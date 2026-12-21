using System;

namespace Turfquake
{
    public enum Modifier { Standard, ShortField, Battery, RedZone, Bounty, Iron, Sudden }

    public readonly struct Event
    {
        public readonly string name, rule, objective;
        public readonly Modifier modifier;
        public readonly int target;
        public Event(string name, string rule, Modifier modifier, int target, string objective)
        {
            this.name = name; this.rule = rule; this.modifier = modifier;
            this.target = target; this.objective = objective;
        }
    }

    [Serializable]
    public sealed class Career
    {
        public const int Stops = 7, MaxUpgrade = 3;
        public static readonly Event[] Tour = {
            new Event("Opening night","First downs take just 15 yards.",Modifier.ShortField,3,"Complete 3 passes"),
            new Event("Live wire","Turbo refills twice as fast.",Modifier.Battery,2,"Break 2 tackles"),
            new Event("Red alert","Start every scoring drive at midfield.",Modifier.RedZone,40,"Rush for 40 yards"),
            new Event("The rumble","Aftershock hits earn double charge.",Modifier.Bounty,3,"Trigger 3 overdrives"),
            new Event("Heavy metal","A first down takes 25 yards.",Modifier.Iron,30,"Break a 30-yard play"),
            new Event("Last stand","Two short quarters. No halftime lead is safe.",Modifier.Sudden,3,"Land 3 big hits in play"),
            new Event("Quake Bowl","Four quarters for the title.",Modifier.Standard,3,"Score 3 touchdowns")
        };
        public static readonly string[] Parts = { "Speed", "Power", "Hands", "Turbo" };
        public static readonly string[] Benefits = { "Run faster", "Break blocks & hit harder", "Catch wider throws", "Burn less turbo" };

        public int team = -1, stage, coins, wins, losses, crowns, bestScore, touchdowns, bonusMask, medalMask;
        public int[] upgrades = new int[4];
        public int[] results = new int[Stops];
        public int[] goals = new int[Stops];
        public bool Started => team>=0 && team<Club.All.Length;
        public bool Complete => stage>=Stops;
        public int Medals
        {
            get { int total=0; for (int i=0;i<Stops;i++) total+=results[i]; return total; }
        }
        public bool Chrome => crowns>0 || Medals>=8;
        public int Rival(int index)
        {
            // Visit all seven opponents, keeping the toughest for the final.
            int last = team==7 ? 0 : 7;
            int count=0;
            for (int i=1;i<=8;i++)
            {
                int id = (team+i)%8;
                if (id==team || id==last) continue;
                if (index==count++) return id;
            }
            return last;
        }
        public void Start(int id)
        {
            if (id<0 || id>=8) return;
            team=id;
            stage=coins=bonusMask=medalMask=0;
            upgrades=new int[4];
            results=new int[Stops];
            goals=new int[Stops];
        }
        public void Repair()
        {
            if (!Started) team=-1;
            if (upgrades==null || upgrades.Length!=4) upgrades=new int[4];
            if (results==null || results.Length!=Stops) results=new int[Stops];
            if (goals==null || goals.Length!=Stops) goals=new int[Stops];
            stage=Math.Min(Stops,Math.Max(0,stage));
            for(int i=0;i<4;i++) upgrades[i]=Math.Min(MaxUpgrade,Math.Max(0,upgrades[i]));
        }
        public int Price(int i) => upgrades[i]+1;
        public bool Buy(int i)
        {
            if (i<0 || i>=4 || upgrades[i]>=MaxUpgrade || coins<Price(i)) return false;
            coins-=Price(i);
            upgrades[i]++;
            return true;
        }
        public MatchSettings SetUp(int index, int difficulty, bool chrome)
        {
            return new MatchSettings {
                home=team, away=Rival(index), stadium=Rival(index), quarterSeconds=index==6 ? 45 : 30,
                difficulty=Math.Min(2, Math.Max(0,difficulty + (index<2 ? -1 : index>=5 ? 1 : 0))),
                speed=upgrades[0], strength=upgrades[1], catchSkill=upgrades[2], stamina=upgrades[3],
                altKit=chrome && Chrome, modifier=Tour[index].modifier
            };
        }
        public static int Progress(int index, Line l)
        {
            switch(index)
            {
                case 0: return l.completions;
                case 1: return l.breaks;
                case 2: return l.rushYards;
                case 3: return l.overdrives;
                case 4: return l.longest;
                case 5: return l.bigHits;
                default: return l.touchdowns;
            }
        }

        public Award Record(int index, Line us, Line them)
        {
            if (index<0 || index>=Stops || index>stage || us.score==them.score)
                throw new ArgumentOutOfRangeException(nameof(index));
            bool won=us.score>them.score, advancing=won && index==stage;
            int progress = Progress(index,us);
            bool goal = progress>=Tour[index].target;
            bool firstGoal = goal && (bonusMask & 1<<index)==0;
            bool bigWin = us.score-them.score>=10;
            bool firstMargin = bigWin && (medalMask & 1<<index)==0;
            bool wasChrome = Chrome;
            if (firstGoal) bonusMask |= 1<<index;
            if (firstMargin) medalMask |= 1<<index;
            // One medal each for the win, the side objective and a ten-point margin.
            // Objectives persist on rematches, even if achieved during a loss.
            if (won || results[index]>0)
                results[index] = 1 + ((bonusMask & 1<<index)!=0 ? 1 : 0) + ((medalMask & 1<<index)!=0 ? 1 : 0);
            goals[index] = Math.Max(goals[index],progress);
            if (won) wins++; else losses++;
            bestScore=Math.Max(bestScore,us.score);
            touchdowns+=us.touchdowns;
            int pay = (advancing ? 3 : 1) + (firstGoal ? 2 : 0) + (firstMargin ? 1 : 0);
            coins+=pay;
            if (advancing && ++stage==Stops) crowns++;
            return new Award { pay=pay, goal=goal, progress=progress, stars=results[index],
                title=advancing && index==Stops-1, unlocked=!wasChrome && Chrome };
        }
    }

    public struct Award
    {
        public int pay, stars, progress;
        public bool title, goal, unlocked;
    }
}
