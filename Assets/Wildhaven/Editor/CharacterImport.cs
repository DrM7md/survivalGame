using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Wildhaven.Editor
{
    /// <summary>
    /// Import settings for the character pack, applied by code so a fresh checkout imports it the
    /// same way every time (the pack's own setup guide asks for these by hand):
    /// axis conversion baked in, a humanoid rig, no imported materials (the game's shader is
    /// used), animations held in place and looping where their name ends in _Loop. The body
    /// also gets each vertex's rest position stored in a spare UV channel, from which the
    /// character shader paints the clothes (see WildhavenCharacter.shader).
    /// </summary>
    public sealed class CharacterImport : AssetPostprocessor
    {
        public const string Folder="Assets/ThirdParty/Quaternius/";
        public const string BodyPath=Folder+"UniversalBaseCharacters/Superhero_Male_FullBody.fbx";
        public const string AnimationsPath=Folder+"UniversalAnimationLibrary/UAL1_Standard.fbx";
        /// <summary>The UV channel that carries the rest position (TEXCOORD2 in the shader).</summary>
        public const int RestPositionChannel=2;
        // Rest positions are stored for a body of this height, in metres, whatever the file's units.
        const float ReferenceHeight=1.81f;
        const string BodyMeshName="SuperHero_Male",EyesMeshName="Eyes";
        const int MobileTextureSize=1024;

        public override uint GetVersion(){return 3;}

        bool Ours=>assetPath.StartsWith(Folder);

        void OnPreprocessModel()
        {
            if(!Ours)return;
            var model=(ModelImporter)assetImporter;
            bool animations=assetPath==AnimationsPath,body=assetPath==BodyPath;
            model.bakeAxisConversion=true;
            model.materialImportMode=ModelImporterMaterialImportMode.None;
            model.importCameras=false;
            model.importLights=false;
            model.importBlendShapes=false;
            model.importVisibility=false;
            model.importAnimation=animations;
            // The hair pieces carry their own copy of the skeleton only to say they follow the
            // head; the game rebinds them to the body's bones, so they need no avatar.
            if(animations||body)
            {
                model.animationType=ModelImporterAnimationType.Human;
                model.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            }
            else
            {
                model.animationType=ModelImporterAnimationType.Generic;
                model.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
            }
            model.animationCompression=ModelImporterAnimationCompression.Optimal;
        }

        void OnPreprocessAnimation()
        {
            if(!Ours)return;
            var model=(ModelImporter)assetImporter;
            if(!model.importAnimation)return;
            var clips=new List<ModelImporterClipAnimation>();
            foreach(var clip in model.defaultClipAnimations)
            {
                // Takes are named like "Armature|Idle_Loop"; the clip keeps the last part.
                string name=clip.takeName.Substring(clip.takeName.LastIndexOf('|')+1);
                clip.name=name;
                clip.loopTime=name.EndsWith("_Loop");
                // Movement is driven by the game, so every clip stays where it was recorded.
                clip.lockRootRotation=true;
                clip.lockRootHeightY=true;
                clip.lockRootPositionXZ=true;
                clip.keepOriginalOrientation=true;
                clip.keepOriginalPositionY=true;
                clip.keepOriginalPositionXZ=true;
                clips.Add(clip);
            }
            model.clipAnimations=clips.ToArray();
        }

        void OnPreprocessTexture()
        {
            if(!Ours)return;
            var texture=(TextureImporter)assetImporter;
            if(assetPath.EndsWith("_Normal.png"))texture.textureType=TextureImporterType.NormalMap;
            else if(assetPath.EndsWith("_Roughness.png"))texture.sRGBTexture=false;
            texture.mipmapEnabled=true;
            texture.maxTextureSize=2048;
            texture.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name="Android",
                overridden=true,
                maxTextureSize=MobileTextureSize,
                format=TextureImporterFormat.ASTC_6x6,
            });
        }

        void OnPostprocessModel(GameObject root)
        {
            if(assetPath!=BodyPath)return;
            SkinnedMeshRenderer body=null,eyes=null;
            foreach(var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(renderer.sharedMesh==null)continue;
                if(renderer.sharedMesh.name==BodyMeshName||renderer.name==BodyMeshName)body=renderer;
                else if(renderer.name==EyesMeshName)eyes=renderer;
            }
            if(body==null){Debug.LogWarning("Wildhaven: no body mesh named "+BodyMeshName+" in "+assetPath);return;}
            StoreRestPositions(root.transform,body,eyes);
        }

        // Each vertex's place on the body at rest, in metres for a body of the reference height,
        // with x across (either way), y up from the soles and z towards the face.
        static void StoreRestPositions(Transform root,SkinnedMeshRenderer body,SkinnedMeshRenderer eyes)
        {
            var mesh=body.sharedMesh;
            var vertices=mesh.vertices;
            var placed=new Vector3[vertices.Length];
            float low=float.MaxValue,high=float.MinValue;
            for(int i=0;i<vertices.Length;i++)
            {
                placed[i]=root.InverseTransformPoint(body.transform.TransformPoint(vertices[i]));
                low=Mathf.Min(low,placed[i].y);
                high=Mathf.Max(high,placed[i].y);
            }
            float scale=ReferenceHeight/Mathf.Max(.01f,high-low);
            // The eyes are at the front of the head, which says which way the body faces.
            float facing=1;
            if(eyes!=null)facing=Mathf.Sign(Centre(root,eyes).z-Centre(root,body).z);
            var rest=new List<Vector4>(placed.Length);
            foreach(var point in placed)rest.Add(new Vector4(point.x*scale,(point.y-low)*scale,point.z*scale*facing,1));
            mesh.SetUVs(RestPositionChannel,rest);
        }

        static Vector3 Centre(Transform root,SkinnedMeshRenderer renderer)
        {
            return root.InverseTransformPoint(renderer.transform.TransformPoint(renderer.sharedMesh.bounds.center));
        }
    }
}
