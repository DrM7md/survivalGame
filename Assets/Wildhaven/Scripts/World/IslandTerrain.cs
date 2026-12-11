using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// Turns <see cref="IslandShape"/> into ground you can see and walk on: a grid of smoothly
    /// shaded chunks, each with its own collider, coloured by biome. The Terrain shader adds the
    /// close-up detail; this class only decides shape and base colour.
    /// </summary>
    public sealed class IslandTerrain
    {
        /// <summary>Distance between ground vertices in metres. Smaller is smoother but heavier.</summary>
        public const float CellSize=1.5f;
        /// <summary>The colour of ground too steep for anything to grow on. Boulders share it.</summary>
        public const string CliffColor="#857F72";
        const string ShaderName="WildhavenTerrain";
        const int ChunkCells=32;
        const int CellsPerSide=(int)(IslandShape.HalfSize*2/CellSize);

        static readonly Dictionary<Biome,string> Palette=new Dictionary<Biome,string>
        {
            {Biome.Sea,"#E3D2A4"},
            {Biome.Beach,"#EBDCB2"},
            {Biome.Meadow,"#89AB57"},
            {Biome.Forest,"#67894A"},
            {Biome.Highland,"#7F8C66"},
            {Biome.Cliff,CliffColor},
            {Biome.Peak,"#C3C7C0"},
        };

        readonly List<Mesh> owned=new List<Mesh>();
        Material material;
        float[,] heights;

        public void Build(Transform parent)
        {
            var shader=Resources.Load<Shader>(ShaderName);
            if(shader==null)throw new System.InvalidOperationException(ShaderName+" shader is missing from Resources.");
            material=new Material(shader);

            SampleHeights();
            for(int chunkZ=0;chunkZ<CellsPerSide;chunkZ+=ChunkCells)
                for(int chunkX=0;chunkX<CellsPerSide;chunkX+=ChunkCells)
                    AddChunk(parent,chunkX,chunkZ);
            heights=null;
        }

        public void Dispose()
        {
            foreach(var mesh in owned)Object.Destroy(mesh);
            owned.Clear();
            Object.Destroy(material);
        }

        // Heights are sampled one step past every edge so slopes can be measured at the border too.
        void SampleHeights()
        {
            heights=new float[CellsPerSide+3,CellsPerSide+3];
            for(int z=-1;z<=CellsPerSide+1;z++)
                for(int x=-1;x<=CellsPerSide+1;x++)
                    heights[x+1,z+1]=IslandShape.Height(World(x),World(z));
        }

        float HeightAt(int x,int z){return heights[x+1,z+1];}

        void AddChunk(Transform parent,int chunkX,int chunkZ)
        {
            int side=ChunkCells+1;
            var vertices=new Vector3[side*side];
            var normals=new Vector3[side*side];
            var colors=new Color[side*side];
            for(int z=0;z<side;z++)
                for(int x=0;x<side;x++)
                {
                    int gridX=chunkX+x,gridZ=chunkZ+z,index=z*side+x;
                    float height=HeightAt(gridX,gridZ);
                    // The slope comes from the neighbours on the shared grid, so normals and
                    // colours match exactly where two chunks meet.
                    float riseX=(HeightAt(gridX+1,gridZ)-HeightAt(gridX-1,gridZ))/(2*CellSize);
                    float riseZ=(HeightAt(gridX,gridZ+1)-HeightAt(gridX,gridZ-1))/(2*CellSize);
                    vertices[index]=new Vector3(World(gridX),height,World(gridZ));
                    normals[index]=new Vector3(-riseX,1,-riseZ).normalized;

                    Biome biome=IslandShape.BiomeFor(World(gridX),World(gridZ),height,Mathf.Sqrt(riseX*riseX+riseZ*riseZ));
                    Color color=ShapeFactory.Linear(Palette[biome]);
                    // Alpha tells the shader this is sand, which gets ripples and a wet edge.
                    color.a=biome==Biome.Beach||biome==Biome.Sea?1:0;
                    colors[index]=color;
                }

            var triangles=new int[ChunkCells*ChunkCells*6];
            int next=0;
            for(int z=0;z<ChunkCells;z++)
                for(int x=0;x<ChunkCells;x++)
                {
                    int corner=z*side+x;
                    triangles[next++]=corner;triangles[next++]=corner+side;triangles[next++]=corner+side+1;
                    triangles[next++]=corner;triangles[next++]=corner+side+1;triangles[next++]=corner+1;
                }

            var mesh=new Mesh{name="Ground "+chunkX/ChunkCells+","+chunkZ/ChunkCells};
            mesh.vertices=vertices;
            mesh.normals=normals;
            mesh.colors=colors;
            mesh.triangles=triangles;
            mesh.RecalculateBounds();
            owned.Add(mesh);

            var chunk=new GameObject(mesh.name);
            chunk.transform.SetParent(parent,false);
            chunk.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=chunk.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.On;
            chunk.AddComponent<MeshCollider>().sharedMesh=mesh;
        }

        static float World(int index){return index*CellSize-IslandShape.HalfSize;}
    }
}
