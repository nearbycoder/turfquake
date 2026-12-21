using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Turfquake
{
    public sealed class FieldView
    {
        public readonly Camera camera;
        public readonly Transform root;
        public readonly AthleteView[] players=new AthleteView[14];
        public readonly Stadium stadium;
        public Match game { get; private set; }
        public Vector3 focus { get; private set; }
        public float zoom, trauma, shake=1;
        readonly Kit kit;
        readonly Transform ball;
        float cameraX,cameraY,cameraBack,angle;
        int focusPlayer=-1;
        Vector3 frozenBall;
        bool resetCamera;
        Phase last;
        int lastAttack=-1;
        public bool Visible => root.gameObject.activeSelf;

        public FieldView(Camera cam)
        {
            camera=cam;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.032f,.058f,.126f);
            camera.nearClipPlane=.12f;
            camera.farClipPlane=290;
            camera.allowHDR=false;
            camera.allowMSAA=true;
            root=new GameObject("Turfquake Arena").transform;
            kit=new Kit();
            stadium=new Stadium(root);
            ball=new GameObject("Spiral").transform;
            ball.SetParent(root,false);
            ball.gameObject.AddComponent<MeshFilter>().sharedMesh=kit.ball;
            var r=ball.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=kit.material;
            r.shadowCastingMode=ShadowCastingMode.Off;
        }

        public void Bind(Match match)
        {
            if (game==match) return;
            game=match;
            stadium.Theme(game);
            for(int i=0;i<players.Length;i++)
            {
                if (players[i]==null) players[i]=new AthleteView(kit,root,match.roster[i]);
                else players[i].Attach(match.roster[i]);
            }
            lastAttack=-1;
            Enter();
        }
        public void Playing()
        {
            Enter();
            ball.gameObject.SetActive(true);
            foreach(var p in players) p.root.gameObject.SetActive(true);
        }

        public void ShowTeams(int home,int away,float time,float dt,bool chrome)
        {
            root.gameObject.SetActive(true);
            ball.gameObject.SetActive(false);
            camera.fieldOfView=38;
            camera.transform.position=new Vector3(0,1.43f,43.4f);
            camera.transform.rotation=Quaternion.Euler(.5f,0,0);
            game.settings.home=home;
            game.settings.away=away;
            stadium.Theme(game);
            for (int i=0;i<players.Length;i++)
            {
                AthleteView a=players[i];
                bool show=i==1 || i==8;
                a.root.gameObject.SetActive(show);
                if (!show)continue;
                bool right=i==8;
                Athlete p=a.player;
                p.pos=new V((right?1:-1)*2.03f*Min(1, camera.aspect/1.77f),49.46f);
                p.facing=new V((right?-1:1)*(.39f+.08f*Sin(time*1.12f)), -1);
                a.Dress(right?away:home,right,right,chrome&&!right);
                a.Pose(game,time,dt,true);
                a.bone[0].localPosition=Vector3.up*(1.156f+.014f*Sin(time*3+i));
                a.bone[1].localRotation=Quaternion.Euler(8,Sin(time*1.47f+i)*7,0);
                a.bone[2].localRotation=Quaternion.Euler(-2+3*Sin(time*2.2f+i),Sin(time*1.67f)*11,0);
                for(int side=0;side<2;side++)
                {
                    int sign=side==0?-1:1;
                    a.bone[3+side].localRotation=Quaternion.Euler(21+Sin(time*1.6f+i)*3,0,sign*19);
                    a.bone[5+side].localRotation=Quaternion.Euler(-42,0,-sign*20);
                    a.bone[9+side].localRotation=Quaternion.Euler(-14+sign*8,sign*6,sign*13);
                    a.bone[11+side].localRotation=Quaternion.Euler(21,0,0);
                }
            }
            stadium.Update(game,players,false);
        }
        public void Hide() { root.gameObject.SetActive(false); }
        public void Enter()
        {
            root.gameObject.SetActive(true);
            resetCamera=true;
            trauma=0;
        }
        public void Impact(Signal e)
        {
            if(e.type==Cue.Flatten || e.type==Cue.Break || (e.type==Cue.Hit && e.force>.4f))
            {
                trauma=Max(trauma,Min(1,e.force*.82f));
                players[e.pawn].hitFlash=Min(.58f,e.force*.46f);
                if (game.phase==Phase.Aftershock && game.Age>.16f)
                {
                    var p=game.roster[e.pawn];
                    if (p.Human || p.id==game.carrier) focusPlayer=p.id;
                }
            }
        }

        public void Draw(float time,float dt)
        {
            if(!Visible || game==null) return;
            bool lineUp=game.phase==Phase.Huddle || game.phase==Phase.Set;
            bool moved=(game.phase!=last && lineUp)||lastAttack!=game.attack;
            bool reset=moved || resetCamera;
            if (reset) {trauma=0;focusPlayer=-1;}
            if (game.phase!=last && game.phase==Phase.Aftershock) frozenBall=ball.position;
            if (game.phase==Phase.Aftershock && last!=game.phase) focusPlayer=game.carrier;
            for (int i=0;i<14;i++)
            {
                var p=players[i];
                int team=p.player.team;
                p.Dress(game.settings.ClubId(team),team!=game.attack,team==1,team==0 && game.settings.altKit);
                p.Pose(game,time,dt,reset);
            }
            DrawBall(time,dt,lineUp);
            Follow(time,dt,reset);
            stadium.Update(game,players, lineUp || (game.phase==Phase.Live && !game.Kicking && game.Possession==game.attack));
            lastAttack=game.attack;
            last=game.phase;
            resetCamera=false;
        }

        void DrawBall(float time,float dt,bool formation)
        {
            bool late=game.phase==Phase.Aftershock || game.phase==Phase.Try || game.phase==Phase.Final;
            var carrier=players[game.carrier];
            if (formation)
            {
                ball.position=new Vector3(game.LineX,.225f,game.spot+.2f);
                ball.rotation=Quaternion.Euler(18,0,0);
            }
            else if (game.InAir)
            {
                ball.position=game.Ball.Field(game.BallHeight);
                V path=game.Destination-game.Ball;
                ball.rotation=Quaternion.LookRotation(path.Field((.5f-game.FlightT)*5))*
                    (game.Kicking ? Quaternion.Euler(time*900,0,0) : Quaternion.Euler(0,0,time*1300));
            }
            else if(late)
            {
                float t=game.phase==Phase.Aftershock ? game.Age : 3;
                float hop=Abs(Sin(t*10))*Exp(-t*2.2f)*1.12f;
                ball.position=new Vector3(frozenBall.x+1.2f*(1-Exp(-t*1.55f)),Max(.195f,frozenBall.y-10*t)+hop,frozenBall.z);
                ball.rotation=Quaternion.Euler(0,330*(1-Exp(-t*2)),t*170);
            }
            else
            {
                Vector3 dest=carrier.CarryPoint(game.MayPass);
                ball.position=game.Age<.13f?Vector3.Lerp(new Vector3(game.LineX,.225f,game.spot+.2f),dest,game.Age/.13f):dest;
                ball.rotation=carrier.bone[1].rotation*Quaternion.Euler(-34,game.MayPass?-56:-28,time*13);
            }
            ball.localScale=Vector3.one*(game.InAir?1.58f:1.17f);
        }
        public Vector3 BallPosition=>ball.position;
        internal Transform Football=>ball;

        void Follow(float time,float dt,bool reset)
        {
            bool late=game.phase==Phase.Aftershock || game.phase==Phase.Try || game.phase==Phase.Final;
            bool passing=game.MayPass || game.phase==Phase.Set || game.phase==Phase.Huddle;
            float desiredPitch=passing ? 21.36f : 25.5f;
            Vector3 runner=players[game.carrier].root.position;
            Vector3 aim=runner;
            float height=passing?8.75f:8.6f,back=passing?13.4f:12;
            if (passing)
            {
                aim.x=runner.x*.72f;
                aim.z=Min(game.spot-3.9f,runner.z+.1f);
                float widen=Clamp01((game.Age-.25f)*.58f)*(game.phase==Phase.Live?1:0);
                height+=widen*2.15f;
                back+=widen*1.2f;
            }
            else if (game.InAir)
            {
                Vector3 to=game.Destination.Field();
                aim=Vector3.Lerp(runner,to,SmoothStep(.08f,.95f,game.FlightT));
                aim.z=Max(runner.z-2,aim.z-1);
                desiredPitch=21;
                height=11.5f;
                back=14.4f;
                if (game.Kicking) { height=13.5f; back=17;desiredPitch=12; }
            }
            else if (late)
            {
                if (focusPlayer>=0) aim=Vector3.Lerp(runner,players[focusPlayer].root.position,.45f);
                height=6.15f; back=9.15f;
                desiredPitch=23;
            }
            else if(game.Possession!=game.attack)
            {
                // Hold more space below the returner without reversing anyone's controls.
                aim.z-=4.7f;
                desiredPitch=34; height=11.3f;back=12.6f;
            }
            else aim+=game.Runner.velocity.Field()*.061f;
            float narrow=Clamp(1.68f/camera.aspect,1,1.47f);
            height*=narrow; back*=narrow;
            camera.fieldOfView=49+zoom;
            float ease=reset?1:1-Exp(-dt*(late?4.45f:game.InAir?12f:9.5f));
            focus=Vector3.Lerp(focus,aim,ease);
            float side=Clamp(focus.x*.11f,-2.7f,2.7f);
            cameraX=Lerp(cameraX,Clamp(focus.x+side,-19.1f,19.1f),ease);
            cameraY=Lerp(cameraY,height,ease);
            cameraBack=Lerp(cameraBack,back,ease);
            angle=Lerp(angle,desiredPitch,ease);
            float jolt=trauma*trauma*shake;
            trauma=Max(0,trauma-dt*4.25f);
            camera.transform.position=new Vector3(cameraX+Sin(time*83)*jolt*.148f,
                cameraY+Sin(time*67)*jolt*.16f,focus.z-cameraBack);
            camera.transform.rotation=Quaternion.Euler(angle+Sin(time*61)*jolt*.77f,-side*2.46f,Sin(time*92)*jolt*1.55f);
        }
        public void Release()
        {
            foreach(var player in players) player?.Release();
            stadium.Release();
            kit.Release();
            if(root) Object.Destroy(root.gameObject);
        }
    }
}
