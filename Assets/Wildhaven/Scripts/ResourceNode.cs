using UnityEngine;

namespace Wildhaven
{
    public sealed class ResourceNode : MonoBehaviour
    {
        public int Id { get; private set; }
        public ResourceKind Kind { get; private set; }
        public int MaxHits => Kind == ResourceKind.Wood ? 5 : 3;
        public void Initialize(int id, ResourceKind kind) { Id=id; Kind=kind; }
    }
}
