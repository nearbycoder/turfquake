using System;
using Turfquake;
class SimulationTests
{
    static void Must(bool condition, string note) { if (!condition) throw new Exception(note); }
    static void Main(string[] args)
    {
        Contracts.Run();
        Scoring.Run();
        int games = args.Length>0 ? int.Parse(args[0]) : 10;
        int[] plays = new int[8];
        int t=0, pts=0, drives=0, throws=0, caught=0, picks=0, sacks=0, yards=0, touchdowns=0, ot=0, hits=0;
        int[] count = new int[12], yd=new int[8], touch=new int[8], seconds=new int[8], stopped=new int[8], giveaways=new int[8], total=new int[8];
        for(int game=0;game<games;game++)
        {
            var sim = new Match(new MatchSettings { home = game%8, away=(game+3)%8 }, (game+7)*719);
            int frames = 0, extra=0, spot=0, score=0;
            while(sim.phase!=Phase.Final)
            {
                var before = sim.phase;
                sim.Step();
                frames++;
                if(before==Phase.Set && sim.phase==Phase.Live) plays[sim.OffPlay]++;
                if(before==Phase.Live) seconds[sim.OffPlay]++;
                if(before==Phase.Live && sim.phase==Phase.Aftershock)
                {
                    extra=0;
                    spot=sim.spot; score=sim.stats[0].score+sim.stats[1].score;
                    count[(int)sim.result]++;
                    if(!sim.conversion) {
                        int k=sim.OffPlay;
                        total[k]++; yd[k]+=sim.result==Result.Interception ? 0 :sim.yards;
                        if (sim.result==Result.Touchdown && sim.scorer==sim.attack) touch[k]++;
                        if(sim.turnover) giveaways[k]++;
                        if(sim.yards<3) stopped[k]++;
                    }
                    if(sim.turnover||sim.scorer>=0||sim.Kicking) drives++;
                }
                if(before==Phase.Aftershock)
                {
                    extra++;
                    Must(score==sim.stats[0].score+sim.stats[1].score,"post-play score changed");
                    if(sim.phase==Phase.Aftershock) Must(sim.spot==spot,"post-play movement changed spot");
                    Must((extra==180) == (sim.phase!=Phase.Aftershock),"three-second timer");
                }
                Must(sim.down>0 && sim.down<=4 && sim.marker>sim.spot && sim.spot>0 && sim.spot<100,"down or distance");
                Must(frames < 80000,"game stuck in "+sim.phase);
                if (frames%25==0) foreach(var p in sim.roster)
                    Must(Math.Abs(p.pos.x)<24 && p.pos.y>=-11 && p.pos.y<112,"invalid position");
            }
            Must(sim.Winner>=0,"tied game");
            t+=frames;
            if(sim.Overtime)ot++;
            foreach(Line l in sim.stats)
            {
                pts+=l.score; throws+=l.attempts; caught+=l.completions; picks+=l.picks;
                sacks+=l.sacks; yards+=l.Yards; touchdowns+=l.touchdowns; hits+=l.smashes;
            }
        }
        Console.WriteLine("{0} games, {1:0.0}s/game, {2:0.0} combined points, {3:0.0} TDs, {4:0.0} possessions, {5:0.0} smashes, {6} OT",
            games,(double)t/60/games,(double)pts/games,(double)touchdowns/games,(double)drives/games,(double)hits/games,ot);
        Console.WriteLine("Throws {0} caught {1} ({2:P0}) picks {3} sacks {4} yards/game {5}",throws,caught,(double)caught/throws,picks,sacks,yards/games);
        Console.WriteLine("Play choices: "+string.Join(" ",plays));
        for(int i=0;i<count.Length;i++) Console.Write("{0} {1}  ",(Result)i,count[i]);
        Console.WriteLine();
        for(int i=0;i<6;i++)
            Console.WriteLine("{0} mean {1:0.0} yds, {2:0.0}s, TD {3:P0}, stopped {4:P0}, turnover {5:P0}",
                Book.Attack[i].name,(double)yd[i]/total[i],seconds[i]/60f/plays[i],(double)touch[i]/total[i],(double)stopped[i]/total[i],(double)giveaways[i]/total[i]);
    }
}
