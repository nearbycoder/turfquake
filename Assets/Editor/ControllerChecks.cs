using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;
using UnityEditor.SceneManagement;

namespace Turfquake.Editor
{
    // Native Input System integration. The browser has its own gamepad bridge
    // and uses Tests/web.mjs to cover the equivalent hot-plug path.
    public static class ControllerChecks
    {
        static void Check(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException("Controller check failed at "+label);
        }
        public static void Run()
        {
            if(!Application.isBatchMode)throw new InvalidOperationException("Run in a separate Unity batch process.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cam=new GameObject("Test camera").AddComponent<Camera>();
            cam.targetTexture=new RenderTexture(1280,720,24);
            cam.aspect=16f/9f;
            var pads=new Gamepad[4];
            var app=new Arcade(cam,true);
            void Tick()
            {
                InputSystem.Update();
                app.Tick(Match.Dt);
            }
            void State(int i,GamepadState state)
            {
                InputSystem.QueueStateEvent(pads[i],state);
                Tick();
            }
            void Press(int i,GamepadButton button)
            {
                State(i,new GamepadState().WithButton(button));
                State(i,default);
            }
            try
            {
                for(int i=0;i<4;i++)pads[i]=InputSystem.AddDevice<XInputController>();
                Tick();
                for(int i=0;i<4;i++)
                {
                    Press(i,GamepadButton.Start);
                    Check(app.input.Count==i+1 && app.input.slots[i].IsPad,"four Menu buttons");
                }
                Press(0,GamepadButton.A);
                Check(app.page==Page.Matchup,"title");
                var home=app.home;
                Press(0,GamepadButton.DpadRight);
                Check(home!=app.home,"team select");
                Press(0,GamepadButton.DpadLeft);
                Press(0,GamepadButton.A);
                Check(app.page==Page.Play && app.game.phase==Phase.Huddle,"kickoff");
                var match=app.game;
                Press(0,GamepadButton.A);
                Press(1,GamepadButton.A);
                Check(match.phase==Phase.Set,"both captains");
                var before=match.seats[1].pawn;
                Press(1,GamepadButton.LeftShoulder);
                Check(before!=match.seats[1].pawn,"switch defender");
                for(int i=0;i<10;i++)Tick();
                Press(0,GamepadButton.A);
                Check(match.phase==Phase.Live,"snap");
                State(0,new GamepadState{leftStick=Vector2.left,rightTrigger=1});
                Check(match.Runner.boosting && match.Runner.velocity.x<0,"stick and right trigger");
                Press(0,GamepadButton.X);
                Check(match.InAir && match.Target==2,"left throw");
                var remaining=app.input.slots[2];
                InputSystem.RemoveDevice(pads[1]);
                Tick();
                Check(app.input.Count==3 && !match.seats[1].Joined && app.input.slots[2]==remaining,"unplug");
                Press(2,GamepadButton.Select);
                Check(app.input.Count==2 && !match.seats[2].Joined,"View drops the original seat");
                pads[1]=InputSystem.AddDevice<XInputController>();
                Press(1,GamepadButton.Start);
                Check(match.seats[1].Joined && app.input.Count==3,"replace disconnected controller");
                Press(3,GamepadButton.Start);
                Check(app.page==Page.Pause,"Menu on a joined controller");
                Press(3,GamepadButton.B);
                Check(app.page==Page.Play,"resume");
                foreach(int i in new[]{0,1,3})Press(i,GamepadButton.Select);
                Check(app.input.Count==0,"all CPU");
                for(int i=0;i<1500 && match.playCount<2;i++)Tick();
                Check(match.playCount==2,"CPU next play");
                Press(2,GamepadButton.Start);
                Check(app.input.Count==1 && match.seats[0].Joined,"rejoin live play");
                Debug.Log("TURFQUAKE XINPUT PASSED");
            }
            finally
            {
                foreach(var pad in pads)if(pad!=null && pad.added)InputSystem.RemoveDevice(pad);
                app.input.Release();
            }
        }
    }
}
