using System;
using static Turfquake.V;

namespace Turfquake
{
    public sealed partial class Match
    {
        int flight, travel;
        V origin, flightEnd;
        int target = -1;
        bool kickMade;
        public int Target => target;
        public bool InAir => flight > 0;
        public V Destination => flightEnd;
        public float FlightT => InAir ? 1f - (float)flight/travel : 0;
        public V Ball => InAir ? origin + (flightEnd-origin)*FlightT : Runner.pos;
        public float BallHeight
        {
            get
            {
                if (!InAir) return 1.65f;
                float u = FlightT, h = Kicking ? 12f : Math.Min(6,1.25f+Dist(origin,flightEnd)*.105f);
                return (Kicking ? .45f + (OffPlay == Book.Kick ? 5 : 0)*u : 2.1f - u*.35f)
                    + 4*u*(1-u)*h;
            }
        }

        public V RoutePoint(int role, int index)
        {
            V[] path = Book.Attack[OffPlay].routes[role];
            return (new V(LineX,spot) + path[index]).Clamp(-17.25f,17.25f,-7,106);
        }

        V Lead(Athlete p, float seconds)
        {
            if (p.Human && orders[p.seat].move.Sqr > .01f)
                return (p.pos + p.velocity * seconds).Clamp(-18,18,-8,107);
            V[] route = Book.Attack[OffPlay].routes[p.role];
            float left = seconds * BasePace(p) * .95f;
            V result = p.pos;
            for (int i=p.path;i<route.Length;i++)
            {
                V to = RoutePoint(p.role,i) - result;
                if (to.Length >= left) return result + to.Unit*left;
                result += to; left -= to.Length;
            }
            return result;
        }

        void Pass(int role)
        {
            if (role < 1 || role > 3 || !MayPass || Runner.stunned>0 || Runner.dive>0) return;
            Athlete receiver = roster[Qb+role];
            attempted = true;
            if (!conversion) stats[attack].attempts++;
            origin = Runner.pos + Runner.facing*.4f;
            float dist = Dist(origin,receiver.pos);
            float seconds = Fit(.25f+dist/39, .24f, 1.23f);
            if (surge[attack]>0) seconds *= .77f;
            flightEnd = receiver.stunned > .08f ? receiver.pos : Lead(receiver,seconds*.92f);
            target = receiver.id;
            Runner.facing = (flightEnd-origin).Unit;
            Runner.release = .33f;
            travel = flight = (int)Math.Ceiling(seconds*Hz);
            Emit(Cue.Throw,carrier);
        }

        void Kick(float error)
        {
            origin = Runner.pos;
            target = -1;
            kickMade = error <= KickWindow;
            float distance = 35 + 15 * (1-Sat(error));
            float offset = kickMade ? 2f*error : 3.6f + error*6f;
            if (dice.Next() < .5f) offset *= -1;
            flightEnd = OffPlay == Book.Kick ? new V(offset,109) : new V(LineX*.6f,Math.Min(108,spot+distance));
            travel = flight = OffPlay == Book.Kick ? 115 : 136;
            Runner.release = .6f;
            Emit(Cue.Kick,carrier);
        }

        void FlightFrame()
        {
            if (!InAir) return;
            if (Kicking)
            {
                if (--flight <= 0) End(OffPlay == Book.Punt ? Result.Punt : kickMade ? Result.Kick : Result.Miss);
                return;
            }
            // Contact with a descending pass is decided in world space. A jumping
            // defender gets both a higher reach and a larger interception radius.
            float t = FlightT;
            V here = Ball;
            float height = BallHeight;
            Athlete catcher = roster[target];
            if (t > .54f && height <= 3.55f)
            {
                Athlete guard = null;
                float best = float.PositiveInfinity;
                for (int j=0;j<7;j++)
                {
                    Athlete p = roster[Defense*7+j];
                    if (p.stunned>0 || p.dive>0 || p.engage>0) continue;
                    bool high = p.leap > .1f;
                    float reach = high ? 3.55f : 2.52f;
                    if (height > reach) continue;
                    float d = Dist(p.pos,here);
                    if (d < (high ? 1.68f : 1.12f) && d < best) { best=d; guard=p; }
                }
                if (guard != null)
                {
                    float gap = Dist(catcher.pos,here)-best;
                    float bias = (teams[attack].hands-8)*.045f + (attack==0 ? settings.catchSkill*.045f : 0);
                    bool contest = gap > .24f+bias || guard.leap>.1f || catcher.stunned>0;
                    if (contest && (catcher.leap<=.08f || gap > .64f || guard.leap>.1f))
                    {
                        if ((guard.leap>.1f && gap>-.25f) || gap > 2.0f+bias || (best<.6f && t>.84f && gap>.76f+bias))
                        {
                            returned = true;
                            if (!conversion) stats[Defense].picks++;
                            TakeBall(guard.id);
                            Runner.catchTime = .32f;
                            Runner.protection = .24f;
                            Runner.facing = new V(0,-1);
                            Runner.velocity = Runner.facing * 5;
                            flight = 0; target = -1;
                            Emit(Cue.Pick,carrier);
                            return;
                        }
                        Emit(Cue.Swat,guard.id);
                        End(Result.Incomplete);
                        return;
                    }
                }
            }
            if (--flight > 0) return;
            float radius = 2.02f + (teams[attack].hands-8)*.15f + (catcher.leap>0 ? 1.45f : 0)
                + (attack==0 ? settings.catchSkill*.15f : 0);
            if (Dist(catcher.pos,flightEnd)>radius || catcher.stunned>.07f)
            {
                End(Result.Incomplete);
                return;
            }
            completed = true;
            if (!conversion) stats[attack].completions++;
            TakeBall(catcher.id);
            Runner.catchTime = .32f;
            Runner.protection = .135f;
            target = -1;
            Emit(Cue.Catch,carrier);
        }

        void CheckField()
        {
            if (InAir) return;
            V p = Runner.pos;
            if (Math.Abs(p.x) >= Sideline)
            {
                outOfBounds = true;
                End(p.y <= 0 && !returned ? Result.Safety : Result.Out);
            }
            else if (returned ? p.y <= 0 : p.y >= 100) End(Result.Touchdown);
            else if (p.y <= -9.85f || p.y >= 109.85f) End(returned ? Result.Interception : Result.Safety);
            else if (elapsed >= PlayLimit) End(p.y<=0 ? Result.Safety : Result.Tackle);
            else if (carrier == Qb && p.y >= spot) rushing = true;
        }
    }
}
