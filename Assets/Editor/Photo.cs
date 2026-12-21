using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Turfquake.Editor
{
    public static class Photo
    {
        static Camera cam;
        static string folder;
        static void Start(string name)
        {
            folder=Environment.GetEnvironmentVariable("TQ_PHOTOS") ?? "Builds/Photos";
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            cam=new GameObject("Camera").AddComponent<Camera>();
            cam.targetTexture=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            cam.aspect=16f/9f;
        }
        static void Shot(string name)
        {
            cam.Render();
            RenderTexture.active=cam.targetTexture;
            var tex=new Texture2D(cam.targetTexture.width,cam.targetTexture.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            RenderTexture.active=null;
        }
        public static void Screens()
        {
            Start("Screens");
            var cabinet=new Arcade(cam,true);
            void Frame(string name,int count=1)
            {
                for(int i=0;i<count;i++)
                {
                    cabinet.ui.Begin();
                    cabinet.TickPage(1/60f);
                    cabinet.ui.End();
                }
                Shot(name);
            }
            Frame("title",30);
            cabinet.Setup(Mode.Arcade);Frame("teams",4);
            cabinet.StartMatch(335);Frame("plays",10);
            cabinet.input.Add(cabinet.input.inputs[1],1,cabinet.game);
            Frame("split");
            cabinet.game.Select(0,0);cabinet.game.Select(1,5);Frame("ready",15);
            cabinet.input.Key.play=new Command{main=true};
            Frame("snapNow",1);
            cabinet.input.Key.play=default;Frame("snap",39);
            cabinet.input.Key.play=new Command{left=true};
            Frame("pass",10);
            cabinet.input.Key.play=default;
            Frame("rush",35);
            for(int i=0;i<700 && cabinet.game.phase!=Phase.Aftershock;i++)
            {
                cabinet.ui.Begin();cabinet.TickPage(1f/60);cabinet.ui.End();
            }
            Frame("brawl",26);
            cabinet.Go(Page.Pause);Frame("pause");
            cabinet.WatchPlay();Frame("replay",61);
            cabinet.input.tabR=true;Frame("nextCam");cabinet.input.tabR=false;
            Frame("reverse",19);
            cabinet.input.uiBack=true;Frame("replayExit");cabinet.input.uiBack=false;
            cabinet.Go(Page.Players);Frame("seats");
            cabinet.Go(Page.Options);Frame("options");
            cabinet.Go(Page.Guide);Frame("guide");
            cabinet.tab=3;Frame("rules");
            cabinet.Go(Page.Title);
            cabinet.career.Start(0);
            cabinet.Setup(Mode.Career);Frame("tour");
            cabinet.Go(Page.Garage);Frame("shop");
            cabinet.Go(Page.Title);cabinet.Setup(Mode.Arcade);cabinet.StartMatch(744);
            cabinet.game.stats[0].score=21;cabinet.game.stats[1].score=14;
            cabinet.Go(Page.Results);Frame("results");
            cabinet.Go(Page.Title);
            cam.targetTexture=new RenderTexture(1710,790,24,RenderTextureFormat.ARGB32){antiAliasing=2};
            cam.aspect=1710f/790;
            cabinet.input.touchMode=true;
            cabinet.input.Drop(cabinet.input.Key);cabinet.input.Drop(cabinet.input.inputs[1]);
            cabinet.input.current=cabinet.input.Mobile;Frame("phoneTitle",24);
            cabinet.Setup(Mode.Arcade);Frame("phoneTeams",8);
            cabinet.StartMatch(987);Frame("phonePlaybook",35);
            cabinet.game.Select(0,0);
            Frame("phoneReady",20);
            cabinet.input.Mobile.play=new Command{main=true};
            Frame("phoneSnap",1);
            cabinet.input.Mobile.play=default;Frame("phonePass",22);
            Debug.Log("Saved UI stills to "+folder);
        }
        public static void Field()
        {
            Start("Field");
            var m=new Match(new MatchSettings(),171);
            m.Join(0,0);m.Select(0,0);m.Select(1,0);m.Step();
            var view=new FieldView(cam);view.Bind(m);
            for(int i=0;i<24;i++) { m.Step();view.Draw(i/60f,1/60f); }
            Shot("line");
            cam.transform.position=new Vector3(-5,1.9f,23.9f);
            cam.transform.LookAt(m.roster[1].pos.Field(1.45f));
            Shot("uniform");
            var keys=new Command[4];
            for(int i=0;i<=360;i++)
            {
                keys[0]=new Command {main=i==0,left=i==88,move=i>88?new V(-.1f,1):default,boost=i>88,skill=i==162};
                m.Step(keys); view.Draw(1+i/60f,1/60f);
                if(i==45 || i==85 || i==107 || i==142 || i==175 || i==210 || i==248 || i==290 || i==340) Shot("action"+i);
            }
            Debug.Log("Saved field stills to "+folder);
        }
    }
}
