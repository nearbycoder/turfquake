using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Turfquake.Editor
{
    // Uses the actual rig, jersey numbers and helmet decals from each club.
    public static class Portraits
    {
        public static void Render()
        {
            string dir=Environment.GetEnvironmentVariable("TQ_PHOTOS") ?? "Builds/Photos";
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cam=new GameObject("Portrait camera").AddComponent<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=Color.clear;
            cam.targetTexture=new RenderTexture(1152,1152,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            cam.aspect=1;
            cam.fieldOfView=36;
            cam.allowHDR=false;
            var kit=new Kit();
            var lineup=new Match(new MatchSettings());
            int[] roles={1,0,2,3,4,5,3,6};
            var node=new GameObject("Squad").transform;
            var a=new AthleteView(kit,node,lineup.roster[1]);
            for(int i=0;i<Club.All.Length;i++)
            {
                var p=lineup.roster[roles[i]];
                p.pos=default;
                p.facing=new V(-.49f,-1);
                a.Attach(p);
                a.Dress(i,false,false,false);
                a.Pose(lineup,1,1f/60,true);
                var b=a.bone;
                float bank=(i%4)*4;
                b[0].localPosition=new Vector3(0,1.18f,0);
                b[0].localRotation=Quaternion.Euler(0,0,0);
                b[1].localRotation=Quaternion.Euler(11,bank-9,-4);
                b[2].localRotation=Quaternion.Euler(-6,-14+bank,4);
                for(int side=0;side<2;side++)
                {
                    int sign=side==0?-1:1;
                    b[3+side].localRotation=Quaternion.Euler(20+sign*7,0,sign*(21+bank*.38f));
                    b[5+side].localRotation=Quaternion.Euler(-49-sign*14,sign*12,-sign*34);
                    b[9+side].localRotation=Quaternion.Euler(-17+sign*14,sign*6,sign*11);
                }
                cam.transform.position=new Vector3(-.1f,1.42f,-3.95f)*a.scale;
                cam.transform.LookAt(new Vector3(-.06f,1.62f,0)*a.scale);
                cam.Render();
                RenderTexture.active=cam.targetTexture;
                var tex=new Texture2D(1152,1152,TextureFormat.RGBA32,false);
                tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir,"athlete-"+i+".png"),tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                RenderTexture.active=null;
            }
            Debug.Log("Saved club portraits in "+dir);
        }
    }
}
