using System;
using static Turfquake.V;

namespace Turfquake
{
    public sealed partial class Match
    {
        float decision, patience, preference;
        int favorite;

        void BotSetup()
        {
            decision = .85f + dice.Next()*1.15f - settings.difficulty*.06f;
            if (OffPlay==2) decision += .48f;
            if (OffPlay==3) decision -= .37f;
            if (Distance<=5) decision *= .77f;
            patience = decision + .55f + dice.Next();
            favorite = 1 + dice.Pick(3);
            preference = dice.Next()*2.8f;
        }

        void ReadPocket()
        {
            float threat = Dist(NearestOpponent(Runner,false).pos,Runner.pos);
            if (Age < .52f || (Age < decision && (threat>2.1f || favorite==1))) return;
            float open = float.NegativeInfinity;
            int receiver = -1;
            for (int role=1;role<=3;role++)
            {
                Athlete wr = roster[Qb+role];
                if (wr.stunned>.15f) continue;
                V point = Lead(wr, Fit(.25f+Dist(wr.pos,Runner.pos)/39,.25f,1.22f));
                float space = 12f;
                foreach (var enemy in roster)
                {
                    if (enemy.team == attack || enemy.stunned>.1f || enemy.engage>.1f) continue;
                    float d = Dist(point,enemy.pos+enemy.velocity*.27f);
                    if (d < space) space=d;
                }
                float depth = Math.Min(point.y,100) - spot;
                float need = down==4 ? 6 : down==3 ? 3 : 1.25f;
                float read = Math.Min(6,space) + depth*.125f + (depth>=Distance ? need : 0)
                    + (role==favorite ? preference : 0) + dice.Next()*(2.7f-settings.difficulty);
                if (space<1.85f) read-=2.8f;
                if (read>open) { open = read; receiver = role; }
            }
            if (receiver>=0 && (open>=4 || threat<3.1f || Age>=patience)) Pass(receiver);
            else if (Age>patience) rushing=true;
            else decision+=.13f;
        }

        Athlete NearestOpponent(Athlete p, bool brawl)
        {
            int start = (1-p.team)*7;
            Athlete best = roster[start];
            float cost = float.PositiveInfinity;
            for (int i=start;i<start+7;i++)
            {
                Athlete q = roster[i];
                float d = (q.pos - p.pos).Sqr;
                if (brawl)
                {
                    if (q.protection>0) d+=50f;
                    if (q.stunned>0) d+=4f;
                }
                else if (q.stunned>0 || q.engage>0) d+=80f;
                if (d<cost) { best=q; cost=d; }
            }
            return best;
        }

        Command Think(Athlete p, bool after)
        {
            if (after)
            {
                // Only a few bots join each scrum. The others jog clear of the pile.
                if ((p.role+playCount*3+p.team)%7>=3 || p.hits>0)
                {
                    V back = (p.start - p.pos);
                    return new Command { move = back.Length>4 ? back.Unit*.21f : default };
                }
                var victim = NearestOpponent(p,true);
                V gap = victim.pos-p.pos;
                if (p.brain<=0)
                {
                    p.intent = (gap + victim.velocity*.15f).Unit;
                    p.brain=.12f + dice.Next()*.13f;
                    if (gap.Sqr<22 && p.cooldown<=0 && victim.protection<=0 && Age>.32f &&
                        dice.Next() < .33f) p.windup=.09f;
                }
                return new Command { move=p.intent, boost=true, main=p.windup>0 && gap.Sqr<24 };
            }
            if (Kicking) return default;
            if (p.id==carrier && !InAir)
            {
                if (MayPass)
                    return new Command { move = Age<.58f ? new V(0,-.46f) : new V(Math.Sign(NearestOpponent(p,false).pos.x-p.pos.x)*-.35f,0) };
                return Carry(p);
            }
            if (p.team==Possession)
            {
                if (p.role>=1 && p.role<=3 && (MayPass || InAir || (rushing && !returned && Age < .24f)))
                    return RunRoute(p);
                return Block(p);
            }
            return Cover(p);
        }

        Command RunRoute(Athlete p)
        {
            V[] path = Book.Attack[OffPlay].routes[p.role];
            bool targeted = p.id==target && InAir;
            V to;
            if (targeted) to = Destination - p.pos;
            else
            {
                while (p.path < path.Length && Dist(p.pos,RoutePoint(p.role,p.path))<.86f) p.path++;
                if (p.path>=path.Length) return default;
                to = RoutePoint(p.role,p.path)-p.pos;
            }
            return new Command {
                move = to.Length < .38f ? default : to.Unit,
                boost = targeted && to.Length>flight*Dt*BasePace(p),
                skill = targeted && flight<17 && to.Length>2.9f
            };
        }

