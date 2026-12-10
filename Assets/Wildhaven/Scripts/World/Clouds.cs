using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>A handful of low-poly clouds that drift over the island on the wind.</summary>
    public sealed class Clouds : MonoBehaviour
    {
        const int Count=16,Variants=4,Seed=2203;
        const float Spread=330,MinHeight=95,MaxHeight=150,DriftSpeed=1.6f;
        const string White="#FFFFFF",Shade="#E8EEF2";

        readonly List<Mesh> owned=new List<Mesh>();
        readonly List<Transform> clouds=new List<Transform>();
        Vector3 drift;

        public void Initialize(ShapeFactory shapes,Vector2 windDirection)
        {
            drift=new Vector3(windDirection.x,0,windDirection.y)*DriftSpeed;
            var random=new System.Random(Seed);
            var builder=new MeshBuilder();
            var variants=new Mesh[Variants];
            for(int i=0;i<Variants;i++)
            {
                int puffs=random.Next(4,8);
                for(int puff=0;puff<puffs;puff++)
                {
                    var position=new Vector3(random.Range(-1.6f,1.6f),random.Range(-.15f,.35f),random.Range(-.7f,.7f));
                    var size=new Vector3(random.Range(.8f,1.4f),random.Range(.45f,.7f),random.Range(.7f,1.1f));
                    builder.Add(shapes.Gem,position,Quaternion.Euler(0,random.Range(0,360),0),size,ShapeFactory.Linear(puff%3==0?Shade:White));
                }
                variants[i]=builder.Build("Cloud");
                owned.Add(variants[i]);
            }

            for(int i=0;i<Count;i++)
            {
                var renderer=shapes.Show(variants[i%Variants],"Cloud",transform,false);
                renderer.receiveShadows=false;
                var cloud=renderer.transform;
                cloud.position=new Vector3(random.Range(-Spread,Spread),random.Range(MinHeight,MaxHeight),random.Range(-Spread,Spread));
                cloud.rotation=Quaternion.Euler(0,random.Range(0,360),0);
                cloud.localScale=Vector3.one*random.Range(11,24);
                clouds.Add(cloud);
            }
        }

        void Update()
        {
            Vector3 step=drift*Time.deltaTime;
            foreach(var cloud in clouds)
            {
                Vector3 position=cloud.position+step;
                // A cloud leaving one side of the sky comes back in on the other.
                if(position.x>Spread)position.x-=Spread*2;else if(position.x<-Spread)position.x+=Spread*2;
                if(position.z>Spread)position.z-=Spread*2;else if(position.z<-Spread)position.z+=Spread*2;
                cloud.position=position;
            }
        }

        void OnDestroy()
        {
            foreach(var mesh in owned)Destroy(mesh);
        }
    }
}
