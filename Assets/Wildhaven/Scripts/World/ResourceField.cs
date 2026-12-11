using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// All harvestable nodes of the world: places trees, rocks and bushes and finds the one in reach.
    /// Node ids are handed out in creation order and stored in saves, so the order nodes are added
    /// in must never change. Used-up nodes that regrow are checked now and then and stood up again.
    /// </summary>
    public sealed class ResourceField
    {
        public const float HarvestReach=2.8f;

        // How far the crosshair may be off a node's aim point and still count as aiming at it.
        const float AimTolerance=1.15f;
        const float RegrowthCheckSeconds=2;

        readonly List<ResourceNode> nodes=new List<ResourceNode>();
        readonly ShapeFactory shapes;
        readonly Flora flora;
        readonly Transform parent;
        readonly SurvivalRules rules;
        float regrowthTimer;

        public ResourceField(ShapeFactory shapes,Flora flora,Transform parent,SurvivalRules rules)
        {
            this.shapes=shapes;
            this.flora=flora;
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
                if(!node.Available)continue;
                float squared=(position-node.transform.position).sqrMagnitude;
                if(squared<bestSquared){bestSquared=squared;best=node;}
            }
            return best;
        }

        /// <summary>
        /// The node the view ray points at, among those the survivor can reach, or null.
        /// Deliberately forgiving: it picks the reachable node nearest to the ray rather than
        /// requiring a pixel-perfect hit on a thin trunk.
        /// </summary>
        public ResourceNode Aimed(Ray view,Vector3 survivor,float reach=HarvestReach)
        {
            ResourceNode best=null;
            float bestOffset=AimTolerance;
            foreach(var node in nodes)
            {
                if(!node.Available)continue;
                Vector3 flat=node.transform.position-survivor;
                flat.y=0;
                if(flat.sqrMagnitude>reach*reach)continue;

                Vector3 toAim=node.AimPoint-view.origin;
                float along=Vector3.Dot(toAim,view.direction);
                if(along<=0)continue;
                float offset=(toAim-view.direction*along).magnitude;
                if(offset<bestOffset){bestOffset=offset;best=node;}
            }
            return best;
        }

        public void AddPine(Vector3 position,System.Random random){AddTree(position,NodeKind.Pine,flora.Pines,random);}

        public void AddLeafyTree(Vector3 position,System.Random random){AddTree(position,NodeKind.LeafyTree,flora.LeafyTrees,random);}

        public void AddPalm(Vector3 position,System.Random random){AddTree(position,NodeKind.Palm,flora.Palms,random);}

        public void AddRock(Vector3 position,System.Random random)
        {
            AddNode(position,NodeKind.Rock,random.Pick(flora.Rocks),random,.8f,1.3f);
        }

        public void AddBush(Vector3 position,System.Random random)
        {
            AddNode(position,NodeKind.BerryBush,random.Pick(flora.Bushes),random,.9f,1.2f);
        }

        /// <summary>Call every frame: now and then, stands up the nodes that have had time to grow back.</summary>
        public void Tick(float deltaTime)
        {
            regrowthTimer+=deltaTime;
            if(regrowthTimer<RegrowthCheckSeconds)return;
            regrowthTimer=0;
            foreach(var node in nodes)
                if(!node.gameObject.activeSelf&&rules.TryRegrow(node.Id,node.Kind))node.Regrow();
        }

        void AddTree(Vector3 position,NodeKind kind,Prop[] variants,System.Random random)
        {
            AddNode(position,kind,random.Pick(variants),random,.85f,1.25f);
        }

        void AddNode(Vector3 position,NodeKind kind,Prop prop,System.Random random,float minScale,float maxScale)
        {
            int id=nodes.Count;
            float scale=random.Range(minScale,maxScale);
            // Every instance is turned and sized a little differently so the shared meshes do not repeat visibly.
            var root=prop.Place(shapes,kind+" "+id,parent,position,random.Range(0,360),scale);

            var node=root.gameObject.AddComponent<ResourceNode>();
            node.Initialize(id,kind,prop.AimHeight*scale,prop.WobbleDegrees,prop.ChipColor);
            nodes.Add(node);
            // Nodes used up in an earlier session stay gone.
            root.gameObject.SetActive(!rules.IsUsedUp(id,kind));
        }
    }
}