        Command Carry(Athlete p)
        {
            int dir = returned ? -1 : 1;
            if (p.brain<=0)
            {
                float best = float.NegativeInfinity;
                bool runningPlay = Book.Attack[OffPlay].run && p.role==1 && !returned;
                V lane = new V(0,dir);
                if (runningPlay && Age<1.36f) lane = RunRoute(p).move;
                // Score several escape lanes using predicted pursuit, yards gained,
                // remaining sideline space and the designed handoff direction.
                for (int i=-4;i<=4;i++)
                {
                    V aim = new V(i*.73f,dir).Unit;
                    V ahead = p.pos + aim*5f;
                    float space = 9;
                    for (int j=0;j<7;j++)
                    {
                        var q = roster[(1-p.team)*7+j];
                        if (q.stunned>.15f || q.engage>.32f || (q.pos.y-p.pos.y)*dir < -1.8f) continue;
                        float d = Dist(ahead,q.pos+q.velocity*.18f);
                        if (d<space) space = d;
                    }
                    float edge = Math.Max(0,Math.Abs(ahead.x)-15.5f);
                    float score = Math.Min(6,space) + aim.y*dir*4.3f + Dot(lane,aim)*(runningPlay && Age<1.36f ? 11 : 1)
                        + Dot(p.intent,aim)*2 - edge*4 + dice.Next()*.32f;
                    if (score>best) { best=score; p.intent=aim; }
                }
                p.brain=.145f + dice.Next()*.055f;
                var nearest = NearestOpponent(p,false);
                V gap = nearest.pos-p.pos;
                if (gap.Sqr < 15 && gap.y*dir>-1 && p.cooldown<=0 && dice.Next()<(runningPlay ? .52f : .125f) + .085f*settings.difficulty)
                {
                    p.windup=.07f;
                    p.committed = dice.Next() < .53f || Math.Abs(p.pos.x)>15;
                }
            }
            return new Command { move=p.intent, boost = p.turbo>.08f || Age<2.1f || charge[p.team]>=100,
                main=p.windup>0 && p.committed, skill=p.windup>0 && !p.committed };
        }

        Command Block(Athlete p)
        {
            if (p.id == Qb && InAir) return default;
            V goal = Runner.pos + new V(0,returned ? -4 : 4);
            Athlete mark = null;
            float best = float.PositiveInfinity;
            for (int i=0;i<7;i++)
            {
                Athlete q = roster[(1-p.team)*7+i];
                if (q.stunned>.12f) continue;
                float d = Dist(p.pos,q.pos) + Dist(goal,q.pos)*.41f;
                if (q.engage>0) d+=4;
                if (p.role == q.role && (MayPass || (rushing && Age<1.35f))) d-=5.8f;
                if (d<best) { mark=q; best=d; }
            }
            V chase = mark==null ? goal : mark.pos + mark.velocity*.095f;
            return new Command { move=(chase-p.pos).Unit, boost= !MayPass && p.turbo>.35f };
        }

        Command Cover(Athlete p)
        {
            V toBall = (InAir ? Destination : Runner.pos) - p.pos;
            int scheme = DefPlay;
            bool rush = p.role>=4 || (p.role==0 && (scheme==1 || scheme==3)) || (p.role==1 && scheme==3);
            bool react = !MayPass && (!InAir || FlightT > .34f - settings.difficulty*.095f);
            if (rushing && Age<.33f && !rush)
                return new Command {move=new V(0,-.25f)};
            if (p.brain<=0)
            {
                p.brain = .105f + dice.Next()*.1f + (2-settings.difficulty)*.028f;
                V goal;
                if (react || rush || (!InAir && toBall.Sqr<9))
                {
                    float intercept = Math.Min(.92f,toBall.Length/15);
                    goal = InAir ? Destination : Runner.pos + Runner.velocity * intercept;
                    if (!InAir && p.role>=4 && MayPass && p.role!=4 && Age<1.05f)
                        goal.x += p.role==5 ? -3.9f : 3.9f;
                    if (!InAir && p.cooldown<=0 && Age>.4f && toBall.Sqr<17 && toBall.Sqr>3.2f &&
                        dice.Next() < .26f + .073f*settings.difficulty) p.windup = .07f;
                    if (InAir && flight<18 && toBall.Sqr<9 && dice.Next()<.11f+.10f*settings.difficulty)
                        p.windup = .09f;
                }
                else
                {
                    int role = p.role==2 || p.role==3 ? p.role : 1;
                    Athlete wr = roster[Qb+role];
                    V match = wr.pos + new V(0,1.85f) + wr.velocity*.1f;
                    goal = match;
                    float centre = LineX;
                    if (p.role==1)
                    {
                        float depth = 11;
                        float x = 0;
                        for (int r=1;r<=3;r++)
                        {
                            Athlete deep = roster[Qb+r];
                            if (deep.pos.y-spot>depth) { depth=deep.pos.y-spot; x=deep.pos.x; }
                        }
                        goal = new V(x*.68f,spot+depth+2);
                    }
                    if (scheme == 4)
                    {
                        V zone = new V(centre+(role==2 ? -9 : role==3 ? 9 : 0),spot+(p.role==1 ? 16 : 5));
                        goal = Dist(zone,match)<6.5f ? match : zone;
                    }
                    else if (scheme==2 || scheme==5)
                    {
                        float cushion = scheme==5 ? 4 : 1.6f;
                        if (p.role==0) goal = new V(centre+wr.pos.x*.4f,spot+6);
                        if (role>=2) goal.y = Math.Max(goal.y + cushion,spot+(scheme==5 ? 14 : 8));
                    }
                    else if (p.role==0 && match.y<spot+1) goal=new V(centre,spot+3);
                }
                V delta = goal.Clamp(-18,18,-8,107)-p.pos;
                p.intent = delta.Length<.58f ? default : delta.Unit;
            }
            return new Command {
                move=p.intent, boost=(react || (rush && Age>1.1f)) && (p.turbo>.14f || charge[p.team]>=100),
                main=!InAir && p.windup>0 && toBall.Sqr<23, skill=InAir && p.windup>0
            };
        }
    }
}
