using UnityEngine;
using static UnityEngine.Mathf;

namespace Turfquake
{
    // Only record visible transforms. Rewinding never steps the match, rolls
    // random numbers, awards currency or reassigns a controller.
    public sealed class ReplayTape
    {
        const int Rate=30, Players=14, Joints=15;
        const int Capacity=(Match.PlayLimit+Match.AfterFrames)*Rate/Match.Hz+4;
        static readonly int fx=Shader.PropertyToID("_FX");
        struct Body
        {
            public Vector3 position, hips;
            public Quaternion rotation;
            public Vector4 light;
        }
        sealed class Frame
        {
            public float time,fov,ballScale;
            public Vector3 camera,ball,anchor;
            public Quaternion look,spin;
            public int attack;
            public readonly Body[] people=new Body[Players];
            public readonly Quaternion[] rotations=new Quaternion[Players*Joints];
            public void Read(FieldView view,float t)
            {
                time=t;
                attack=view.game.attack;
                camera=view.camera.transform.position;
                look=view.camera.transform.rotation;
                fov=view.camera.fieldOfView;
                ball=view.Football.position;
                spin=view.Football.rotation;
                ballScale=view.Football.localScale.x;
                anchor=view.focus+Vector3.up*1.42f;
                if(view.game.InAir) anchor=Vector3.Lerp(anchor,ball,.8f);
                for(int i=0;i<Players;i++)
                {
                    var a=view.players[i];
                    people[i]=new Body{position=a.root.position,rotation=a.root.rotation,
                        hips=a.bone[0].localPosition,light=a.uniform.GetVector(fx)};
                    for(int b=0;b<Joints;b++) rotations[i*Joints+b]=a.bone[b].localRotation;
                }
            }
        }

        readonly Frame[] frames=new Frame[Capacity];
        readonly Frame resume=new Frame();
        int count,play=-1;
        float whistle=-1;
        public float Length=>count>0?frames[count-1].time:0;
        public float Whistle=>whistle;
        public bool Available=>Length>=.33f;

        public void Reset()
        {
            play=-1;
            count=0;
            whistle=-1;
        }
        public void Capture(FieldView view)
        {
            var m=view.game;
            if(m.phase!=Phase.Live && m.phase!=Phase.Aftershock)return;
            if(m.playCount!=play){ Reset();play=m.playCount; }
            if(m.phase==Phase.Aftershock)whistle=m.LiveTicks*Match.Dt;
            float stamp=m.Age+Max(0,whistle);
            if(count>=frames.Length || (count>0 && stamp-Length<1f/Rate-.0001f))return;
            var entry=frames[count]??=new Frame();
            entry.Read(view,stamp);
            count++;
        }
        public void Open(FieldView view)=>resume.Read(view,0);
        public void Close(FieldView view)=>Apply(view,resume,resume,0,0);
        public void Show(FieldView view,float stamp,int camera)
        {
            if(count<2)return;
            int lo=0,hi=count-1;
            while(lo+1<hi)
            {
                int mid=(lo+hi)/2;
                if(frames[mid].time<=stamp)lo=mid;
                else hi=mid;
            }
            var a=frames[lo];var b=frames[hi];
            Apply(view,a,b,InverseLerp(a.time,b.time,stamp),camera);
        }
        static void Apply(FieldView view,Frame a,Frame b,float fraction,int angle)
        {
            var m=view.game;
            for(int i=0;i<Players;i++)
            {
                var model=view.players[i];
                var current=a.people[i];var next=b.people[i];
                model.Dress(m.settings.ClubId(i/7),i/7!=a.attack,i>=7,i<7 && m.settings.altKit);
                model.root.SetPositionAndRotation(Vector3.Lerp(current.position,next.position,fraction),
                    Quaternion.Slerp(current.rotation,next.rotation,fraction));
                model.bone[0].localPosition=Vector3.Lerp(current.hips,next.hips,fraction);
                for(int j=0;j<Joints;j++)
                    model.bone[j].localRotation=Quaternion.Slerp(a.rotations[i*Joints+j],b.rotations[i*Joints+j],fraction);
                model.uniform.SetVector(fx,Vector4.Lerp(current.light,next.light,fraction));
            }
            view.Football.SetPositionAndRotation(Vector3.Lerp(a.ball,b.ball,fraction),Quaternion.Slerp(a.spin,b.spin,fraction));
            view.Football.localScale=Vector3.one*Lerp(a.ballScale,b.ballScale,fraction);
            var cam=view.camera;
            if(angle==0)
            {
                cam.transform.SetPositionAndRotation(Vector3.Lerp(a.camera,b.camera,fraction),Quaternion.Slerp(a.look,b.look,fraction));
                cam.fieldOfView=Lerp(a.fov,b.fov,fraction);
            }
            else
            {
                Vector3 point=Vector3.Lerp(a.anchor,b.anchor,fraction);
                Vector3 offset=angle==1 ? new Vector3(8.9f,2.7f,-4.4f) : new Vector3(-3.3f,3.65f,9.3f);
                var pos=point+offset;
                pos.x=Clamp(pos.x,-25.5f,25.5f);
                pos.z=Clamp(pos.z,-13.7f,114.9f);
                cam.fieldOfView=37.5f;
                cam.transform.position=pos;
                cam.transform.LookAt(point);
            }
            view.stadium.Update(m,view.players,false);
        }
    }
}
