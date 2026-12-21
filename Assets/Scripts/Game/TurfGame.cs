using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static Turfquake.Print;
using static UnityEngine.Mathf;

namespace Turfquake
{
    [Serializable]
    public sealed class Preferences
    {
        public int length=1, level=1, sound=4, music=3, camera=1;
        public bool shake=true, hints=true, chrome, mute;
        public static readonly int[] Seconds={30,45,60,90};
        public static readonly string[] Levels={"Rookie","Pro","Ruthless"};
        public void Repair()
        {
            length=Clamp(length,0,3);level=Clamp(level,0,2);
            sound=Clamp(sound,0,5);music=Clamp(music,0,5);camera=Clamp(camera,0,2);
        }
    }

    public sealed class TurfGame : MonoBehaviour
    {
        Arcade arcade;
        bool verifying=false;
        void Awake()
        {
            Application.targetFrameRate=60;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
            Time.maximumDeltaTime=.12f;
            QualitySettings.vSyncCount=0;
            QualitySettings.antiAliasing=Application.isMobilePlatform ? 2 : 4;
            QualitySettings.shadows=ShadowQuality.Disable;
            var cam=GetComponent<Camera>();
            if(cam==null) cam=gameObject.AddComponent<Camera>();
            if(GetComponent<AudioListener>()==null) gameObject.AddComponent<AudioListener>();
#if UNITY_STANDALONE && !UNITY_EDITOR
            verifying=Application.isBatchMode &&
                Array.IndexOf(Environment.GetCommandLineArgs(),"-tq-verify")>=0;
            if(verifying)
            {
                try
                {
                    arcade=new Arcade(cam,true);
                    StartCoroutine(BuildVerification.Check(arcade));
                }
                catch(Exception e){ Debug.LogException(e); Application.Quit(2); }
                return;
            }
#endif
            arcade=new Arcade(cam);
        }
        void Update() { if(!verifying)arcade.Tick(Time.unscaledDeltaTime); }
        void OnApplicationPause(bool pause) { if (pause && !verifying) arcade?.Suspend(); }
        void OnApplicationFocus(bool focus) { if (!focus && !verifying) arcade?.Suspend(); }
        void OnApplicationQuit() => arcade?.Save();
        void OnDestroy() => arcade?.Release();
    }

    public enum Page { Title, Matchup, Guide, Options, Tour, Garage, Play, Pause, Players, Results, Quit, Restart, Replay }
    public enum Mode { Arcade, Career, Practice }

