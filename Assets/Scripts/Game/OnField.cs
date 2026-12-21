using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Turfquake.Print;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        Vector2 PlayerPoint(int id,float height=0)
        {
            var a=view.players[id];
            return ui.Project(a.root.position+Vector3.up*height);
        }

        static Color ReceiverColor(int role) => role==1 ? Gold : role==2 ? Cyan : new Color(1,.36f,.205f);
        Vector2 Receiver(int role)
        {
            Vector2 pt=PlayerPoint(game.Qb+role,3.16f);
            pt.x=Clamp(pt.x,ui.SafeL+44,ui.SafeR-44);
            pt.y=Clamp(pt.y,ui.SafeT+161,ui.SafeB-108);
            return pt;
        }

        void PointActions()
        {
            var d=input.Key;
            var mouse=Mouse.current;
            if(mouse==null || !d.Active || input.touchMode)return;
            if(input.secondary)d.play.skill=true;
            bool down=mouse.leftButton.isPressed;
            if(!down)mouseDrive=false;
            var seat=game.seats[d.seat];
            if(input.menuClick)
            {
                if(game.MayPass && seat.pawn==game.Qb)
                {
                    float closest=float.PositiveInfinity;
                    int pick=1;
                    for(int i=1;i<=3;i++)
                    {
                        float cost=(Receiver(i)-ui.pointer).sqrMagnitude;
                        if (cost<closest){ closest=cost;pick=i; }
                    }
                    d.play.left=pick==2;d.play.right=pick==3;d.play.main=pick==1;
                }
                else if(game.phase==Phase.Set)d.play.main=true;
                else if(seat.pawn!=game.carrier || game.phase==Phase.Aftershock)
                {
                    d.play.main=true;
                    mouseDrive=true;
                }
                else {d.play.main=true;mouseDrive=true;}
            }
            if(mouseDrive && down && game.phase!=Phase.Set)
            {
                Vector2 delta=ui.pointer-PlayerPoint(seat.pawn);
                V movement=new V(delta.x,-delta.y*1.35f);
                if(movement.Length>23)d.play.move=movement.Unit;
            }
        }

        void Markers()
        {
            bool after=game.phase==Phase.Aftershock;
            bool passing=game.MayPass || (game.phase==Phase.Set && !game.Kicking && !Book.Attack[game.OffPlay].run);
            if (game.phase==Phase.Set && !game.Kicking && config.hints && game.Captain(game.attack)>=0)
            {
                var play=Book.Attack[game.OffPlay];
                for(int i=1;i<=3;i++)
                {
                    if(play.run && i!=1)continue;
                    Vector2 start=PlayerPoint(game.Qb+i);
                    for(int j=0;j<play.routes[i].Length;j++)
                    {
                        Vector2 end=ui.Project(game.RoutePoint(i,j).Field(.075f));
                        Color col=ReceiverColor(i);
                        float len=Vector2.Distance(start,end);
                        Vector2 dir=(end-start).normalized;
                        for(float t=Repeat(time*27,23);t<len;t+=23)
                        {
                            Vector2 a=start+dir*t,b=start+dir*Min(t+14,len);
                            ui.Line(a,b,8,Ink.Alpha(.26f));ui.Line(a,b,4.8f,col.Alpha(.79f));
                        }
                        if(j==play.routes[i].Length-1)
                        {
                            Vector2 perp=Vector2.Perpendicular(dir)*10;
                            ui.Triangle(end+dir*8,end-dir*13+perp,end-dir*13-perp,col);
                        }
                        start=end;
                    }
                }
            }
            if(game.InAir && !game.Kicking)
            {
                Vector2 a=ui.Project(game.Destination.Field(.1f));
                ui.Ring(a.x,a.y,38,17,4,Gold);
                Vector2 b=ui.Project(view.BallPosition);
                ui.Ring(b.x,b.y,17,17,2.5f,Milk.Alpha(.92f));
            }
            if(!game.InAir && !after)
            {
                Vector2 p=PlayerPoint(game.carrier);
                if (!game.Runner.Human)
                {
                    ui.Ring(p.x,p.y,46,17,5,Ink);
                    ui.Ring(p.x,p.y,43,14,4,Gold);
                    p=PlayerPoint(game.carrier,3.37f);
                    ui.Triangle(p+new Vector2(-15,-6),p+new Vector2(15,-6),p+new Vector2(0,12),Gold);
                }
            }
            for(int s=0;s<4;s++)
            {
                var seat=game.seats[s];if(!seat.Joined)continue;
                var a=view.players[seat.pawn];
                Vector2 foot=PlayerPoint(seat.pawn);
                Color color=seatColors[s];
                bool off=foot.y>ui.SafeB-46 || foot.y<ui.SafeT+28 || foot.x<ui.SafeL+30 || foot.x>ui.SafeR-30;
                if(off)
                {
                    foot.x=Clamp(foot.x,ui.SafeL+44,ui.SafeR-44);foot.y=Clamp(foot.y,ui.SafeT+55,ui.SafeB-68);
                }
                else
                {
                    float r=Clamp(Abs(ui.Project(a.Spot+Vector3.right).x-foot.x),26,67);
                    ui.Ring(foot.x,foot.y,r,r*.35f,7,Ink.Alpha(.9f));
                    ui.Ring(foot.x,foot.y,r-2,r*.35f-1.9f,4.5f,color);
                }
                Vector2 t=foot+new Vector2(0,off?0:24);
                ui.Box(t.x-27,t.y,54,31,Ink,5);ui.Box(t.x-24,t.y+2,49,26,color,4);
                ui.Text("P"+(s+1),t.x+3,t.y+7,16,Ink,0,.5f);
            }
            if (passing && game.roster[game.Qb].Human)
            {
                var qb=input.slots[game.roster[game.Qb].seat];
                for(int i=1;i<=3;i++)
                {
                    Vector2 v=Receiver(i);
                    float r=ui.hover && (v-ui.pointer).sqrMagnitude<3000 ? 34:27;
                    Color col=ReceiverColor(i);
                    ui.Circle(v.x,v.y,r+5,Ink);
                    ui.Circle(v.x,v.y,r,col);
                    ui.Triangle(v+new Vector2(-8,r+1),v+new Vector2(8,r+1),v+new Vector2(0,r+13),col);
                    ui.Text(qb.Pass(i),v.x,v.y-r*.4f,r*.8f,Ink,1,.5f,r*1.6f);
                }
            }
            if(game.phase==Phase.Set)
            {
                var d=game.roster[game.Qb].Human?input.slots[game.roster[game.Qb].seat]:null;
                if(game.Kicking)
                {
                    float y=ui.SafeT+219;
                    float width=game.OffPlay==Book.Kick ? game.KickWindow:.3f;
                    ui.Box(536,y-46,528,90,Ink,9);
                    ui.Text(game.OffPlay==Book.Kick ? game.KickDistance+" YD   /   Snap in the gold":"Punt   /   Snap in the gold",800,y-34,21,Milk,1,.5f,505);
                    ui.Box(560,y,480,19,Slate);
                    ui.Box(800-width*240,y,width*480,19,Gold);
                    ui.Box(796+game.KickMeter*240,y-6,8,31,Milk);
                }
                else if(!input.Mobile.Active)
                {
                    ui.Box(636,ui.SafeB-135,320,53,Ink.Alpha(.95f),10);
                    string label=d==null?"Defense ready":d.Main+"   /   Snap";
                    ui.Text(label,800,ui.SafeB-122,26,Gold,0,.5f,282);
                }
            }
        }

        void Meters()
        {
            int n=0;
            bool touch=input.Mobile.Active;
            for(int i=0;i<4;i++)
            {
                var d=input.slots[i];
                if(d==null)continue;
                var p=game.roster[game.seats[i].pawn];
                float x=touch ? ui.SafeL+32 : ui.SafeL+30+267*n;
                float y=touch?ui.SafeT+105+n*70:ui.SafeB-83;
                float w=touch?220:247;
                float amount=game.surge[p.team]>0?game.surge[p.team]/3.4f:game.charge[p.team]/100f;
                Color charge=amount>=1||game.surge[p.team]>0?Gold:Blue;
                ui.Box(x,y,w,65,Ink.Alpha(.93f),10);
                ui.Text("P"+(i+1),x+17,y+19,25,seatColors[i]);
                ui.Text(amount>=1?"Ready":game.surge[p.team]>0?"Overdrive":"Turbo",x+67,y+8,14,amount>=1?Gold:Milk,1);
                ui.Box(x+66,y+29,w-81,11,Slate,3);
                ui.Box(x+66,y+29,(w-81)*p.turbo,11,seatColors[i],3);
                ui.Box(x+64,y+47,w-81,7,Slate,2);
                ui.Box(x+64,y+47,(w-81)*amount,7,charge,2);
                ui.Symbol(Icon.Bolt,x+w-67,y+5,18,charge);
                ui.Text(RoundToInt(amount*100)+"%",x+w-13,y+9,13,Milk,1,1);
                n++;
            }
        }

        void Hints()
        {
            if(input.Count==0)return;
            var d=input.Lead;
            bool offense=d.team==game.Possession;
            string guide;
            if(game.phase==Phase.Set)
            {
                guide=offense?Book.Attack[game.OffPlay].name+"   •   "+(Book.Attack[game.OffPlay].run?"Auto handoff":"Get ready"):d.Swap+"   Switch player";
            }
            else if(game.phase==Phase.Aftershock)guide=d.Main+"   Late hit      "+d.Boost+"   Chase";
            else if(!offense) guide=d.Main+"   Hit      "+d.Right+"   Switch      "+d.Skill+"   Jump";
            else if(game.Possession!=game.attack && game.Runner.seat==d.seat)
                guide="Return toward the bottom     "+d.Boost+"   Turbo";
            else if(game.MayPass && game.Runner.seat==d.seat)guide=d.Left+"   /   "+d.Main+"   /   "+d.Right+"   Throw";
            else if(!game.InAir && game.Runner.seat!=d.seat)guide=d.Main+"   Block      "+d.Skill+"   Jump";
            else if(game.InAir)guide=d.Skill+"   Jump";
            else guide=d.Boost+"   Turbo      "+d.Skill+"   Spin      "+d.Main+"   Truck";
            float width=Min(ui.Width(guide,21,1)+58,ui.Wide-77-input.Count*267);
            ui.Box(ui.SafeR-42-width,ui.SafeB-80,width,56,Ink.Alpha(.84f),11);
            ui.Text(guide,ui.SafeR-37-width*.5f,ui.SafeB-63,21,Milk,1,.5f,width-39);
        }
        void Whistle()
        {
            string text;
            switch(game.result)
            {
                case Result.Touchdown:text="Touchdown!";break;
                case Result.Incomplete:text="Incomplete";break;
                case Result.Sack:text="Sacked!";break;
                case Result.Out:text="Out of bounds";break;
                case Result.Safety:text="Safety  +2";break;
                case Result.Interception:text="Intercepted";break;
                case Result.Conversion:text="Conversion  +2";break;
                case Result.Denied:text="Try stopped";break;
                case Result.Kick:text="It's good!  +3";break;
                case Result.Punt:text="Punt";break;
                case Result.Miss:text="No good";break;
                default:text=game.firstDown?"First down":game.turnover?"Turnover":game.yards>0?"+"+game.yards+" yards":game.yards==0?"Stuffed":game.yards+" yards";break;
            }
            if(game.turnover && game.result!=Result.Interception) text="Turnover";
            bool big=game.scorer>=0;
            float t=game.Age;
            float y=ui.SafeT+154;
            float pop=1+Pow(Clamp01(1-t*4),3)*.55f;
            float size=(big?72:49)*pop;
            if(t<1.77f || big)
            {
                ui.opacity=big?1:Clamp01((1.77f-t)*5);
                if(big)
                {
                    float width=Min(914,ui.Width(text,size)+95);
                    float x=800-width*.5f-11;
                    int club=game.settings.ClubId(game.scorer);
                    ui.Box(x+5,y-9,width,size+36,ui.primary[club],26);
                    ui.Box(x,y-17,width,size+36,Ink.Alpha(.95f),26);
                    ui.Box(x-24,y-17,13,size+36,Gold,26);
                    ui.Box(x+width+8,y-17,13,size+36,Gold,26);
                }
                ui.Shadow(text,800,y,size,big?Gold:Milk,.5f,883);
                if(game.firstDown && game.yards>0)ui.Shadow("+"+game.yards+" YDS",800,y+size+13,21,Gold);
                ui.opacity=1;
            }
            float bottom=ui.SafeB-(input.Mobile.Active?111:input.Count>2?168:119);
            ui.Box(582,bottom,416,62,Ink.Alpha(.93f),14);
            ui.Box(591,bottom+55,391,6,Slate);
            ui.Box(591,bottom+55,391*game.Remaining/3,6,Gold);
            ui.Symbol(Icon.Bolt,610,bottom+9,37,Red);
            ui.Text("Aftershock",657,bottom+14,27,Gold);
            ui.Text(game.Remaining.ToString("0.0"),964,bottom+9,36,Milk,0,1,83);
        }
    }
}
