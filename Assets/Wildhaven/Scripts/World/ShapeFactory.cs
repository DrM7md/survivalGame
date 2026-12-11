using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// Creates the coloured primitives and meshes all world props are made of, sharing one
    /// material per colour. Owns those materials and meshes; call <see cref="Dispose"/> when done.
    /// </summary>
    public sealed class ShapeFactory : IDisposable
    {
        const string ShaderName="WildhavenLit";

        readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        readonly Shader shader;

        public Mesh Cone {get;}
        public Mesh Gem {get;}
        public Mesh Column {get;}
        /// <summary>The white material for meshes that carry their colours per vertex.</summary>
        public Material VertexColored=>Material("#FFFFFF");

        public ShapeFactory()
        {
            shader=Resources.Load<Shader>(ShaderName);
            if(shader==null)throw new InvalidOperationException(ShaderName+" shader is missing from Resources.");
            Cone=LowPolyMeshes.Cone();
            Gem=LowPolyMeshes.Gem();
            Column=LowPolyMeshes.Prism(6,.7f);
        }

        /// <summary>A Unity primitive. It only blocks movement when <paramref name="collider"/> is set.</summary>
        public GameObject Primitive(PrimitiveType type,Transform parent,Vector3 position,Vector3 scale,string color,bool collider=false)
        {
            var shape=GameObject.CreatePrimitive(type);
            Place(shape.transform,parent,position,scale);
            shape.GetComponent<Renderer>().sharedMaterial=Material(color);
            if(!collider)
            {
                var unused=shape.GetComponent<Collider>();
                unused.enabled=false;
                UnityEngine.Object.Destroy(unused);
            }
            return shape;
        }

        /// <summary>A collider-free instance of one of the low-poly meshes.</summary>
        public Transform Detail(Mesh mesh,Transform parent,Vector3 position,Vector3 scale,string color)
        {
            var detail=new GameObject("Low-poly detail");
            Place(detail.transform,parent,position,scale);
            detail.AddComponent<MeshFilter>().sharedMesh=mesh;
            detail.AddComponent<MeshRenderer>().sharedMaterial=Material(color);
            return detail.transform;
        }

        /// <summary>Bakes many instances into a single shadowless mesh (grass, flowers).</summary>
        public void Merged(string name,Transform parent,List<CombineInstance> instances,string color)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(instances.ToArray());
            var merged=new GameObject(name);
            merged.transform.SetParent(parent,false);
            merged.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=merged.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Material(color);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        public Material Material(string color)
        {
            if(materials.TryGetValue(color,out var material))return material;
            material=Variant(color);
            material.color=Hex(color);
            return material;
        }

        /// <summary>
        /// A white material of its own, kept under a name, for a caller that switches on one of
        /// the Lit shader's options (rock colouring, the grass carpet). Made on first request.
        /// </summary>
        public Material Variant(string name)
        {
            if(materials.TryGetValue(name,out var material))return material;
            material=new Material(shader){enableInstancing=true};
            materials.Add(name,material);
            return material;
        }

        public static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString(html,out var color);
            return color;
        }

        /// <summary>
        /// A colour for vertex data or shader globals. Unity converts material colours to linear
        /// space itself but passes these through untouched, so the conversion is done here.
        /// </summary>
        public static Color Linear(string html){return Hex(html).linear;}

        /// <summary>A scene object showing a ready-made mesh with per-vertex colours.</summary>
        /// <param name="material">Leave out for the plain vertex-coloured material.</param>
        public MeshRenderer Show(Mesh mesh,string name,Transform parent,bool castShadows=true,Material material=null)
        {
            var holder=new GameObject(name);
            holder.transform.SetParent(parent,false);
            holder.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material!=null?material:VertexColored;
            renderer.shadowCastingMode=castShadows?ShadowCastingMode.On:ShadowCastingMode.Off;
            return renderer;
        }

        public void Dispose()
        {
            foreach(var material in materials.Values)UnityEngine.Object.Destroy(material);
            materials.Clear();
            if(Cone!=null)UnityEngine.Object.Destroy(Cone);
            if(Gem!=null)UnityEngine.Object.Destroy(Gem);
            if(Column!=null)UnityEngine.Object.Destroy(Column);
        }

        static void Place(Transform shape,Transform parent,Vector3 position,Vector3 scale)
        {
            shape.SetParent(parent,false);
            shape.localPosition=position;
            shape.localScale=scale;
        }
    }
}
