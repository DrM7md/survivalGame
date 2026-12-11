using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The thick grass close to the camera. Covering the whole island that densely would take
    /// millions of blades, so instead one small square of tufts is repeated on a grid that
    /// follows the camera. The Lit shader stands every tuft on the ground beneath it and decides
    /// how tall it grows, reading both from the ground map baked here; with distance the tufts
    /// thin out and shrink away, leaving the sparser grass of <see cref="Meadow"/>.
    /// </summary>
    public sealed class GrassCarpet : MonoBehaviour
    {
        const int Seed=7718;
        const float TileSize=8;
        // How many tufts a square metre holds, and how many tiles reach out from the camera's own.
        const float Tufts=22,MobileTufts=5;
        const int Reach=4,MobileReach=2;
        // The share of the reach within which the carpet is still at full thickness.
        const float FullShare=.4f;
        // Grass outside the meadow's drifts is thinner, not absent, so the ground never looks bald up close.
        const float BetweenDrifts=.7f;
        // The tile's bounds must hold any ground it may be stood on.
        const float LowestGround=-2,HighestGround=90;
        // The ground map has one texel per ground vertex, so grass and ground agree on the height.
        const float CellSize=IslandTerrain.CellSize;
        const int MapSize=(int)(IslandShape.HalfSize*2/CellSize)+1;

        static readonly int GroundMapProperty=Shader.PropertyToID("_WildGroundMap"),GroundMapAreaProperty=Shader.PropertyToID("_WildGroundMapArea");
        static readonly int CarpetProperty=Shader.PropertyToID("_Carpet"),CarpetFadeProperty=Shader.PropertyToID("_CarpetFade"),CarpetReachProperty=Shader.PropertyToID("_WildCarpetReach");

        Mesh tile;
        Texture2D groundMap;
        Transform[] tiles;
        Transform eye;
        int reach,centreX=int.MinValue,centreZ;

        /// <param name="isClear">Spots to leave bare, such as the camp plot.</param>
        public void Initialize(ShapeFactory shapes,System.Func<Vector3,bool> isClear)
        {
            bool mobile=Application.isMobilePlatform;
            reach=mobile?MobileReach:Reach;
            groundMap=BuildGroundMap(isClear);
            Shader.SetGlobalTexture(GroundMapProperty,groundMap);
            float corner=-IslandShape.HalfSize-CellSize/2;
            // xy = the world position of the map's corner, z = 1 / its width in metres, w = metres per texel.
            Shader.SetGlobalVector(GroundMapAreaProperty,new Vector4(corner,corner,1/(CellSize*MapSize),CellSize));

            // The ground shader reads the same distances, to paint far grass where the carpet thins.
            var fade=new Vector4(reach*TileSize*FullShare,reach*TileSize,0,0);
            Shader.SetGlobalVector(CarpetReachProperty,fade);
            var material=shapes.Variant("Grass carpet");
            material.SetFloat(CarpetProperty,1);
            material.SetVector(CarpetFadeProperty,fade);

            tile=BuildTile(mobile?MobileTufts:Tufts);
            int side=reach*2+1;
            tiles=new Transform[side*side];
            for(int i=0;i<tiles.Length;i++)tiles[i]=shapes.Show(tile,"Grass tile",transform,false,material).transform;
        }

        void OnDestroy()
        {
            Destroy(tile);
            Destroy(groundMap);
        }

        // Tiles only ever move by whole tiles, so the grass stays put while the camera travels over it.
        void LateUpdate()
        {
            if(eye==null)
            {
                var view=Camera.main;
                if(view==null)return;
                eye=view.transform;
            }
            Vector3 position=eye.position;
            int x=Mathf.FloorToInt(position.x/TileSize),z=Mathf.FloorToInt(position.z/TileSize);
            if(x==centreX&&z==centreZ)return;
            centreX=x;
            centreZ=z;
            int side=reach*2+1;
            for(int i=0;i<tiles.Length;i++)
                tiles[i].position=new Vector3((x-reach+i%side)*TileSize,0,(z-reach+i/side)*TileSize);
        }

        // One square of tufts rooted in flat ground at height zero. Each tuft's rank, spread evenly
        // from 0 to 1, travels in its wind phase: the shader drops the highest ranks first
        // wherever grass should be thinner.
        static Mesh BuildTile(float tuftsPerSquareMetre)
        {
            var random=new System.Random(Seed);
            var builder=new MeshBuilder();
            int count=Mathf.RoundToInt(TileSize*TileSize*tuftsPerSquareMetre);
            for(int tuft=0;tuft<count;tuft++)
            {
                var root=new Vector3(random.Range(0,TileSize),-Meadow.RootDepth,random.Range(0,TileSize));
                Meadow.AddTuft(builder,random,root,false,tuft/(float)count*Mathf.PI*2);
            }
            var mesh=builder.Build("Grass tile");
            mesh.bounds=new Bounds(new Vector3(TileSize/2,(LowestGround+HighestGround)/2,TileSize/2),new Vector3(TileSize+2,HighestGround-LowestGround,TileSize+2));
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Red = height of the ground, green = how thickly grass grows there (0 to 1).
        static Texture2D BuildGroundMap(System.Func<Vector3,bool> isClear)
        {
            // One extra sample past every edge, so slopes can be measured at the border too.
            var heights=new float[MapSize+2,MapSize+2];
            for(int z=-1;z<=MapSize;z++)
                for(int x=-1;x<=MapSize;x++)
                    heights[x+1,z+1]=IslandShape.Height(World(x),World(z));

            var pixels=new Color[MapSize*MapSize];
            for(int z=0;z<MapSize;z++)
                for(int x=0;x<MapSize;x++)
                {
                    float height=heights[x+1,z+1];
                    float riseX=(heights[x+2,z+1]-heights[x,z+1])/(2*CellSize),riseZ=(heights[x+1,z+2]-heights[x+1,z])/(2*CellSize);
                    float worldX=World(x),worldZ=World(z);
                    float cover=Meadow.Cover(worldX,worldZ,height,Mathf.Sqrt(riseX*riseX+riseZ*riseZ),out Biome biome);
                    // The beach keeps only its scattered dune grass.
                    if(biome==Biome.Beach||isClear(new Vector3(worldX,height,worldZ)))cover=0;
                    else if(!Meadow.InDrift(worldX,worldZ))cover*=BetweenDrifts;
                    pixels[z*MapSize+x]=new Color(height,cover,0,0);
                }

            var map=new Texture2D(MapSize,MapSize,TextureFormat.RGHalf,false,true){name="Ground map",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            map.SetPixels(pixels);
            map.Apply(false,true);
            return map;
        }

        static float World(int index){return index*CellSize-IslandShape.HalfSize;}
    }
}
