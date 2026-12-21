using UnityEngine;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
using static UnityEngine.Mathf;
using static Turfquake.Print;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        void TouchPlay(bool draw)
        {
            Device device=input.Mobile;
            if(device.seat<0)return;
            var pawn=game.seats[device.seat].pawn;
            bool snap=game.phase==Phase.Set;
            bool late=game.phase==Phase.Aftershock;
            bool carrier=game.carrier==pawn && !game.InAir;
            bool pass=carrier && game.MayPass;
            bool defense=device.team!=game.Possession;
            bool swap=!carrier && !late;
            Vector2 origin=new Vector2(ui.SafeL+209,ui.SafeB-205);
            Vector2 main=new Vector2(ui.SafeR-157,ui.SafeB-159);
            Vector2 sprint=main+new Vector2(-191,34);
            Vector2 skill=main+new Vector2(-175,-113);
            Vector2 left=main+new Vector2(-110,-244);
            Vector2 right=main+new Vector2(36,-191);
            if (!draw)
            {
                bool active=false;
                foreach(var touch in Touch.activeTouches)
                {
                    if(touch.phase==TouchPhase.Ended || touch.phase==TouchPhase.Canceled)continue;
                    Vector2 pt=ui.Local(touch.screenPosition);
                    bool tap=touch.phase==TouchPhase.Began;
                    if (tap && pass)
                    {
                        bool targeted=false;
                        for(int i=1;i<=3;i++)
                        {
                            if((pt-Receiver(i)).sqrMagnitude>4500)continue;
                            if(i==1)device.play.main=true;
                            if(i==2)device.play.left=true;
                            if(i==3)device.play.right=true;
                            targeted=true;break;
                        }
                        if(targeted)continue;
                    }
                    if((pt-sprint).sqrMagnitude<=7600){ device.play.boost=true;continue; }
                    if(tap && (pt-main).sqrMagnitude<=9800){ device.play.main=true;continue; }
                    if(tap && (pt-skill).sqrMagnitude<=5550){ device.play.skill=true;continue; }
                    if(tap && (pt-left).sqrMagnitude<=5200 && pass){ device.play.left=true;continue; }
                    if(tap && (pt-right).sqrMagnitude<=5450)
                    {
                        if(pass)device.play.right=true;
                        else if(swap)device.play.swap=true;
                        continue;
                    }
                    if(tap && pt.x<770 && pt.y>ui.SafeT+220 && input.stickFinger<0)
                    {
                        input.stickFinger=touch.touchId;
                        input.stickBase=pt;
                    }
                    if(touch.touchId==input.stickFinger)
                    {
                        active=true;
                        input.finger=Vector2.ClampMagnitude(pt-input.stickBase,105);
                        Vector2 v=input.finger/86f;
                        if(v.sqrMagnitude>.018f)device.play.move=new V(v.x,-v.y);
                    }
                }
                if(!active){input.finger=Vector2.zero;input.stickFinger=-1;}
                return;
            }
            var stick=input.stickFinger<0?origin:input.stickBase;
            ui.Circle(stick.x,stick.y,145,Ink.Alpha(.38f),52);
            ui.Ring(stick.x,stick.y,143,143,5,Milk.Alpha(.63f));
            Vector2 knob=stick+input.finger;
            ui.Circle(knob.x,knob.y,57,Milk.Alpha(.74f));
            ui.Circle(knob.x,knob.y,47,Ink.Alpha(.76f));
            string action=late?"Hit":snap && carrier?"Snap":pass?"M":defense?"Hit":carrier?"Truck":"Block";
            TouchButton(main,88,action,Gold,true);
            TouchButton(sprint,70,"Turbo",Cyan,device.play.boost);
            TouchButton(skill,60,carrier?"Spin":"Jump",Gold,false);
            if(pass) TouchButton(left,55,"L",Cyan,true);
            if(pass || swap)TouchButton(right,56,pass?"R":"Swap",pass?Red:Milk,pass);
        }
        void TouchButton(Vector2 center,float r,string name,Color col,bool active)
        {
            float x=center.x,y=center.y;
            ui.Circle(x,y+6,r+3,Ink.Alpha(.65f));
            ui.Circle(x,y,r,active?col.Alpha(.95f):Ink.Alpha(.76f));
            ui.Ring(x,y,r-3,r-3,4,active?Ink.Alpha(.59f):col);
            float cap=r*.46f;
            ui.Text(name,x,y-cap*.5f,cap,active?Ink:Milk,0,.5f,1.52f*r);
        }
    }
}
