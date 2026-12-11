using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Wildhaven.Editor
{
    /// <summary>
    /// Writes Resources/SurvivorKit.asset: which imported body, hair, pictures and animations the
    /// survivor is made of. Run as part of "Configure project", so the kit is always rebuilt from
    /// the files in Assets/ThirdParty and never edited by hand.
    /// </summary>
    public static class SurvivorKitBuilder
    {
        const string KitPath="Assets/Wildhaven/Resources/"+SurvivorKit.ResourceName+".asset";
        const string Characters=CharacterImport.Folder+"UniversalBaseCharacters/";
        const string Textures=Characters+"Textures/";
        static readonly string[] HairPieces={"Hair_SimpleParted.fbx","Hair_Beard.fbx"};

        // The animation library's clip for each motion, in SurvivorMotion order.
        static readonly string[] ClipNames=
        {
            "Idle_Loop","Walk_Loop","Jog_Fwd_Loop","Sprint_Loop","Jump_Start","Jump_Loop","Jump_Land",
            "Sword_Attack","Punch_Cross","Punch_Jab","PickUp_Table","Interact","Fixing_Kneeling",
        };

        [MenuItem("Wildhaven/Rebuild survivor kit")]
        public static void Build()
        {
            if(ClipNames.Length!=Enum.GetValues(typeof(SurvivorMotion)).Length)throw new InvalidOperationException("Every SurvivorMotion needs a clip name.");
            var hair=new List<GameObject>();
            foreach(var piece in HairPieces)hair.Add(Require<GameObject>(Characters+piece));

            var clips=new Dictionary<string,AnimationClip>();
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(CharacterImport.AnimationsPath))
                if(asset is AnimationClip clip&&!clip.name.StartsWith("__preview__"))clips[clip.name]=clip;
            var motions=new AnimationClip[ClipNames.Length];
            for(int i=0;i<ClipNames.Length;i++)
                if(!clips.TryGetValue(ClipNames[i],out motions[i]))throw new InvalidOperationException("Animation not found: "+ClipNames[i]+" in "+CharacterImport.AnimationsPath);

            var kit=AssetDatabase.LoadAssetAtPath<SurvivorKit>(KitPath);
            bool created=kit==null;
            if(created)kit=ScriptableObject.CreateInstance<SurvivorKit>();
            kit.Fill(Require<GameObject>(CharacterImport.BodyPath),hair.ToArray(),
                Require<Texture2D>(Textures+"T_Superhero_Male_Ligh.png"),Require<Texture2D>(Textures+"T_Superhero_Male_Normal.png"),
                Require<Texture2D>(Textures+"T_Superhero_Male_Roughness.png"),Require<Texture2D>(Textures+"T_Eye_Brown.png"),
                Require<Texture2D>(Textures+"T_Hair_1_BaseColor.png"),Require<Texture2D>(Textures+"T_Hair_1_Normal.png"),motions);
            if(created)AssetDatabase.CreateAsset(kit,KitPath);
            else EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();
        }

        static T Require<T>(string path) where T:UnityEngine.Object
        {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(asset==null)throw new InvalidOperationException("Missing "+typeof(T).Name+": "+path);
            return asset;
        }
    }
}
