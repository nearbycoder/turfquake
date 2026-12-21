using System;
using static Turfquake.V;

namespace Turfquake
{
    public sealed partial class Match
    {
        public const int Hz = 60, AfterFrames = 3 * Hz;
        public const int PlayLimit = 14 * Hz;
        public int LiveTicks { get; private set; }
        public const float Dt = 1f / Hz, Sideline = 18.5f;
        public int ToGo => settings.Series;
        public readonly MatchSettings settings;
        public readonly Athlete[] roster = new Athlete[14];
        public readonly Line[] stats = { new Line(), new Line() };
        public readonly Seat[] seats = { new Seat(), new Seat(), new Seat(), new Seat() };
        public readonly int[] call = { -1, -1 };
        public readonly float[] charge = { 15, 15 };
        public readonly float[] surge = { 0, 0 };
        public readonly Club[] teams;
        public Action<Signal> Sound;
        public Phase phase { get; private set; }
        public Result result { get; private set; }
        public int attack { get; private set; }
        public int Defense => 1 - attack;
        public int down { get; private set; }
        public int spot { get; private set; }
        public int marker { get; private set; }
        public int Distance => marker - spot;
        public int quarter { get; private set; } = 1;
        public int playCount { get; private set; }
        public int elapsed { get; private set; }
        public float Age => elapsed * Dt;
        public float Remaining => Math.Max(0,limit - elapsed) * Dt;
        public float Clock => ticksLeft * Dt;
        public bool Overtime => quarter > settings.Quarters;
        public bool conversion { get; private set; }
        public int yards { get; private set; }
        public bool turnover { get; private set; }
        public bool firstDown { get; private set; }
        public int scorer { get; private set; } = -1;
        public int carrier { get; private set; }
        public Athlete Runner => roster[carrier];
        public int Possession => Runner.team;
        public int Qb => attack * 7;
        public bool MayPass => phase == Phase.Live && !InAir && !rushing && carrier == Qb && !attempted;
        public int OffPlay => Math.Max(0,call[attack]);
        public int DefPlay => Math.Max(0,call[Defense]);
        public bool Kicking => OffPlay >= Book.Kick;
        public int KickDistance => 117 - spot;
        public float KickMeter => (float)Math.Sin(Age * (4.25f + KickDistance*.024f) - 1.57f);
        public float KickWindow => Fit(.78f - (KickDistance-20) * .013f, .105f, .74f);
        public int Winner => stats[0].score == stats[1].score ? -1 : (stats[0].score > stats[1].score ? 0 : 1);
        public float LineX { get; private set; }
        public bool Goal => marker == 100;
        public int LastSpot => spot + yards;
        public bool PeriodChange { get; private set; }
        public bool AlternatePossession { get; private set; }
        public int TryTeam => touchdownTeam;

        int ticksLeft, limit, touchdownTeam, newOwner, newSpot;
        float newX;
        bool attempted, completed, rushing, returned, outOfBounds;
        Dice dice;
        readonly Command[] orders = new Command[4];

        public Match(MatchSettings options, int seed = 11)
        {
            settings = options;
            teams = new[] { Club.All[options.home], Club.All[options.away] };
            dice = new Dice(seed);
            for (int i = 0; i < 14; i++) roster[i] = new Athlete(i);
            ticksLeft = options.quarterSeconds * Hz;
            NewDrive(0,settings.StartYard);
            Huddle();
        }

        public int Captain(int team)
        {
            for (int i = 0; i < 4; i++) if (seats[i].team == team) return i;
            return -1;
        }

        public void Join(int seat, int team)
        {
            if (seat < 0 || seat >= 4 || team < 0 || team > 1) return;
            Leave(seat);
            seats[seat].team = team;
            Assign(seat, BestPawn(team));
        }

        public void Leave(int seat)
        {
            if (seat < 0 || seat >= 4) return;
            Seat s = seats[seat];
            if (s.pawn >= 0) roster[s.pawn].seat = -1;
            s.pawn = s.team = -1;
            orders[seat] = default;
        }

        void Assign(int seat, int pawn)
        {
            if (pawn < 0 || roster[pawn].Human || seats[seat].team != roster[pawn].team) return;
            if (seats[seat].pawn >= 0) roster[seats[seat].pawn].seat = -1;
            seats[seat].pawn = pawn;
            roster[pawn].seat = seat;
        }

