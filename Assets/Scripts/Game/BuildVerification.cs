#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace Turfquake
{
    // Opt in on a packaged standalone player with -batchmode -tq-verify.
    // Exercises resources and the real screen transitions without user saves.
    static class BuildVerification
    {
        static void Expect(bool passed,string message)
        {
            if(!passed) throw new InvalidOperationException("Turfquake check failed at "+message);
        }
        static void Advance(Arcade app, Command command=default,int count=1)
        {
            for(int i=0;i<count;i++)
            {
                app.ui.Begin();
                app.input.Key.play=i==0?command:default;
                app.TickPage(Match.Dt);
                app.ui.End();
            }
        }
        static void Run(Arcade app)
        {
            Expect(Resources.Load<Texture2D>("Cover")!=null,"cover");
            Expect(Resources.Load<AudioClip>("Audio/Faultline")!=null,"audio");
            app.input.current=app.input.Key;
            Advance(app);
            app.Setup(Mode.Arcade);
            Advance(app);
            Expect(app.page==Page.Matchup && app.view.Visible,"lineup");
            app.StartMatch(3);
            Advance(app);
            var m=app.game;
            Expect(app.view.players.Length==14 && app.view.players[0].renderer.sharedMesh.vertexCount>1000,"roster");
            m.Select(0,0);m.Select(1,5);
            Advance(app,default,15);
            Expect(m.phase==Phase.Set,"play call");
            Advance(app,new Command{main=true});
            Expect(m.phase==Phase.Live,"snap");
            Advance(app,default,75);
            Advance(app,new Command{left=true});
            Expect(m.InAir,"pass");
            for(int i=0;i<4*Match.Hz && m.phase==Phase.Live;i++)Advance(app);
            Expect(m.phase==Phase.Aftershock,"whistle");
            for(int i=1;i<4;i++)app.input.Add(app.input.inputs[i],i%2,m);
            Expect(app.input.Count==4,"drop-in");
            Advance(app,default,179);
            Expect(m.phase==Phase.Aftershock,"late contact window");
            app.input.Drop(app.input.Key,m);
            Advance(app);
            Expect(m.phase==Phase.Huddle && app.input.Count==3,"bot handoff");
            app.Go(Page.Pause);Advance(app);
            int snapCount=m.playCount, score=m.stats[0].score, pawn=m.seats[2].pawn;
            float clock=m.Clock;
            app.WatchPlay();Advance(app,default,14);
            Expect(app.page==Page.Replay && m.phase==Phase.Huddle,"instant replay");
            app.input.tabR=true;Advance(app);app.input.tabR=false;
            app.input.dy=1;Advance(app);app.input.dy=0;
            app.input.dx=-1;Advance(app);app.input.dx=0;
            Expect(m.playCount==snapCount && m.stats[0].score==score && m.Clock==clock &&
                m.seats[2].pawn==pawn && app.input.Count==3,"replay modified the game");
            app.input.uiBack=true;Advance(app);app.input.uiBack=false;
            Expect(app.page==Page.Pause,"replay return");
            app.Go(Page.Guide);Advance(app);
            app.Go(Page.Title);Advance(app);
            app.career.Start(0);
            app.Setup(Mode.Career);Advance(app);
            Expect(app.page==Page.Tour,"career");
            app.Go(Page.Garage);Advance(app);
        }
        public static IEnumerator Check(Arcade app)
        {
            yield return null;
            try {Run(app);}
            catch(Exception e)
            {
                Debug.LogException(e);Application.Quit(2);yield break;
            }
            yield return null;
            Debug.Log("TURFQUAKE CHECK PASSED  "+Application.platform+"  "+SystemInfo.graphicsDeviceType);
            Application.Quit(0);
        }
    }
}
#endif
