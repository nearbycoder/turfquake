using UnityEngine;
using static UnityEngine.Mathf;
using static Turfquake.Print;

namespace Turfquake
{
    // Short-lived ink effects use the HUD's existing draw call. Positions and
    // velocities live in the stadium so a pan or camera jolt moves them too.
    public sealed partial class Arcade
    {
        enum Mark { Impact, Chip, Paper, Flare }
        struct Particle
        {
            public Vector3 start, velocity;
            public Color ink;
            public float age, life, spin, size;
            public Mark kind;
        }

        readonly Particle[] sparks=new Particle[240];
        int sparkIndex;
        uint randomInk=8349;
        float RandomInk()
        {
            // Art must not change the football simulation's random sequence.
            randomInk=unchecked(randomInk*1664525u+1013904223u);
            return (randomInk>>8)*(1f/16777216f);
        }
        void AddMark(Mark kind,Vector3 p,Vector3 velocity,Color col,float size,float life)
        {
            sparks[sparkIndex]=new Particle{kind=kind,start=p,velocity=velocity,ink=col,
                life=life,size=size,spin=RandomInk()*2*PI};
            sparkIndex=(sparkIndex+1)%sparks.Length;
        }

        void Burst(Signal cue)
        {
            bool strike=cue.type==Cue.Hit || cue.type==Cue.Flatten || cue.type==Cue.Break;
            bool bright=cue.type==Cue.Powered || cue.type==Cue.Pick;
            if(strike || bright || cue.type==Cue.Catch || cue.type==Cue.Swat)
            {
                float intensity=bright?1.12f:strike?cue.force:.43f;
                Vector3 center=cue.pos.Field(strike || bright?1.5f:2.15f);
                Color col=cue.type==Cue.Pick?Cyan:cue.type==Cue.Break?Red:Gold;
                if(intensity>.31f)
                    AddMark(Mark.Impact,center,default,col,intensity,.29f);
                int count=CeilToInt(15*intensity);
                for(int i=0;i<count;i++)
                {
                    float angle=(i+RandomInk())*2*PI/count;
                    float speed=RandomInk()*6.3f+3.1f;
                    Vector3 velocity=new Vector3(Cos(angle)*speed,Sin(angle)*speed*.81f+3,RandomInk()*6-3);
                    AddMark(Mark.Chip,center,velocity,i%3==0?Milk:i%3==1?col:Red,
                        (.032f+.058f*RandomInk())*intensity,.19f+.32f*RandomInk());
                }
            }
            if(cue.type==Cue.Score)
            {
                int club=game.settings.ClubId(game.scorer);
                // Side cannons throw team colors into the end zone.
                for(int i=0;i<136;i++)
                {
                    int sign=i%2==0?1:-1;
                    var p=cue.pos.Field(.35f+RandomInk()*3)+new Vector3(sign*(3+RandomInk()*6),0,RandomInk()*11-4);
                    var v=new Vector3(-sign*RandomInk()*7,2+RandomInk()*10,RandomInk()*5-2);
                    Color ink=(i/2)%4==0?Gold:(i/2)%4==1?Milk:(i/2)%4==2?ui.trim[club]:ui.primary[club];
                    AddMark(Mark.Paper,p,v,ink,.075f+.085f*RandomInk(),2+RandomInk());
                }
            }
        }
        void Effects(float dt)
        {
            if(game.phase!=Phase.Live && game.phase!=Phase.Aftershock) return;
            if(game.InAir)
            {
                Vector3 end=view.BallPosition;
                var back=game.Destination-game.Ball;
                Vector3 dir=back.Field((.5f-game.FlightT)*back.Length*1.1f).normalized;
                Vector2 head=ui.Project(end),tail=ui.Project(end-dir*2.65f);
                var side=Vector2.Perpendicular(head-tail).normalized;
                ui.Triangle(tail,head+side*11,head-side*11,Gold.Alpha(.47f));
                ui.Triangle(tail,head+side*5,head-side*5,Milk.Alpha(.85f));
            }
            foreach(var p in game.roster)
            {
                if(!p.boosting || p.stunned>0 || p.velocity.Sqr<45 || (!p.Human && p.id!=game.carrier)) continue;
                bool surge=game.surge[p.team]>0;
                Vector3 origin=p.pos.Field(.44f);
                var dir=p.velocity.Unit.Field();
                var side=new Vector3(dir.z,0,-dir.x);
                Color col=surge?Gold:p.Human?seatColors[p.seat]:Milk;
                for(int i=-1;i<=1;i+=2)
                {
                    Vector3 corner=origin+side*i*.6f;
                    Vector2 a=ui.Project(corner),b=ui.Project(corner-dir*(surge?3.7f:1.87f));
                    var perp=Vector2.Perpendicular(a-b).normalized;
                    ui.Triangle(a-perp*(surge?6:3),a+perp*(surge?6:3),b,col.Alpha(surge?.84f:.55f));
                }
                if(RandomInk()<(surge?55:19)*dt)
                    AddMark(Mark.Flare,origin+side*(RandomInk()-.5f),-dir*2+Vector3.up*RandomInk()*3,
                        col,surge?.114f:.06f,.17f+RandomInk()*.12f);
            }
            for(int i=0;i<sparks.Length;i++)
            {
                ref Particle item=ref sparks[i];
                if(item.life<=0 || item.age>=item.life) continue;
                float t=item.age,u=t/item.life;
                item.age+=dt;
                bool paper=item.kind==Mark.Paper;
                Vector3 pt=item.start+item.velocity*t;
                if(paper)
                {
                    pt.y-=6.7f*t*t;
                    pt.x+=Sin(t*6+item.spin)*.53f;
                }
                else if(item.kind==Mark.Chip) pt.y-=11.5f*t*t;
                if(pt.y<0) continue;
                Vector3 projected=camera.WorldToScreenPoint(pt);
                if(projected.z<1)continue;
                Vector2 c=ui.Local(projected);
                if(c.x<ui.Left-70 || c.x>ui.Right+70 || c.y<ui.Top-70 || c.y>ui.Bottom+70) continue;
                float scale=Clamp(ui.Tall/(2*Tan(camera.fieldOfView*.5f*Deg2Rad)*projected.z),8,158);
                float s=item.size*scale;
                Color color=item.ink.Alpha(Clamp01((1-u)*3));
                if(item.kind==Mark.Impact)
                {
                    float r=s*(.42f+1.5f*(1-Pow(1-u,3)));
                    ui.Ring(c.x,c.y,r,r*.75f,Max(1,7*(1-u)),Milk.Alpha(.8f*(1-u)));
                    for(int j=0;j<11;j++)
                    {
                        float a=j*PI*2/11+item.spin;
                        Vector2 dir=new Vector2(Cos(a),Sin(a)*.81f);
                        Vector2 edge=Vector2.Perpendicular(dir)*r*.125f*(1-u);
                        Vector2 start=c+dir*r*.55f;
                        ui.Triangle(start-edge,start+edge,c+dir*r*(j%2==0?1.4f:1),color.Alpha((1-u)*.93f));
                    }
                }
                else if(paper)
                {
                    float a=t*10+item.spin;
                    Vector2 d=new Vector2(Cos(a),Sin(a))*s*.81f;
                    ui.Line(c-d,c+d,Max(1,Abs(Sin(a*1.25f))*s*.84f),color);
                }
                else
                {
                    Vector2 d=(c-ui.Project(pt-item.velocity*.05f)).normalized;
                    Vector2 side=Vector2.Perpendicular(d)*s*(1-u);
                    ui.Triangle(c-side,c+side,c-d*s*(item.kind==Mark.Chip?5:3),color);
                }
            }
        }
    }
}
