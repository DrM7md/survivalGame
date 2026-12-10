using System;

namespace Wildhaven
{
    /// <summary>What one kind of resource node gives and how long it lasts.</summary>
    public sealed class ResourceDefinition
    {
        public readonly ResourceKind Kind;
        /// <summary>Items gained per hit.</summary>
        public readonly int Yield;
        /// <summary>Hits before the node is used up.</summary>
        public readonly int MaxHits;

        public ResourceDefinition(ResourceKind kind,int yield,int maxHits)
        {
            Kind=kind;
            Yield=yield;
            MaxHits=maxHits;
        }
    }

    /// <summary>The table of resource kinds. Add a row here to introduce a new resource.</summary>
    public static class ResourceCatalog
    {
        static readonly ResourceDefinition[] Definitions=
        {
            new ResourceDefinition(ResourceKind.Wood,3,5),
            new ResourceDefinition(ResourceKind.Stone,2,3),
            new ResourceDefinition(ResourceKind.Berries,2,3),
        };

        public static readonly int MaxHitsOfAnyKind=LargestMaxHits();

        public static ResourceDefinition Get(ResourceKind kind)
        {
            foreach(var definition in Definitions)
                if(definition.Kind==kind)return definition;
            throw new ArgumentOutOfRangeException(nameof(kind),kind,"No definition for this resource kind");
        }

        static int LargestMaxHits()
        {
            int largest=0;
            foreach(var definition in Definitions)largest=Math.Max(largest,definition.MaxHits);
            return largest;
        }
    }
}
