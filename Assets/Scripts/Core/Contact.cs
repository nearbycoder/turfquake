using System;
using static Turfquake.V;

namespace Turfquake
{
    public sealed partial class Match
    {
        static float Tick(float t) => t <= Dt ? 0 : t-Dt;

        void RunFrame(bool after)
        {
            for (int s=0;s<4;s++)
            {
                if (!seats[s].Joined) continue;
                if (orders[s].swap || (orders[s].right && seats[s].team != Possession && !after))
                    Switch(s);
            }
            for (int i=0;i<2;i++) surge[i] = Tick(surge[i]);
            if (!after && MayPass && Runner.Human) Pass(orders[Runner.seat].Pass);
            else if (!after && MayPass) ReadPocket();
            foreach (Athlete p in roster)
            {
                p.stunned=Tick(p.stunned); p.dodge=Tick(p.dodge); p.evade=Tick(p.evade);
                p.leap=Tick(p.leap); p.drive=Tick(p.drive); p.cooldown=Tick(p.cooldown);
                p.release=Tick(p.release); p.catchTime=Tick(p.catchTime); p.engage=Tick(p.engage);
                p.brain=Tick(p.brain); p.shield=Tick(p.shield); p.impact=Tick(p.impact);
                p.protection=Tick(p.protection); p.windup=Tick(p.windup);
                if (p.stunned>0)
                {
                    p.velocity = p.knock * Sat(p.stunned/p.downDuration*1.6f);
                    p.knock *= .949f;
                    p.pos = (p.pos + p.velocity * Dt).Clamp(-21,21,-9.3f,109.3f);
                    continue;
                }
                if (p.dive>0)
                {
                    p.dive=Tick(p.dive);
                    p.velocity = p.launch * (10f + p.dive*17f);
                    p.pos += p.velocity * Dt;
                    if (p.dive == 0) Fall(p,p.launch*3.5f,.34f);
                }
                else
                {
                    Command cmd = p.Human ? orders[p.seat] : default;
                    bool assist = !p.Human || (cmd.move.Sqr<.01f && !after &&
                        ((p.team==attack && p.id!=carrier && !returned) || (p.id==carrier && p.catchTime>.12f)));
                    if (assist || (!after && Kicking))
                    {
                        Command help = Think(p,after);
                        if (p.Human) { cmd.move = help.move; cmd.boost |= help.boost; }
                        else cmd = help;
                    }
                    Move(p,cmd,after);
                }
                if (after || carrier!=p.id || InAir)
                    p.pos = p.pos.Clamp(after?-21:-18.2f,after?21:18.2f,-9.5f,109.5f);
            }
            if (!after)
            {
                FlightFrame();
                if (phase != Phase.Live) return;
                CheckField();
                if (phase != Phase.Live || Kicking) return;
            }
            Interactions(after);
        }

        float BasePace(Athlete p)
        {
            float speed = p.role>=4 ? 7.45f : p.role==0 && p.team==attack ? 8.4f : 9.1f;
            speed += (teams[p.team].pace-8)*.17f;
            if (p.team!=Possession && p.role<4 && !MayPass && !InAir && Age>1.6f)
                speed += Fit((Age-1.6f)*.53f,0,1.95f);
            if (p.team==0) speed += settings.speed*.16f;
            if (!p.Human) speed += (settings.difficulty-1) * (p.team==1 ? .45f : .12f);
            return speed;
        }

