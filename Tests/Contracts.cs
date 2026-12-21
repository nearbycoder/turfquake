using System;
using Turfquake;

static class Contracts
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    static void Ownership(Match game)
    {
        int count=0;
        for(int i=0;i<game.seats.Length;i++)
        {
            var s=game.seats[i];
            if (s.Joined)
            {
                Check(s.pawn>=0 && game.roster[s.pawn].team==s.team && game.roster[s.pawn].seat==i,"slot ownership");
                count++;
            }
            else Check(s.pawn==-1,"orphan controls");
        }
        foreach(var p in game.roster)
            if (p.Human) { Check(game.seats[p.seat].pawn==p.id,"two avatars on one device"); count--; }
        Check(count==0,"duplicate slot");
    }

    public static void Run()
    {
        AftershockPower();
        var game=new Match(new MatchSettings());
        game.Join(0,0); game.Join(1,1); game.Join(2,0); game.Join(3,1);
        Ownership(game);
        var keys=new Command[4];
        game.Select(0,0); game.Select(1,1); game.Step();
        Check(game.phase==Phase.Set,"line up");
        for(int i=0;i<15;i++) game.Step();
        keys[0].main=true; game.Step(keys);
        Check(game.phase==Phase.Live && game.MayPass,"snap");
        keys[0].main=false;
        keys[0].left=true;
        game.Step(keys);
        Check(game.InAir && game.Target==2,"left pass");
        game.Leave(0);
        game.Join(1,0);
        Ownership(game);
        int steps=0;
        while(game.phase==Phase.Live && ++steps<=900) game.Step();
        Check(game.phase==Phase.Aftershock,"whistle");
        game.Leave(1);
        game.Leave(2);
        game.Leave(3);
        game.Join(0,0);
        Ownership(game);
        int hits=game.stats[0].smashes;
        var attacker=game.roster[game.seats[0].pawn];
        var victim=game.roster[9];
        attacker.stunned=attacker.dive=attacker.cooldown=attacker.release=0;
        attacker.pos=new V(0,50);
        victim.pos=new V(0,51);
        victim.protection=0;
        keys[0]=new Command{ main=true, move=new V(0,1) };
        game.Step(keys);
        Check(game.stats[0].smashes>hits,"late hit did not land");
        for(int i=1;i<180;i++) { Check(game.phase==Phase.Aftershock,"early end"); game.Step(); }
        Check(game.phase!=Phase.Aftershock,"late end");

        var rng=new Random(4);
        for(int seed=1;seed<=4;seed++)
        {
            var m=new Match(new MatchSettings {quarterSeconds=15}, seed*113);
            for(int frame=0;frame<80000 && m.phase!=Phase.Final;frame++)
            {
                if (frame%23==0)
                {
                    int s=rng.Next(4);
                    if (rng.Next(4)==0) m.Leave(s);
                    else m.Join(s,rng.Next(2));
                }
                for(int k=0;k<4;k++)
                {
                    keys[k]= new Command { move=new V(rng.Next(-1,2),rng.Next(-1,2)), main=rng.Next(15)==0,
                        left=rng.Next(40)==0, right=rng.Next(30)==0, swap=rng.Next(55)==0, skill=rng.Next(28)==0, boost=rng.Next(5)!=0 };
                }
                if (m.phase==Phase.Huddle) { m.Select(0,rng.Next(6)); m.Select(1,rng.Next(6)); }
                if (m.phase==Phase.Try) m.TryFor(2);
                m.Step(keys);
                Ownership(m);
            }
            Check(m.phase==Phase.Final,"four-player match stalled");
        }
        var tour=new Career();
        for(int t=0;t<8;t++)
        {
            tour.Start(t);
            int rivals=1<<t;
            for(int eventId=0;eventId<7;eventId++)
            {
                rivals |= 1<<tour.Rival(eventId);
                var config=tour.SetUp(eventId,1,false);
                game = new Match(config,t*91+eventId*11);
                Check(game.spot==config.StartYard && game.Distance==config.Series,"round rules");
                var loss = tour.Record(eventId,new Line{score=7},new Line{score=8});
                Check(tour.stage==eventId && loss.pay==1,"retry");
                var win=tour.Record(eventId,new Line{score=28,touchdowns=4,completions=6,rushYards=75,breaks=5,overdrives=4,longest=50,bigHits=6},new Line{score=16});
                Check(win.stars==3 && win.goal && win.pay==6,"tour bonus");
                int old=tour.stage;
                tour.Record(eventId,new Line{score=14},new Line{score=7});
                Check(tour.stage==old && tour.results[eventId]==3,"rematch erased a medal");
            }
            Check(tour.Complete && tour.crowns==t+1 && rivals==255 && tour.Chrome,"career finish");
            for(int part=0;part<4;part++)
            {
                for(int n=0;n<3;n++) Check(tour.Buy(part),"buy upgrade");
                Check(!tour.Buy(part),"upgrade overflow");
            }
        }
        Console.WriteLine("Passed controls, late contact, Overdrive, 4-player handoffs, 8 tour routes, rewards and upgrades.");
    }

    static void AftershockPower()
    {
        foreach (var rule in new[]{Modifier.Standard, Modifier.Bounty})
        {
            var m=new Match(new MatchSettings{modifier=rule});
            m.Join(0,0);
            m.Select(0,0); m.Select(1,4);
            m.Step();
            for(int i=0;i<12;i++)m.Step();
            m.Step(new[]{new Command { main=true }});
            m.charge[0]=100;
            for(int i=0;i<15;i++)m.Step();
            Check(m.charge[0]==100 && m.surge[0]==0,"bots spent a human team's charge");
            m.Step(new[]{new Command { boost=true }});
            Check(m.surge[0]>3.39f && m.charge[0]==0 && m.stats[0].overdrives==1,"manual Overdrive");
            m.Runner.pos=new V(20,41);
            m.Step();
            Check(m.phase==Phase.Aftershock && m.surge[0]==0,"Overdrive lasted past the whistle");
            float clock=m.Clock;
            m.charge[0]=0;
            // Put each pair too far apart to score a second uncontrolled hit.
            foreach(var p in m.roster)
            {
                p.Set(new V(p.team==0 ? -16 : 16,7+12*p.role),p.team==0);
            }
            m.Runner.pos=new V(0,40);
            m.roster[7].pos=new V(0,41);
            m.Step(new[]{new Command { main=true, move=new V(0,1) }});
            Check(m.charge[0]==(rule==Modifier.Bounty ? 10 : 5),"incorrect late hit bonus");
            m.charge[0]=100;
            for(int i=1;i<Match.AfterFrames;i++)
            {
                m.Step(new[]{new Command { boost=true }});
                Check(m.charge[0]==100 && m.surge[0]==0 && m.Clock==clock,"post-play charge or clock");
            }
            Check(m.spot==41 && m.phase==Phase.Huddle,"spot moved after the whistle");
        }
    }
}
