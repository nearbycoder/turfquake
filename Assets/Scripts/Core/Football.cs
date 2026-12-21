// Simulation coordinates are in yards. The offense always attacks toward +y.
// The rendering layer maps y to world z. No Unity types or wall-clock dependencies here.
using System;

namespace Turfquake
{
    public struct V
    {
        public float x, y;
        public V(float x, float y) { this.x = x; this.y = y; }
        public float Sqr => x*x + y*y;
        public float Length => (float)Math.Sqrt(Sqr);
        public V Unit { get { float n = Length; return n < .00001f ? default : this / n; } }
        public static V operator +(V a, V b) => new V(a.x + b.x, a.y + b.y);
        public static V operator -(V a, V b) => new V(a.x - b.x, a.y - b.y);
        public static V operator *(V a, float b) => new V(a.x * b, a.y * b);
        public static V operator /(V a, float b) => new V(a.x / b, a.y / b);
        public static float Dot(V a, V b) => a.x*b.x + a.y*b.y;
        public static float Dist(V a, V b) => (a-b).Length;
        public V Clamp(float left, float right, float lo, float hi)
            => new V(Fit(x, left, right), Fit(y, lo, hi));
        public static float Fit(float n, float min, float max) => Math.Max(min, Math.Min(n,max));
        public static float Sat(float v) => Fit(v,0,1);
    }

    public enum Phase { Huddle, Set, Live, Aftershock, Try, Final }
    public enum Result { Tackle, Sack, Incomplete, Out, Touchdown, Safety, Interception, Kick, Miss, Punt, Conversion, Denied }
    public enum Cue { Lock, Ready, Hike, Throw, Catch, Pick, Swat, Charge, Spin, Jump, Dive, Hit, Flatten, Whistle, Score, Horn, Turnover, First, Kick, Powered, Break }
    public struct Signal
    {
        public Cue type;
        public int pawn;
        public V pos, dir;
        public float force;
    }

    public struct Command
    {
        public V move;
        public bool main, left, right, skill, swap, boost;
        public int Pass => left ? 2 : right ? 3 : main ? 1 : -1;
        public void ClearEdges() { main = left = right = skill = swap = false; }
    }

    // Slots belong to people, not the characters they happen to control this down.
    public sealed class Seat
    {
        public int team = -1, pawn = -1;
        public bool Joined => team >= 0;
    }

    public sealed class Athlete
    {
        public readonly int id, team, role;
        public int seat = -1, path, blocks, hits;
        public bool Human => seat >= 0;
        public V pos, velocity, facing, knock, launch, start;
        public float turbo, stunned, downDuration, dive, dodge, evade, leap, drive, cooldown,
            release, catchTime, engage, windup, brain, shield, impact, protection;
        public bool boosting, committed, airHit;
        public V intent;
        public Athlete(int id) { this.id = id; team = id / 7; role = id % 7; }
        public void Set(V p, bool attacking)
        {
            pos = start = p;
            facing = new V(0, attacking ? 1 : -1);
            velocity = intent = launch = knock = default;
            turbo = 1;
            stunned = dive = evade = dodge = leap = drive = cooldown = release = catchTime =
                engage = windup = brain = shield = impact = protection = 0;
            downDuration = 1;
            boosting = committed = airHit = false;
            path = blocks = hits = 0;
        }
    }

    [Serializable]
    public sealed class Line
    {
        public int score, touchdowns, rushYards, passYards, completions, attempts, picks, sacks,
            rushes, firsts, plays, smashes, breaks, bigHits, fieldGoals, longest, overdrives;
        public int Yards => rushYards + passYards;
    }

    public sealed class Club
    {
        public readonly string city, name, code, primary, secondary, trim, stadium, trait;
        public readonly int pace, muscle, hands;
        public Club(string city, string name, string code, string primary, string secondary, string trim,
            int pace, int muscle, int hands, string stadium, string trait)
        {
            this.city = city; this.name = name; this.code = code; this.primary = primary;
            this.secondary = secondary; this.trim = trim; this.pace = pace; this.muscle = muscle;
            this.hands = hands; this.stadium = stadium; this.trait = trait;
        }
        // Each team gets the same number of rating points.
        public static readonly Club[] All = {
            new Club("Motor City", "Nitro", "NIT", "F2381C", "101B38", "FFCA38", 9,8,7, "The Furnace", "Fast off the snap"),
            new Club("Bay City", "Surge", "SRG", "155DF5", "092263", "55F5FF", 8,7,9, "Pier 99", "Deep-ball specialists"),
            new Club("Evergreen", "Fangs", "FNG", "008A69", "06323F", "CAFD32", 10,6,8, "The Canopy", "Deadly on the edge"),
            new Club("Las Vegas", "Aces", "ACE", "8725D7", "250B4A", "FF7CCD", 7,7,10, "Neon Bowl", "Fearless in traffic"),
            new Club("Iron Valley", "Anvils", "ANV", "FFB312", "262442", "FFF5D9", 6,10,8, "The Foundry", "Crushing front line"),
            new Club("Frost Bay", "Howl", "HWL", "76DDF3", "152C52", "F6FDFF", 7,9,8, "Icebox", "Hard to bring down"),
            new Club("South Beach", "Razors", "RAZ", "E21767", "301244", "2FFADE", 9,6,9, "High Tide", "Quick cuts, sure hands"),
            new Club("Black Rock", "Havoc", "HAV", "333555", "111128", "FF5248", 8,10,6, "Ground Zero", "Punishing ground game")
        };
    }

    public sealed class MatchSettings
    {
        public int home, away = 1, quarterSeconds = 45, difficulty = 1;
        public int speed, strength, catchSkill, stamina;
        public bool practice, altKit;
        public Modifier modifier;
        public int Quarters => modifier==Modifier.Sudden ? 2 : 4;
        public int StartYard => modifier==Modifier.RedZone ? 50 : 25;
        public int Series => modifier==Modifier.ShortField ? 15 : modifier==Modifier.Iron ? 25 : 20;
        public int stadium = -1;
        public int arena => stadium < 0 ? home : stadium;
        public int ClubId(int team) => team == 0 ? home : away;
    }

    // Tiny, portable generator. The same seed and commands give the same game on every platform.
    internal struct Dice
    {
        uint state;
        public Dice(int seed) { state = (uint)seed | 1; }
        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFF) * (1f / 16777216f);
        }
        public int Pick(int count) => (int)(Next() * count);
    }
}
