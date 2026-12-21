using System;

namespace Turfquake
{
    public sealed class Play
    {
        public readonly string name, hint;
        public readonly V[][] routes;
        public readonly bool run;
        public Play(string name, string hint, V[] left, V[] mid, V[] right, bool run = false)
        {
            this.name = name;
            this.hint = hint;
            this.run = run;
            routes = new[] { Array.Empty<V>(), mid, left, right };
        }
    }

    public static class Book
    {
        public const int Kick = 6, Punt = 7;
        static V[] Route(params float[] xy)
        {
            V[] path = new V[xy.Length/2];
            for (int i=0;i<path.Length;i++) path[i] = new V(xy[i*2],xy[i*2+1]);
            return path;
        }

        // Used by the play diagrams, on-field route trails and the receivers themselves.
        public static readonly Play[] Attack = {
            new Play("Crossfire","Two crossing routes. Hit the open side.",
                Route(-11,5, 7,13, 15,26), Route(2,3, 2,30), Route(11,8, -8,18, -14,27)),
            new Play("Jet sweep","Auto handoff. Sprint around the right edge.",
                Route(-11,12,-3,24), Route(9,-2,14,8,14,29), Route(13,4, 9,14), true),
            new Play("Moonshot","Three deep threats. Give them time.",
                Route(-13,10,-15,36), Route(-4,5,1,17,2,34), Route(12,10,13,38)),
            new Play("Slipstream","Quick outlet left. Cut back inside.",
                Route(-10,7,-2,18), Route(-10,-1,-15,4,-14,22), Route(11,6,3,12,8,28)),
            new Play("Wrecking ball","Auto handoff. Burst through the middle.",
                Route(-10,6,-5,12), Route(-2,4, 2,13,1,28), Route(9,6,8,17), true),
            new Play("Switchback","Outside curls with a deep wheel route.",
                Route(-12,13,-15,9), Route(8,1,6,17,-2,33), Route(12,16,15,11)),
            new Play("Field goal","Time the kick for three points.",Route(),Route(),Route()),
            new Play("Punt","Pin them back and flip the field.",Route(),Route(),Route())
        };

        public static readonly Play[] Guard = {
            new Play("Lockdown","Trail each receiver. Rush three.",
                Route(-11,0), Route(0,-5), Route(11,0)),
            new Play("Shockwave","Send the backer. Stop the run early.",
                Route(-12,2), Route(-2,-6), Route(12,2)),
            new Play("Twin peaks","Two deep zones. Cover the sidelines.",
                Route(-10,15), Route(0,6), Route(10,15)),
            new Play("All out","Five rushers. Leave the deep middle open.",
                Route(-12,2), Route(0,-5), Route(12,2)),
            new Play("Tripwire","Sit underneath and cut off short throws.",
                Route(-9,6), Route(0,4), Route(9,6)),
            new Play("Lookout","Protect the goal line against deep passes.",
                Route(-12,22), Route(0,11), Route(12,22))
        };
        public static readonly V[] Offense = {
            new V(0,-4.6f), new V(-3.2f,-5.2f), new V(-11.5f,-.7f),
            new V(11.5f,-.7f), new V(0,-.45f), new V(-2.15f,-.65f), new V(2.15f,-.65f)
        };
        public static V Attacker(int role, int play)
        {
            if (role == 1 && play == 1) return new V(3.65f,-4);
            if (role == 1 && play == 4) return new V(-1.25f,-3.55f);
            if (role == 0 && play >= Kick) return new V(0,-6);
            return Offense[role];
        }
        public static V Defender(int role, int scheme)
        {
            bool rush = scheme == 1 || scheme == 3;
            switch(role)
            {
                case 0: return new V(rush ? -3.5f : -1, rush ? 2.8f : 5.5f);
                case 1: return new V(scheme == 3 ? 3.5f : 1.8f, scheme == 3 ? 3f : scheme == 5 ? 16 : 11);
                case 2: case 3: return new V(role == 2 ? -11.2f : 11.2f, scheme == 5 ? 9 : scheme == 4 ? 3 : 5);
                case 4: return new V(0,1.15f);
                default: return new V(role == 5 ? -2.75f : 2.75f,1.3f);
            }
        }
    }
}
