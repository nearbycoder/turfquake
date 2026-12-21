using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Turfquake.Editor
{
    public static class Ship
    {
        public const string SceneFile="Assets/Scenes/Arcade.unity";
        const string Bundle="io.github.nearbycoder.turfquake";
        public static void Configure()
        {
            if(!File.Exists(SceneFile))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var node=new GameObject("Arcade",typeof(Camera),typeof(AudioListener),typeof(TurfGame));
                node.tag="MainCamera";
                var cam=node.GetComponent<Camera>();
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Print.Ink;
                cam.nearClipPlane=.12f;
                cam.farClipPlane=290;
                EditorSceneManager.SaveScene(scene,SceneFile);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneFile,true)};
            PlayerSettings.companyName="Turfquake";
            PlayerSettings.productName="Turfquake";
            PlayerSettings.bundleVersion="1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,Bundle);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,Bundle);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS,Bundle);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.WebGL,Bundle);
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait=false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;
            PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=810;
            PlayerSettings.defaultWebScreenWidth=1440;PlayerSettings.defaultWebScreenHeight=810;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.runInBackground=false;
            PlayerSettings.SplashScreen.show=false;
            PlayerSettings.SplashScreen.showUnityLogo=false;
            PlayerSettings.SplashScreen.backgroundColor=Print.Ink;
            PlayerSettings.stripEngineCode=true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{
                GraphicsDeviceType.Direct3D11,GraphicsDeviceType.Vulkan,GraphicsDeviceType.Direct3D12
            });
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback=true;
            PlayerSettings.WebGL.dataCaching=true;
            PlayerSettings.WebGL.template="APPLICATION:Minimal";
            PlayerSettings.WebGL.initialMemorySize=128;
            PlayerSettings.WebGL.maximumMemorySize=1024;
            PlayerSettings.WebGL.exceptionSupport=WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode=1;
            PlayerSettings.iOS.buildNumber="1";
            PlayerSettings.iOS.targetOSVersionString="15.0";
            PlayerSettings.iOS.requiresFullScreen=true;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon.png");
            if(icon==null)throw new BuildFailedException("Run npm run art to generate the app icon");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
            AssetDatabase.SaveAssets();
        }
        static string Env(string k)=>Environment.GetEnvironmentVariable(k);
        [MenuItem("Turfquake/Build active target")]
        public static void Run()
        {
            Configure();
            string root=Env("TQ_BUILD_DIR") ?? Path.GetFullPath("Builds");
            string name;
            var target=EditorUserBuildSettings.activeBuildTarget;
            switch(target)
            {
                case BuildTarget.StandaloneOSX: name="macOS/Turfquake.app";break;
                case BuildTarget.StandaloneWindows64: name="Windows/Turfquake.exe";break;
                case BuildTarget.StandaloneLinux64: name="Linux/Turfquake.x86_64";break;
                case BuildTarget.WebGL:
                    name="Web";
                    EditorUserBuildSettings.webGLBuildSubtarget=WebGLTextureSubtarget.Generic;
                    break;
                case BuildTarget.iOS:
                    bool simulator=Env("TQ_IOS_SIMULATOR")=="1";
                    PlayerSettings.iOS.sdkVersion=simulator?iOSSdkVersion.SimulatorSDK:iOSSdkVersion.DeviceSDK;
                    PlayerSettings.iOS.simulatorSdkArchitecture=AppleMobileArchitectureSimulator.ARM64;
                    PlayerSettings.iOS.appleEnableAutomaticSigning=false;
                    name=simulator?"Simulator":"iOS";
                    break;
                case BuildTarget.Android:
                    EditorUserBuildSettings.buildAppBundle=false;
                    EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
                    PlayerSettings.Android.useCustomKeystore=false;
                    name="Android/Turfquake.apk";
                    break;
                default:throw new BuildFailedException("Unsupported platform: "+target);
            }
            string destination=Path.Combine(root,name);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                target=target, scenes=new[]{SceneFile}, locationPathName=destination,
                options=BuildOptions.StrictMode|BuildOptions.CompressWithLz4HC
            });
            var status=report.summary;
            Debug.Log($"Turfquake {target}: {status.result}, {status.totalSize:N0} bytes in {status.totalTime}, {status.totalErrors} errors.");
            if(status.result!=BuildResult.Succeeded)throw new BuildFailedException("Build failed for "+target);
        }
    }
}