        void Move(Athlete p, Command cmd, bool after)
        {
            bool runner = p.id==carrier && !InAir && !after;
            bool pursuit = p.team!=Possession;
            bool actionable = p.cooldown<=0 && p.release<=0 && (!Kicking || after);
            V dir = cmd.move;
            if (dir.Sqr > 1) dir = dir.Unit;
            if (cmd.boost && dir.Sqr<.02f)
            {
                if (after) dir = (NearestOpponent(p,true).pos-p.pos).Unit;
                else if (runner) dir = new V(0,returned ? -1 : 1);
                else if (pursuit) dir = ((InAir ? Destination : Runner.pos)-p.pos).Unit;
            }
            if (!after && !Kicking && cmd.boost && charge[p.team]>=100 && surge[p.team]<=0 &&
                (p.Human || Captain(p.team)<0))
            {
                charge[p.team] = 0; surge[p.team] = 3.4f;
                stats[p.team].overdrives++;
                Emit(Cue.Powered,p.id);
            }
            bool powered = surge[p.team]>0;
            p.boosting = cmd.boost && dir.Sqr>.02f && (p.turbo>.02f || powered) && p.engage<=0;
            p.turbo = Sat(p.turbo + (p.boosting && !powered ? -.37f + (p.team==0 ? settings.stamina*.04f : 0) : cmd.boost ? 0 : settings.modifier==Modifier.Battery ? .42f : .21f)*Dt);
            if (actionable && p.engage<=0 && (after || !runner) && cmd.main && !(p.release>0))
            {
                Dive(p,dir,after);
                return;
            }
            if (actionable && runner && !MayPass && cmd.main)
            {
                p.drive = .36f; p.cooldown = .84f;
                Emit(Cue.Charge,p.id);
            }
            if (actionable && runner && (cmd.skill || (!MayPass && (cmd.left || cmd.right))))
            {
                p.dodge = .49f;
                p.evade = powered ? .49f : .255f;
                p.cooldown = .93f;
                int side = cmd.left ? -1 : cmd.right ? 1 : (dir.x<-.1f ? -1 : dir.x>.1f ? 1 : (p.pos.x>0 ? -1 : 1));
                p.velocity += new V(side*8,0);
                Emit(Cue.Spin,p.id);
            }
            else if (actionable && !runner && cmd.skill)
            {
                p.leap = .55f;
                p.cooldown = .87f;
                Emit(Cue.Jump,p.id);
            }
            float pace = BasePace(p) * (p.boosting ? 1.28f : 1) * (powered ? 1.09f : 1);
            if (p.drive>0) pace *= 1.19f;
            if (p.engage>0) pace *= .18f;
            if (p.release>0) pace *= .3f;
            if (p.dodge>.24f) pace *= 1.17f;
            if (p.id == Qb && MayPass && dir.y<-.2f) pace *= .81f;
            if (dir.Sqr>.01f && p.release<=0) p.facing = dir.Unit;
            if (p.drive>.19f && dir.Sqr<.04f) dir = p.facing;
            float grip = p.dodge>.26f ? .047f : p.engage>0 ? .38f : .2f;
            p.velocity += (dir*pace-p.velocity) * grip;
            p.pos += p.velocity*Dt;
        }

        void Dive(Athlete p, V aim, bool after)
        {
            Athlete prey = !after && p.team != Possession && !InAir ? Runner : NearestOpponent(p,after);
            V link = prey.pos - p.pos;
            if (aim.Sqr<.01f || (link.Sqr < 30 && Dot(aim,link.Unit)>-.2f))
                aim = link + prey.velocity * Math.Min(.21f,link.Length*.04f);
            p.launch = p.facing = aim.Sqr<.001f ? p.facing : aim.Unit;
            p.dive = .32f;
            p.cooldown = .74f;
            p.airHit = false;
            Emit(Cue.Dive,p.id,.55f);
        }

        void Fall(Athlete p, V impulse, float seconds)
        {
            p.knock = impulse;
            p.dive = p.engage = p.leap = p.dodge = p.evade = p.drive = 0;
            p.boosting = false;
            p.stunned = p.downDuration = seconds;
            p.protection = .33f;
            p.impact = .21f;
            p.velocity = impulse;
        }

        void Slam(Athlete p, Athlete victim, bool after, bool heavy)
        {
            V push = ((victim.pos-p.pos).Unit + p.facing*1.25f + new V(0,.002f)).Unit;
            float force = heavy ? (p.boosting || surge[p.team]>0 ? 1.32f : 1.1f) : .72f;
            force += (teams[p.team].muscle-8)*.035f;
            if (p.team == 0) force += settings.strength*.035f;
            p.airHit = true;
            p.hits++;
            if (after)
            {
                stats[p.team].smashes++;
                Gain(p.team,settings.modifier==Modifier.Bounty ? 10 : 5);
            }
            else if (heavy) { stats[p.team].bigHits++; Gain(p.team,7); }
            Fall(victim,push*(heavy ? 16*force : 7*force), heavy ? .93f : .67f);
            if (p.dive>0) Fall(p,push*6f,.42f);
            else { p.cooldown = .52f; p.impact=.14f; p.velocity *= .4f; }
            Emit(heavy ? Cue.Flatten : Cue.Hit,victim.id,force);
        }