    public sealed partial class Arcade
    {
        public readonly Print ui;
        public readonly Controls input;
        public readonly SoundDesk audio;
        public readonly Preferences config;
        public readonly Career career;
        public FieldView view { get; private set; }
        public Match game { get; private set; }
        public Page page { get; private set; } = Page.Title;
        public Mode mode { get; private set; }
        public int home=0, away=1, row, stop, tab;
        public float time;
        float age, lag, noticeTime;
        int noticeSeat;
        string notice;
        Award award;
        Match preview;
        Page backTo;
        readonly Camera camera;
        readonly int[] selection={0,0};
        readonly Color[] seatColors=SeatInk;
        const string SaveKey="turfquake.tour.v1", ConfigKey="turfquake.prefs.v1";
        const float Fixed=1f/Match.Hz;
        bool live => page==Page.Play;
        bool tourMode=>mode==Mode.Career;
        bool practice=>mode==Mode.Practice;
        float menuTop=>Max(ui.SafeT+30,28);
        float menuBase=>Min(ui.SafeB-28,872);
        public Arcade(Camera camera, bool test=false)
        {
            this.camera=camera;
            ephemeral=test;
            ui=new Print(camera);
            input=new Controls();
            config=test?new Preferences():Read<Preferences>(ConfigKey);
            career=test?new Career():Read<Career>(SaveKey);
            config.Repair();career.Repair();
            audio=new SoundDesk(config,test);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Ink;
            camera.nearClipPlane=.12f;
        }
        static T Read<T>(string name) where T:class,new()
        {
            if (!PlayerPrefs.HasKey(name)) return new T();
            try { return JsonUtility.FromJson<T>(PlayerPrefs.GetString(name)) ?? new T(); }
            catch(ArgumentException) { return new T(); }
        }
        readonly bool ephemeral;
        public void Save()
        {
            if(ephemeral)return;
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(career));
            PlayerPrefs.SetString(ConfigKey,JsonUtility.ToJson(config));
            PlayerPrefs.Save();
        }
        public void Suspend()
        {
            if(live && !practice && input.Count==0)return;
            if(live)Go(Page.Pause);
            Save();
        }
        public void Release()
        {
            input.Release();
            view?.Release();audio.Release();ui.Release();
        }
        public void Go(Page next, int selected=0)
        {
            if(page==Page.Options || page==Page.Garage) Save();
            if(next==Page.Guide || next==Page.Options) backTo=page;
            row=selected;
            tab=next==Page.Guide ? (input.current.IsPad?1:input.touchMode?2:0) : 0;
            age=lag=0;
            if(next!=Page.Play) input.Flush();
            if(next==Page.Title || next==Page.Matchup || next==Page.Tour || next==Page.Garage ||
                ((next==Page.Guide || next==Page.Options) && page==Page.Title))
                view?.Hide();
            if(next==Page.Matchup) preview=null;
            if(next==Page.Title) { game=null;preview=null;noticeTime=0; }
            page=next;
            audio.Tap(true);
        }
        void Announce(string message,int seat=0)
        {
            notice=message;
            noticeTime=2.15f;
            noticeSeat=Clamp(seat,0,3);
        }
        void Seats()
        {
            foreach(var d in input.inputs)
            {
                if (!d.join && !d.leave) continue;
                if(d.Active)
                {
                    int seat=d.seat;
                    input.Drop(d,game);
                    Announce("P"+(seat+1)+" dropped out  /  CPU in",seat);
                }
                else if(d.join && input.Add(d,tourMode && page!=Page.Title ? 0:-1,game))
                    Announce("P"+(d.seat+1)+" joined  /  "+d.Label,d.seat);
                else if(d.join) Announce("All four seats are taken");
                d.play=default;
                audio.Tap(true);
            }
        }
        void FirstPlayer()
        {
            if(input.Count==0) input.Add(input.current,0);
        }
        public void Setup(Mode selected)
        {
            mode=selected;
            FirstPlayer();
            if(tourMode)
            {
                foreach(var d in input.slots) if(d!=null)input.Side(d,0);
                if(career.Started)
                {
                    home=career.team;stop=Min(career.stage,Career.Stops-1);
                    Go(Page.Tour);return;
                }
            }
            if(away==home) away=(home+1)%8;
            Go(Page.Matchup);
        }
        public void StartMatch(int? seed=null)
        {
            var opts=tourMode?career.SetUp(stop,config.level,config.chrome):new MatchSettings {
                home=home,away=away,practice=practice,quarterSeconds=Preferences.Seconds[config.length],
                difficulty=config.level,altKit=config.chrome && career.Chrome
            };
            game=new Match(opts,seed ?? Environment.TickCount);
            input.Bind(game);
            view ??= new FieldView(camera);
            view.Bind(game);
            view.Playing();
            game.Sound=React;
            replay.Reset();
            selection[0]=selection[1]=0;
            noticeTime=flashTime=0;
            Array.Clear(sparks,0,sparks.Length);
            lastPhase=game.phase;
            input.Flush();
            Go(Page.Play);
        }
        void CloseMatch()
        {
            game=null;view?.Hide();
            if(tourMode) Go(Page.Tour);
            else Go(Page.Title);
        }
        void ResultPage()
        {
            if(tourMode)
            {
                award=career.Record(stop,game.stats[0],game.stats[1]);
                if(award.unlocked) config.chrome=true;
                Save();
            }
            Go(Page.Results);
        }

        public void Tick(float dt)
        {
            ui.Begin();
            input.Poll(ui);
            Seats();
            TickPage(dt);
            ui.End();
#if UNITY_WEBGL && !UNITY_EDITOR
            DescribeGame();
#endif
        }
        public void TickPage(float dt)
        {
            dt=Min(dt,.12f);
            time+=dt;
            age+=dt;
            noticeTime=Max(0,noticeTime-dt);
            audio.Frame(dt,page==Page.Play,game?.phase==Phase.Live || game?.phase==Phase.Aftershock);
            if(page==Page.Play) Play(dt);
            else
            {
                if(page==Page.Matchup) Preview(dt);
                else if(page!=Page.Replay && view!=null && view.Visible && game!=null) view.Draw(time,0);
                switch(page)
                {
                    case Page.Title: Title();break;
                    case Page.Matchup: Matchup();break;
                    case Page.Tour: Tour();break;
                    case Page.Garage: Garage();break;
                    case Page.Options: Options();break;
                    case Page.Guide: Guide();break;
                    case Page.Pause: Pause();break;
                    case Page.Replay: Replay(dt);break;
                    case Page.Players: Players();break;
                    case Page.Results: Results();break;
                    case Page.Quit: case Page.Restart: Confirm();break;
                }
            }
            if(noticeTime>0)
            {
                float y=page==Page.Play?145:menuTop+73;
                float w=Clamp(ui.Width(notice,23,1)+70,268,580);
                ui.Box(800-w*.5f,y,w,48,Ink.Alpha(.96f),9);
                ui.Box(800-w*.5f,y,8,48,seatColors[noticeSeat],9);
                ui.Text(notice,804,y+12,23,seatColors[noticeSeat],1,.5f,w-30);
            }
        }

