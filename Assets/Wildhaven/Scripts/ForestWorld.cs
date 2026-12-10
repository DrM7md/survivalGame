using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    public sealed class ForestWorld : MonoBehaviour
    {
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly List<ResourceNode> nodes = new List<ResourceNode>();
        readonly List<GameObject> pieces = new List<GameObject>();
        readonly List<Transform> flames = new List<Transform>();
        readonly List<Vector3> firePositions = new List<Vector3>();
        Transform shelter, scenery;
        Shader shader;
        Mesh cone, gem;
        int resourceId;
        public Vector3 ShelterPosition => new Vector3(0, 0, -3);
        public Color SkyColor { get; private set; }

        public void Generate(SurvivalRules rules)
        {
            shader = Resources.Load<Shader>("WildhavenLit");
            if (shader == null) throw new System.InvalidOperationException("WildhavenLit shader is missing from Resources.");
            cone = ConeMesh(); gem = GemMesh();
            scenery = new GameObject("Forest scenery").transform; scenery.SetParent(transform);
            var ground = Shape(PrimitiveType.Cube, scenery, new Vector3(0,-.22f,0),new Vector3(150,.4f,150),"#91AA62",true);
            ground.name="Meadow";
            var rng = new System.Random(4729);
            for(int i=-28;i<62;i++)
            {
                float z=i*1.15f, x=7+Mathf.Sin(i*.115f)*3.5f;
                ShapeMesh(gem,scenery,new Vector3(x,-.07f,z),new Vector3(2.3f,.09f,1.65f),"#B3AD77");
            }
            // A shallow blue lake, with a necklace of shoreline stones.
            Shape(PrimitiveType.Cylinder,scenery,new Vector3(-23,-.01f,-20),new Vector3(23,.025f,19),"#77ABAA",false);
            for(int i=0;i<26;i++)
            {
                float a=i*Mathf.PI*2/26;
                ShapeMesh(gem,scenery,new Vector3(-23+Mathf.Sin(a)*11.8f,.13f,-20+Mathf.Cos(a)*9.8f),new Vector3(.6f,.4f,.6f),"#A2AA91");
            }
            MakeTree(new Vector3(-6,0,4),false,rules,rng);
            MakeTree(new Vector3(8,0,-6),true,rules,rng);
            MakeTree(new Vector3(-6,0,-8),true,rules,rng);
            MakeRock(new Vector3(-3,0,6),rules);
            MakeBush(new Vector3(4,0,5),rules);
            MakeBush(new Vector3(-4,0,-1),rules);
            for(int i=0;i<100;i++)
            {
                var p=new Vector3(Range(rng,-60,60),0,Range(rng,-60,60));
                if(p.magnitude<11 || NearLake(p))continue;
                MakeTree(p,rng.NextDouble()>.28,rules,rng);
            }
            for(int i=0;i<28;i++)
            {
                var p=new Vector3(Range(rng,-52,52),0,Range(rng,-52,52));
                if(p.magnitude<8 || NearLake(p))continue;
                if(i%2==0) MakeRock(p,rules); else MakeBush(p,rules);
            }
            var tufts = new List<CombineInstance>(); var flowers=new List<CombineInstance>();
            for(int i=0;i<4000;i++)
            {
                var p=new Vector3(Range(rng,-65,65),.18f,Range(rng,-65,65));
                if(NearLake(p) || (Mathf.Abs(p.x)<2.2f && p.z>-5.3f && p.z<-.7f)) continue;
                float scale=Range(rng,.65f,1.4f);
                tufts.Add(new CombineInstance{mesh=cone,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,Range(rng,0,360),Range(rng,-15,15)),new Vector3(.19f,.5f,.19f)*scale)});
                if(i%9==0)flowers.Add(new CombineInstance{mesh=gem,transform=Matrix4x4.TRS(p+Vector3.up*.25f,Quaternion.identity,Vector3.one*.09f)});
            }
            Combine("Meadow grasses",tufts,"#7E9F53"); Combine("Wildflowers",flowers,"#E5CD88");
            shelter=new GameObject("Shelter • build piece by piece").transform;shelter.SetParent(transform);shelter.position=ShelterPosition;
            var stakes = new GameObject("Construction markers").transform; stakes.SetParent(shelter,false);
            foreach(float x in new[]{-1.8f,1.8f})foreach(float z in new[]{-1.8f,1.8f})
                Shape(PrimitiveType.Cube,stakes,new Vector3(x,.38f,z),new Vector3(.09f,.76f,.09f),"#DBBC7A",false);
            for(int i=0;i<rules.Pieces;i++)AddShelterPiece(i);
            foreach(var fire in rules.Fires)AddFire(new Vector3(fire.x,0,fire.z));
            // Static batching preserves per-resource visibility when a node is depleted.
            foreach(Transform child in scenery.GetComponentsInChildren<Transform>())child.gameObject.isStatic=true;
            StaticBatchingUtility.Combine(scenery.gameObject);
            SkyColor=Hex("#BCD2CC");
        }
        static bool NearLake(Vector3 p) => Mathf.Pow((p.x+23)/13,2)+Mathf.Pow((p.z+20)/11,2)<1;
        static float Range(System.Random rng,float min,float max)=>(float)rng.NextDouble()*(max-min)+min;
        public ResourceNode Closest(Vector3 position,float distance=2.8f)
        {
            ResourceNode best=null; float sq=distance*distance;
            foreach(var node in nodes)
            {
                if(!node.gameObject.activeSelf)continue;
                float d=(position-node.transform.position).sqrMagnitude;
                if(d<sq){sq=d;best=node;}
            }
            return best;
        }
        Transform Node(Vector3 position,ResourceKind kind,SurvivalRules rules)
        {
            var root=new GameObject(kind+" "+resourceId);root.transform.SetParent(scenery);root.transform.position=position;
            var node=root.AddComponent<ResourceNode>();node.Initialize(resourceId++,kind);nodes.Add(node);
            root.SetActive(rules.Hits(node.Id)<node.MaxHits);
            return root.transform;
        }
        void MakeTree(Vector3 p,bool pine,SurvivalRules rules,System.Random rng)
        {
            var root=Node(p,ResourceKind.Wood,rules);float h=Range(rng,4.3f,6.1f);
            Shape(PrimitiveType.Cylinder,root,new Vector3(0,h*.4f,0),new Vector3(.5f,h*.4f,.5f),"#765039",false);
            var collider=root.gameObject.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,h*.4f,0);collider.height=h*.8f;collider.radius=.33f;
            if(pine)for(int i=0;i<4;i++)
                ShapeMesh(cone,root,new Vector3(0,2.5f+i*.95f,0),new Vector3(3.9f-i*.65f,2.6f,3.9f-i*.65f),i%2==0?"#386C49":"#4B8053");
            else for(int i=0;i<5;i++)
                ShapeMesh(gem,root,new Vector3(Mathf.Sin(i*2.2f)*1.1f,h+Mathf.Cos(i)*.6f,Mathf.Cos(i*2.2f)*1.1f),Vector3.one*Range(rng,1.75f,2.25f),i%2==0?"#83A24D":"#6E9044");
        }
        void MakeRock(Vector3 p,SurvivalRules rules)
        {
            var root=Node(p,ResourceKind.Stone,rules);
            ShapeMesh(gem,root,new Vector3(0,.42f,0),new Vector3(1.2f,.8f,.9f),"#909B90");
            var c=root.gameObject.AddComponent<SphereCollider>();c.center=Vector3.up*.35f;c.radius=.65f;
        }
        void MakeBush(Vector3 p,SurvivalRules rules)
        {
            var root=Node(p,ResourceKind.Berries,rules);ShapeMesh(gem,root,new Vector3(0,.65f,0),new Vector3(1,.9f,1),"#567847");
            for(int i=0;i<10;i++)ShapeMesh(gem,root,new Vector3(Mathf.Sin(i*2.4f)*.76f,.65f+(i%3)*.22f,Mathf.Cos(i*2.4f)*.76f),Vector3.one*.11f,"#82608D");
        }
        public void AddShelterPiece(int index)
        {
            if(index<0||index>=6)return;
            var root=new GameObject("Piece "+(index+1));root.transform.SetParent(shelter,false);pieces.Add(root);
            var parent=root.transform;
            if(index==0)
            {
                for(int i=0;i<10;i++)Box(parent,new Vector3(-1.55f+i*.345f,.12f,0),new Vector3(.33f,.18f,3.5f),i%2==0);
                ColliderBox(parent,new Vector3(0,.12f,0),new Vector3(3.5f,.18f,3.5f));
            }
            else if(index<=3)
            {
                for(int i=0;i<11;i++)
                {
                    float y=.4f+i*.24f;
                    if(index==1)Box(parent,new Vector3(0,y,-1.65f),new Vector3(3.5f,.21f,.18f),i%2==0);
                    else Box(parent,new Vector3(index==2?-1.65f:1.65f,y,0),new Vector3(.18f,.21f,3.5f),i%2==0);
                }
                ColliderBox(parent,index==1?new Vector3(0,1.5f,-1.65f):new Vector3(index==2?-1.65f:1.65f,1.5f,0),index==1?new Vector3(3.5f,2.8f,.18f):new Vector3(.18f,2.8f,3.5f));
            }
            else if(index==4)
            {
                // The entrance remains open so the survivor can actually enter the shelter.
                for(int i=0;i<11;i++)
                {
                    float y=.4f+i*.24f;
                    Box(parent,new Vector3(-1.23f,y,1.65f),new Vector3(.98f,.21f,.18f),i%2==0);
                    Box(parent,new Vector3(1.23f,y,1.65f),new Vector3(.98f,.21f,.18f),i%2==0);
                    if(i>7)Box(parent,new Vector3(0,y,1.65f),new Vector3(1.5f,.21f,.18f),i%2==0);
                }
                ColliderBox(parent,new Vector3(-1.23f,1.5f,1.65f),new Vector3(.98f,2.8f,.18f));
                ColliderBox(parent,new Vector3(1.23f,1.5f,1.65f),new Vector3(.98f,2.8f,.18f));
            }
            else
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var roof=Box(parent,new Vector3(side*.93f,3.2f,0),new Vector3(2.12f,.16f,3.95f),true);roof.localRotation=Quaternion.Euler(0,0,-side*24);
                    for(int i=0;i<11;i++)
                    {
                        var rib=Box(parent,new Vector3(side*.93f,3.3f,-1.8f+i*.36f),new Vector3(2.12f,.05f,.055f),false);rib.localRotation=roof.localRotation;
                    }
                }
            }
        }
        Transform Box(Transform parent,Vector3 pos,Vector3 scale,bool light)=>Shape(PrimitiveType.Cube,parent,pos,scale,light?"#C3A677":"#AA855D",false).transform;
        static void ColliderBox(Transform parent,Vector3 center,Vector3 size){var c=parent.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;}
        public bool CanPlaceFire(Vector3 p)
        {
            if(Mathf.Abs(p.x)<2.8f && Mathf.Abs(p.z+3)<2.8f)return false;
            if(Mathf.Abs(p.x)>63||Mathf.Abs(p.z)>63||NearLake(p))return false;
            if(Closest(p,1.2f)!=null)return false;
            foreach(var f in firePositions)if((p-f).sqrMagnitude<4)return false;
            return true;
        }
        public bool WarmAt(Vector3 p){foreach(var f in firePositions)if((p-f).sqrMagnitude<16)return true;return false;}
        public bool ShelteredAt(Vector3 p)=>Mathf.Abs(p.x)<1.5f&&Mathf.Abs(p.z+3)<1.5f;
        public void AddFire(Vector3 p)
        {
            firePositions.Add(p);var root=new GameObject("Campfire").transform;root.SetParent(transform);root.position=p;
            for(int i=0;i<9;i++)ShapeMesh(gem,root,new Vector3(Mathf.Sin(i*7)*.65f,.15f,Mathf.Cos(i*7)*.65f),Vector3.one*.23f,"#949185");
            for(int i=0;i<3;i++){var log=Shape(PrimitiveType.Cylinder,root,new Vector3(0,.19f,0),new Vector3(.21f,.56f,.21f),"#735037",false);log.transform.rotation=Quaternion.Euler(90,0,i*60);}
            var flame=ShapeMesh(cone,root,new Vector3(0,.75f,0),new Vector3(.65f,1.2f,.65f),"#F3A33D");flames.Add(flame);
            ShapeMesh(cone,flame,Vector3.zero,new Vector3(.53f,.8f,.53f),"#FFE39B");
            if(firePositions.Count<=2){var lightObject=new GameObject("Fire light");lightObject.transform.SetParent(root,false);var light=lightObject.AddComponent<Light>();light.type=LightType.Point;light.color=Hex("#FFB664");light.range=7;light.intensity=1.9f;light.transform.position=p+Vector3.up*1.1f;}
        }
        public void AnimateFires(float t){for(int i=0;i<flames.Count;i++){var f=flames[i];f.localScale=new Vector3(.65f,1.2f+Mathf.Sin(t*11+i)*.16f,.65f);f.localRotation=Quaternion.Euler(0,t*25+i*70,0);}}
        public Transform CreateSurvivor(Transform parent,out Transform[] legs,out Transform axe)
        {
            var root=new GameObject("Survivor model").transform;root.SetParent(parent,false);
            Shape(PrimitiveType.Cube,root,new Vector3(0,1.04f,0),new Vector3(.62f,.8f,.4f),"#D18645",false);
            Shape(PrimitiveType.Cylinder,root,new Vector3(0,1.68f,0),new Vector3(.45f,.2f,.45f),"#DDB383",false);
            Shape(PrimitiveType.Cylinder,root,new Vector3(0,1.91f,0),new Vector3(.56f,.08f,.56f),"#E1A450",false);
            Shape(PrimitiveType.Cube,root,new Vector3(0,1.87f,.22f),new Vector3(.5f,.055f,.35f),"#E1A450",false);
            Shape(PrimitiveType.Cube,root,new Vector3(0,1.12f,-.33f),new Vector3(.54f,.65f,.3f),"#955734",false);
            Shape(PrimitiveType.Cube,root,new Vector3(0,1.18f,-.49f),new Vector3(.42f,.08f,.04f),"#DEBC89",false);
            legs=new Transform[2];int n=0;
            foreach(float side in new[]{-1f,1f})
            {
                var leg=new GameObject("Leg").transform;leg.SetParent(root,false);leg.localPosition=new Vector3(side*.19f,.62f,0);legs[n++]=leg;
                Shape(PrimitiveType.Cube,leg,new Vector3(0,-.24f,0),new Vector3(.24f,.5f,.25f),"#3D4C40",false);
                Shape(PrimitiveType.Cube,leg,new Vector3(0,-.53f,.08f),new Vector3(.26f,.17f,.39f),"#494234",false);
                Shape(PrimitiveType.Cube,root,new Vector3(side*.43f,1.03f,0),new Vector3(.2f,.65f,.23f),"#C98142",false);
            }
            axe=new GameObject("Axe").transform;axe.SetParent(root,false);axe.localPosition=new Vector3(-.52f,.86f,.23f);
            Shape(PrimitiveType.Cube,axe,Vector3.zero,new Vector3(.07f,.72f,.07f),"#83603E",false);
            Shape(PrimitiveType.Cube,axe,new Vector3(-.12f,.27f,0),new Vector3(.32f,.2f,.1f),"#B3BFB6",false);
            return root;
        }
        GameObject Shape(PrimitiveType type,Transform parent,Vector3 p,Vector3 scale,string color,bool collider)
        {
            var go=GameObject.CreatePrimitive(type);go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=Material(color);
            if(!collider){var c=go.GetComponent<Collider>();c.enabled=false;Destroy(c);}return go;
        }
        Transform ShapeMesh(Mesh mesh,Transform parent,Vector3 p,Vector3 scale,string color)
        {
            var go=new GameObject("Low-poly detail");go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=Material(color);return go.transform;
        }
        Material Material(string color)
        {
            if(materials.TryGetValue(color,out var material))return material;
            material=new Material(shader){color=Hex(color),enableInstancing=true};materials.Add(color,material);return material;
        }
        void Combine(string name,List<CombineInstance> entries,string color)
        {
            var combined=new Mesh{name=name,indexFormat=IndexFormat.UInt32};combined.CombineMeshes(entries.ToArray());
            var root=new GameObject(name);root.transform.SetParent(scenery,false);root.AddComponent<MeshFilter>().sharedMesh=combined;
            var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterial=Material(color);renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        static Color Hex(string s){ColorUtility.TryParseHtmlString(s,out var color);return color;}
        static Mesh ConeMesh()
        {
            var v=new List<Vector3>();var indices=new List<int>();
            for(int i=0;i<7;i++)
            {
                float a=i*Mathf.PI*2/7,b=(i+1)*Mathf.PI*2/7;
                var edgeA=new Vector3(Mathf.Sin(a)*.5f,-.5f,Mathf.Cos(a)*.5f);
                var edgeB=new Vector3(Mathf.Sin(b)*.5f,-.5f,Mathf.Cos(b)*.5f);
                v.Add(new Vector3(0,.5f,0));v.Add(edgeA);v.Add(edgeB);
                v.Add(new Vector3(0,-.5f,0));v.Add(edgeB);v.Add(edgeA);
            }
            for(int i=0;i<v.Count;i++)indices.Add(i);
            var mesh=new Mesh{name="Faceted pine cone"};mesh.SetVertices(v);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh GemMesh()
        {
            float t=(1+Mathf.Sqrt(5))/2;
            var points=new[]{new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1)};
            int[] faces={0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
            var vertices=new Vector3[faces.Length];var triangles=new int[faces.Length];for(int i=0;i<faces.Length;i++){vertices[i]=points[faces[i]].normalized;triangles[i]=i;}
            var mesh=new Mesh{name="Faceted foliage"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();return mesh;
        }
        void OnDestroy(){foreach(var m in materials.Values)Destroy(m);if(cone!=null)Destroy(cone);if(gem!=null)Destroy(gem);}
    }
}
