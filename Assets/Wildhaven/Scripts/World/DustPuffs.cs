using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// Soft puffs of sand kicked up where a foot comes down on the beach: small see-through clouds
    /// that swell, drift outwards and fade. All puffs in the air are one mesh of camera-facing
    /// quads, rebuilt each frame they are alive and drawn in a single call; nothing allocates once
    /// the pool exists.
    /// </summary>
    public sealed class DustPuffs : MonoBehaviour
    {
        const string ShaderName="WildhavenDust";
        const int PoolSize=48;
        const float MinLife=.6f,MaxLife=1.05f,StartSize=.1f,EndSize=.55f,MaxAlpha=.55f;
        const float MinSpeed=.25f,MaxSpeed=.7f,Rise=.25f,Drag=2.6f;

        struct Puff
        {
            public Vector3 Position,Velocity;
            public float Age,Life,Seed,Spread;
        }

        readonly Puff[] puffs=new Puff[PoolSize];
        readonly Vector3[] vertices=new Vector3[PoolSize*4];
        readonly Vector2[] uvs=new Vector2[PoolSize*4];
        readonly Color[] colors=new Color[PoolSize*4];
        Mesh mesh;
        Material material;
        int next,alive;

        /// <param name="color">The colour of the sand, as #RRGGBB.</param>
        public void Initialize(string color)
        {
            var shader=Resources.Load<Shader>(ShaderName);
            if(shader==null)throw new System.InvalidOperationException(ShaderName+" shader is missing from Resources.");
            material=new Material(shader){color=ShapeFactory.Hex(color)};
            mesh=new Mesh{name="Dust puffs"};
            mesh.MarkDynamic();
            var triangles=new int[PoolSize*6];
            for(int i=0;i<PoolSize;i++)
            {
                int v=i*4,t=i*6;
                triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;
                triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
                puffs[i].Age=puffs[i].Life=1;
            }
            mesh.vertices=vertices;
            mesh.uv=uvs;
            mesh.colors=colors;
            mesh.triangles=triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.enabled=false;
            enabled=false;
        }

        void OnDestroy()
        {
            if(mesh!=null)Destroy(mesh);
            if(material!=null)Destroy(material);
        }

        /// <summary>Kicks up <paramref name="count"/> puffs around a point on the ground.</summary>
        public void Emit(Vector3 point,int count)
        {
            for(int i=0;i<count;i++)
            {
                ref Puff puff=ref puffs[next];
                next=(next+1)%PoolSize;
                if(puff.Age>=puff.Life)alive++;
                Vector2 out2=Random.insideUnitCircle.normalized*Random.Range(MinSpeed,MaxSpeed);
                puff.Position=point+new Vector3(out2.x,0,out2.y)*.15f+Vector3.up*.04f;
                puff.Velocity=new Vector3(out2.x,Rise*Random.Range(.5f,1.2f),out2.y);
                puff.Age=0;
                puff.Life=Random.Range(MinLife,MaxLife);
                puff.Seed=Random.value;
                puff.Spread=Random.Range(.75f,1.2f);
            }
            enabled=true;
            GetComponent<MeshRenderer>().enabled=true;
        }

        // Runs only while dust hangs in the air.
        void LateUpdate()
        {
            var view=Camera.main;
            if(view==null)return;
            Vector3 right=view.transform.right,up=view.transform.up;
            float deltaTime=Time.deltaTime;
            float slowing=Mathf.Exp(-Drag*deltaTime);
            Vector3 low=new Vector3(1e9f,1e9f,1e9f),high=-low;
            for(int i=0;i<PoolSize;i++)
            {
                ref Puff puff=ref puffs[i];
                int v=i*4;
                if(puff.Age>=puff.Life)
                {
                    for(int k=0;k<4;k++)colors[v+k]=Color.clear;
                    vertices[v]=vertices[v+1]=vertices[v+2]=vertices[v+3]=transform.position;
                    continue;
                }
                puff.Age+=deltaTime;
                // Just settled: count it out and go round once more to clear its quad.
                if(puff.Age>=puff.Life){alive--;i--;continue;}
                puff.Velocity*=slowing;
                puff.Position+=puff.Velocity*deltaTime;
                float t=puff.Age/puff.Life;
                // Swells fast, then lingers; fades in quickly and out slowly.
                float size=Mathf.Lerp(StartSize,EndSize,1-(1-t)*(1-t))*puff.Spread;
                float alpha=MaxAlpha*Mathf.Clamp01(t*8)*(1-t)*(1-t);
                Vector3 centre=puff.Position-transform.position;
                Vector3 a=(right+up)*size,b=(right-up)*size;
                vertices[v]=centre-a;vertices[v+1]=centre-b;vertices[v+2]=centre+a;vertices[v+3]=centre+b;
                uvs[v]=new Vector2(-1,-1);uvs[v+1]=new Vector2(-1,1);uvs[v+2]=new Vector2(1,1);uvs[v+3]=new Vector2(1,-1);
                var color=new Color(puff.Seed,0,0,alpha);
                for(int k=0;k<4;k++)colors[v+k]=color;
                low=Vector3.Min(low,centre-Vector3.one*size);
                high=Vector3.Max(high,centre+Vector3.one*size);
            }
            mesh.vertices=vertices;
            mesh.uv=uvs;
            mesh.colors=colors;
            if(alive>0)mesh.bounds=new Bounds((low+high)/2,high-low);
            else
            {
                enabled=false;
                GetComponent<MeshRenderer>().enabled=false;
            }
        }
    }
}
