using System;

namespace Wildhaven
{
    /// <summary>Something the survivor can make by hand from what the bag holds.</summary>
    public sealed class Recipe
    {
        public readonly Item Result;
        public readonly int Amount;
        public readonly ItemAmount[] Cost;

        public Recipe(Item result,int amount,ItemAmount[] cost)
        {
            Result=result;
            Amount=amount;
            Cost=cost;
        }
    }

    /// <summary>How an attempt to make something ended.</summary>
    public enum CraftOutcome { Made, Missing, NoRoom, Refused }

    /// <summary>
    /// The table of things made by hand, in the order the crafting list shows them. Rope is
    /// twisted from plant fibre and binds everything that is lashed together; a stone tool is a
    /// stone head bound to a stick handle. Add a row to introduce a new recipe.
    /// </summary>
    public static class CraftCatalog
    {
        public static readonly Recipe[] All=
        {
            new Recipe(Item.Rope,1,ItemCatalog.List((Item.Fibre,3))),
            new Recipe(Item.StoneAxe,1,ItemCatalog.List((Item.Sticks,2),(Item.Stone,2),(Item.Rope,1))),
            new Recipe(Item.StonePick,1,ItemCatalog.List((Item.Sticks,2),(Item.Stone,3),(Item.Rope,1))),
        };

        public static Recipe Get(Item result)
        {
            foreach(var recipe in All)
                if(recipe.Result==result)return recipe;
            throw new ArgumentOutOfRangeException(nameof(result),result,"Nothing makes this item");
        }
    }
}
