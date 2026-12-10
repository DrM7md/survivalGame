using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Grass and wildflowers. They are baked into one mesh per patch of ground, so tens of
    /// thousands of blades cost a few dozen draw calls, and they sway through the Lit shader.
    /// </summary>
    public sealed class Meadow
    {
        const int Seed=7717;
        const float PatchSize=48,PatchScale=22,PatchThreshold=.38f;
        const int AttemptsPerPatch=2600,TuftsPerFlower=16;
        const float BladeSway=.16f,MaxSlope=.7f;
        static readonly string[] Greens={"#7E9F53","#8BAA58","#73964E","#97B263"};
        static readonly string[] DuneGreens={"#A9AE6A","#9BA661"};
        static readonly string[] Petals={"#F2E7B0","#E9C46A","#E8A7B8","#F4F1EA"};

        readonly List<Mesh> owned=new List<Mesh>();

        /// <param name="isClear">Spots to leave bare, such as the camp plot.</param>
        public void Grow(ShapeFactory shapes,Transform parent,System.Func<Vector3,bool> isClear)
        {
            var random=new System.Random(Seed);
            var builder=new MeshBuilder();
            for(float z=-IslandShape.HalfSize;z<IslandShape.HalfSize;z+=PatchSize)
                for(float x=-IslandShape.HalfSize;x<IslandShape.HalfSize;x+=PatchSize)
                {
                    FillPatch(builder,shapes,random,x,z,isClear);
                    if(builder.IsEmpty)continue;
                    var mesh=builder.Build("Grass");
                    owned.Add(mesh);
                    shapes.Show(mesh,"Grass",parent,false);
                }
        }

        public void Dispose()
        {
            foreach(var mesh in owned)Object.Destroy(mesh);
            owned.Clear();
        }

        static void FillPatch(MeshBuilder builder,ShapeFactory shapes,System.Random random,float left,float bottom,System.Func<Vector3,bool> isClear)
        {
            for(int attempt=0;attempt<AttemptsPerPatch;attempt++)
            {
                float x=left+random.Range(0,PatchSize),z=bottom+random.Range(0,PatchSize);
                float chance=(float)random.NextDouble();
                // Grass grows in drifts rather than evenly, which reads as far more natural.
                if(Noise.Fractal(x/PatchScale,z/PatchScale,Seed,2)<PatchThreshold)continue;

                float height=IslandShape.Height(x,z);
                if(height<1.1f)continue;
                float slope=IslandShape.Slope(x,z);
                if(slope>MaxSlope)continue;
                Biome biome=IslandShape.BiomeFor(x,z,height,slope);
                if(chance>Density(biome))continue;
                var position=new Vector3(x,height-.03f,z);
                if(isClear(position))continue;

                bool dune=biome==Biome.Beach;
                float size=random.Range(.7f,1.5f);
                var lean=Quaternion.Euler(random.Range(-16,16),random.Range(0,360),random.Range(-16,16));
                builder.Add(shapes.Blade,position,lean,new Vector3(.13f,dune?.5f:.36f,.13f)*size,
                    ShapeFactory.Linear(random.Pick(dune?DuneGreens:Greens)),BladeSway*size,random.Range(0,6f));

                if(biome==Biome.Meadow&&attempt%TuftsPerFlower==0)
                    builder.Add(shapes.Gem,position+Vector3.up*(.3f*size),Quaternion.identity,Vector3.one*.06f,
                        ShapeFactory.Linear(random.Pick(Petals)),BladeSway*size,random.Range(0,6f));
            }
        }

        static float Density(Biome biome)
        {
            switch(biome)
            {
                case Biome.Meadow: return 1;
                case Biome.Forest: return .45f;
                case Biome.Highland: return .25f;
                case Biome.Beach: return .05f;
                default: return 0;
            }
        }
    }
}
