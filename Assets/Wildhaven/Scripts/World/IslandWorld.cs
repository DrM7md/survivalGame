using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Builds the island and owns its parts: ground, sea, sky dressing, plants, resources and
    /// whatever the player has built. Generation is deterministic (fixed seed), and saves depend on
    /// that: the order of the random draws and of the resource nodes below must not change.
    /// </summary>
    public sealed class IslandWorld : MonoBehaviour
    {
        const int Seed=4729;
        // Half the side of the trampled square at the camp plot where no grass grows.
        const float CampClearing=2.4f;
        // The wind blows towards the north-east; x and z of a unit vector.
        static readonly Vector2 WindDirection=new Vector2(.8f,.6f);
        const float WindStrength=1;
        static readonly int WindProperty=Shader.PropertyToID("_WildWind");

        DetailTextures details;
        IslandTerrain terrain;
        Sea sea;
        Flora flora;
        Meadow meadow;
        GrassCarpet carpet;

        public ShapeFactory Shapes {get;private set;}
        public ResourceField Nodes {get;private set;}
        public Structures Structures {get;private set;}
        public Campfires Fires {get;private set;}
        public ChipBurst Chips {get;private set;}
        /// <summary>Sand kicked up by footsteps on the beach.</summary>
        public ChipBurst Dust {get;private set;}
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

            flora=new Flora(Shapes,Application.isMobilePlatform);
            Nodes=new ResourceField(Shapes,flora,Child("Resource nodes"),rules);
            Chips=Child("Chips").gameObject.AddComponent<ChipBurst>();
            Chips.Initialize(Shapes,BurstStyle.Chips);
            Dust=Child("Dust").gameObject.AddComponent<ChipBurst>();
            Dust.Initialize(Shapes,BurstStyle.Dust);
            Marker=Child("Target marker").gameObject.AddComponent<TargetMarker>();
            Marker.Initialize(Shapes);
            Fires=new Campfires(Shapes);
            Structures=new Structures(Shapes,Child("Structures"),Fires,Application.isMobilePlatform);

            var random=new System.Random(Seed);
            PlaceStarterResources(random);
            ScatterResources(random);
            ScatterBoulders();
            meadow=new Meadow();
            meadow.Grow(Shapes,Child("Grass"),InCampClearing);
            carpet=Child("Grass carpet").gameObject.AddComponent<GrassCarpet>();
            carpet.Initialize(Shapes,InCampClearing);
            RestoreProgress(rules);
        }

        void LateUpdate()
        {
            Structures?.Tick();
        }

        void OnDestroy()
        {
            details?.Dispose();
            terrain?.Dispose();
            sea?.Dispose();
            flora?.Dispose();
            meadow?.Dispose();
            Structures?.Dispose();
            Shapes?.Dispose();
        }

        /// <summary>The point on the ground at these map coordinates.</summary>
        public static Vector3 OnGround(float x,float z){return new Vector3(x,IslandShape.Height(x,z),z);}

        // The level plot a short walk from the beach, kept bare as an obvious first place to build.
        static bool InCampClearing(Vector3 point)
        {
            return Mathf.Abs(point.x-IslandShape.CampX)<CampClearing&&Mathf.Abs(point.z-IslandShape.CampZ)<CampClearing;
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
            Nodes.AddLeafyTree(OnGround(x-8,z+5),random);
            Nodes.AddPine(OnGround(x+9,z+2),random);
            Nodes.AddPalm(OnGround(x-7,z-7),random);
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
                        if(roll<.3f)Nodes.AddPalm(point,random);
                        else if(roll<.36f)Nodes.AddRock(point,random);
                        break;
                    case Biome.Meadow:
                        if(roll<.1f)Nodes.AddLeafyTree(point,random);
                        else if(roll<.2f)Nodes.AddBush(point,random);
                        else if(roll<.25f)Nodes.AddRock(point,random);
                        break;
                    case Biome.Forest:
                        if(roll<.5f)Nodes.AddPine(point,random);
                        else if(roll<.75f)Nodes.AddLeafyTree(point,random);
                        else if(roll<.82f)Nodes.AddBush(point,random);
                        else if(roll<.87f)Nodes.AddRock(point,random);
                        break;
                    case Biome.Highland:
                        if(roll<.3f)Nodes.AddPine(point,random);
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
            // How far a boulder is buried, as a share of its radius, and how fully it leans with the slope.
            const float buried=.4f,leaning=.85f;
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
                var point=new Vector3(x,height,z);
                if(roll>chance||Nodes.Closest(point,spacing)!=null)continue;
                // Tipped to lie along the slope and sunk in square to it, a boulder reads as
                // rock breaking through the mountainside rather than a stone set down on top.
                Prop boulder=random.Pick(flora.Boulders);
                IslandShape.Gradient(x,z,out float riseX,out float riseZ);
                Vector3 outward=Vector3.Slerp(Vector3.up,new Vector3(-riseX,1,-riseZ).normalized,leaning);
                var rotation=Quaternion.FromToRotation(Vector3.up,outward)*Quaternion.Euler(0,yaw,0);
                boulder.Place(Shapes,"Boulder",parent,point-outward*(buried*boulder.ColliderRadius*scale),rotation,scale);
            }
        }

        static bool Near(float x,float z,float otherX,float otherZ,float distance)
        {
            return (x-otherX)*(x-otherX)+(z-otherZ)*(z-otherZ)<distance*distance;
        }

        void RestoreProgress(SurvivalRules rules)
        {
            foreach(var piece in rules.Structures)Structures.Add(piece);
        }
    }
}
