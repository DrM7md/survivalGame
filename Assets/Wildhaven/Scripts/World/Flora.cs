using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// A ready-made plant or rock: its meshes and the numbers gameplay needs about it.
    /// This is the seam between "what a tree looks like" and the rest of the game. Anything that
    /// can fill in these fields, whether built in code by <see cref="Flora"/> or loaded from an
    /// imported model, can be placed, struck and harvested.
    /// </summary>
    public sealed class Prop
    {
        // Share of the screen height an instance must cover to be drawn in full detail, and
        // below which it is not drawn at all.
        const float FullDetailShare=.2f,HiddenShare=.006f;

        public Mesh Mesh;
        /// <summary>A lighter version drawn at a distance. May be null.</summary>
        public Mesh FarMesh;
        /// <summary>Height above the ground of the spot the survivor aims at and strikes.</summary>
        public float AimHeight;
        /// <summary>How far it tips when struck, in degrees.</summary>
        public float WobbleDegrees;
        public string ChipColor;
        /// <summary>The material it is drawn with. Null for the plain vertex-coloured one.</summary>
        public Material Surface;
        /// <summary>Blocking shape: an upright capsule, or a ball when the height is zero.</summary>
        public float ColliderRadius,ColliderHeight;

        /// <summary>Puts one instance into the world, with its distance version and its collider.</summary>
        public Transform Place(ShapeFactory shapes,string name,Transform parent,Vector3 position,float yaw,float scale)
        {
            return Place(shapes,name,parent,position,Quaternion.Euler(0,yaw,0),scale);
        }

        /// <summary>The same, for an instance that does not stand upright.</summary>
        public Transform Place(ShapeFactory shapes,string name,Transform parent,Vector3 position,Quaternion rotation,float scale)
        {
            var root=Show(shapes,name,parent,Mesh,FarMesh,Surface);
            root.SetPositionAndRotation(position,rotation);
            root.localScale=Vector3.one*scale;
            AddCollider(root.gameObject);
            return root;
        }

        /// <summary>
        /// A scene object that draws a mesh up close, its lighter version at a distance and nothing
        /// once it is too small to matter. Without a far mesh the one mesh is always drawn.
        /// </summary>
        public static Transform Show(ShapeFactory shapes,string name,Transform parent,Mesh mesh,Mesh farMesh,Material surface=null)
        {
            var near=shapes.Show(mesh,name,parent,true,surface);
            var root=near.transform;
            if(farMesh==null)return root;
            var far=shapes.Show(farMesh,"Far",root,true,surface);
            var levels=root.gameObject.AddComponent<LODGroup>();
            levels.SetLODs(new[]{new LOD(FullDetailShare,new Renderer[]{near}),new LOD(HiddenShare,new Renderer[]{far})});
            levels.RecalculateBounds();
            return root;
        }

        void AddCollider(GameObject instance)
        {
            if(ColliderHeight<=0)
            {
                var ball=instance.AddComponent<SphereCollider>();
                ball.center=Vector3.up*ColliderRadius*.6f;
                ball.radius=ColliderRadius;
                return;
            }
            var trunk=instance.AddComponent<CapsuleCollider>();
            trunk.center=Vector3.up*ColliderHeight/2;
            trunk.height=ColliderHeight;
            trunk.radius=ColliderRadius;
        }
    }

    /// <summary>
    /// Builds the island's plants and rocks. A few variants of each kind are made once and then
    /// shared by every instance in the world, so hundreds of trees cost only a handful of meshes.
    /// Every variant is built twice from the same recipe: finely for up close, coarsely for far away.
    /// </summary>
    public sealed class Flora
    {
        const int VariantsPerKind=5,Seed=9051;
        const float Circle=Mathf.PI*2,BelowGround=.35f;
        const string Bark="#7A5740",BarkDark="#4E3A2C",PineBark="#6B4A38",PalmBark="#A58A63",PalmBarkDark="#6F5A40",WoodChip="#C3A677";
        const string PineInner="#24503A",PineTips="#4E8A56",PineTipsWarm="#5C8F4E",PineUnder="#173426";
        const string LeafShade="#3C5E30",LeafLight="#86A94E",LeafDeep="#6F9A48",LeafWarm="#9DAE55";
        const string FrondRib="#7FA64B",FrondEdge="#4A8540",FrondEdgeDark="#3D7238",Coconut="#5F4630";
        const string Rock="#9AA39A",RockDark="#5F6763",RockWarm="#A8A294",RockPale="#B5B8B0",Moss="#6F8A4A";
        const string BushShade="#35542F",BushLight="#6C9350",Berry="#8A5F97";
        // Boulders are the colour of the ground on a cliff, and the shader mixes the mountain's
        // layered rock into them by this share, much as it does for the cliff itself.
        const string BoulderUnder="#5C584F";
        const float BoulderRockShare=.85f;
        static readonly string[] StoneTops={Rock,RockWarm,RockPale},BoulderTops={IslandTerrain.CliffColor};
        static readonly int RockProperty=Shader.PropertyToID("_Rock");

        readonly ShapeFactory shapes;
        readonly Material mountainRock;
        readonly MeshBuilder builder=new MeshBuilder();
        readonly List<Mesh> owned=new List<Mesh>();
        readonly List<Vector3> path=new List<Vector3>();
        readonly List<float> radii=new List<float>();
        readonly List<Vector4> cuts=new List<Vector4>();

        public Prop[] Pines {get;}
        public Prop[] LeafyTrees {get;}
        public Prop[] Palms {get;}
        public Prop[] Rocks {get;}
        public Prop[] Bushes {get;}
        /// <summary>Big rocks that are scenery only: they block the way but cannot be mined.</summary>
        public Prop[] Boulders {get;}

        /// <param name="lowDetail">For weaker devices: only the coarse version of everything is built and drawn.</param>
        public Flora(ShapeFactory shapes,bool lowDetail)
        {
            this.shapes=shapes;
            mountainRock=shapes.Variant("Mountain rock");
            mountainRock.SetFloat(RockProperty,BoulderRockShare);
            Mesh fineBall=LowPolyMeshes.Sphere(2),coarseBall=LowPolyMeshes.Sphere(1),rockBall=LowPolyMeshes.Sphere(3);
            var fine=new Tessellation{Ball=fineBall,RockBall=rockBall,TubeSides=8,TubeRings=7,FrondSegments=8,SkirtPoints=9};
            var coarse=new Tessellation{Ball=coarseBall,RockBall=coarseBall,TubeSides=5,TubeRings=4,FrondSegments=4,SkirtPoints=6};
            if(lowDetail)fine=null;

            Pines=Variants(0,fine,coarse,Pine);
            LeafyTrees=Variants(1,fine,coarse,LeafyTree);
            Palms=Variants(2,fine,coarse,Palm);
            Rocks=Variants(3,fine,coarse,RockPile);
            Bushes=Variants(4,fine,coarse,BerryBush);
            Boulders=Variants(5,fine,coarse,Boulder);

            Object.Destroy(fineBall);
            Object.Destroy(coarseBall);
            Object.Destroy(rockBall);
        }

        public void Dispose()
        {
            foreach(var mesh in owned)Object.Destroy(mesh);
            owned.Clear();
        }

        // Both versions of a variant start from the same seed, so they are the same plant.
        // Recipes must therefore draw the same random numbers whatever the tessellation.
        Prop[] Variants(int kind,Tessellation fine,Tessellation coarse,System.Func<System.Random,Tessellation,Prop> build)
        {
            var variants=new Prop[VariantsPerKind];
            for(int i=0;i<VariantsPerKind;i++)
            {
                int seed=Seed+kind*97+i;
                var far=build(new System.Random(seed),coarse);
                if(fine==null){variants[i]=far;continue;}
                variants[i]=build(new System.Random(seed),fine);
                variants[i].FarMesh=far.Mesh;
            }
            return variants;
        }

        // ---------- The kinds ----------

        Prop Pine(System.Random random,Tessellation detail)
        {
            float height=random.Range(6.5f,9.5f),trunkHeight=height*.93f;
            int tiers=random.Next(6,9);
            Vector3 lean=Sideways(random,random.Range(0,.4f));
            Trunk(detail,trunkHeight,.21f,.04f,lean,Vector3.zero,ShapeFactory.Linear(BarkDark),ShapeFactory.Linear(PineBark));

            float lowest=height*random.Range(.2f,.28f),spacing=(height-lowest)/tiers,phase=random.Range(0,6f);
            Color inner=Leaf(PineInner),under=Leaf(PineUnder),tips=Leaf(random.Next(2)==0?PineTips:PineTipsWarm);
            for(int tier=0;tier<tiers;tier++)
            {
                float along=tier/(float)(tiers-1),y=lowest+spacing*tier;
                float radius=Mathf.Lerp(2.15f,.5f,Mathf.Pow(along,.85f))*random.Range(.88f,1.1f);
                Vector3 centre=TrunkPoint(trunkHeight,lean,Vector3.zero,y/trunkHeight);
                PlantShapes.PineSkirt(builder,centre,radius,spacing*1.9f,detail.SkirtPoints,random.Range(0,Circle),inner,tips,under,.035f*radius,phase+tier);
            }
            return Finish("Pine",height,.3f,TreeProp(height));
        }

        Prop LeafyTree(System.Random random,Tessellation detail)
        {
            float height=random.Range(3.4f,4.8f);
            Vector3 lean=Sideways(random,random.Range(0,.6f)),bow=Sideways(random,random.Range(0,.25f));
            Color barkLow=ShapeFactory.Linear(BarkDark),barkHigh=ShapeFactory.Linear(Bark);
            Trunk(detail,height,.27f,.13f,lean,bow,barkLow,barkHigh);

            Color shade=Leaf(LeafShade),light=Leaf(random.Pick(new[]{LeafLight,LeafDeep,LeafWarm})),other=Leaf(LeafLight);
            Vector3 top=TrunkPoint(height,lean,bow,1);
            int branches=random.Next(3,5);
            float turn=random.Range(0,Circle);
            for(int branch=0;branch<branches;branch++)
            {
                float angle=turn+branch*Circle/branches+random.Range(-.3f,.3f);
                var outward=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                Vector3 from=TrunkPoint(height,lean,bow,random.Range(.6f,.8f));
                Vector3 tip=from+outward*random.Range(1.1f,1.8f)+Vector3.up*random.Range(.9f,1.6f);
                Branch(detail,from,tip,.1f,.04f,barkHigh);
                Clump(detail,random,tip,random.Range(1,1.35f),shade,light,other);
                Clump(detail,random,tip+outward*random.Range(.3f,.7f)+Vector3.up*random.Range(-.3f,.3f),random.Range(.7f,1),shade,light,other);
            }
            Clump(detail,random,top+Vector3.up*random.Range(.8f,1.3f),random.Range(1.2f,1.6f),shade,light,other);
            Clump(detail,random,top+Sideways(random,random.Range(.3f,.8f))+Vector3.up*.3f,random.Range(.9f,1.2f),shade,light,other);
            // Small outlying tufts break up the outline of the crown.
            for(int tuft=0;tuft<4;tuft++)
                Clump(detail,random,top+Sideways(random,random.Range(1.4f,2.3f))+Vector3.up*random.Range(.2f,1.9f),random.Range(.45f,.7f),shade,light,other);
            return Finish("Leafy tree",height+2.5f,.22f,TreeProp(height));
        }

        Prop Palm(System.Random random,Tessellation detail)
        {
            float height=random.Range(6,8.5f);
            Vector3 lean=Sideways(random,random.Range(.8f,2));
            Trunk(detail,height,.2f,.13f,lean,Vector3.zero,ShapeFactory.Linear(PalmBarkDark),ShapeFactory.Linear(PalmBark));
            Vector3 top=TrunkPoint(height,lean,Vector3.zero,1);

            int fronds=random.Next(11,14);
            Color rib=Leaf(FrondRib);
            for(int frond=0;frond<fronds;frond++)
            {
                float angle=frond*Circle/fronds+random.Range(-.2f,.2f);
                // Every fourth frond is a young one, short and still pointing up.
                bool young=frond%4==3;
                float length=young?random.Range(1.6f,2.1f):random.Range(2.7f,3.5f);
                float lift=young?random.Range(.9f,1.3f):random.Range(.25f,.6f),droop=young?random.Range(.3f,.5f):random.Range(.7f,1.1f);
                PlantShapes.Frond(builder,top+Vector3.up*.1f,new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle)),length,young?.5f:.85f,lift,droop,
                    detail.FrondSegments,rib,Leaf(frond%2==0?FrondEdge:FrondEdgeDark),.28f,random.Range(0,6f));
            }
            for(int nut=0;nut<3;nut++)
                builder.Add(shapes.Gem,top+new Vector3(Mathf.Sin(nut*2.1f)*.22f,-.2f,Mathf.Cos(nut*2.1f)*.22f),Quaternion.identity,
                    Vector3.one*.17f,ShapeFactory.Linear(Coconut));
            return Finish("Palm",height,.4f,TreeProp(height));
        }

        Prop RockPile(System.Random random,Tessellation detail)
        {
            float size=random.Range(.8f,1.25f);
            Stone(detail,random,Vector3.zero,size,RockDark,StoneTops,true);
            int extras=random.Next(1,3);
            for(int extra=0;extra<extras;extra++)
                Stone(detail,random,Sideways(random,.85f*size),size*random.Range(.35f,.55f),RockDark,StoneTops,true);
            return Finish("Rock",1,0,new Prop{AimHeight=.45f*size,WobbleDegrees=2,ChipColor=Rock,ColliderRadius=.7f*size});
        }

        Prop Boulder(System.Random random,Tessellation detail)
        {
            float size=random.Range(1.8f,3.4f);
            Stone(detail,random,Vector3.zero,size,BoulderUnder,BoulderTops,false);
            Stone(detail,random,Sideways(random,.8f*size),size*random.Range(.4f,.6f),BoulderUnder,BoulderTops,false);
            return Finish("Boulder",1,0,new Prop{ColliderRadius=.8f*size,Surface=mountainRock});
        }

        Prop BerryBush(System.Random random,Tessellation detail)
        {
            int clumps=random.Next(5,8);
            Color shade=Leaf(BushShade),light=Leaf(BushLight);
            for(int clump=0;clump<clumps;clump++)
            {
                float angle=clump*Circle/clumps,spread=random.Range(.25f,.5f),size=random.Range(.38f,.55f);
                var centre=new Vector3(Mathf.Sin(angle)*spread,random.Range(.35f,.75f),Mathf.Cos(angle)*spread);
                PlantShapes.Blob(builder,detail.Ball,centre,new Vector3(size,size*.85f,size),Turned(random),.25f,random.Next(1000),shade,light,.04f,random.Range(0,6f));
            }
            for(int berry=0;berry<12;berry++)
            {
                float angle=berry*2.4f,ring=random.Range(.6f,.9f);
                builder.Add(shapes.Gem,new Vector3(Mathf.Sin(angle)*ring,random.Range(.4f,1),Mathf.Cos(angle)*ring),Quaternion.identity,
                    Vector3.one*.085f,ShapeFactory.Linear(Berry),.04f);
            }
            return Finish("Berry bush",1.3f,.05f,new Prop{AimHeight=.65f,WobbleDegrees=8,ChipColor=Berry,ColliderRadius=.55f});
        }

        // ---------- Shared pieces ----------

        // Where the middle of a trunk is at a share of its height: it leans more the higher it
        // goes, may bow sideways in the middle, and starts a little underground so that no gap
        // shows on a slope.
        static Vector3 TrunkPoint(float height,Vector3 lean,Vector3 bow,float along)
        {
            return lean*(along*along)+bow*Mathf.Sin(along*Mathf.PI)+Vector3.up*Mathf.Lerp(-BelowGround,height,along);
        }

        void Trunk(Tessellation detail,float height,float baseRadius,float topRadius,Vector3 lean,Vector3 bow,Color low,Color high)
        {
            path.Clear();
            radii.Clear();
            for(int ring=0;ring<=detail.TubeRings;ring++)
            {
                float along=ring/(float)detail.TubeRings;
                path.Add(TrunkPoint(height,lean,bow,along));
                // The trunk flares out where it meets the ground.
                radii.Add(Mathf.Lerp(baseRadius,topRadius,along)*(1+.7f*Mathf.Exp(-along*9)));
            }
            PlantShapes.Tube(builder,path,radii,detail.TubeSides,low,high);
        }

        void Branch(Tessellation detail,Vector3 from,Vector3 to,float baseRadius,float tipRadius,Color color)
        {
            int rings=Mathf.Max(2,detail.TubeRings/2);
            path.Clear();
            radii.Clear();
            for(int ring=0;ring<=rings;ring++)
            {
                float along=ring/(float)rings;
                path.Add(Vector3.Lerp(from,to,along)+Vector3.up*(Mathf.Sin(along*Mathf.PI)*.25f));
                radii.Add(Mathf.Lerp(baseRadius,tipRadius,along));
            }
            PlantShapes.Tube(builder,path,radii,Mathf.Max(4,detail.TubeSides-3),color,color);
        }

        // One mass of leaves, slightly squashed, dark below and in one of the tree's greens above.
        void Clump(Tessellation detail,System.Random random,Vector3 centre,float size,Color shade,Color light,Color other)
        {
            Color top=Color.Lerp(light,other,random.Range(0,.35f));
            PlantShapes.Blob(builder,detail.Ball,centre,new Vector3(size,size*.78f,size),Turned(random),.34f,random.Next(1000),shade,top,.07f,random.Range(0,6f));
        }

        // A stone: a lumpy ball with slices taken off it, which leaves the flat faces and
        // edges of broken rock. The first slice is the underside, so it sits on the ground.
        void Stone(Tessellation detail,System.Random random,Vector3 at,float size,string under,string[] tops,bool mossy)
        {
            var extent=new Vector3(random.Range(.85f,1.15f),random.Range(.55f,.8f),random.Range(.7f,1))*size;
            cuts.Clear();
            cuts.Add(new Vector4(0,-1,0,.45f));
            int slices=random.Next(3,6);
            for(int slice=0;slice<slices;slice++)
            {
                var facing=new Vector3(random.Range(-1,1f),random.Range(-.15f,1),random.Range(-1,1f)).normalized;
                cuts.Add(new Vector4(facing.x,facing.y,facing.z,random.Range(.55f,.85f)));
            }
            Color top=ShapeFactory.Linear(random.Pick(tops));
            // Some stones carry moss on top.
            float moss=random.Range(-.5f,.5f);
            if(mossy&&moss>0)top=Color.Lerp(top,ShapeFactory.Linear(Moss),moss);
            PlantShapes.Blob(builder,detail.RockBall,at+Vector3.up*(extent.y*.45f),extent,Turned(random),.16f,random.Next(1000),
                ShapeFactory.Linear(under),top,cuts:cuts);
        }

        static Prop TreeProp(float height)
        {
            return new Prop{AimHeight=1.05f,WobbleDegrees=3.5f,ChipColor=WoodChip,ColliderRadius=.3f,ColliderHeight=height*.7f};
        }

        Prop Finish(string name,float bendHeight,float bend,Prop prop)
        {
            prop.Mesh=builder.Build(name,bend,bendHeight);
            owned.Add(prop.Mesh);
            return prop;
        }

        // Vertex alpha 0 marks foliage for the Lit shader: dappled, and lit from behind by the sun.
        static Color Leaf(string hex)
        {
            Color color=ShapeFactory.Linear(hex);
            color.a=0;
            return color;
        }

        static Vector3 Sideways(System.Random random,float distance)
        {
            float angle=random.Range(0,Circle);
            return new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*distance;
        }

        static Quaternion Turned(System.Random random){return Quaternion.Euler(0,random.Range(0,360),0);}
    }

    public static class RandomExtensions
    {
        public static float Range(this System.Random random,float min,float max)
        {
            return (float)random.NextDouble()*(max-min)+min;
        }

        public static T Pick<T>(this System.Random random,T[] options){return options[random.Next(options.Length)];}
    }
}
