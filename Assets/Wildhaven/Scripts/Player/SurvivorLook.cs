using System;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The survivor's materials: skin, hair and eyes from the character pack, and the clothes he
    /// stands up in, which the character shader paints over the body. Change his clothes here.
    /// </summary>
    public sealed class SurvivorLook : IDisposable
    {
        const string ShaderName="WildhavenCharacter";
        // A sun-faded chambray shirt, khaki shorts and brown leather sandals.
        const string Shirt="#7E95A3",Shorts="#8C7C5C",Leather="#6A4529",Sole="#2C2520",Dirt="#5C4A36";
        // Skin a little browned by the sun; dark brown hair and beard.
        const string Skin="#F2DCCB",Hair="#3B2A1E";
        // Where the clothes end (see the shader's _Cut): shirt hem, sleeve length, shorts hem (m), dirt.
        static readonly Vector4 Cut=new Vector4(.97f,.37f,.47f,.55f);
        const float BodyPart=0,HairPart=1,EyePart=2;

        public Material Body {get;}
        public Material HairMaterial {get;}
        public Material Eyes {get;}

        public SurvivorLook(SurvivorKit kit,bool mobile)
        {
            var shader=Resources.Load<Shader>(ShaderName);
            if(shader==null)throw new InvalidOperationException(ShaderName+" shader is missing from Resources.");
            // Phones skip the normal maps: the shading still reads and it saves memory and time.
            Body=Make(shader,"Survivor body",BodyPart,Skin,kit.Skin,mobile?null:kit.SkinNormal,kit.SkinRoughness);
            Body.SetColor("_Shirt",ShapeFactory.Hex(Shirt));
            Body.SetColor("_Shorts",ShapeFactory.Hex(Shorts));
            Body.SetColor("_Leather",ShapeFactory.Hex(Leather));
            Body.SetColor("_Sole",ShapeFactory.Hex(Sole));
            Body.SetColor("_Dirt",ShapeFactory.Hex(Dirt));
            Body.SetVector("_Cut",Cut);
            HairMaterial=Make(shader,"Survivor hair",HairPart,Hair,kit.HairColour,mobile?null:kit.HairNormal,null);
            Eyes=Make(shader,"Survivor eyes",EyePart,"#FFFFFF",kit.Eyes,null,null);
        }

        static Material Make(Shader shader,string name,float part,string tint,Texture2D picture,Texture2D normal,Texture2D roughness)
        {
            var material=new Material(shader){name=name};
            material.SetFloat("_Part",part);
            material.SetColor("_Tint",ShapeFactory.Hex(tint));
            material.SetTexture("_BaseMap",picture);
            if(normal!=null)material.SetTexture("_NormalMap",normal);
            if(roughness!=null)material.SetTexture("_RoughMap",roughness);
            return material;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Body);
            UnityEngine.Object.Destroy(HairMaterial);
            UnityEngine.Object.Destroy(Eyes);
        }
    }
}
