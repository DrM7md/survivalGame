using UnityEngine;

namespace Wildhaven
{
    /// <summary>A harvestable tree, rock or bush. Its id ties it to the hit count in the save.</summary>
    public sealed class ResourceNode : MonoBehaviour
    {
        public int Id {get;private set;}
        public ResourceDefinition Definition {get;private set;}
        public ResourceKind Kind=>Definition.Kind;
        public int MaxHits=>Definition.MaxHits;

        public void Initialize(int id,ResourceKind kind)
        {
            Id=id;
            Definition=ResourceCatalog.Get(kind);
        }
    }
}
