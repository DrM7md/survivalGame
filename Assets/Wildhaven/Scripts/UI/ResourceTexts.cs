using System;
using System.Collections.Generic;
using System.Text;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>Which UI text belongs to each item and resource node, and how amounts are written.</summary>
    public static class ResourceTexts
    {
        const string Separator=" · ";

        public static TextId Name(Item item)
        {
            switch(item)
            {
                case Item.Wood: return TextId.Wood;
                case Item.Sticks: return TextId.Sticks;
                case Item.Stone: return TextId.Stone;
                case Item.Fibre: return TextId.Fibre;
                case Item.Leaves: return TextId.Leaves;
                case Item.Berries: return TextId.Berries;
                case Item.Coconut: return TextId.Coconut;
                case Item.Rope: return TextId.Rope;
                case Item.StoneAxe: return TextId.StoneAxe;
                case Item.StonePick: return TextId.StonePick;
                default: throw new ArgumentOutOfRangeException(nameof(item),item,null);
            }
        }

        public static TextId Hint(NodeKind kind)
        {
            switch(kind)
            {
                case NodeKind.Pine: return TextId.HintPine;
                case NodeKind.LeafyTree: return TextId.HintLeafyTree;
                case NodeKind.Palm: return TextId.HintPalm;
                case NodeKind.Rock: return TextId.HintRock;
                case NodeKind.BerryBush: return TextId.HintBush;
                default: throw new ArgumentOutOfRangeException(nameof(kind),kind,null);
            }
        }

        /// <summary>What a bag still lacks of a cost.</summary>
        public static List<ItemAmount> Missing(ItemAmount[] cost,Inventory bag)
        {
            var missing=new List<ItemAmount>();
            foreach(var entry in cost)
            {
                int lacking=entry.Amount-bag.Count(entry.Item);
                if(lacking>0)missing.Add(new ItemAmount(entry.Item,lacking));
            }
            return missing;
        }

        /// <summary>Amounts as logical text: "3 wood · 2 fibre", each on its own line when asked.</summary>
        /// <param name="sign">Written in front of every number, "+" for gains.</param>
        public static string List(IEnumerable<ItemAmount> amounts,string sign="",bool lines=false)
        {
            var text=new StringBuilder();
            foreach(var entry in amounts)
            {
                if(text.Length>0)text.Append(lines?"\n":Separator);
                text.Append(sign).Append(entry.Amount).Append(' ').Append(Loc.Get(Name(entry.Item)));
            }
            return text.ToString();
        }
    }
}
