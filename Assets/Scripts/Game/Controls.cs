using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using PhaseIn = UnityEngine.InputSystem.TouchPhase;
using static UnityEngine.Mathf;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Turfquake
{
    public enum DeviceKind { Keyboard, Arrows, Touch, Xbox }

    public sealed class Device
    {
        public int seat=-1, team, padId=-1;
        public DeviceKind kind;
        public bool available, join, leave, accept, back, pause, change, next, prev;
        public int dx,dy;
        public Command play;
        public bool Active => seat>=0;
        public bool IsPad=>kind==DeviceKind.Xbox;
        public string Label => IsPad ? "Pad "+(padId+1) : kind==DeviceKind.Touch ? "Touch" : kind==DeviceKind.Arrows ? "Arrows" : "WASD";
        public string Main => IsPad ? "A" : kind==DeviceKind.Touch ? "Tap" : kind==DeviceKind.Arrows?"K":"Space";
        public string Left => IsPad?"X":kind==DeviceKind.Touch?"L":kind==DeviceKind.Arrows?"J":"Q";
        public string Right => IsPad?"B":kind==DeviceKind.Touch?"R":kind==DeviceKind.Arrows?"L":"E";
        public string Boost => IsPad?"RT":kind==DeviceKind.Touch?"Go":kind==DeviceKind.Arrows?"O":"Shift";
        public string Skill => IsPad?"Y":kind==DeviceKind.Touch?"Spin":kind==DeviceKind.Arrows?"I":"F";
        public string Swap => IsPad?"LB":kind==DeviceKind.Touch?"Swap":kind==DeviceKind.Arrows?"U":"C";
        public string Pass(int role)=>role==2 ? Left : role==3 ? Right : IsPad||kind==DeviceKind.Arrows?Main:kind==DeviceKind.Touch?"M":"SPC";
        public int buttons, lastHeld;
        public float repeat;
        public Command queued;
        public void Begin()
        {
            dx=dy=0; play=default;
            join=leave=accept=back=pause=next=prev=change=false;
        }
        public void Push()
        {
            queued.move=play.move;
            queued.boost=play.boost;
            queued.main|=play.main;
            queued.left|=play.left;
            queued.right|=play.right;
            queued.skill|=play.skill;
            queued.swap|=play.swap;
        }
    }

    public sealed class Controls
    {
        public const int PadBase=3, MaxPads=8;
        public readonly Device[] inputs=new Device[PadBase+MaxPads];
        public readonly Device[] slots=new Device[4];
        public readonly Command[] frame=new Command[4];
        public Device Key=>inputs[0];
        public Device Mobile=>inputs[2];
        public Device current;
        public bool touchMode, tapped, secondary, moveMouse, menuClick, uiBack, accept,pause,tabL,tabR,enter,focused=true;
        public int dx,dy;
        public float stick;
        public Vector2 finger,stickBase;
        public int stickFinger=-1;
        public bool HasPad
        {
            get {for(int i=PadBase;i<inputs.Length;i++) if(inputs[i].available) return true; return false;}
        }
        public int Count { get {int n=0; foreach(var d in slots) if(d!=null) n++; return n;} }
        public int TeamCount(int team) { int n=0; foreach(var d in slots) if(d!=null && d.team==team)n++;return n; }
        public Device Lead
        {
            get { foreach(var d in slots) if(d!=null)return d;return current; }
        }

        Vector2 oldMouse;
        bool typing;
        readonly int[] hardware=new int[MaxPads];
        readonly float[] state=new float[MaxPads*20];

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void TQ_ReadPads([In,Out] float[] buffer);
        [DllImport("__Internal")] static extern int TQ_Touch();
#endif
        public Controls()
        {
            EnhancedTouchSupport.Enable();
            for(int i=0;i<inputs.Length;i++)
                inputs[i]=new Device { kind=(DeviceKind)Min(i,3), padId=i-PadBase };
            touchMode=Application.isMobilePlatform;
#if UNITY_WEBGL && !UNITY_EDITOR
            touchMode |= TQ_Touch()!=0;
#endif
            current=touchMode?Mobile:Key;
        }

        public void Release() { EnhancedTouchSupport.Disable(); }
        public int FirstFree()
        {
            for(int i=0;i<4;i++) if(slots[i]==null)return i;
            return -1;
        }
        public bool Add(Device d,int team=-1,Match game=null)
        {
            int seat=FirstFree();
            if (d==null || seat<0 || d.Active) return false;
            if (team<0) team=TeamCount(0)>TeamCount(1)?1:0;
            slots[seat]=d;d.seat=seat;d.team=team;d.queued=default;
            game?.Join(seat,team);
            return true;
        }
        public void Drop(Device d,Match game=null)
        {
            if(d==null || !d.Active) return;
            game?.Leave(d.seat);
            slots[d.seat]=null;d.seat=-1;d.queued=default;
        }
        public void Side(Device d,int team,Match game=null)
        {
            if (d==null || !d.Active || d.team==team) return;
            d.team=team;
            d.queued=default;
            game?.Join(d.seat,team);
        }
        public void Bind(Match game)
        {
            for(int i=0;i<4;i++)
            {
                if(slots[i]!=null)
                {
                    game.Join(i,slots[i].team);
                    slots[i].queued=default;
                }
                else game.Leave(i);
            }
        }

        void KeyboardRead()
        {
            var k=Keyboard.current;
            var d=Key; var p=inputs[1];
            d.available=k!=null || Mouse.current!=null;
            p.available=k!=null;
            if (k==null) return;
            static int Pair(bool minus,bool plus)=>minus?-1:plus?1:0;
            d.play=new Command {
                move=new V(Pair(k.aKey.isPressed,k.dKey.isPressed),Pair(k.sKey.isPressed,k.wKey.isPressed)),
                main=k.spaceKey.wasPressedThisFrame,left=k.qKey.wasPressedThisFrame,right=k.eKey.wasPressedThisFrame,
                boost=k.leftShiftKey.isPressed,skill=k.fKey.wasPressedThisFrame,swap=k.cKey.wasPressedThisFrame
            };
            p.play=new Command{
                move=new V(Pair(k.leftArrowKey.isPressed,k.rightArrowKey.isPressed),Pair(k.downArrowKey.isPressed,k.upArrowKey.isPressed)),
                main=k.kKey.wasPressedThisFrame,left=k.jKey.wasPressedThisFrame,right=k.lKey.wasPressedThisFrame,
                boost=k.oKey.isPressed || k.rightShiftKey.isPressed,skill=k.iKey.wasPressedThisFrame,swap=k.uKey.wasPressedThisFrame
            };
            d.dx=Pair(k.aKey.wasPressedThisFrame,k.dKey.wasPressedThisFrame);
            d.dy=Pair(k.wKey.wasPressedThisFrame,k.sKey.wasPressedThisFrame);
            p.dx=Pair(k.leftArrowKey.wasPressedThisFrame,k.rightArrowKey.wasPressedThisFrame);
            p.dy=Pair(k.upArrowKey.wasPressedThisFrame,k.downArrowKey.wasPressedThisFrame);
            d.join=k.digit1Key.wasPressedThisFrame;
            p.join=k.digit2Key.wasPressedThisFrame;
            d.pause=k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame;
            d.back=d.pause || k.backspaceKey.wasPressedThisFrame;
            enter=k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            d.accept=enter || d.play.main;
            p.accept=p.play.main;
            d.next=k.eKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame;
            d.prev=k.qKey.wasPressedThisFrame;
            d.change=k.rKey.wasPressedThisFrame;
        }

        void Pads()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            TQ_ReadPads(state);
#else
            Array.Clear(state,0,state.Length);
            // Native device IDs survive disconnection of a different controller.
            for(int i=0;i<MaxPads;i++)
            {
                bool found=false;
                foreach (Gamepad pad in Gamepad.all) if(pad.deviceId==hardware[i]) found=true;
                if(!found) hardware[i]=0;
            }
            foreach(Gamepad pad in Gamepad.all)
            {
                int i=Array.IndexOf(hardware,pad.deviceId);
                if(i<0)
                {
                    i=Array.IndexOf(hardware,0);
                    if(i<0)continue;
                    hardware[i]=pad.deviceId;
                }
                int o=i*20;
                state[o]=1;
                Vector2 v=pad.leftStick.ReadValue();
                state[o+1]=v.x;state[o+2]=v.y;
                state[o+3]=pad.buttonSouth.ReadValue();state[o+4]=pad.buttonEast.ReadValue();
                state[o+5]=pad.buttonWest.ReadValue();state[o+6]=pad.buttonNorth.ReadValue();
                state[o+7]=pad.leftShoulder.ReadValue();state[o+8]=pad.rightShoulder.ReadValue();
                state[o+9]=pad.leftTrigger.ReadValue();state[o+10]=pad.rightTrigger.ReadValue();
                state[o+11]=pad.selectButton.ReadValue();state[o+12]=pad.startButton.ReadValue();
                state[o+15]=pad.dpad.up.ReadValue();state[o+16]=pad.dpad.down.ReadValue();
                state[o+17]=pad.dpad.left.ReadValue();state[o+18]=pad.dpad.right.ReadValue();
            }
#endif
            for(int i=0;i<MaxPads;i++)
            {
                int off=i*20;
                var d=inputs[PadBase+i];
                d.available=state[off]>.5f;
                if(!d.available)
                {
                    d.buttons=d.lastHeld=0;
                    d.leave=d.Active;
                    continue;
                }
                int pressed=0;
                for (int bit=0;bit<17;bit++) if(state[off+bit+3]>.42f)pressed|=1<<bit;
                int edges=pressed & ~d.buttons; d.buttons=pressed;
                bool Edge(int n)=>(edges & (1<<n))!=0;
                bool Held(int n)=>(pressed & (1<<n))!=0;
                float x=state[off+1], y=state[off+2];
                V move=new V(x,y);
                if(move.Sqr<.035f) move=default;
                int left=Held(14)?-1:Held(15)?1:0,up=Held(12)?1:Held(13)?-1:0;
                if(left!=0 || up!=0) move=new V(left,up);
                int horizontal=move.x<-.56f?-1:move.x>.56f?1:0;
                int vertical=move.y>.56f?-1:move.y<-.56f?1:0;
                int key=vertical*3+horizontal;
                d.repeat-=Time.unscaledDeltaTime;
                if(key!=0 && (d.lastHeld!=key || d.repeat<=0))
                {
                    d.dx=horizontal; d.dy=vertical;
                    d.repeat=d.lastHeld==key?.125f:.36f;
                }
                d.lastHeld=key;
                d.play=new Command {move=move,main=Edge(0),left=Edge(2),right=Edge(1),skill=Edge(3),
                    boost=Held(7)||Held(5),swap=Edge(4)};
                d.join=!d.Active && Edge(9);
                d.leave=d.Active && Edge(8);
                d.accept=Edge(0);d.back=Edge(1);d.pause=d.Active && Edge(9);d.change=Edge(3);
                d.prev=Edge(4);d.next=Edge(5);
            }
        }

        public void Poll(Print ui)
        {
            tapped=secondary=moveMouse=menuClick=uiBack=accept=pause=tabL=tabR=enter=false;
            dx=dy=0;
            foreach(var d in inputs) d.Begin();
            KeyboardRead();Pads();
            foreach(var d in inputs)
            {
                if(!d.available) continue;
                if(d.dx!=0) dx=d.dx;
                if(d.dy!=0) dy=d.dy;
                if(d.accept || d.dx!=0 || d.dy!=0 || d.join || d.pause || d.change || d.back || d.prev || d.next)
                {
                    current=(d.kind==DeviceKind.Arrows && !d.Active && !d.join)?Key:d;
                    if(d!=Mobile) touchMode=false;
                    typing=true;
                }
                accept|=d.accept;pause|=d.pause;uiBack|=d.back;tabL|=d.prev;tabR|=d.next;
            }
            Mouse mouse=Mouse.current;
            if(mouse!=null)
            {
                Vector2 point=mouse.position.ReadValue();
                moveMouse=(oldMouse-point).sqrMagnitude>.49f;
                oldMouse=point;
                menuClick=mouse.leftButton.wasPressedThisFrame;
                secondary=mouse.rightButton.wasPressedThisFrame;
                if (menuClick || moveMouse || secondary)
                {
                    typing=false;
                    if(menuClick || secondary) { current=Key;touchMode=false; }
                }
                ui.pointer=ui.Local(point);
                ui.hover=!typing && !touchMode;
                ui.pressed=menuClick;
            }
            Mobile.available=touchMode || Touchscreen.current!=null;
            foreach(var touch in Touch.activeTouches)
            {
                if(touch.phase!=PhaseIn.Began) continue;
                Mobile.available=touchMode=tapped=true;
                current=Mobile;typing=false;
                ui.pressed=true;ui.hover=false;
                ui.pointer=ui.Local(touch.screenPosition);
            }
        }
        public void Commit()
        {
            foreach(var d in slots) if(d!=null) d.Push();
        }
        public Command[] Consume()
        {
            for(int i=0;i<4;i++)
            {
                var d=slots[i];
                frame[i]=d?.queued??default;
                if(d!=null) d.queued.ClearEdges();
            }
            return frame;
        }
        public void Flush()
        {
            foreach(var d in inputs) { d.queued=default;d.play=default; }
            stick=0;stickFinger=-1;
        }
    }
}
