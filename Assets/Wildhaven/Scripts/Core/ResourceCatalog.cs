using System;

namespace Wildhaven
{
    /// <summary>The kinds of harvestable node the island grows.</summary>
    public enum NodeKind { Pine, LeafyTree, Palm, Rock, BerryBush }

    /// <summary>What one kind of resource node gives, how long it lasts and whether it comes back.</summary>
    public sealed class NodeDefinition
    {
        public readonly NodeKind Kind;
        /// <summary>Hits before the node is used up.</summary>
        public readonly int MaxHits;
        /// <summary>Items gained by every hit.</summary>
        public readonly ItemAmount[] PerHit;
        /// <summary>Extra items from the hit that uses it up: the felled trunk, the fallen coconuts.</summary>
        public readonly ItemAmount[] WhenUsedUp;
        /// <summary>Game days until a used-up node has grown back; zero means it never does.</summary>
        public readonly float RegrowDays;
        /// <summary>A tree, which topples when used up; other nodes just shrink away.</summary>
        public readonly bool Falls;

        public bool Regrows=>RegrowDays>0;

        public NodeDefinition(NodeKind kind,int maxHits,float regrowDays,bool falls,ItemAmount[] perHit,ItemAmount[] whenUsedUp=null)
        {
            Kind=kind;
            MaxHits=maxHits;
            RegrowDays=regrowDays;
            Falls=falls;
            PerHit=perHit;
            WhenUsedUp=whenUsedUp??new ItemAmount[0];
        }
    }

    /// <summary>
    /// The table of resource nodes: what each plant or rock yields. Tune gathering here.
    /// Pines are the timber trees, leafy trees give sticks and bark fibre, palms give fronds
    /// for thatch (and coconuts when they come down), rocks give stone, bushes berries and fibre.
    /// </summary>
    public static class ResourceCatalog
    {
        static readonly NodeDefinition[] Definitions=
        {
            new NodeDefinition(NodeKind.Pine,5,6,true,
                ItemCatalog.List((Item.Wood,2),(Item.Sticks,1)),
                ItemCatalog.List((Item.Wood,2))),
            new NodeDefinition(NodeKind.LeafyTree,4,5,true,
                ItemCatalog.List((Item.Wood,1),(Item.Sticks,2),(Item.Fibre,1)),
                ItemCatalog.List((Item.Wood,1))),
            new NodeDefinition(NodeKind.Palm,4,5,true,
                ItemCatalog.List((Item.Wood,1),(Item.Leaves,2)),
                ItemCatalog.List((Item.Coconut,2),(Item.Fibre,2))),
            new NodeDefinition(NodeKind.Rock,3,0,false,
                ItemCatalog.List((Item.Stone,2))),
            new NodeDefinition(NodeKind.BerryBush,3,2,false,
                ItemCatalog.List((Item.Berries,2),(Item.Fibre,1))),
        };

        public static readonly int MaxHitsOfAnyKind=LargestMaxHits();

        public static NodeDefinition Get(NodeKind kind)
        {
            foreach(var definition in Definitions)
                if(definition.Kind==kind)return definition;
            throw new ArgumentOutOfRangeException(nameof(kind),kind,"No definition for this node kind");
        }

        static int LargestMaxHits()
        {
            int largest=0;
            foreach(var definition in Definitions)largest=Math.Max(largest,definition.MaxHits);
            return largest;
        }
    }
}
