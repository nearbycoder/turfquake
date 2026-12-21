using System;
using System.IO;
using System.Globalization;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Turfquake.Editor
{
    // Every down uses the retail Match, HUD, animations and camera. This recorder
    // supplies controller commands at 60 Hz and samples the result at 30 fps.
    public sealed class Reel
    {
        const int W=1600,H=900;
        readonly string folder=Environment.GetEnvironmentVariable("TQ_REEL") ?? "Builds/Reel";
        Camera cam;
        Arcade cabinet;
        Texture2D capture;
        StreamWriter audio;
        int frame, hit;
        string Label => frame.ToString("D4");
        void Output()
        {
            cam.Render();
            RenderTexture.active=cam.targetTexture;
            capture.ReadPixels(new Rect(0,0,W,H),0,0,false);
            File.WriteAllBytes(Path.Combine(folder,Label+".jpg"),capture.EncodeToJPG(95));
            RenderTexture.active=null;
            frame++;
        }
        void Tick(Command command=default)
        {
            cabinet.input.Key.play=command;
            cabinet.ui.Begin();
            cabinet.TickPage(1f/60);
            cabinet.ui.End();
        }
        void Sound(string clip,float volume)
            => audio.WriteLine(frame+" "+clip+" "+volume.ToString(CultureInfo.InvariantCulture));
        void CueAudio(Signal s)
        {
            switch(s.type)
            {
                case Cue.Hike: Sound("Hut",.63f); break;
                case Cue.Throw: case Cue.Spin: Sound("Air",.62f); break;
                case Cue.Whistle: case Cue.First: Sound("Whistle",.34f); break;
                case Cue.Catch: Sound("Catch",.75f);break;
                case Cue.Score: Sound("Score",.68f); Sound("Roar",.55f); break;
                case Cue.Break: case Cue.Flatten: case Cue.Hit:
                    if(s.force>.3f) Sound("Impact"+hit++%3,s.force*.55f); break;
            }
        }
        void Down(int home,int away,int seed,int off,int def,int delay,int target,
            int start,int count,int alignment=0,int book=0)
        {
            cabinet.home=home;cabinet.away=away;
            cabinet.StartMatch(seed);
            var g=cabinet.game;
            g.Select(1,def);
            if(book>0)
            {
                Sound("Tick",.47f);
                for(int i=0;i<book;i++){Tick();Tick();Output();}
            }
            g.Select(0,off);
            for(int i=0;i<15;i++) Tick();
            if(g.phase!=Phase.Set)throw new Exception("Missing formation");
            for(int i=0;i<alignment;i++){Tick();Tick();Output();}
            int first=frame;
            g.Sound+=CueAudio;
            for(int tick=-1;tick<start+count*2-1;tick++)
            {
                int t=g.elapsed;
                bool go=t>delay && !g.InAir && !g.MayPass;
                bool live=g.phase==Phase.Live;
                Command key;
                if(tick<0)key=new Command{main=true};
                else if(live)key=new Command{
                    main=(t==delay&&target==1)||(go&&t%62==54),left=t==delay&&target==2,
                    right=t==delay&&target==3,boost=go,skill=go&&t%72==29,
                    move=go?new V(t>190?(g.Runner.pos.x<0?.12f:-.12f):0,g.Possession==0?1:-1):default
                };
                else key=new Command{boost=true,main=t==55||t==111};
                if(tick==start-1 && start>0)g.Sound+=CueAudio;
                if(tick==-1 && start>0)g.Sound-=CueAudio;
                Tick(key);
                if(tick>=start && (tick-start)%2==0) Output();
            }
            if(frame-first!=count) throw new Exception("Clip duration");
            Debug.Log("Clip "+first+" to "+frame+"  "+g.phase+" "+g.result+"  "+g.yards+" yards");
        }
        void Record()
        {
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            cam=new GameObject("Reel").AddComponent<Camera>();
            cam.targetTexture=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            cam.aspect=(float)W/H;
            capture=new Texture2D(W,H,TextureFormat.RGB24,false);
            cabinet=new Arcade(cam,true);
            cabinet.Setup(Mode.Arcade);
            using(audio=new StreamWriter(Path.Combine(folder,"mix.txt"),false))
            {
                // A 10-bar edit against the 128 bpm soundtrack.
                Sound("Lock",.54f);
                for(int i=0;i<33;i++){Tick();Tick();Output();}
                Down(0,1,3,0,5,75,2,0,133,25,22);
                Down(4,3,55,1,1,0,0,0,129,13);
                Down(0,1,143,0,5,75,2,64,80);
                Down(0,1,143,0,5,75,2,386,80);
                Sound("Charge",.44f);
                cabinet.Go(Page.Title);
                for(int i=0;i<48;i++)
                {
                    var ui=cabinet.ui;
                    ui.Begin();ui.Photo();
                    float width=727+Mathf.Pow(1-Mathf.Clamp01(i/8f),3)*922;
                    ui.Gradient(0,0,990,900,Print.Ink.Alpha(.71f),Color.clear);
                    ui.Logo(355-width*.5f,420-width*.282f,width);
                    ui.End();Output();
                }
            }
            Debug.Log("Saved "+frame+" frames to "+folder);
        }
        public static void Render()=>new Reel().Record();
    }
}
