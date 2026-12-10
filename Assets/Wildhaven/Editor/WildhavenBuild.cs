using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven.Editor
{
    public static class WildhavenBuild
    {
        public const string ScenePath="Assets/Wildhaven/Scenes/PineValley.unity";
        [MenuItem("Wildhaven/1. Configure project")]
        public static void Configure()
        {
            // This kit targets Unity 6.0 LTS's supported Built-in renderer.
            GraphicsSettings.defaultRenderPipeline=null;QualitySettings.renderPipeline=null;
            PlayerSettings.companyName="Wildhaven";PlayerSettings.productName="Wildhaven";
            PlayerSettings.bundleVersion="0.1.0";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.wildhaven.survival");
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.resizableWindow=true;PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var settings=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if(settings.Length>0)
            {
                var serialized=new SerializedObject(settings[0]);var input=serialized.FindProperty("activeInputHandler");
                if(input!=null){input.intValue=0;serialized.ApplyModifiedPropertiesWithoutUndo();}
            }
            EnsureScene();EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Wildhaven/2. Open game scene")]
        public static void OpenScene()
        {
            EnsureScene();
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);
        }
        static void EnsureScene()
        {
            if(File.Exists(ScenePath))return;
            Directory.CreateDirectory("Assets/Wildhaven/Scenes");
            var previous=SceneManagerSetup();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("Wildhaven Game");root.AddComponent<GameSession>();
            EditorSceneManager.SaveScene(scene,ScenePath);
            if(previous.Length>0)EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        static SceneSetup[] SceneManagerSetup()=>EditorSceneManager.GetSceneManagerSetup();
        [MenuItem("Wildhaven/Build Windows EXE")]
        public static void Windows()
        {
            Configure();EnsureModule(BuildTarget.StandaloneWindows64);
            string directory="Builds/Windows";Directory.CreateDirectory(directory);
            Build(BuildTarget.StandaloneWindows64,directory+"/Wildhaven.exe");
        }
        [MenuItem("Wildhaven/Build Android APK")]
        public static void Android()
        {
            Configure();EnsureModule(BuildTarget.Android);EditorUserBuildSettings.buildAppBundle=false;
            Directory.CreateDirectory("Builds/Android");Build(BuildTarget.Android,"Builds/Android/Wildhaven.apk");
        }
        [MenuItem("Wildhaven/Build Android AAB (store signing required)")]
        public static void AndroidBundle()
        {
            Configure();EnsureModule(BuildTarget.Android);
            if(!PlayerSettings.Android.useCustomKeystore)throw new InvalidOperationException("Configure your release keystore in Player Settings before building a store bundle.");
            EditorUserBuildSettings.buildAppBundle=true;Directory.CreateDirectory("Builds/Android");Build(BuildTarget.Android,"Builds/Android/Wildhaven.aab");
        }
        static void EnsureModule(BuildTarget target)
        {
            if(!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))throw new InvalidOperationException("Install the "+target+" build support module in Unity Hub.");
        }
        static void Build(BuildTarget target,string output)
        {
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=output,target=target,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Build failed: "+report.summary.result+". Inspect the Unity Console/build log.");
            Debug.Log("Wildhaven build created: "+Path.GetFullPath(output));
        }
        [MenuItem("Wildhaven/Run gameplay checks")]
        public static void CheckRules()
        {
            var rules=new SurvivalRules(new SaveData{wood=30,stone=10});
            for(int i=0;i<6;i++)if(!rules.TryBuild(rules.RequiredPiece))throw new InvalidOperationException("Shelter construction failed at "+i);
            if(rules.TryBuild(Tool.Roof))throw new InvalidOperationException("Completed shelter accepted an extra piece");
            if(!rules.TryFire(4,2))throw new InvalidOperationException("Campfire creation failed");
            for(int i=0;i<600;i++)rules.Tick(.25f,false,true,true);
            if(!rules.Won)throw new InvalidOperationException("Survival objective failed");
            Debug.Log("Wildhaven gameplay checks passed. Run Play Mode and device checks before shipping.");
        }
    }
}
