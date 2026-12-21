using System;
using Turfquake;

// Drive the normal snap, contact and down transitions. Relocate the ball
// carrier for boundary cases that are hard to reach reliably with bot play.
static class Scoring
{
    static void Check(bool condition, string where)
    {
        if (!condition) throw new InvalidOperationException("Scoring failed at " + where);
    }

    static Match Kickoff()
    {
        var m = new Match(new MatchSettings(), 71);
        m.Join(0, 0);
        m.Join(1, 1);
        return m;
    }

    static void Snap(Match m, int play, bool goodKick = false)
    {
        m.Select(m.attack, play);
        m.Select(m.Defense, 1);
        m.Step();
        Check(m.phase == Phase.Set, "calls");
        for (int i = 0; i < 8; i++) m.Step();
        if (play == Book.Kick)
        {
            while (m.phase == Phase.Set && (Math.Abs(m.KickMeter) < m.KickWindow) != goodKick)
                m.Step();
            Check(m.phase == Phase.Set, "kick meter");
        }
        var keys = new Command[4];
        keys[m.attack].main = true;
        m.Step(keys);
        Check(m.phase == Phase.Live, "snap");
    }

    static void Whistle(Match m, Result result)
    {
        for (int i=0; i<=Match.PlayLimit && m.phase == Phase.Live; i++) m.Step();
        Check(m.phase == Phase.Aftershock && m.result == result, result.ToString());
        for (int i=0; i<Match.AfterFrames; i++) m.Step();
        Check(m.phase != Phase.Aftershock, "extra contact ended");
    }

    public static void Run()
    {
        foreach (int points in new[]{1,2})
        {
            var m = Kickoff();
            Snap(m, 1);
            m.Runner.pos = new V(0,100.5f);
            Whistle(m, Result.Touchdown);
            Check(m.stats[0].score==6 && m.phase==Phase.Try, "touchdown");
            m.TryFor(points);
            if (points==2)
            {
                Check(m.spot==95 && m.conversion && !m.CanCall(0,Book.Kick), "conversion spot");
                float clock = m.Clock;
                Snap(m, 4);
                m.Runner.pos = new V(0,101);
                Whistle(m, Result.Conversion);
                Check(m.Clock==clock, "conversion clock");
            }
            Check(m.stats[0].score==6+points && m.attack==1 && m.spot==25 && !m.conversion, "extra points");
        }
        foreach (bool made in new[]{false,true})
        {
            var m = Kickoff();
            Check(!m.CanCall(0,Book.Kick), "kick range");
            Snap(m, 1);
            m.Runner.pos = new V(-19,61);
            Whistle(m, Result.Out);
            Check(m.down==1 && m.spot==61 && m.Distance==20 && m.CanCall(0,Book.Kick), "fresh downs");
            Snap(m, Book.Kick, made);
            Whistle(m, made?Result.Kick:Result.Miss);
            Check(m.stats[0].score==(made?3:0) && m.attack==1 && m.spot==(made?25:39), "kick result");
        }
        var game = Kickoff();
        Snap(game,0);
        game.Runner.pos = new V(1,-10);
        Whistle(game,Result.Safety);
        Check(game.stats[1].score==2 && game.attack==1 && game.down==1, "safety");
        for (int down=1;down<=4;down++)
        {
            Check(game.attack==1 && game.down==down, "down progression");
            Snap(game,1);
            game.Runner.pos = new V(19,25);
            Whistle(game, Result.Out);
        }
        Check(game.attack==0 && game.down==1 && game.spot==75, "turnover on downs");
        Snap(game, Book.Punt);
        Whistle(game,Result.Punt);
        Check(game.attack==1 && game.spot==20 && game.down==1, "punt touchback");
        Console.WriteLine("Passed extra points, kick meter, safeties, sideline spots, turnovers and punt touchbacks.");
    }
}
