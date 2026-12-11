using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The fire of every campfire piece: adds the flames (and, for the first few, a light) to a
    /// built campfire and keeps them flickering. Where fires stand and what they warm is decided
    /// by <see cref="SurvivalRules"/>; this is only what the player sees.
    /// </summary>
    public sealed class Campfires
    {
        // Real-time lights are expensive on phones, so only a few fires get one.
        const int MaxLights=2;
        const string Flame="#F3A33D",FlameCore="#FFE39B",Glow="#FFB664";
        static readonly Vector3 FlameScale=new Vector3(.65f,1.2f,.65f);

        readonly List<Transform> flames=new List<Transform>();
        readonly ShapeFactory shapes;
        int lights;

        public Campfires(ShapeFactory shapes)
        {
            this.shapes=shapes;
        }

        /// <summary>Sets a built campfire burning.</summary>
        public void Light(Transform fire)
        {
            var flame=shapes.Detail(shapes.Cone,fire,new Vector3(0,.75f,0),FlameScale,Flame);
            flame.name="Flame";
            shapes.Detail(shapes.Cone,flame,Vector3.zero,new Vector3(.53f,.8f,.53f),FlameCore);
            flames.Add(flame);
            if(lights<MaxLights)AddLight(fire);
        }

        /// <summary>Forgets a campfire that is being taken down.</summary>
        public void PutOut(Transform fire)
        {
            int index=flames.FindIndex(flame=>flame.parent==fire);
            if(index<0)return;
            if(fire.GetComponentInChildren<Light>()!=null)lights--;
            flames.RemoveAt(index);
        }

        // The light hangs from the fire, not from the flame, which is rescaled every frame.
        void AddLight(Transform fire)
        {
            var holder=new GameObject("Fire light");
            holder.transform.SetParent(fire,false);
            holder.transform.localPosition=Vector3.up*1.1f;
            var light=holder.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=ShapeFactory.Hex(Glow);
            light.range=7;
            light.intensity=1.9f;
            lights++;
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