        int BestPawn(int team)
        {
            if (Possession == team && !Runner.Human) return carrier;
            int best = -1;
            float cost = float.PositiveInfinity;
            foreach (Athlete p in roster)
            {
                if (p.team != team || p.Human) continue;
                float d;
                if (phase == Phase.Huddle || phase == Phase.Set || phase == Phase.Try)
                    d = p.role == 1 && p.team != attack ? 3.5f : p.role;
                else
                    d = Dist(p.pos, InAir ? flightEnd : Runner.pos) + p.stunned*10 + p.dive*5
                        - (target == p.id && InAir ? 50 : 0);
                if (team == Possession && p.role >= 4) d += 15;
                if (d < cost) { best = p.id; cost = d; }
            }
            return best;
        }

        public void Switch(int seat)
        {
            Seat s = seats[seat];
            if (!s.Joined || (s.pawn == carrier && (phase == Phase.Live || phase == Phase.Set))) return;
            int best = BestPawn(s.team);
            if (phase == Phase.Set)
            {
                for (int i=1;i<7;i++)
                {
                    int candidate = s.team*7 + (s.pawn+i)%7;
                    if (!roster[candidate].Human) { best = candidate; break; }
                }
            }
            Assign(seat,best);
        }

        void TakeBall(int pawn)
        {
            int previous = Runner.seat;
            carrier = pawn;
            if (Runner.Human) return;
            int seat = previous >= 0 && seats[previous].team == Possession ? previous : Captain(Possession);
            if (seat >= 0) Assign(seat,pawn);
        }

        void ResetControl()
        {
            foreach (var p in roster) p.seat = -1;
            foreach (var s in seats) s.pawn = -1;
            for (int i=0;i<4;i++) if (seats[i].Joined) Assign(i,BestPawn(seats[i].team));
        }

        void Enter(Phase next, int frames = 0)
        {
            phase = next;
            elapsed = 0;
            limit = frames;
        }

        void NewDrive(int team, int start, float x = 0)
        {
            attack = team;
            spot = Math.Max(1, Math.Min(99, start));
            LineX = Fit(x,-3,3);
            down = 1;
            marker = Math.Min(100,spot + ToGo);
        }

        void Huddle()
        {
            Enter(Phase.Huddle, 10*Hz);
            call[0] = call[1] = -1;
            carrier = Qb;
            surge[0] = surge[1] = 0;
            attempted = completed = rushing = returned = outOfBounds = false;
            flight = 0;
            target = -1;
            Formation();
            ResetControl();
        }

        public int Choices(int team) => team == attack && !conversion ? 8 : 6;
        public bool CanCall(int team, int index) => index >= 0 && index < Choices(team)
            && (index != Book.Kick || KickDistance <= 66);

        public void Select(int team, int index)
        {
            if (phase != Phase.Huddle || call[team] >= 0 || !CanCall(team,index)) return;
            call[team] = index;
            if (Captain(team) >= 0) Emit(Cue.Lock,Qb);
        }

        int AutoCall(int team)
        {
            if (team == Defense)
            {
                if (Distance < 5 || conversion) return dice.Next() < .6f ? 4 : 1;
                if (down == 4 && Distance > 12) return dice.Next() < .5f ? 5 : 2;
                return dice.Pick(6);
            }
            int margin = stats[Defense].score - stats[attack].score;
            bool ending = quarter == settings.Quarters && Clock < 8;
            if (!conversion && !settings.practice && (down == 4 || ending || Overtime))
            {
                if (KickDistance <= 54 && (!ending || margin <= 3) && (Distance > 3 || ending || Overtime))
                    return Book.Kick;
                if (down == 4 && Distance > 7 && spot < 47 && !(quarter == settings.Quarters && margin > 0))
                    return Book.Punt;
            }
            if (Distance <= 4 && dice.Next() < .5f) return dice.Next() < .5f ? 1 : 4;
            if (Distance >= 12 && down >= 3) return dice.Next() < .5f ? 2 : 0;
            return dice.Pick(6);
        }

        void Formation()
        {
            foreach (Athlete p in roster)
            {
                V local = p.team == attack ? Book.Attacker(p.role,OffPlay) : Book.Defender(p.role,DefPlay);
                V start = (local + new V(LineX,spot)).Clamp(-17,17,-8,106);
                p.Set(start,p.team == attack);
            }
            BotSetup();
        }

