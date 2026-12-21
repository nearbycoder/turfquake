using UnityEngine;
using static UnityEngine.Mathf;
using static Turfquake.Print;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        float flashTime;
        string flash;
        Color flashColor;
        Phase lastPhase;
        bool mouseDrive;

        void React(Signal cue)
        {
            view.Impact(cue);audio.Play(cue);Burst(cue);
            switch(cue.type)
            {
                case Cue.Pick: Pop("Picked off!",Red);break;
                case Cue.Powered: Pop("Overdrive",Gold);break;
                case Cue.Break: Pop("Breakaway",Gold);break;
                case Cue.Swat: Pop("Batted down",Cyan);break;
            }
        }
        void Pop(string label,Color color)
        {
            flashTime=.79f;flash=label;flashColor=color;
        }
        void Play(float dt)
        {
            if(input.pause || ui.Tap(ui.SafeR-100,ui.SafeT+19,81,71))
            {Go(Page.Pause);return;}
            if(input.tapped && !input.Mobile.Active && input.Count<4)
            {
                input.Add(input.Mobile,tourMode?0:-1,game);
                Announce("Touch joined",input.Mobile.seat);
                ui.pressed=false;
            }
            if(input.current==input.Key && input.Count==0 && (input.accept || input.menuClick))
                input.Add(input.Key,tourMode?0:-1,game);
            bool onField=game.phase==Phase.Set || game.phase==Phase.Live || game.phase==Phase.Aftershock;
            if(onField)
            {
                PointActions();
                if(input.Mobile.Active) TouchPlay(false);
                input.Commit();
            }
            else { input.Flush();mouseDrive=false; }
            lag+=dt;
            flashTime=Max(0,flashTime-dt);
            while(lag>=Fixed)
            {
                game.Step(input.Consume());
                lag-=Fixed;
                if(lastPhase!=game.phase)
                {
                    if(game.phase==Phase.Huddle)
                    {
                        selection[0]=selection[1]=0;
                        flashTime=0;
                        System.Array.Clear(sparks,0,sparks.Length);
                    }
                    if(game.phase==Phase.Set || game.phase==Phase.Aftershock || game.phase==Phase.Try)
                    {
                        input.Flush();
                        mouseDrive=false;
                    }
                    lastPhase=game.phase;
                }
            }
            if(game.phase==Phase.Final){ ResultPage();Results();return; }
            view.zoom=(config.camera-1)*6;
            view.shake=config.shake?1:0;
            view.Draw(time,dt);
            replay.Capture(view);
            // A light frame vignette keeps bright stadium details behind the prompts.
            ui.Gradient(ui.Left,ui.Top,ui.Wide,154,Ink.Alpha(.56f),Ink.Alpha(0),true);
            ui.Gradient(ui.Left,ui.Bottom-155,ui.Wide,155,Ink.Alpha(0),Ink.Alpha(.57f),true);
            if(game.phase==Phase.Huddle) Huddle();
            else if(game.phase==Phase.Try) Conversion();
            else
            {
                Effects(dt);
                Markers();
                if(game.phase==Phase.Aftershock) Whistle();
                else if(flashTime>0) ui.Shadow(flash,800,ui.SafeT+147,44+Max(0,flashTime-.6f)*90,flashColor);
                if(input.Mobile.Active)TouchPlay(true);
                Meters();
                if(config.hints && !input.Mobile.Active) Hints();
            }
            Scoreboard();
            TileIcon(Icon.Pause,ui.SafeR-90,ui.SafeT+23,62);
        }
        static string Clock(float seconds)
        {
            int n=CeilToInt(seconds-.0001f);
            return (n/60)+":"+(n%60).ToString("00");
        }
        string Down()
        {
            if(game.conversion)return "Two-point try";
            if(game.phase==Phase.Try)return "Extra point";
            return (game.down==1?"1st":game.down==2?"2nd":game.down==3?"3rd":"4th")+" & "+(game.Goal?"Goal":game.Distance.ToString());
        }

        void Scoreboard()
        {
            float y=ui.SafeT+19;
            ui.Box(426,y+6,730,71,Ink.Alpha(.83f),14);
            ui.Box(427,y,728,70,Milk.Alpha(.97f),13);
            for(int i=0;i<2;i++)
            {
                int id=game.settings.ClubId(i);
                float x=431+i*461;
                ui.Box(x,y+3,260,64,ui.secondary[id],12);
                ui.Box(x+1,y+61,260,6,ui.primary[id],2);
                float side=i==0?1:-1;
                float left=i==0?x+5:x+191;
                ui.Badge(id,left,y-7,81);
                ui.Text(game.teams[i].code,i==0?x+91:x+172,y+19,31,Milk,0,i==0?0:1);
                ui.Text(game.stats[i].score.ToString(),i==0?x+237:x+29,y+12,42,Gold,0,i==0?1:0,74);
                if(game.attack==i)
                    ui.Triangle(new Vector2(x+131,y+60),new Vector2(x+155,y+60),new Vector2(x+143,y+74),Gold);
            }
            ui.Box(688,y+3,204,64,Ink,13);
            string period=practice?"Lab":game.Overtime?"OT":"Q"+game.quarter;
            ui.Text(period,714,y+23,24,Gold,1);
            ui.Text(practice?"Free":game.Overtime?"Next":Clock(game.Clock),813,y+16,35,game.Clock<=10&&!practice?Gold:Milk,0,.5f,114);
            ui.Box(672,y+69,242,42,Gold,10);
            ui.Text(Down(),800,y+78,22,Ink,0,.5f,218);
            if(game.phase==Phase.Set && !practice)
            {
                ui.Box(932,y+74,63,37,game.Remaining<2?Red:Ink,8);
                ui.Text(CeilToInt(game.Remaining).ToString("00"),967,y+81,22,Milk,0,.5f);
            }
            if(game.phase==Phase.Huddle || game.phase==Phase.Try)return;
            if(input.Count==0)
            {
                ui.Box(ui.SafeL+28,y+6,321,52,Ink,8);
                ui.Text("CPU    /    Press 1 to join",ui.SafeL+54,y+20,23,Gold,1,0,272);
            }
            else if(tourMode)
            {
                ui.Text(Career.Tour[stop].name,ui.SafeL+38,y+7,24,Gold,0,0,353);
                ui.Text(Career.Tour[stop].objective,ui.SafeL+40,y+44,17,Milk,1,0,356);
            }
            else if(practice)
            {
                ui.Text("Practice",ui.SafeL+38,y+10,28,Gold);
                ui.Text("No play clock",ui.SafeL+39,y+52,18,Milk,1);
            }
        }

        void Huddle()
        {
            ui.Overlay(Ink.Alpha(.74f));
            int first=game.Captain(0),second=game.Captain(1);
            bool both=first>=0 && second>=0;
            if(first<0 && second<0)
            {
                ui.Shadow("CPU play call",800,392,75,Gold);
                ui.Text("Press 1, 2 or controller Menu to jump in",800,525,24,Milk,2,.5f);
                return;
            }
            string clock=practice?"Free play":CeilToInt(game.Remaining)+" sec";
            ui.Box(ui.SafeL+38,ui.SafeT+26,271,59,Navy,11);
            ui.Text(clock,ui.SafeL+178,ui.SafeT+41,28,game.Remaining<3&&!practice?Gold:Milk,0,.5f);
            if(game.PeriodChange)
                ui.Text(game.Overtime?"Next score wins":game.quarter==game.settings.Quarters/2+1?"Second half":"New quarter",
                    1336,ui.SafeT+43,22,Gold,0,.5f,258);
            if(both)
            {
                Calls(0,46,733,true);
                Calls(1,817,733,true);
            }
            else Calls(first>=0?0:1,117,1351,false);
            ui.Text(input.touchMode?"Tap a play to lock it in":both?
                "Each side chooses    /    WASD + Space      •      Arrows + K      •      D-pad + A":
                "Move to highlight   /   Select to lock in   /   Press 1, 2 or Menu to join",
                800,846,19,Pale,1,.5f,1469,.024f);
        }

        void Calls(int team,float x,float w,bool split)
        {
            bool offense=team==game.attack;
            var list=offense?Book.Attack:Book.Guard;
            int captain=game.Captain(team);
            var device=input.slots[captain];
            int count=game.Choices(team);
            bool locked=game.call[team]>=0;
            int cols=split?2:(count==8?4:3);
            int rows=(count+cols-1)/cols;
            float height=(split?480:437)/rows-13;
            float width=w/cols-16;
            Color seat=seatColors[captain];
            ui.Box(x+9,164,81,44,seat,10);
            ui.Text("P"+(captain+1),x+54,172,27,Ink,0,.5f);
            ui.Text(offense?"Offense":"Defense",x+116,159,48,Milk);
            ui.Text(device.Label,x+w-13,177,22,seat,1,1,246);
            if (locked)
            {
                ui.Box(x+8,250,w-16,451,Navy.Alpha(.83f),14);
                ui.Symbol(Icon.Check,x+w*.5f-50,342,100,Mint);
                ui.Text("Locked in",x+w*.5f,471,45,Milk,0,.5f);
                return;
            }
            int dx=device.dx,dy=device.dy;
            bool accept=device.accept;
            if(!split && (input.current==input.Key || input.current.kind==DeviceKind.Arrows) && !device.IsPad)
                {dx=input.dx;dy=input.dy;accept=input.accept;}
            int selected=selection[team];
            if (dx!=0 || dy!=0)
            {
                int r=selected/cols,c=selected%cols;
                int next=((r+dy+rows)%rows)*cols+(c+dx+cols)%cols;
                selected=next%count;audio.Tap();
            }
            string hint=list[selected].hint;
            if (selected==Book.Kick)
                hint=game.KickDistance+" yd field goal   /   "+(game.CanCall(team,selected)?"Snap in the gold zone.":"Out of range. Maximum 66 yards.");
            if(!split)ui.Text(hint,x+12,230,20,Milk,2,0,w-26);
            float top=split?242:293;
            for(int i=0;i<count;i++)
            {
                float tx=x+i%cols*(width+16);
                float ty=top+i/cols*(height+13);
                bool tapped=ui.Tap(tx,ty,width+7,height);
                if(tapped || (ui.hover && input.moveMouse && ui.Over(tx,ty,width,height))) selected=i;
                bool on=i==selected;
                bool enabled=game.CanCall(team,i);
                Color edge=enabled?on?Gold:Slate:Slate.Alpha(.63f);
                ui.Box(tx,ty,width,height,edge,14);
                ui.Box(tx+3,ty+3,width-6,height-7,on?Swatch.RGB("172F56"):Navy,14);
                if(on)ui.Box(tx+5,ty+height-10,width-7,9,Gold,2);
                float sz=split?22:26;
                float cx=tx+width*.5f+7;
                if(split)
                {
                    ui.Text(list[i].name,tx+28,ty+height*.5f-sz*.5f,sz,enabled?on?Gold:Milk:Pale,0,0,width*.52f);
                    Diagram(list[i],i,offense,tx+width*.6f,ty+10,width*.36f,height-25,enabled);
                }
                else
                {
                    ui.Box(tx+11,ty+3,width-6,46,on?Gold:Slate,4);
                    ui.Text(list[i].name,cx,ty+13,sz,enabled?on?Ink:Milk:Pale,0,.5f,width-28);
                    Diagram(list[i],i,offense,tx+29,ty+62,width-52,height-84,enabled);
                }
                if(tapped)accept=true;
            }
            selection[team]=selected;
            if(split)ui.Text(hint,x+10,740,17,Pale,2,0,w-12);
            else
            {
                string summary=offense ? "Yellow  /  Middle      •      Blue  /  Left      •      Coral  /  Right" :
                    "Track receivers, protect the first-down line or pressure the quarterback";
                ui.Text(summary,800,757,21,Gold,1,.5f,1310);
            }
            if(accept)
            {
                if(!game.CanCall(team,selected))Announce("Outside field goal range",captain);
                else game.Select(team,selected);
            }
        }

        void Diagram(Play play,int id,bool offense,float x,float y,float w,float h,bool enabled)
        {
            if(!enabled) {ui.Text("Out of range",x+w*.5f,y+h*.4f,21,Pale,1,.5f,w);return;}
            if(offense && id>=Book.Kick)
            {
                if(id==Book.Kick)
                {
                    ui.Box(x+w*.5f-3,y+h*.37f,6,h*.6f,Gold);
                    ui.Box(x+w*.3f,y+h*.42f,w*.4f,5,Gold);
                    for(int i=0;i<2;i++)ui.Box(x+w*(i==0?.3f:.7f),y,5,h*.47f,Gold);
                }
                else
                {
                    Vector2 p=new Vector2(x,y+h);
                    for(int i=1;i<=12;i++)
                    {
                        float u=i/12f;
                        Vector2 n=new Vector2(x+w*u,y+h*(1-3.6f*u*(1-u)));
                        ui.Line(p,n,4,Gold);p=n;
                    }
                    ui.Bolt(x+w*.68f,y+h*.33f,w*.28f);
                }
                return;
            }
            Vector2 Pos(V p) => new Vector2(x+w*(.5f+p.x/37),y+h*Clamp01(1-(p.y+7)/(offense?45:31)));
            float line=Pos(default).y;
            ui.Box(x,line,w,1.7f,Slate);
            float size=Clamp(w*.019f,2.8f,6);
            for(int k=4;k<7;k++)
            {
                Vector2 p=Pos(offense?Book.Attacker(k,id):Book.Defender(k,id));
                ui.Circle(p.x,p.y,size,Milk,10);
            }
            for(int k=1;k<=3;k++)
            {
                if(play.run && k!=1 && w<150)continue;
                int r=(!offense && k==1)?0:k;
                Vector2 p=Pos(offense?Book.Attacker(k,id):Book.Defender(r,id));
                Color ink=k==1?Gold:k==2?Cyan:Swatch.RGB("FF6649");
                ui.Circle(p.x,p.y,size*1.24f,ink,12);
                V[] route=play.routes[k];
                for(int j=0;j<route.Length;j++)
                {
                    Vector2 q=Pos(route[j]);
                    Vector2 d=(q-p).normalized;
                    if (d.sqrMagnitude<.01f) d=Vector2.up;
                    ui.Line(p,q,size*(play.run && k==1 ? 1.22f:.74f),ink);
                    if(j==route.Length-1)
                    {
                        Vector2 s=Vector2.Perpendicular(d)*size*1.39f;
                        ui.Triangle(q+d*size*1.6f,q-d*size+s,q-d*size-s,ink);
                    }
                    p=q;
                }
            }
        }

        void Conversion()
        {
            ui.Overlay(Ink.Alpha(.83f));
            int seat=game.Captain(game.TryTeam);
            ui.Badge(game.settings.ClubId(game.TryTeam),706,166,188);
            ui.Shadow("Extra point",800,361,69,Milk);
            if(seat<0){ ui.Text("CPU choosing...",800,513,31,Pale,1,.5f);return; }
            var d=input.slots[seat];
            if (d.dx!=0 || d.dy!=0)row=1-row;
            row=Clamp(row,0,1);
            ui.Text("P"+(seat+1)+"  /  "+game.teams[game.TryTeam].name+"  •  "+CeilToInt(game.Remaining)+" sec",800,485,24,seatColors[seat],1,.5f);
            bool one=Button("Kick  +1",262,566,508,79,row==0);
            bool two=Button("Go for  +2",816,566,508,79,row==1);
            ui.Text("One guaranteed point",520,686,20,Milk,2,.5f);
            ui.Text("Score from the five-yard line",1070,686,20,Milk,2,.5f);
            if(one || two || d.accept)
            {
                game.TryFor(two || (!one && row==1)?2:1);
                row=0;input.Flush();
            }
        }
    }
}