        void Interactions(bool after)
        {
            for (int a=0;a<roster.Length;a++)
            for (int b=a+1;b<roster.Length;b++)
            {
                Athlete p = roster[a], q = roster[b];
                V link = q.pos - p.pos;
                if (link.Sqr>3.7f) continue;
                float distance = Math.Max(.001f,link.Length);
                bool same = p.team==q.team;
                if (!same)
                {
                    if (after)
                    {
                        if (CanHit(p,q,distance)) Slam(p,q,true,true);
                        else if (CanHit(q,p,distance)) Slam(q,p,true,true);
                    }
                    else if (!InAir && (p.id==carrier || q.id==carrier))
                    {
                        Athlete guard = p.id==carrier ? q : p;
                        if (Tackle(guard,Runner,distance)) return;
                        // A well-timed spin or truck must be able to clear the defender.
                        continue;
                    }
                    else if (p.stunned<=0 && q.stunned<=0)
                    {
                        Athlete blocker = p.team==Possession ? p : q;
                        Athlete guard = p.team==Possession ? q : p;
                        if (CanHit(blocker,guard,distance)) Slam(blocker,guard,false,true);
                        else if (CanHit(guard,blocker,distance)) Slam(guard,blocker,false,true);
                        else if (distance < 1.48f && blocker.dive<=0 && guard.dive<=0 &&
                            (blocker.role>=4 || returned || completed || rushing) &&
                            guard.protection<=0 && blocker.cooldown<=0 && guard.engage<=0)
                        {
                            float strength = (teams[blocker.team].muscle-teams[guard.team].muscle)*.05f;
                            if (blocker.team == 0) strength += settings.strength*.04f;
                            float hold = (blocker.role>=4 ? .84f : .27f) + dice.Next()*.58f + strength;
                            if (surge[guard.team]>0) hold *= .4f;
                            guard.engage = blocker.engage = Math.Max(.15f,hold);
                            blocker.cooldown = guard.engage + 1.25f;
                            guard.protection = guard.engage + .87f;
                            blocker.blocks++;
                            blocker.facing = (guard.pos - blocker.pos).Unit;
                            guard.facing = blocker.facing * -1;
                            Emit(Cue.Hit,guard.id,.21f);
                        }
                    }
                }
                if (p.stunned>0 || q.stunned>0 || p.dive>0 || q.dive>0) continue;
                float separation = same ? 1.06f : 1.21f;
                if (distance >= separation) continue;
                V offset = link * ((separation - distance)*.46f/distance);
                if (p.id!=carrier || after) p.pos -= offset;
                if (q.id!=carrier || after) q.pos += offset;
            }
        }

        static bool CanHit(Athlete p, Athlete victim, float distance)
            => p.dive>0 && !p.airHit && victim.protection<=0 && distance < 1.78f;

        bool Tackle(Athlete guard, Athlete runner, float distance)
        {
            if (guard.stunned>0 || guard.engage>0 || runner.protection>0 || Age<.23f) return false;
            bool heavy = guard.dive>0 || (guard.boosting && guard.velocity.Sqr>78);
            float radius = guard.dive>0 ? 1.75f : guard.boosting ? 1.32f : 1.16f;
            if (distance >= radius) return false;
            float advantage = teams[runner.team].muscle - teams[guard.team].muscle;
            if (runner.team == 0) advantage+=settings.strength;
            if (guard.team == 0) advantage-=settings.strength;
            bool truck = runner.drive>0 && Dot(runner.facing,(guard.pos-runner.pos).Unit)>-.2f;
            bool steamroll = surge[runner.team]>0 && !heavy && runner.boosting;
            if (runner.evade>0 || (truck && (guard.dive<=0 || runner.drive>.2f)) || steamroll ||
                (!heavy && runner.boosting && runner.shield<=0 && dice.Next()<Fit(.15f+advantage*.04f,.04f,.34f)))
            {
                runner.protection=.28f;
                runner.shield = 1.35f;
                runner.drive = Math.Min(.12f,runner.drive);
                stats[runner.team].breaks++;
                Gain(runner.team,8);
                Fall(guard,((guard.pos-runner.pos).Unit+runner.facing*.5f)*9f, .67f);
                Emit(Cue.Break,guard.id,truck ? 1.25f : .8f);
                return false;
            }
            bool sack = MayPass;
            Slam(guard,runner,false,heavy);
            End(runner.pos.y<=0 && !returned ? Result.Safety : sack ? Result.Sack : Result.Tackle);
            return true;
        }
    }
}
