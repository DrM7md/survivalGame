using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// All harvestable nodes of the world: builds trees, rocks and bushes and finds the one in reach.
    /// Node ids are handed out in creation order and stored in saves, so the order nodes are added
    /// in must never change.
    /// </summary>
    public sealed class ResourceField
    {
        public const float HarvestReach=2.8f;

        const string Trunk="#765039",PineDark="#386C49",PineLight="#4B8053",LeafLight="#83A24D",LeafDark="#6E9044";
        const string Rock="#909B90",BushLeaf="#567847",Berry="#82608D";

        readonly List<ResourceNode> nodes=new List<ResourceNode>();
        readonly ShapeFactory shapes;
        readonly Transform parent;
        readonly SurvivalRules rules;

        public ResourceField(ShapeFactory shapes,Transform parent,SurvivalRules rules)
        {
            this.shapes=shapes;
            this.parent=parent;
            this.rules=rules;
        }

        /// <summary>The nearest node that still has resources within <paramref name="reach"/>, or null.</summary>
        public ResourceNode Closest(Vector3 position,float reach=HarvestReach)
        {
            ResourceNode best=null;
            float bestSquared=reach*reach;
            foreach(var node in nodes)
            {
                if(!node.gameObject.activeSelf)continue;
                float squared=(position-node.transform.position).sqrMagnitude;
                if(squared<bestSquared){bestSquared=squared;best=node;}
            }
            return best;
        }

        public void AddTree(Vector3 position,bool pine,System.Random random)
        {
            var root=AddNode(position,ResourceKind.Wood);
            float height=random.Range(4.3f,6.1f);
            shapes.Primitive(PrimitiveType.Cylinder,root,new Vector3(0,height*.4f,0),new Vector3(.5f,height*.4f,.5f),Trunk);
            var trunk=root.gameObject.AddComponent<CapsuleCollider>();
            trunk.center=new Vector3(0,height*.4f,0);
            trunk.height=height*.8f;
            trunk.radius=.33f;

            if(pine)
            {
                for(int tier=0;tier<4;tier++)
                {
                    float width=3.9f-tier*.65f;
                    shapes.Detail(shapes.Cone,root,new Vector3(0,2.5f+tier*.95f,0),new Vector3(width,2.6f,width),tier%2==0?PineDark:PineLight);
                }
                return;
            }
            for(int blob=0;blob<5;blob++)
            {
                var offset=new Vector3(Mathf.Sin(blob*2.2f)*1.1f,height+Mathf.Cos(blob)*.6f,Mathf.Cos(blob*2.2f)*1.1f);
                shapes.Detail(shapes.Gem,root,offset,Vector3.one*random.Range(1.75f,2.25f),blob%2==0?LeafLight:LeafDark);
            }
        }

        public void AddRock(Vector3 position)
        {
            var root=AddNode(position,ResourceKind.Stone);
            shapes.Detail(shapes.Gem,root,new Vector3(0,.42f,0),new Vector3(1.2f,.8f,.9f),Rock);
            var body=root.gameObject.AddComponent<SphereCollider>();
            body.center=Vector3.up*.35f;
            body.radius=.65f;
        }

        public void AddBush(Vector3 position)
        {
            var root=AddNode(position,ResourceKind.Berries);
            shapes.Detail(shapes.Gem,root,new Vector3(0,.65f,0),new Vector3(1,.9f,1),BushLeaf);
            for(int i=0;i<10;i++)
            {
                var offset=new Vector3(Mathf.Sin(i*2.4f)*.76f,.65f+(i%3)*.22f,Mathf.Cos(i*2.4f)*.76f);
                shapes.Detail(shapes.Gem,root,offset,Vector3.one*.11f,Berry);
            }
        }

        /// <summary>Hides a node once it has been hit as often as its kind allows.</summary>
        public void RefreshDepletion(ResourceNode node)
        {
            node.gameObject.SetActive(rules.Hits(node.Id)<node.MaxHits);
        }

        Transform AddNode(Vector3 position,ResourceKind kind)
        {
            int id=nodes.Count;
            var root=new GameObject(kind+" "+id);
            root.transform.SetParent(parent);
            root.transform.position=position;
            var node=root.AddComponent<ResourceNode>();
            node.Initialize(id,kind);
            nodes.Add(node);
            RefreshDepletion(node);
            return root.transform;
        }
    }
}
