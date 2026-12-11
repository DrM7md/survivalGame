using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// The survivor's body: the rigged man from the character pack with his hair and beard,
    /// dressed by <see cref="SurvivorLook"/>, animated by <see cref="SurvivorAnimator"/>, with
    /// the stone tools in his right hand. Leans and bends are laid on top of the animation.
    /// </summary>
    public sealed class SurvivorModel : IDisposable
    {
        const string BodyRenderer="SuperHero_Male",EyesRenderer="Eyes";

        readonly Transform pivot,body;
        readonly Transform spine,chest;
        readonly SurvivorLook look;
        float bend;

        public SurvivorAnimator Animation {get;}
        public HandTools Tools {get;}
        public Transform LeftFoot {get;}
        public Transform RightFoot {get;}

        public SurvivorModel(ShapeFactory shapes,Transform parent,bool mobile)
        {
            var kit=SurvivorKit.Load();
            pivot=new GameObject("Survivor model").transform;
            pivot.SetParent(parent,false);
            body=UnityEngine.Object.Instantiate(kit.Body,pivot,false).transform;
            body.name="Body";
            look=new SurvivorLook(kit,mobile);

            var bones=new Dictionary<string,Transform>();
            foreach(var bone in body.GetComponentsInChildren<Transform>(true))bones[bone.name]=bone;
            foreach(var renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))Dress(renderer,mobile);
            foreach(var piece in kit.Hair)Attach(piece,bones,mobile);

            var animator=body.GetComponent<Animator>();
            if(animator==null)animator=body.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController=null;
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            spine=animator.GetBoneTransform(HumanBodyBones.Spine);
            chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            LeftFoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            RightFoot=animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Tools=new HandTools(shapes,animator,pivot);
            Animation=new SurvivorAnimator(animator,kit);
        }

        /// <summary>Tilts the whole body: sideways into a turn, forwards when speeding up (degrees).</summary>
        public void Lean(float sideways,float forwards)
        {
            pivot.localRotation=Quaternion.Euler(forwards,0,-sideways);
        }

        /// <summary>Bends forward at the waist by this much (degrees), on top of the animation.</summary>
        public void Bend(float degrees){bend=degrees;}

        /// <summary>Call after the animation has posed the body for the frame.</summary>
        public void ApplyBend()
        {
            if(Mathf.Abs(bend)<.01f)return;
            // Shared between the lower and upper spine so the back curves instead of folding.
            Vector3 axis=pivot.right;
            if(spine!=null)spine.rotation=Quaternion.AngleAxis(bend*.5f,axis)*spine.rotation;
            if(chest!=null)chest.rotation=Quaternion.AngleAxis(bend*.5f,axis)*chest.rotation;
        }

        public void Dispose()
        {
            Animation.Dispose();
            look.Dispose();
            Tools.Dispose();
        }

        void Dress(SkinnedMeshRenderer renderer,bool mobile)
        {
            bool skin=renderer.name==BodyRenderer,eyes=renderer.name==EyesRenderer;
            var material=skin?look.Body:eyes?look.Eyes:look.HairMaterial;
            var materials=new Material[renderer.sharedMesh.subMeshCount];
            for(int i=0;i<materials.Length;i++)materials[i]=material;
            renderer.sharedMaterials=materials;
            renderer.quality=mobile?SkinQuality.Bone2:SkinQuality.Bone4;
            renderer.updateWhenOffscreen=false;
            // Only the body is big enough to cast a shadow worth drawing.
            renderer.shadowCastingMode=skin?ShadowCastingMode.On:ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        // A hair piece comes with its own copy of the skeleton; it is moved onto the body and
        // bound to the body's bones of the same names, then the copy is thrown away.
        void Attach(GameObject piece,Dictionary<string,Transform> bones,bool mobile)
        {
            var copy=UnityEngine.Object.Instantiate(piece);
            foreach(var renderer in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mapped=new Transform[renderer.bones.Length];
                for(int i=0;i<mapped.Length;i++)
                    if(renderer.bones[i]!=null)bones.TryGetValue(renderer.bones[i].name,out mapped[i]);
                Transform root=null;
                if(renderer.rootBone!=null)bones.TryGetValue(renderer.rootBone.name,out root);
                renderer.transform.SetParent(body,false);
                renderer.bones=mapped;
                renderer.rootBone=root;
                Dress(renderer,mobile);
            }
            UnityEngine.Object.Destroy(copy);
        }
    }
}