        void BreakHuddle()
        {
            Enter(Phase.Set, 6*Hz);
            Formation();
            ResetControl();
            Emit(Cue.Ready,Qb);
        }

        void Snap(bool timedOut)
        {
            float accuracy = Math.Abs(KickMeter);
            if (Captain(attack)<0) accuracy = dice.Next() * (.74f - .06f * settings.difficulty);
            else if (timedOut) accuracy = 1;
            Enter(Phase.Live);
            PeriodChange = AlternatePossession = false;
            scorer = -1;
            firstDown = turnover = false;
            yards = 0;
            ++playCount;
            if (!conversion) stats[attack].plays++;
            foreach (var p in roster) p.protection = 0;
            Emit(Cue.Hike,Qb);
            if (Kicking) { Kick(accuracy); return; }
            if (Book.Attack[OffPlay].run)
            {
                rushing = true;
                TakeBall(Qb+1);
                Runner.protection = .55f;
                Runner.catchTime = .19f;
            }
        }

        public void TryFor(int points)
        {
            if (phase != Phase.Try) return;
            if (points == 1)
            {
                stats[touchdownTeam].score++;
                Emit(Cue.Kick,carrier);
                newOwner = 1-touchdownTeam; newSpot = settings.StartYard; newX = 0;
                NextDown();
            }
            else if (points == 2)
            {
                conversion = true;
                NewDrive(touchdownTeam,95);
                Huddle();
            }
        }

        public void Step(Command[] input = null)
        {
            if (phase == Phase.Final) return;
            for (int i=0;i<4;i++)
                orders[i] = input != null && seats[i].Joined && i < input.Length ? input[i] : default;
            elapsed++;
            switch (phase)
            {
                case Phase.Huddle:
                    for (int i=0;i<=1;i++)
                        if (call[i] < 0 && ((Captain(i)<0 && elapsed>=35) || (elapsed>=limit && !settings.practice)))
                            Select(i,AutoCall(i));
                    if (call[0]>=0 && call[1]>=0) BreakHuddle();
                    break;
                case Phase.Set:
                    for (int i=0;i<4;i++)
                        if (orders[i].swap || (seats[i].team == Defense && orders[i].right)) Switch(i);
                    int qb = roster[Qb].seat;
                    if (qb<0 ? elapsed >= 70 : (orders[qb].main && elapsed>6) || (elapsed >= limit && !settings.practice))
                        Snap(elapsed>=limit);
                    break;
                case Phase.Live:
                    if (!settings.practice && !conversion && !Overtime) ticksLeft = Math.Max(0,ticksLeft-1);
                    RunFrame(false);
                    break;
                case Phase.Aftershock:
                    RunFrame(true);
                    if (elapsed >= AfterFrames)
                    {
                        if (result == Result.Touchdown && !Overtime && !settings.practice)
                            Enter(Phase.Try,6*Hz);
                        else NextDown();
                    }
                    break;
                case Phase.Try:
                    if (Captain(touchdownTeam)<0 && elapsed >= 60)
                    {
                        int diff = stats[1-touchdownTeam].score - stats[touchdownTeam].score;
                        TryFor((quarter>=settings.Quarters && (diff==2 || diff==-1)) || dice.Next() < .22f ? 2 : 1);
                    }
                    else if (elapsed >= limit) TryFor(1);
                    break;
            }
        }

