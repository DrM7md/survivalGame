using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Builds the island and owns its parts: ground, sea, sky dressing, plants, resources, the
    /// shelter site and campfires. Generation is deterministic (fixed seed), and saves depend on
    /// that: the order of the random draws and of the resource nodes below must not change.
    /// </summary>
    public sealed class IslandWorld : MonoBehaviour
    {
        const int Seed=4729;
        const float FireResourceClearance=1.2f,FireDryHeight=.6f,FireMaxSlope=.45f;
        // The wind blows towards the north-east; x and z of a unit vector.
        static readonly Vector2 WindDirection=new Vector2(.8f,.6f);
        const float WindStrength=1;
        static readonly int WindProperty=Shader.PropertyToID("_WildWind");

        DetailTextures details;
        IslandTerrain terrain;
        Sea sea;
        Flora flora;
        Meadow meadow;

        public ShapeFactory Shapes {get;private set;}
        public ResourceField Nodes {get;private set;}
        public ShelterSite Shelter {get;private set;}
        public Campfires Fires {get;private set;}
        public ChipBurst Chips {get;private set;}
        public TargetMarker Marker {get;private set;}

        public void Generate(SurvivalRules rules)
        {
            Shapes=new ShapeFactory();
            Shader.SetGlobalVector(WindProperty,new Vector4(WindDirection.x,WindDirection.y,WindStrength,0));

            details=new DetailTextures();
            terrain=new IslandTerrain();
            terrain.Build(Child("Ground"));
            sea=new Sea();
            sea.Build(transform);
            Child("Clouds").gameObject.AddComponent<Clouds>().Initialize(Shapes,WindDirection);

            flora=new Flora(Shapes,Application.isMobilePlatform);
            Nodes=new ResourceField(Shapes,flora,Child("Resource nodes"),rules);
            Chips=Child("Chips").gameObject.AddComponent<ChipBurst>();
            Chips.Initialize(Shapes);
            Marker=Child("Target marker").gameObject.AddComponent<TargetMarker>();
            Marker.Initialize(Shapes);
            Shelter=new ShelterSite(Shapes,transform,OnGround(IslandShape.CampX,IslandShape.CampZ));
            Fires=new Campfires(Shapes,transform);

            var random=new System.Random(Seed);
            PlaceStarterResources(random);
            ScatterResources(random);
            ScatterBoulders();
            meadow=new Meadow();
            meadow.Grow(Shapes,Child("Grass"),Shelter.InClearing);
            RestoreProgress(rules);
        }

        void OnDestroy()
        {
            details?.Dispose();
            terrain?.Dispose();
            sea?.Dispose();
            flora?.Dispose();
            meadow?.Dispose();
            Shapes?.Dispose();
        }

        /// <summary>The point on the ground at these map coordinates.</summary>
        public static Vector3 OnGround(float x,float z){return new Vector3(x,IslandShape.Height(x,z),z);}

        /// <summary>A dry, fairly level spot clear of the shelter, resources and other fires.</summary>
        public bool CanPlaceFire(Vector3 point)
        {
            if(IslandShape.Height(point.x,point.z)<FireDryHeight||IslandShape.Slope(point.x,point.z)>FireMaxSlope)return false;
            if(Shelter.BlocksFire(point))return false;
            if(Nodes.Closest(point,FireResourceClearance)!=null)return false;
            return !Fires.TooCloseToAnother(point);
        }

        // ---------- Generation steps ----------

        Transform Child(string name)
        {
            var child=new GameObject(name).transform;
            child.SetParent(transform,false);
            return child;
        }

        // Enough of everything within sight of the camp for the first day.
        void PlaceStarterResources(System.Random random)
        {
            float x=IslandShape.CampX,z=IslandShape.CampZ;
            Nodes.AddTree(OnGround(x-8,z+5),flora.LeafyTrees,random);
            Nodes.AddTree(OnGround(x+9,z+2),flora.Pines,random);
            Nodes.AddTree(OnGround(x-7,z-7),flora.Palms,random);
            Nodes.AddRock(OnGround(x-4,z+8),random);
            Nodes.AddBush(OnGround(x+6,z+7),random);
            Nodes.AddBush(OnGround(x+8,z-5),random);
        }

        // Throws darts at the map; what a dart grows into depends on the ground it lands on.
        void ScatterResources(System.Random random)
        {
            const int attempts=5600;
            const float campClearing=12,spawnClearing=5,spacing=2.6f,maxSlope=.8f,palmMinHeight=.75f;
            float edge=IslandShape.HalfSize-4;
            for(int attempt=0;attempt<attempts;attempt++)
            {
                float x=random.Range(-edge,edge),z=random.Range(-edge,edge);
                float roll=(float)random.NextDouble();
                float height=IslandShape.Height(x,z);
                if(height<palmMinHeight)continue;
                float slope=IslandShape.Slope(x,z);
                if(slope>maxSlope)continue;
                if(Near(x,z,IslandShape.CampX,IslandShape.CampZ,campClearing)||Near(x,z,IslandShape.SpawnX,IslandShape.SpawnZ,spawnClearing))continue;
                var point=new Vector3(x,height,z);
                if(Nodes.Closest(point,spacing)!=null)continue;

                switch(IslandShape.BiomeFor(x,z,height,slope))
                {
                    case Biome.Beach:
                        if(roll<.3f)Nodes.AddTree(point,flora.Palms,random);
                        else if(roll<.36f)Nodes.AddRock(point,random);
                        break;
                    case Biome.Meadow:
                        if(roll<.1f)Nodes.AddTree(point,flora.LeafyTrees,random);
                        else if(roll<.2f)Nodes.AddBush(point,random);
                        else if(roll<.25f)Nodes.AddRock(point,random);
                        break;
                    case Biome.Forest:
                        if(roll<.5f)Nodes.AddTree(point,flora.Pines,random);
                        else if(roll<.75f)Nodes.AddTree(point,flora.LeafyTrees,random);
                        else if(roll<.82f)Nodes.AddBush(point,random);
                        else if(roll<.87f)Nodes.AddRock(point,random);
                        break;
                    case Biome.Highland:
                        if(roll<.3f)Nodes.AddTree(point,flora.Pines,random);
                        else if(roll<.55f)Nodes.AddRock(point,random);
                        break;
                    case Biome.Peak:
                        if(roll<.2f)Nodes.AddRock(point,random);
                        break;
                }
            }
        }

        // Scenery rocks, thickest on the high ground. They use their own dice so that adding or
        // removing them never changes where the resources are.
        void ScatterBoulders()
        {
            const int attempts=900,seedOffset=77;
            const float campClearing=16,spawnClearing=7,spacing=3.5f,minHeight=.3f;
            var random=new System.Random(Seed+seedOffset);
            Transform parent=Child("Boulders");
            float edge=IslandShape.HalfSize-4;
            for(int attempt=0;attempt<attempts;attempt++)
            {
                float x=random.Range(-edge,edge),z=random.Range(-edge,edge),roll=(float)random.NextDouble();
                float yaw=random.Range(0,360),scale=random.Range(.6f,1.25f);
                float height=IslandShape.Height(x,z);
                if(height<minHeight)continue;
                if(Near(x,z,IslandShape.CampX,IslandShape.CampZ,campClearing)||Near(x,z,IslandShape.SpawnX,IslandShape.SpawnZ,spawnClearing))continue;
                float chance,slope=IslandShape.Slope(x,z);
                switch(IslandShape.BiomeFor(x,z,height,slope))
                {
                    case Biome.Cliff:chance=.55f;break;
                    case Biome.Peak:chance=.45f;break;
                    case Biome.Highland:chance=.3f;break;
                    case Biome.Beach:chance=.1f;break;
                    case Biome.Forest:chance=.06f;break;
                    default:chance=.03f;break;
                }
                // Sunk into the ground, deeper on a slope, so the flat underside never shows.
                var point=new Vector3(x,height-(.25f+slope*2)*scale,z);
                if(roll>chance||Nodes.Closest(point,spacing)!=null)continue;
                random.Pick(flora.Boulders).Place(Shapes,"Boulder",parent,point,yaw,scale);
            }
        }

        static bool Near(float x,float z,float otherX,float otherZ,float distance)
        {
            return (x-otherX)*(x-otherX)+(z-otherZ)*(z-otherZ)<distance*distance;
        }

        void RestoreProgress(SurvivalRules rules)
        {
            for(int i=0;i<rules.Pieces;i++)Shelter.AddPiece(i);
            foreach(var fire in rules.Fires)Fires.Add(OnGround(fire.x,fire.z));
        }
    }
}
