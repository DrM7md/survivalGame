using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// What each carried item looks like, made from the same shapes and colours as the island it
    /// comes from: logs and sticks of the trees' bark, the rocks' stone, palm fronds, the bushes'
    /// berries. The stone tools held in the hand are built here too, so the tool in his hand and
    /// its picture in the bag are one and the same model.
    /// Owns the meshes it makes; call <see cref="Dispose"/> when done.
    /// </summary>
    public sealed class ItemModels : IDisposable
    {
        // Colours shared with the trees, rocks and bushes (Flora), and with the building pieces.
        const string Bark="#7A5740",BarkDark="#5E4433",Peeled="#C3A677",StickBark="#6B4A38",StickLight="#8A6A4A";
        const string Rock="#9AA39A",RockDark="#7F877F",Fibre="#B9B07A",FibreDark="#9C9460",Band="#8C7A50";
        const string FrondRib="#7FA64B",FrondEdge="#4A8540",Berry="#8A5F97",BerryDark="#6E4A7C",Leaf="#5E8A45",Coconut="#5F4630",CoconutLight="#7A5C3E";
        // The tools: a handle of peeled wood, a knapped stone head and a binding of plant rope.
        const string Handle="#7E5B3A",ToolStone="#8A877D",DarkStone="#6E6B63",Lashing="#B79F72";

        readonly ShapeFactory shapes;
        readonly MeshBuilder builder=new MeshBuilder();
        readonly List<Mesh> owned=new List<Mesh>();
        // A straight eight-sided rod for handles, sticks and strands. Unity's own cylinder is not
        // used: its second UV set would read as wind sway in the world shader.
        readonly Mesh rod,log;

        public ItemModels(ShapeFactory shapes)
        {
            this.shapes=shapes;
            rod=Own(LowPolyMeshes.Prism(8,1,true));
            log=Own(LowPolyMeshes.Prism(7,1,true));
        }

        public void Dispose()
        {
            foreach(var mesh in owned)UnityEngine.Object.Destroy(mesh);
            owned.Clear();
        }

        Mesh Own(Mesh mesh){owned.Add(mesh);return mesh;}

        /// <summary>A new model of an item, standing at the origin of <paramref name="parent"/>.</summary>
        public GameObject Build(Item item,Transform parent)
        {
            var root=new GameObject(item.ToString());
            root.transform.SetParent(parent,false);
            var t=root.transform;
            switch(item)
            {
                case Item.Wood: Logs(t); break;
                case Item.Sticks: Sticks(t); break;
                case Item.Stone: Stones(t); break;
                case Item.Fibre: FibreBundle(t); break;
                case Item.Leaves: Fronds(t); break;
                case Item.Berries: Berries(t); break;
                case Item.Coconut: Coconuts(t); break;
                case Item.Rope: RopeCoil(t); break;
                case Item.StoneAxe: Axe(t); break;
                case Item.StonePick: Pick(t); break;
                default: throw new ArgumentOutOfRangeException(nameof(item),item,"No model for this item");
            }
            return root;
        }

        // ---------- The tools: built along their own up axis, handle below, head on top, edge forwards ----------

        public void Axe(Transform parent)
        {
            Part(rod,parent,new Vector3(0,.2f,0),Quaternion.identity,new Vector3(.034f,.6f,.034f),Handle);
            Part(shapes.Gem,parent,new Vector3(0,.44f,.05f),Quaternion.identity,new Vector3(.025f,.05f,.085f),ToolStone);
            Part(rod,parent,new Vector3(0,.44f,0),Quaternion.identity,new Vector3(.046f,.07f,.046f),Lashing);
        }

        public void Pick(Transform parent)
        {
            Part(rod,parent,new Vector3(0,.21f,0),Quaternion.identity,new Vector3(.034f,.62f,.034f),Handle);
            Part(shapes.Gem,parent,new Vector3(0,.47f,0),Quaternion.identity,new Vector3(.024f,.03f,.17f),DarkStone);
            Part(rod,parent,new Vector3(0,.47f,0),Quaternion.identity,new Vector3(.046f,.08f,.046f),Lashing);
        }

        // ---------- The materials ----------

        void Logs(Transform parent)
        {
            var lying=Quaternion.Euler(0,0,90);
            Vector3[] spots={new Vector3(-.13f,0,0),new Vector3(.13f,0,.02f),new Vector3(0,.22f,-.01f)};
            for(int i=0;i<spots.Length;i++)
            {
                var turn=Quaternion.Euler(0,i==2?-8:6*i,0)*lying;
                Part(log,parent,spots[i],turn,new Vector3(.24f,.9f,.24f),i==1?BarkDark:Bark);
                // The sawn ends show the pale wood inside.
                Part(log,parent,spots[i]+turn*new Vector3(0,.452f,0),turn,new Vector3(.2f,.012f,.2f),Peeled);
                Part(log,parent,spots[i]-turn*new Vector3(0,.452f,0),turn,new Vector3(.2f,.012f,.2f),Peeled);
            }
        }

        void Sticks(Transform parent)
        {
            for(int i=0;i<5;i++)
            {
                var turn=Quaternion.Euler(0,-20+i*10,90+(i-2)*7);
                Part(rod,parent,new Vector3(0,i*.035f,(i-2)*.03f),turn,new Vector3(.032f,.75f-.04f*Mathf.Abs(i-2),.032f),i%2==0?StickBark:StickLight);
            }
        }

        void Stones(Transform parent)
        {
            Part(shapes.Gem,parent,new Vector3(-.05f,.12f,0),Quaternion.Euler(10,20,5),new Vector3(.2f,.14f,.17f),Rock);
            Part(shapes.Gem,parent,new Vector3(.16f,.07f,.08f),Quaternion.Euler(-5,60,12),new Vector3(.12f,.08f,.1f),RockDark);
        }

        void FibreBundle(Transform parent)
        {
            for(int i=0;i<11;i++)
            {
                float spread=(i-5)/5f;
                var turn=Quaternion.Euler(spread*7,0,90+spread*9);
                Part(rod,parent,new Vector3(0,.02f*Mathf.Abs(spread)+i%3*.012f,spread*.05f),turn,new Vector3(.014f,.66f,.014f),i%3==0?FibreDark:Fibre);
            }
            Part(rod,parent,Vector3.zero,Quaternion.Euler(0,0,90),new Vector3(.075f,.07f,.075f),Band);
        }

        void Fronds(Transform parent)
        {
            Color rib=ShapeFactory.Linear(FrondRib),edge=ShapeFactory.Linear(FrondEdge);
            PlantShapes.Frond(builder,new Vector3(-.3f,0,0),new Vector3(1,0,.15f).normalized,.75f,.24f,.3f,.35f,8,rib,edge,0,0);
            PlantShapes.Frond(builder,new Vector3(-.28f,.02f,.06f),new Vector3(1,0,-.3f).normalized,.65f,.2f,.35f,.4f,8,rib,edge,0,0);
            Show(builder.Build("Fronds icon"),parent);
        }

        void Berries(Transform parent)
        {
            Part(shapes.Gem,parent,new Vector3(.02f,.02f,-.06f),Quaternion.Euler(0,30,0),new Vector3(.16f,.025f,.07f),Leaf);
            Vector3[] spots={new Vector3(0,.07f,0),new Vector3(.1f,.06f,.03f),new Vector3(-.09f,.06f,.04f),new Vector3(.04f,.07f,.1f),new Vector3(-.03f,.15f,.04f),new Vector3(.06f,.15f,-.02f)};
            for(int i=0;i<spots.Length;i++)
                Part(shapes.Gem,parent,spots[i],Quaternion.Euler(i*23,i*41,0),Vector3.one*.062f,i%3==0?BerryDark:Berry);
        }

        void Coconuts(Transform parent)
        {
            Part(shapes.Gem,parent,new Vector3(0,.16f,0),Quaternion.Euler(12,30,0),new Vector3(.17f,.15f,.16f),Coconut);
            Part(shapes.Gem,parent,new Vector3(.2f,.11f,.1f),Quaternion.Euler(-20,10,15),new Vector3(.12f,.11f,.11f),CoconutLight);
        }

        void RopeCoil(Transform parent)
        {
            const int Segments=16;
            for(int loop=0;loop<3;loop++)
            {
                float radius=.2f-loop*.035f,height=loop*.045f;
                for(int i=0;i<Segments;i++)
                {
                    float angle=(i+.5f+loop*.3f)/Segments*Mathf.PI*2;
                    var position=new Vector3(Mathf.Cos(angle)*radius,height,Mathf.Sin(angle)*radius);
                    var tangent=new Vector3(-Mathf.Sin(angle),0,Mathf.Cos(angle));
                    Part(rod,parent,position,Quaternion.FromToRotation(Vector3.up,tangent),new Vector3(.045f,radius*Mathf.PI*2/Segments*1.15f,.045f),i%2==0?Lashing:Band);
                }
            }
        }

        // ---------- Helpers ----------

        void Part(Mesh mesh,Transform parent,Vector3 position,Quaternion rotation,Vector3 scale,string color)
        {
            shapes.Detail(mesh,parent,position,scale,color).localRotation=rotation;
        }

        void Show(Mesh mesh,Transform parent)
        {
            Own(mesh);
            shapes.Show(mesh,mesh.name,parent);
        }
    }
}