        void End(Result why)
        {
            if (phase != Phase.Live) return;
            LiveTicks=elapsed;
            // The whistle ends the boost. All subsequent hits charge the next play.
            surge[0] = surge[1] = 0;
            bool incomplete = why == Result.Incomplete;
            int progress = incomplete ? spot : (int)Math.Round(Fit(Runner.pos.y,1,99));
            if (why == Result.Touchdown) progress = returned ? 0 : 100;
            if (why == Result.Safety) progress = 0;
            yards = progress - spot;
            result = why;
            newOwner = attack;
            newSpot = progress;
            newX = incomplete ? LineX : Fit(Runner.pos.x,-3,3);
            Line line = stats[attack];
            if (conversion)
            {
                result = why == Result.Touchdown ? Result.Conversion : Result.Denied;
                if (result == Result.Conversion) { scorer = Possession; stats[scorer].score += 2; }
                newOwner = 1 - touchdownTeam; newSpot = settings.StartYard; newX = 0;
            }
            else if (Kicking)
            {
                yards = 0;
                newOwner = Defense; newX = 0;
                if (why == Result.Kick) { scorer = attack; line.fieldGoals++; line.score += 3; newSpot = settings.StartYard; }
                else if (why == Result.Punt) newSpot = flightEnd.y >= 100 ? 20 : (int)Math.Max(1,100-flightEnd.y);
                else newSpot = Math.Max(20,100-spot);
            }
            else
            {
                if (!returned)
                {
                    if (completed) line.passYards += yards;
                    else if (!incomplete) { line.rushes++; line.rushYards += yards; }
                    line.longest = Math.Max(line.longest,yards);
                }
                if (why == Result.Touchdown)
                {
                    scorer = touchdownTeam = Possession;
                    stats[scorer].touchdowns++;
                    stats[scorer].score += 6;
                    newOwner = 1-scorer; newSpot = settings.StartYard; newX = 0;
                }
                else if (why == Result.Safety)
                {
                    scorer = Defense;
                    stats[Defense].score += 2;
                    newOwner = Defense; newSpot = settings.StartYard; newX = 0;
                }
                else if (returned)
                {
                    result = Result.Interception;
                    newOwner = Defense;
                    newSpot = Runner.pos.y >= 100 ? 20 : 100-progress;
                    newX = -newX;
                    turnover = true;
                }
                else if (progress >= marker)
                {
                    firstDown = true;
                    line.firsts++;
                    Gain(attack,16);
                }
                else if (down >= 4)
                {
                    turnover = true;
                    newOwner = Defense; newSpot = 100-progress; newX = -newX;
                }
                if (why == Result.Sack) stats[Defense].sacks++;
            }
            if (scorer >= 0) Gain(scorer,16);
            if (turnover || why == Result.Sack) Gain(Defense,14);
            if (!settings.practice && !conversion && !Overtime && !incomplete && !outOfBounds &&
                scorer < 0 && !turnover && !Kicking && ticksLeft > 10*Hz)
                ticksLeft = Math.Max(0,ticksLeft-2*Hz);
            flight = 0;
            target = -1;
            foreach (var player in roster)
            {
                player.hits = 0;
                player.windup = player.brain = player.engage = 0;
                if (player.stunned <= 0) player.protection = 0;
            }
            Enter(Phase.Aftershock,AfterFrames);
            Emit(scorer >= 0 ? Cue.Score : turnover ? Cue.Turnover : firstDown ? Cue.First : Cue.Whistle,carrier);
        }

        void NextDown()
        {
            bool tryPlayed = conversion;
            conversion = false;
            PeriodChange = false;
            if (settings.practice)
            {
                if (newOwner != attack || scorer >= 0 || newSpot > 96) NewDrive(0,settings.StartYard);
                else if (firstDown) NewDrive(0,newSpot,newX);
                else { spot = newSpot; LineX = newX; down++; }
                Huddle();
                return;
            }
            if (ticksLeft == 0 && !Overtime)
            {
                if (quarter == settings.Quarters && Winner >= 0) { Finish(); return; }
                quarter++;
                ticksLeft = Overtime ? 0 : settings.quarterSeconds * Hz;
                PeriodChange = true;
                Emit(Cue.Horn,carrier);
            }
            else if (Overtime && Winner >= 0) { Finish(); return; }
            if (PeriodChange && (quarter == settings.Quarters/2 + 1 || Overtime))
            {
                newOwner = quarter == settings.Quarters/2 + 1 ? 1 : dice.Pick(2);
                NewDrive(newOwner,settings.StartYard);
                AlternatePossession = true;
            }
            else
            {
                AlternatePossession = newOwner != attack || tryPlayed || scorer >= 0;
                if (AlternatePossession || firstDown) NewDrive(newOwner,newSpot,newX);
                else { spot = newSpot; LineX = newX; down++; }
            }
            Huddle();
        }

        void Finish() { Enter(Phase.Final); Emit(Cue.Horn,carrier); }

        void Gain(int team, float points)
        {
            if (surge[team] <= 0) charge[team] = Math.Min(100,charge[team]+points);
        }

        void Emit(Cue cue, int id, float strength = 1)
        {
            if (Sound == null) return;
            Athlete p = roster[id];
            Sound(new Signal { type = cue, pawn = id, pos = p.pos, dir = p.facing, force = strength });
        }
    }
}
