using System;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>Which UI text belongs to each resource kind.</summary>
    public static class ResourceTexts
    {
        public static TextId Name(ResourceKind kind)
        {
            switch(kind)
            {
                case ResourceKind.Wood: return TextId.Wood;
                case ResourceKind.Stone: return TextId.Stone;
                case ResourceKind.Berries: return TextId.Berries;
                default: throw new ArgumentOutOfRangeException(nameof(kind),kind,null);
            }
        }

        public static TextId Hint(ResourceKind kind)
        {
            switch(kind)
            {
                case ResourceKind.Wood: return TextId.HintWood;
                case ResourceKind.Stone: return TextId.HintStone;
                case ResourceKind.Berries: return TextId.HintBerries;
                default: throw new ArgumentOutOfRangeException(nameof(kind),kind,null);
            }
        }
    }
}
