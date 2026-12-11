using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wildhaven.Editor
{
    public static class WildhavenBuild
    {
        public const string ScenePath="Assets/Wildhaven/Scenes/PineValley.unity";
        [MenuItem("Wildhaven/1. Configure project")]
        public static void Configure()
        {
            ConfigureRendering();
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
            SurvivorKitBuilder.Build();
            AssetDatabase.SaveAssets();
        }
        const string RenderingFolder="Assets/Wildhaven/Rendering";
        const string PipelinePath=RenderingFolder+"/WildhavenPipeline.asset",RendererPath=RenderingFolder+"/WildhavenRenderer.asset";
        const string PostProcessDataPath="Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        // The game renders with URP in linear colour. The pipeline assets are created here, in
        // code, so the project can be set up from the command line without opening the editor.
        static void ConfigureRendering()
        {
            PlayerSettings.colorSpace=ColorSpace.Linear;
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if(pipeline==null)
            {
                Directory.CreateDirectory(RenderingFolder);
                var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                AssetDatabase.CreateAsset(renderer,RendererPath);
                pipeline=UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline,PipelinePath);
            }

            var settings=new SerializedObject(pipeline);
            Set(settings,"m_SupportsHDR",true);
            Set(settings,"m_MSAA",4);
            Set(settings,"m_MainLightShadowmapResolution",2048);
            Set(settings,"m_ShadowDistance",130f);
            Set(settings,"m_ShadowCascadeCount",4);
            Set(settings,"m_SoftShadowsSupported",true);
            // Campfires are the only extra lights; a few per object is plenty.
            Set(settings,"m_AdditionalLightsRenderingMode",1);
            Set(settings,"m_AdditionalLightsPerObjectLimit",4);
            Set(settings,"m_AdditionalLightShadowsSupported",false);
            Set(settings,"m_UseSRPBatcher",true);
            // The sea reads the picture and the depth of what lies behind it.
            Set(settings,"m_RequireDepthTexture",true);
            Set(settings,"m_RequireOpaqueTexture",true);
            Set(settings,"m_OpaqueDownsampling",0);
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            // The depth copy must exist before transparent things are drawn, or the sea has nothing to read.
            var rendererData=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if(rendererData!=null)
            {
                var rendererSettings=new SerializedObject(rendererData);
                Set(rendererSettings,"m_CopyDepthMode",(int)CopyDepthMode.AfterOpaques);
                rendererSettings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rendererData);
            }

            GraphicsSettings.defaultRenderPipeline=pipeline;
            // No quality level overrides the pipeline, so every level uses the one above.
            int current=QualitySettings.GetQualityLevel();
            for(int level=0;level<QualitySettings.names.Length;level++)
            {
                QualitySettings.SetQualityLevel(level,false);
                QualitySettings.renderPipeline=null;
            }
            QualitySettings.SetQualityLevel(current,false);
        }

        static void Set(SerializedObject target,string name,bool value)
        {
            var property=Find(target,name);
            if(property!=null)property.boolValue=value;
        }

        static void Set(SerializedObject target,string name,int value)
        {
            var property=Find(target,name);
            if(property!=null)property.intValue=value;
        }

        static void Set(SerializedObject target,string name,float value)
        {
            var property=Find(target,name);
            if(property!=null)property.floatValue=value;
        }

        static SerializedProperty Find(SerializedObject target,string name)
        {
            var property=target.FindProperty(name);
            if(property==null)Debug.LogWarning("Wildhaven: render pipeline setting not found: "+name);
            return property;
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
            var rules=new SurvivalRules(new SaveData());
            foreach(var item in ItemCatalog.All)rules.Bag.Add(item.Item,item.MaxCarry);
            float x=IslandShape.CampX,z=IslandShape.CampZ,ground=IslandShape.CampHeight;
            // Two walls on the level camp plot, a roof looked up at from between them, and a fire.
            Place(rules,PieceKind.Wall,new BuildAim{X=x,Y=ground,Z=z,DirectionY=-1,BuilderX=x,BuilderZ=z});
            Place(rules,PieceKind.Wall,new BuildAim{X=x,Y=ground,Z=z+3,DirectionY=-1,BuilderX=x,BuilderZ=z});
            Place(rules,PieceKind.Roof,new BuildAim{X=x,Y=ground+PieceCatalog.WallHeight,Z=z+.8f,DirectionY=1,BuilderX=x,BuilderZ=z});
            Place(rules,PieceKind.Campfire,new BuildAim{X=x+3,Y=ground,Z=z-3,DirectionY=-1,BuilderX=x,BuilderZ=z});
            if(BuildRules.Resolve(PieceKind.Roof,new BuildAim{X=x+9,Y=ground,Z=z,DirectionY=-1,BuilderX=x+9,BuilderZ=z},rules.Structures).Allowed)
                throw new InvalidOperationException("A roof was accepted on bare ground");
            for(int i=0;i<600;i++)rules.Tick(.25f,false,true,true);
            if(!rules.Won)throw new InvalidOperationException("Survival objective failed");
            Debug.Log("Wildhaven gameplay checks passed. Run Play Mode and device checks before shipping.");
        }
        static void Place(SurvivalRules rules,PieceKind kind,BuildAim aim)
        {
            if(rules.TryPlace(BuildRules.Resolve(kind,aim,rules.Structures))==null)throw new InvalidOperationException("Could not build: "+kind);
        }
    }
}
