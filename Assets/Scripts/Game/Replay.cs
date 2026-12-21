using UnityEngine;
using UnityEngine.InputSystem;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using static UnityEngine.Mathf;
using static Turfquake.Print;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        readonly ReplayTape replay=new ReplayTape();
        static readonly string[] cameraNames={"Stadium","Sideline","End zone"};
        static readonly string[] speedNames={"1x speed","1/2 speed","1/4 speed"};
        float cursor;
        int lens=1,rate;
        bool scrubbing,rolling;
        Page returnScreen;

        public void WatchPlay()
        {
            if(!replay.Available || (page!=Page.Pause && page!=Page.Results))return;
            returnScreen=page;
            replay.Open(view);
            cursor=Max(0,replay.Length-7);
            rolling=true;
            scrubbing=false;
            Go(Page.Replay);
        }

        void Replay(float dt)
        {
            float y=ui.SafeB-136;
            const float left=169, right=1431;
            Vector2 pos=ui.pointer;
            bool pressed=ui.pressed;
            if(input.touchMode && Touch.activeTouches.Count>0)
            {
                pos=ui.Local(Touch.activeTouches[0].screenPosition);
                pressed=true;
            }
            else if(Mouse.current!=null) pressed|=Mouse.current.leftButton.isPressed;
            if(input.dx!=0)
            {
                cursor=Clamp(cursor+.5f*input.dx,0,replay.Length);
                rolling=false;
            }
            if(!pressed)scrubbing=false;
            if(ui.pressed && Abs(ui.pointer.y-y)<36 && ui.pointer.x>=left-30 && ui.pointer.x<=right+30)
                scrubbing=true;
            if(scrubbing)
            {
                cursor=InverseLerp(left,right,pos.x)*replay.Length;
                rolling=false;
            }
            if(rolling)
            {
                cursor+=dt/(1<<rate);
                if(cursor>=replay.Length){ cursor=replay.Length;rolling=false; }
            }
            replay.Show(view,cursor,lens);
            ui.Gradient(ui.Left,ui.Top,ui.Wide,164,Ink.Alpha(.8f),Ink.Alpha(0),true);
            ui.Gradient(ui.Left,y-103,ui.Wide,ui.Bottom-y+103,Ink.Alpha(0),Ink,true);
            ui.Box(ui.SafeL+30,ui.SafeT+24,330,64,Ink.Alpha(.93f),13);
            ui.Circle(ui.SafeL+68,ui.SafeT+56,11,Red);
            ui.Text("Instant replay",ui.SafeL+93,ui.SafeT+41,29,Milk,0,0,251);
            if(replay.Whistle>=0 && cursor>=replay.Whistle)
                ui.Shadow("Aftershock",800,ui.SafeT+39,33,Gold);
            bool exit=Button("Back",ui.SafeR-224,ui.SafeT+23,182,62,false,Icon.Back,24);
            if(!input.touchMode)
            {
                ui.Box(347,y-75,900,43,Ink.Alpha(.84f),10);
                bool pad=input.current.IsPad;
                ui.Text(pad?"Left / right   Seek     •     Bumpers   Camera     •     Up / down   Speed":
                    "Left / right   Seek     •     Q / E   Camera     •     Up / down   Speed",
                    800,y-63,18,Milk,1,.5f,1333);
            }
            ui.Box(left,y-5,right-left,10,Slate);
            ui.Box(left,y-5,(right-left)*cursor/replay.Length,10,Gold);
            if(replay.Whistle>=0)
            {
                float marker=Lerp(left,right,replay.Whistle/replay.Length);
                ui.Box(marker-3,y-11,6,22,Red);
            }
            float head=Lerp(left,right,cursor/replay.Length);
            ui.Circle(head,y,12,Ink);
            ui.Circle(head,y,9,Gold);
            ui.Text(cursor.ToString("0.0")+" s",101,y-10,20,Gold,1,.5f,104);
            ui.Text(replay.Length.ToString("0.0")+" s",1508,y-10,20,Milk,1,.5f,103);
            float by=y+39;
            if(Button(rolling?"Pause":cursor>=replay.Length?"Restart":"Play",203,by,284,65,true,
                rolling?Icon.Pause:Icon.Play,28) || input.accept)
            {
                if(cursor>=replay.Length)cursor=0;
                rolling=!rolling;audio.Tap();
            }
            if(Button(speedNames[rate],518,by,302,65,false,null,26) || input.dy!=0)
            {
                rate=(rate+(input.dy<0?2:1))%3;audio.Tap();
            }
            if(Button("Camera  /  "+cameraNames[lens],849,by,536,65,false,Icon.Expand,27) || input.tabL || input.tabR)
            {
                lens=(lens+(input.tabL?2:1))%3;audio.Tap();
            }
            if(exit || input.uiBack || input.pause)
            {
                replay.Close(view);
                Go(returnScreen);
            }
        }
    }
}
