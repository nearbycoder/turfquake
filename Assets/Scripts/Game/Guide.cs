using UnityEngine;
using static UnityEngine.Mathf;
using static Turfquake.Print;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        static readonly string[] Prefs={"Difficulty","Quarter length","Sound effects","Music","Camera","Screen shake","Control hints","Chrome helmets"};
        static readonly string[] CameraNames={"Close","Classic","Wide"};
        static readonly string[] PrefHelp={
            "Changes bot reaction time, speed and coverage. Applies next game.",
            "Four quarters per game. The career tour has its own clock.",
            "Crowd, whistles, contact and menu sounds.",
            "Turn the arcade soundtrack up or down.",
            "Pull back for a wider view or move in closer to the ball.",
            "Toggle camera impact when a big hit lands.",
            "Show action reminders during live play.",
            "Earn eight medals in Career to unlock chrome for your home club."
        };
        void Options()
        {
            Backdrop(.89f);
            if(Header("Options",config.mute?"Sound off":"Game settings")){ Go(backTo,backTo==Page.Title?4:3);return;}
            MoveRow(Prefs.Length,input.dy);
            for(int i=0;i<Prefs.Length;i++)
            {
                float y=147+77*i;
                Hover(i,118,y,1349,67);
                bool hot=row==i;
                ui.Box(119,y,1352,66,hot?Gold:Navy,12);
                ui.Text(Prefs[i],165,y+17,30,hot?Ink:Milk);
                string value;
                switch(i)
                {
                    case 0:value=Preferences.Levels[config.level];break;
                    case 1:value=Preferences.Seconds[config.length]+" seconds";break;
                    case 2:value=config.sound*20+"%";break;
                    case 3:value=config.music*20+"%";break;
                    case 4:value=CameraNames[config.camera];break;
                    case 5:value=config.shake?"On":"Off";break;
                    case 6:value=config.hints?"On":"Off";break;
                    default:value=career.Chrome?(config.chrome?"On":"Off"):"Locked";break;
                }
                Color color=hot?Ink:Gold;
                ui.Text(value,1164,y+20,26,color,1,.5f,348,.024f);
                ui.Symbol(Icon.Prev,919,y+14,42,color);
                ui.Symbol(Icon.Next,1374,y+14,42,color);
                int adjust=hot?input.dx:0;
                if(ui.Tap(116,y,1350,67))adjust=ui.pointer.x<1150?-1:1;
                if(hot && input.accept)adjust=1;
                if(adjust!=0)
                {
                    row=i;
                    switch(i)
                    {
                        case 0:config.level=(config.level+3+adjust)%3;break;
                        case 1:config.length=(config.length+4+adjust)%4;break;
                        case 2:config.sound=(config.sound+6+adjust)%6;config.mute=false;break;
                        case 3:config.music=(config.music+6+adjust)%6;config.mute=false;break;
                        case 4:config.camera=(config.camera+3+adjust)%3;break;
                        case 5:config.shake=!config.shake;break;
                        case 6:config.hints=!config.hints;break;
                        case 7:if(career.Chrome)config.chrome=!config.chrome;break;
                    }
                    audio.Tap();
                }
            }
            ui.Text(PrefHelp[row],130,807,20,Pale,2,0,1000);
            if(Button("Done",1190,786,274,63,true,Icon.Check,26)) Go(backTo,backTo==Page.Title?4:3);
        }

        static readonly string[] Guides={"Keyboard & mouse","Xbox controller","Touch","Rules"};
        static readonly string[] Moves={"Move","Snap / run","Throw left  /  middle  /  right","Turbo / overdrive","Spin / jump for a catch","Truck / dive tackle","Switch defender","Join / drop out","Pause"};
        static readonly string[][] Layouts={
            new[]{"W A S D","Space or left click","Q   /   Space   /   E","Hold Shift","F or right click","Space or left click","C or E","1","Esc or P"},
            new[]{"Arrow keys","K","J   /   K   /   L","Hold O","I","K","U or L","2","Esc or P"},
            new[]{"Left stick or D-pad","A","X   /   A   /   B","Hold RT","Y","A","LB or B","Menu / View","Menu"},
            new[]{"Drag left stick","Snap","L   /   M   /   R","Hold Turbo","Spin or Jump","Hit","Swap","Pause > Players","Pause icon"}
        };
        static readonly string[] Tips={
            "Click a receiver to throw. Hold the left mouse button on open turf to steer.",
            "To play with friends, press Menu to join. Use View to leave at any time.",
            "Tap a receiver above the field or use the pass buttons. Hold Turbo with no direction to sprint or chase.",
            "Start Practice for unlimited time with the playbook and a live defense."
        };
        static readonly string[] RulesTitle={"Move the chains","Pick your shot","Hold the line","Finish the job","Aftershock","Overdrive"};
        static readonly string[] RulesBody={
            "Gain 20 yards in four downs. Come up short and the other team takes over.",
            "Snap, then throw while behind the blue line. Follow the colored routes. Run plays hand off automatically.",
            "Run into the ball carrier to tackle. Dive for extra reach or jump in front of a pass to pick it off.",
            "A touchdown earns six. Take one safe point or try for two from the five. A timed field goal earns three.",
            "You have three seconds after the whistle to hit anyone on the other team. Extra hits build team charge.",
            "Fill the team meter and hold turbo for a speed and power burst. Escape tackles with a well-timed spin."
        };
        void Guide()
        {
            Backdrop(.917f);
            if (Header("How to play","Field manual")) {Go(backTo,backTo==Page.Title?3:2);return;}
            int d=input.dx+(input.tabR?1:input.tabL?-1:0);
            if(d!=0){tab=(tab+4+d)%4;audio.Tap();}
            for(int i=0;i<4;i++)
            {
                if(Button(Guides[i],89+357*i,130,342,60,i==tab,i==0?Icon.Keys:i==1?Icon.Pad:i==2?Icon.Phone:Icon.Book,23))
                    {tab=i;audio.Tap();}
            }
            if(tab==3)
            {
                for(int i=0;i<6;i++)
                {
                    float x=88+i%2*719,y=232+i/2*175;
                    ui.Box(x,y,690,151,Navy,13);
                    ui.Text("0"+(i+1),x+28,y+23,30,Red);
                    ui.Text(RulesTitle[i],x+85,y+21,32,Gold);
                    Paragraph(RulesBody[i],x+30,y+79,634,18,30,Milk);
                }
            }
            else
            {
                bool dual=tab==0;
                ui.Text("Action",131,225,20,Pale,1);
                ui.Text(dual?"WASD player":tab==1?"Xbox layout":"Touch input",dual?825:1118,225,20,Pale,1,.5f);
                if(dual)ui.Text("Arrow player",1276,225,20,Pale,1,.5f);
                for(int i=0;i<Moves.Length;i++)
                {
                    float y=262+i*54;
                    ui.Box(94,y,1400,51,i%2==0 ? Navy:Slate.Alpha(.48f),7);
                    ui.Text(Moves[i],133,y+13,24,Milk,1,0,496);
                    string desc=Layouts[dual?0:tab+1][i];
                    ui.Text(desc,dual?825:1118,y+13,24,Gold,0,.5f,dual?420:628);
                    if(dual)ui.Text(Layouts[1][i],1276,y+13,24,Cyan,0,.5f,372);
                }
            }
            Paragraph(Tips[tab],96,795,1060,19,31,Pale);
            if(Button("Got it",1204,780,292,71,true,Icon.Check) || input.accept) Go(backTo,backTo==Page.Title?3:2);
        }
        void Paragraph(string copy,float x,float y,float w,float cap,float gap,Color c)
        {
            int start=0,space=0;
            float width=0;
            for(int i=0;i<copy.Length;i++)
            {
                if(copy[i]==' ')space=i;
                width+=ui.Width(copy[i].ToString(),cap,2);
                if(width>w && space>start)
                {
                    ui.Text(copy.Substring(start,space-start),x,y,cap,c,2);
                    y+=gap;i=space;start=space+1;width=0;
                }
            }
            ui.Text(copy.Substring(start),x,y,cap,c,2);
        }
    }
}
