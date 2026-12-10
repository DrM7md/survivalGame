using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Builds Pine Valley and owns its parts: scenery, resources, the shelter site and campfires.
    /// Generation is deterministic (fixed seed), and saves depend on that: the order of the
    /// random draws and of the resource nodes below must stay exactly as it is.
    /// </summary>
    public sealed class ForestWorld : MonoBehaviour
    {
        const int Seed=4729;
        const float FireEdgeMargin=63,FireResourceClearance=1.2f;
        const string Meadow="#91AA62",Path="#B3AD77",Water="#77ABAA",ShoreStone="#A2AA91",Grass="#7E9F53",Flower="#E5CD88",Sky="#BCD2CC";
        static readonly Vector3 ShelterPosition=new Vector3(0,0,-3);

        Transform scenery;

        public ShapeFactory Shapes {get;private set;}
        public ResourceField Nodes {get;private set;}
        public ShelterSite Shelter {get;private set;}
        public Campfires Fires {get;private set;}
        public Color SkyColor {get;private set;}

        public void Generate(SurvivalRules rules)
        {
            Shapes=new ShapeFactory();
            SkyColor=ShapeFactory.Hex(Sky);
            scenery=new GameObject("Forest scenery").transform;
            scenery.SetParent(transform);
            Nodes=new ResourceField(Shapes,scenery,rules);
            Shelter=new ShelterSite(Shapes,transform,ShelterPosition);
            Fires=new Campfires(Shapes,transform);

            var random=new System.Random(Seed);
            BuildGround();
            BuildPath();
            BuildLake();
            PlaceStarterResources(random);
            ScatterResources(random);
            GrowMeadow(random);
            RestoreProgress(rules);
            BatchScenery();
        }

        void OnDestroy()
        {
            if(Shapes!=null)Shapes.Dispose();
        }

        /// <summary>An open spot: clear of the shelter, the world edge, the lake, resources and other fires.</summary>
        public bool CanPlaceFire(Vector3 point)
        {
            if(Shelter.BlocksFire(point))return false;
            if(Mathf.Abs(point.x)>FireEdgeMargin||Mathf.Abs(point.z)>FireEdgeMargin||Terrain.NearLake(point))return false;
            if(Nodes.Closest(point,FireResourceClearance)!=null)return false;
            return !Fires.TooCloseToAnother(point);
        }

        // ---------- Generation steps ----------

        void BuildGround()
        {
            var ground=Shapes.Primitive(PrimitiveType.Cube,scenery,new Vector3(0,-.22f,0),new Vector3(150,.4f,150),Meadow,true);
            ground.name="Meadow";
        }

        // A winding trail of flat stones running north to south.
        void BuildPath()
        {
            for(int i=-28;i<62;i++)
            {
                float z=i*1.15f,x=7+Mathf.Sin(i*.115f)*3.5f;
                Shapes.Detail(Shapes.Gem,scenery,new Vector3(x,-.07f,z),new Vector3(2.3f,.09f,1.65f),Path);
            }
        }

        // A shallow blue lake, with a necklace of shoreline stones.
        void BuildLake()
        {
            const int stones=26;
            Vector3 centre=Terrain.LakeCentre;
            Shapes.Primitive(PrimitiveType.Cylinder,scenery,new Vector3(centre.x,-.01f,centre.z),new Vector3(23,.025f,19),Water);
            for(int i=0;i<stones;i++)
            {
                float angle=i*Mathf.PI*2/stones;
                var position=new Vector3(centre.x+Mathf.Sin(angle)*11.8f,.13f,centre.z+Mathf.Cos(angle)*9.8f);
                Shapes.Detail(Shapes.Gem,scenery,position,new Vector3(.6f,.4f,.6f),ShoreStone);
            }
        }

        // Enough of everything within sight of the camp for the first day.
        void PlaceStarterResources(System.Random random)
        {
            Nodes.AddTree(new Vector3(-6,0,4),false,random);
            Nodes.AddTree(new Vector3(8,0,-6),true,random);
            Nodes.AddTree(new Vector3(-6,0,-8),true,random);
            Nodes.AddRock(new Vector3(-3,0,6));
            Nodes.AddBush(new Vector3(4,0,5));
            Nodes.AddBush(new Vector3(-4,0,-1));
        }

        void ScatterResources(System.Random random)
        {
            const float campClearingForTrees=11,campClearingForProps=8,leafyShare=.28f;
            for(int i=0;i<100;i++)
            {
                var point=new Vector3(random.Range(-60,60),0,random.Range(-60,60));
                if(point.magnitude<campClearingForTrees||Terrain.NearLake(point))continue;
                Nodes.AddTree(point,random.NextDouble()>leafyShare,random);
            }
            for(int i=0;i<28;i++)
            {
                var point=new Vector3(random.Range(-52,52),0,random.Range(-52,52));
                if(point.magnitude<campClearingForProps||Terrain.NearLake(point))continue;
                if(i%2==0)Nodes.AddRock(point);
                else Nodes.AddBush(point);
            }
        }

        void GrowMeadow(System.Random random)
        {
            const int tuftCount=4000,tuftsPerFlower=9;
            var tufts=new List<CombineInstance>();
            var flowers=new List<CombineInstance>();
            for(int i=0;i<tuftCount;i++)
            {
                var point=new Vector3(random.Range(-65,65),.18f,random.Range(-65,65));
                if(Terrain.NearLake(point)||Shelter.InClearing(point))continue;
                float scale=random.Range(.65f,1.4f);
                var lean=Quaternion.Euler(0,random.Range(0,360),random.Range(-15,15));
                tufts.Add(new CombineInstance{mesh=Shapes.Cone,transform=Matrix4x4.TRS(point,lean,new Vector3(.19f,.5f,.19f)*scale)});
                if(i%tuftsPerFlower==0)
                    flowers.Add(new CombineInstance{mesh=Shapes.Gem,transform=Matrix4x4.TRS(point+Vector3.up*.25f,Quaternion.identity,Vector3.one*.09f)});
            }
            Shapes.Merged("Meadow grasses",scenery,tufts,Grass);
            Shapes.Merged("Wildflowers",scenery,flowers,Flower);
        }

        void RestoreProgress(SurvivalRules rules)
        {
            for(int i=0;i<rules.Pieces;i++)Shelter.AddPiece(i);
            foreach(var fire in rules.Fires)Fires.Add(new Vector3(fire.x,0,fire.z));
        }

        // Static batching keeps each resource separately hideable once it is depleted.
        void BatchScenery()
        {
            foreach(Transform child in scenery.GetComponentsInChildren<Transform>())child.gameObject.isStatic=true;
            StaticBatchingUtility.Combine(scenery.gameObject);
        }
    }
}