        // UI primitives take a cap height, not a typographic point size.
        void MoveRow(int length,int delta)
        {
            if(delta==0)return;
            row=(row+delta+length)%length;
            audio.Tap();
        }
        bool Hover(int index,float x,float y,float w,float h)
        {
            if(ui.hover && input.moveMouse && ui.Over(x,y,w,h) && row!=index)
            {
                row=index;audio.Tap();
            }
            return ui.Tap(x,y,w,h);
        }
        bool Button(string name, float x,float y,float w,float h,bool active=true,Icon? icon=null,float cap=29)
        {
            bool hot=ui.hover && ui.Over(x,y,w,h);
            float offset=hot ? -3:0;
            y+=offset;
            Color face=active?Gold:hot?Slate:Ink.Alpha(.91f);
            Color type=active?Ink:Milk;
            ui.Box(x,y+6,w,h,active?Red:Slate,h*.17f);
            ui.Box(x,y,w,h,face,h*.17f);
            if (active)
            {
                ui.Box(x+h*.17f,y,w,3,Milk.Alpha(.6f));
                ui.Box(x+w-10,y+4,4,h-10,Ink.Alpha(.19f),h*.17f);
            }
            float space=icon.HasValue ? cap*1.57f:0;
            float label=Min(w-31-space,ui.Width(name,cap));
            float left=x+(w-label-space)*.5f+h*.072f;
            if(icon.HasValue)ui.Symbol(icon.Value,left,y+h*.5f-cap*.64f,cap*1.27f,type);
            ui.Text(name,left+space,y+(h-cap)*.5f,cap,type,0,0,label+.01f);
            return ui.Tap(x-6,y-3,w+18,h+8);
        }
        bool TileIcon(Icon id,float x,float y,float size,bool highlight=false)
        {
            bool hot=highlight || (ui.hover && ui.Over(x,y,size,size));
            ui.Box(x,y,size,size,hot?Gold:Ink.Alpha(.88f),5);
            ui.Symbol(id,x+size*.19f,y+size*.16f,size*.68f,hot?Ink:Milk);
            return ui.Tap(x,y,size+5,size);
        }
        void Backdrop(float amount=.9f)
        {
            if(view==null || !view.Visible) ui.Photo();
            ui.Overlay(Ink.Alpha(amount));
            ui.Gradient(ui.Left,ui.Top,ui.Wide,ui.Tall,Navy.Alpha(.35f),Ink.Alpha(.01f),true);
            ui.Dots(ui.Left,ui.Bottom-225,650,220,Blue.Alpha(.12f));
            ui.Box(ui.Left,ui.Bottom-12,344,12,Red,24);
            ui.Box(ui.Left+356,ui.Bottom-12,52,12,Gold,22);
        }
        bool Header(string heading,string tag=null)
        {
            float y=menuTop;
            bool close=TileIcon(Icon.Back,56,y+3,62);
            ui.Shadow(heading,154,y,58,Milk,0,990);
            if(!string.IsNullOrEmpty(tag))
            {
                ui.Box(1174,y+6,353,48,Slate.Alpha(.89f),10);
                ui.Text(tag,1354,y+19,21,Gold,1,.5f,318,.04f);
            }
            return close || input.uiBack;
        }
        void SeatsBar(float x,float y,float width,bool sides)
        {
            float w=width/4-9;
            for(int i=0;i<4;i++)
            {
                float px=x+i*width/4;
                var d=input.slots[i];
                var color=d==null?Pale:seatColors[i];
                bool hot=d!=null && ui.hover && ui.Over(px,y,w,57);
                ui.Box(px,y,w,57,hot?Slate:Ink.Alpha(.88f),9);
                ui.Box(px,y,w,3,color.Alpha(d==null?.32f:1));
                ui.Text("P"+(i+1),px+19,y+17,23,color,0);
                if(d!=null)
                {
                    ui.Symbol(d.IsPad?Icon.Pad:d==input.Mobile?Icon.Phone:Icon.Keys,px+64,y+12,31,Milk);
                    ui.Text(d.Label,px+103,y+19,18,Milk,1,0,w-115-(sides?58:0));
                    if(sides)
                    {
                        ui.Badge(d.team==0?home:away,px+w-54,y+6,47);
                        if(!tourMode && ui.Tap(px,y,w,57))
                        { input.Side(d,1-d.team,game);audio.Tap(); }
                    }
                }
                else
                {
                    ui.Symbol(Icon.Plus,px+66,y+16,24,color);
                    ui.Text(i==0?"Join":i==1?"Join":"Press Menu",px+100,y+20,18,color,1,0,w-106);
                    if(ui.Tap(px,y,w,57))
                    {
                        Device one=input.current;
                        if(one.Active)one=input.Key.Active?input.inputs[1]:input.Key;
                        if(one.available && !one.Active) input.Add(one,tourMode?0:-1,game);
                        else Announce("Press Menu on another controller");
                    }
                }
            }
        }
    }
}
