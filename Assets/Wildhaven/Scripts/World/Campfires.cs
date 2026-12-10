using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>The campfires in the world: builds them, animates the flames, answers warmth queries.</summary>
    public sealed class Campfires
    {
        const float WarmRadius=4,MinSpacing=2;
        // Real-time lights are expensive on phones, so only the first fires get one.
        const int MaxLights=2;
        const string Stone="#949185",Log="#735037",Flame="#F3A33D",FlameCore="#FFE39B",Glow="#FFB664";
        static readonly Vector3 FlameScale=new Vector3(.65f,1.2f,.65f);

        readonly List<Vector3> positions=new List<Vector3>();
        readonly List<Transform> flames=new List<Transform>();
        readonly ShapeFactory shapes;
        readonly Transform parent;

        public Campfires(ShapeFactory shapes,Transform parent)
        {
            this.shapes=shapes;
            this.parent=parent;
        }

        public bool WarmAt(Vector3 point){return AnyWithin(point,WarmRadius);}

        public bool TooCloseToAnother(Vector3 point){return AnyWithin(point,MinSpacing);}

        bool AnyWithin(Vector3 point,float radius)
        {
            foreach(var fire in positions)
                if((point-fire).sqrMagnitude<radius*radius)return true;
            return false;
        }

        public void Add(Vector3 position)
        {
            positions.Add(position);
            var root=new GameObject("Campfire").transform;
            root.SetParent(parent);
            root.position=position;

            for(int i=0;i<9;i++)
                shapes.Detail(shapes.Gem,root,new Vector3(Mathf.Sin(i*7)*.65f,.15f,Mathf.Cos(i*7)*.65f),Vector3.one*.23f,Stone);
            for(int i=0;i<3;i++)
            {
                var log=shapes.Primitive(PrimitiveType.Cylinder,root,new Vector3(0,.19f,0),new Vector3(.21f,.56f,.21f),Log);
                log.transform.rotation=Quaternion.Euler(90,0,i*60);
            }
            var flame=shapes.Detail(shapes.Cone,root,new Vector3(0,.75f,0),FlameScale,Flame);
            shapes.Detail(shapes.Cone,flame,Vector3.zero,new Vector3(.53f,.8f,.53f),FlameCore);
            flames.Add(flame);

            if(positions.Count<=MaxLights)AddLight(root,position);
        }

        static void AddLight(Transform fire,Vector3 position)
        {
            var holder=new GameObject("Fire light");
            holder.transform.SetParent(fire,false);
            holder.transform.position=position+Vector3.up*1.1f;
            var light=holder.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=ShapeFactory.Hex(Glow);
            light.range=7;
            light.intensity=1.9f;
        }

        public void Animate(float time)
        {
            for(int i=0;i<flames.Count;i++)
            {
                var flame=flames[i];
                flame.localScale=new Vector3(FlameScale.x,FlameScale.y+Mathf.Sin(time*11+i)*.16f,FlameScale.z);
                flame.localRotation=Quaternion.Euler(0,time*25+i*70,0);
            }
        }
    }
}
