using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Turfquake
{
    public sealed class AthleteView
    {
        public readonly Transform root;
        public readonly Transform[] bone;
        public readonly Material uniform;
        public readonly SkinnedMeshRenderer renderer;
        public Athlete player { get; private set; }
        readonly Vector3 hip;
        public float yaw, run, stride, hitFlash, scale=1;
        float crouch, fallen, dropYaw, lift, drive, block, tumble;
        int club=-1;
        bool defending, light, chrome;
        static readonly string[] skins = {"A25232","793822","B96842","E9A269","945134","643331","BD7759"};
        static readonly string[] parts={"Hips","Spine","Helmet","Shoulder L","Shoulder R","Elbow L","Elbow R",
            "Glove L","Glove R","Thigh L","Thigh R","Knee L","Knee R","Cleat L","Cleat R"};

        public AthleteView(Kit kit, Transform parent, Athlete p)
        {
            player=p;
            root = new GameObject("Athlete "+p.id).transform;
            root.SetParent(parent,false);
            bone = new Transform[kit.parents.Length];
            hip = kit.joints[0];
            for(int i=0;i<bone.Length;i++)
            {
                var b=bone[i]=new GameObject(parts[i]).transform;
                int j=kit.parents[i];
                b.SetParent(j<0 ? root : bone[j],false);
                b.localPosition=kit.joints[i]-(j<0 ? Vector3.zero : kit.joints[j]);
            }
            renderer=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=kit.body;
            renderer.bones=bone;
            renderer.rootBone=root;
            renderer.quality=SkinQuality.Bone1;
            renderer.localBounds=new Bounds(Vector3.up*1.45f,new Vector3(6.2f,6.8f,6.2f));
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            uniform=new Material(kit.material);
            renderer.sharedMaterial=uniform;
            stride=p.id*1.76f;
        }

        public void Attach(Athlete next)
        {
            player=next;
            club=-1;
            run=hitFlash=fallen=drive=lift=0;
        }
        public void Dress(int id, bool defense, bool white, bool alt)
        {
            if (club==id && defending==defense && light==white && chrome==alt) return;
            club=id; defending=defense; light=white; chrome=alt;
            var team=Club.All[id];
            uniform.SetColor("_Primary",Swatch.RGB(team.primary));
            uniform.SetColor("_Panel",Swatch.RGB(team.secondary));
            uniform.SetColor("_Trim",Swatch.RGB(team.trim));
            uniform.SetColor("_Skin",Swatch.RGB(skins[(player.role+id*3)%7]));
            uniform.SetVector("_Ids",new Vector4(id,player.role,defense ? 1 : 0,white ? 1 : 0));
            bool lineman=player.role>=4;
            scale=lineman?1.055f:player.role==1?.97f:1;
            root.localScale=new Vector3(lineman?1.18f:scale,scale,lineman?1.11f:scale);
        }
        public Vector3 Spot => root.position + Vector3.up*.038f;
        public Vector3 Helmet => bone[2].position + bone[2].up*.42f;
        public Vector3 Palm(bool right) => bone[right?8:7].position - bone[right?8:7].up*.097f;

        public void Pose(Match m, float time, float dt, bool reset)
        {
            Athlete p=player;
            bool set=m.phase==Phase.Set || m.phase==Phase.Huddle || m.phase==Phase.Try;
            bool possession=p.id==m.carrier && !m.InAir && m.phase!=Phase.Aftershock;
            bool qb=p.id==m.Qb && (m.MayPass || set);
            bool down=p.stunned>0;
            bool dive=p.dive>0;
            bool ready=p.role>=4 || (p.role!=0 && !defending);
            bool celebrate=m.phase==Phase.Aftershock && m.scorer==p.team && !p.Human && p.velocity.Sqr<6;
            float s=reset?1:1-Exp(-dt*18);
            float speed = down || dive || set ? 0 : p.velocity.Length;
            float desired=Atan2(p.facing.x,p.facing.y)*Rad2Deg;
            if (!down) yaw=reset?desired:MoveTowardsAngle(yaw,desired,dt*(dive?1450:890));
            if (down && (fallen<.08f || p.impact>.19f))
            {
                dropYaw=Atan2(p.knock.x,p.knock.y)*Rad2Deg;
                tumble=Abs(DeltaAngle(dropYaw,yaw))>90 ? -1 : 1;
            }
            run=Lerp(run,Clamp01(speed/7.9f),s);
            stride+=dt*(4.5f+Min(13,speed)*1.32f);
            float breathe=Sin(time*3.81f+p.id*.85f);
            float wave=Sin(stride),step=wave*run;
            float strideUp=Cos(stride);
            crouch=Lerp(crouch,set ? (ready ? 1 : .51f) : 0,s);
            float fall=down ? Clamp01((p.downDuration-p.stunned+.02f)/.17f)*Clamp01(p.stunned/.16f) : 0;
            fallen=Lerp(fallen,fall,s*1.0f);
            drive=Lerp(drive,p.drive>0?1:0,s);
            block=Lerp(block,p.engage>0?1:0,s);
            float flight=dive ? Sin(PI*Clamp01(1-p.dive/.34f)) : 0;
            float jump=Sin(PI*Clamp01(p.leap/.55f));
            float bounce=down?Sin(PI*Clamp01((p.downDuration-p.stunned)*2.5f)):0;
            lift=Lerp(lift,jump*.89f+flight*.18f+Max(0,bounce)*.73f,s);
            float lean=7+run*17+drive*27+crouch*(ready ? 37 : 13)+block*21;
            float twist=step*13;
            float tilt=drive*12;
            float spin=p.dodge>0 ? (1-p.dodge/.49f)*360 : 0;
            if (spin>0) tilt=-15;
            float floor=1.215f-.128f*crouch-.085f*block-.08f*drive+
                Abs(strideUp)*.125f*run + breathe*.014f*(1-run);
            float pitch=0,roll=0;
            if (dive)
            {
                pitch=53+22*flight; lean=15; floor=1.01f-.35f*(1-p.dive/.32f);
            }
            if (fallen>0)
            {
                float orient=dropYaw+(tumble<0?180:0);
                yaw=LerpAngle(yaw,orient,fallen);
                pitch+=fallen*tumble*(87+18*Sin(PI*p.stunned/p.downDuration));
                roll=fallen*(p.id%2==0 ? 23 : -23);
                floor=Lerp(floor,.338f,fallen);
                lean=Lerp(lean,6,fallen);
            }
            var pos=p.pos.Field();
            root.position=reset || (root.position-pos).sqrMagnitude>36 ? pos : Vector3.Lerp(root.position,pos,1-Exp(-dt*40));
            root.rotation=Quaternion.Euler(0,yaw+spin,0);
            bone[0].localPosition=new Vector3(0,hip.y+(floor-1.215f)+lift,0);
            bone[0].localRotation=Quaternion.Euler(pitch,-step*6,roll-step*2);
            bone[1].localRotation=Quaternion.Euler(lean,twist,tilt-step*3);
            bone[2].localRotation=Quaternion.Euler(-lean*.81f-3+breathe*2,-twist*.58f,step*2);
            float catching=Max(Sin(PI*Clamp01(p.catchTime/.33f)),jump);
            if (p.id==m.Target) catching=Max(catching,Clamp01((m.FlightT-.54f)*3.5f));
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;
                float cycle=side*step;
                float swing=side*strideUp;
                float thigh=-8 - 53*cycle - crouch*(34+10*side) - block*26 - drive*21;
                float knee=13+Max(0,swing)*70*run+Max(0,cycle)*17+crouch*66+block*43+drive*28;
                float foot=-(thigh+knee)*.79f+Max(0,swing)*run*17;
                float shoulder=-6 + 52*cycle + lean - crouch*26;
                float elbow=-18-55*run-18*crouch;
                float abduct=side*(11+Abs(wave)*run*3+6*crouch);
                float inward=0;
                if (qb)
                {
                    shoulder=lean-23;
                    elbow=-84;
                    abduct=side*14; inward=-side*52;
                }
                if (possession && !qb && i==1)
                {
                    shoulder=lean-14;
                    elbow=-109;
                    inward=-42; abduct=15;
                }
                if (p.release>0 && !m.Kicking)
                {
                    float f=Clamp01(p.release/.33f);
                    if (i==1) { shoulder=lean-145*f; elbow=-54+f*36; abduct=20; inward=-31; }
                    else { shoulder=lean-55*f; abduct=-21; }
                }
                if (m.Kicking && p.id==m.Qb && p.release>0 && i==1)
                {
                    thigh=-105*Sin(p.release/.6f*PI); knee=5; foot=12; shoulder=24;
                }
                if (catching>0)
                {
                    shoulder=Lerp(shoulder,-135+lean,catching);
                    elbow=Lerp(elbow,-22,catching); abduct=Lerp(abduct,-side*16,catching);
                    inward=-side*21*catching;
                }
                if (block>.03f)
                {
                    shoulder=Lerp(shoulder,-62,block); elbow=Lerp(elbow,-51,block);
                    abduct=Lerp(abduct,side*25,block);
                    inward=-side*35;
                }
                if (celebrate)
                {
                    shoulder=-159+Sin(time*11+p.id)*14;
                    abduct=side*22; elbow=-17;
                }
                if (dive)
                {
                    shoulder=-163; elbow=-17; abduct=side*16;
                    thigh=side*9; knee=13+12*side; foot=12;
                }
                if (fallen>0)
                {
                    shoulder=Lerp(shoulder,-34+side*36,fallen);
                    abduct=Lerp(abduct,side*68,fallen);
                    elbow=Lerp(elbow,-30,fallen);
                    thigh=Lerp(thigh,-15+side*11,fallen);
                    knee=Lerp(knee,29+side*14,fallen);
                }
                float blend=reset?1:1-Exp(-dt*27);
                Bend(i+3,shoulder,inward,abduct,blend);
                Bend(i+5,elbow,0,-side*10,blend);
                Bend(i+7,-6,0,0,blend);
                Bend(i+9,thigh,side*3,side*(4+12*crouch+6*block),blend);
                Bend(i+11,knee,0,0,blend);
                Bend(i+13,foot,side*7,0,blend);
            }
            // Keep the lower cleat on the surface, accounting for foot roll.
            // During a jump or a fall, leave the body on its ballistic arc.
            if (!dive && fallen<.2f)
            {
                float gap=Min(Sole(bone[13]),Sole(bone[14]));
                float spring=.075f*Abs(strideUp)*run;
                float shift=Clamp(gap-lift-spring,-.10f,.49f);
                bone[0].localPosition-=Vector3.up*(shift/scale);
            }
            hitFlash=Max(0,hitFlash-dt*7);
            uniform.SetVector("_FX",new Vector4(p.impact*4,m.surge[p.team]>0?1:0,hitFlash,chrome?1:0));
        }

        static float Sole(Transform t)
        {
            return Mathf.Min(t.TransformPoint(0,-.13f,-.088f).y,t.TransformPoint(0,-.13f,.281f).y);
        }

        void Bend(int index,float x,float y,float z,float blend)
        {
            Transform t=bone[index];
            t.localRotation=Quaternion.Lerp(t.localRotation,Quaternion.Euler(x,y,z),blend);
        }

        public Vector3 CarryPoint(bool atChest)
        {
            if (atChest) return bone[1].TransformPoint(new Vector3(.065f,.454f,.438f));
            return bone[1].TransformPoint(new Vector3(.367f,.444f,.344f));
        }
        public void Release() => Object.Destroy(uniform);
    }
}
