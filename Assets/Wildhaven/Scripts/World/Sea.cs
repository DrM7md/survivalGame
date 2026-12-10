using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// The sea around the island. The surface is one mesh fixed in the world; every vertex stores
    /// how deep the seabed is beneath it, which is how the Water shader knows where the shore is.
    /// The waves themselves are moved on the GPU from the numbers set here.
    /// </summary>
    public sealed class Sea
    {
        const string ShaderName="WildhavenWater";
        const float CellSize=3,HalfSize=357,HorizonDistance=2600,HorizonOverlap=9,HorizonDrop=.25f;
        // Ground this far above sea level is never reached by a wave, so no water is drawn over it.
        const float DryAbove=1.9f,OpenSeaDepth=45;
        const float TallestWave=1;

        // Direction x, direction z, steepness, wavelength in metres. Long swells first, chop last.
        static readonly Vector4[] Waves=
        {
            new Vector4(1,.3f,.05f,38),
            new Vector4(.6f,-.8f,.045f,23),
            new Vector4(-.3f,1,.04f,16),
            new Vector4(1,-.25f,.032f,12.5f),
        };
        static readonly string[] WaveProperties={"_WildWaveA","_WildWaveB","_WildWaveC","_WildWaveD"};

        Mesh mesh;
        Material material;

        public void Build(Transform parent)
        {
            var shader=Resources.Load<Shader>(ShaderName);
            if(shader==null)throw new System.InvalidOperationException(ShaderName+" shader is missing from Resources.");
            material=new Material(shader);
            for(int i=0;i<Waves.Length;i++)Shader.SetGlobalVector(WaveProperties[i],Waves[i]);

            mesh=BuildSurface();
            var surface=new GameObject("Sea");
            surface.transform.SetParent(parent,false);
            surface.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }

        static Mesh BuildSurface()
        {
            int side=Mathf.RoundToInt(HalfSize*2/CellSize)+1;
            var vertices=new System.Collections.Generic.List<Vector3>(side*side+8);
            var depths=new System.Collections.Generic.List<Vector2>(side*side+8);
            var triangles=new System.Collections.Generic.List<int>();
            var ground=new float[side,side];

            for(int z=0;z<side;z++)
                for(int x=0;x<side;x++)
                {
                    float worldX=x*CellSize-HalfSize,worldZ=z*CellSize-HalfSize;
                    ground[x,z]=IslandShape.Height(worldX,worldZ);
                    vertices.Add(new Vector3(worldX,0,worldZ));
                    depths.Add(new Vector2(-ground[x,z],0));
                }

            for(int z=0;z<side-1;z++)
                for(int x=0;x<side-1;x++)
                {
                    float lowest=Mathf.Min(Mathf.Min(ground[x,z],ground[x+1,z]),Mathf.Min(ground[x,z+1],ground[x+1,z+1]));
                    if(lowest>DryAbove)continue;
                    int corner=z*side+x;
                    triangles.Add(corner);triangles.Add(corner+side);triangles.Add(corner+side+1);
                    triangles.Add(corner);triangles.Add(corner+side+1);triangles.Add(corner+1);
                }

            AddHorizon(vertices,depths,triangles);

            var surface=new Mesh{name="Sea surface",indexFormat=IndexFormat.UInt32};
            surface.SetVertices(vertices);
            surface.SetUVs(0,depths);
            surface.SetTriangles(triangles,0);
            // Waves lift the surface on the GPU, so leave room for them in the culling bounds.
            surface.bounds=new Bounds(Vector3.zero,new Vector3(HorizonDistance*2,TallestWave*2,HorizonDistance*2));
            return surface;
        }

        // Four huge flat pieces from the edge of the detailed water out to the horizon. They sit
        // a touch lower and tuck under its rim so no gap shows where the two meet.
        static void AddHorizon(System.Collections.Generic.List<Vector3> vertices,System.Collections.Generic.List<Vector2> depths,System.Collections.Generic.List<int> triangles)
        {
            int first=vertices.Count;
            float inner=HalfSize-HorizonOverlap;
            Vector2[] corners={new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)};
            foreach(var corner in corners)
            {
                vertices.Add(new Vector3(corner.x*inner,-HorizonDrop,corner.y*inner));
                vertices.Add(new Vector3(corner.x*HorizonDistance,-HorizonDrop,corner.y*HorizonDistance));
                depths.Add(new Vector2(OpenSeaDepth,0));
                depths.Add(new Vector2(OpenSeaDepth,0));
            }
            for(int side=0;side<4;side++)
            {
                int innerA=first+side*2,outerA=innerA+1,innerB=first+(side+1)%4*2,outerB=innerB+1;
                triangles.Add(innerA);triangles.Add(outerA);triangles.Add(outerB);
                triangles.Add(innerA);triangles.Add(outerB);triangles.Add(innerB);
            }
        }
    }
}
