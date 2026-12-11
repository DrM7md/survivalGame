using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Grass and wildflowers across the whole island. They are baked into one mesh per patch of
    /// ground, so tens of thousands of blades cost a few dozen draw calls, and they sway through
    /// the Lit shader. This layer is sparse enough to be drawn to the horizon; close to the
    /// camera <see cref="GrassCarpet"/> fills it in. Both ask this class where grass grows.
    /// </summary>
    public sealed class Meadow
    {
        const int Seed=7717;
        const float PatchSize=48,PatchScale=22,PatchThreshold=.3f;
        const int AttemptsPerPatch=3600,MobileAttemptsPerPatch=1500,BladesPerTuft=4,TuftsPerFlower=16;
        const float BladeSway=.16f,MaxSlope=.7f,MinHeight=1.1f;
        /// <summary>How far below the surface a tuft is rooted, so no gap shows under it on uneven ground.</summary>
        public const float RootDepth=.03f;
        const string Root="#55783F",DuneRoot="#8C9458";
        static readonly string[] Greens={"#8FB25A","#9DBB62","#84A955","#A9C26C"};
        static readonly string[] DuneGreens={"#B9BC76","#AAB36B"};
        static readonly string[] Petals={"#F2E7B0","#E9C46A","#E8A7B8","#F4F1EA"};

        static readonly int ClearableProperty=Shader.PropertyToID("_Clearable");

        readonly List<Mesh> owned=new List<Mesh>();

        /// <param name="isClear">Spots to leave bare, such as the camp plot.</param>
        public void Grow(ShapeFactory shapes,Transform parent,System.Func<Vector3,bool> isClear)
        {
            int attempts=Application.isMobilePlatform?MobileAttemptsPerPatch:AttemptsPerPatch;
            var random=new System.Random(Seed);
            var builder=new MeshBuilder();
            // Its own material, so that the shader can hide the grass under whatever gets built on it.
            var material=shapes.Variant("Meadow grass");
            material.SetFloat(ClearableProperty,1);
            for(float z=-IslandShape.HalfSize;z<IslandShape.HalfSize;z+=PatchSize)
                for(float x=-IslandShape.HalfSize;x<IslandShape.HalfSize;x+=PatchSize)
                {
                    FillPatch(builder,shapes,random,attempts,x,z,isClear);
                    if(builder.IsEmpty)continue;
                    var mesh=builder.Build("Grass");
                    // Nothing reads the blades back, so only the graphics card keeps a copy.
                    mesh.UploadMeshData(true);
                    owned.Add(mesh);
                    shapes.Show(mesh,"Grass",parent,false,material);
                }
        }

        public void Dispose()
        {
            foreach(var mesh in owned)Object.Destroy(mesh);
            owned.Clear();
        }

        static void FillPatch(MeshBuilder builder,ShapeFactory shapes,System.Random random,int attempts,float left,float bottom,System.Func<Vector3,bool> isClear)
        {
            for(int attempt=0;attempt<attempts;attempt++)
            {
                float x=left+random.Range(0,PatchSize),z=bottom+random.Range(0,PatchSize);
                float chance=(float)random.NextDouble();
                if(!InDrift(x,z))continue;

                float height=IslandShape.Height(x,z);
                if(chance>=Cover(x,z,height,IslandShape.Slope(x,z),out Biome biome))continue;
                var position=new Vector3(x,height-RootDepth,z);
                if(isClear(position))continue;

                float size=AddTuft(builder,random,position,biome==Biome.Beach,random.Range(0,Mathf.PI*2));
                if(biome==Biome.Meadow&&attempt%TuftsPerFlower==0)
                    builder.Add(shapes.Gem,position+Vector3.up*(.4f*size),Quaternion.identity,Vector3.one*.06f,
                        ShapeFactory.Linear(random.Pick(Petals)),BladeSway*size,random.Range(0,6f));
            }
        }

        /// <summary>Grass grows in drifts rather than evenly, which reads as far more natural. True inside one.</summary>
        public static bool InDrift(float x,float z)
        {
            return Noise.Fractal(x/PatchScale,z/PatchScale,Seed,2)>=PatchThreshold;
        }

        /// <summary>How thickly grass can grow on a piece of ground, from 0 (none) to 1 (open meadow).</summary>
        public static float Cover(float x,float z,float height,float slope,out Biome biome)
        {
            biome=IslandShape.BiomeFor(x,z,height,slope);
            if(height<MinHeight||slope>MaxSlope)return 0;
            switch(biome)
            {
                case Biome.Meadow: return 1;
                case Biome.Forest: return .45f;
                case Biome.Highland: return .25f;
                case Biome.Beach: return .05f;
                default: return 0;
            }
        }

        /// <summary>
        /// A tuft: a few blades from one root, each bending its own way. Returns its size.
        /// </summary>
        /// <param name="phase">Wind timing shared by its blades, as an angle from 0 to a full turn.</param>
        public static float AddTuft(MeshBuilder builder,System.Random random,Vector3 position,bool dune,float phase)
        {
            float size=random.Range(.7f,1.5f);
            Color root=ShapeFactory.Linear(dune?DuneRoot:Root),tip=ShapeFactory.Linear(random.Pick(dune?DuneGreens:Greens));
            for(int blade=0;blade<BladesPerTuft;blade++)
            {
                float angle=random.Range(0,Mathf.PI*2),tall=(dune?.6f:.42f)*size*random.Range(.65f,1.1f);
                var lean=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(tall*random.Range(.2f,.55f));
                PlantShapes.GrassBlade(builder,position+lean*.25f,lean,tall,.055f*size,root,tip,BladeSway*size,phase);
            }
            return size;
        }
    }
}
