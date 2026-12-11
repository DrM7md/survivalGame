using System;

namespace Wildhaven
{
    /// <summary>
    /// Everything the survivor can carry. The numbers are written into saves, so never renumber
    /// or reuse one; add new items at the end.
    /// </summary>
    public enum Item { Wood=0, Sticks=1, Stone=2, Fibre=3, Leaves=4, Berries=5, Coconut=6, Rope=7, StoneAxe=8, StonePick=9 }

    /// <summary>A number of one item: a yield, a cost or a refund.</summary>
    public readonly struct ItemAmount
    {
        public readonly Item Item;
        public readonly int Amount;

        public ItemAmount(Item item,int amount)
        {
            Item=item;
            Amount=amount;
        }
    }

    /// <summary>What the game needs to know about one item.</summary>
    public sealed class ItemDefinition
    {
        public readonly Item Item;
        /// <summary>The most of it the survivor can carry.</summary>
        public readonly int MaxCarry;
        /// <summary>Hunger and health restored by eating one; zero for things that are not food.</summary>
        public readonly float Hunger,Health;

        public bool Edible=>Hunger>0;

        public ItemDefinition(Item item,int maxCarry,float hunger=0,float health=0)
        {
            Item=item;
            MaxCarry=maxCarry;
            Hunger=hunger;
            Health=health;
        }
    }

    /// <summary>The table of items. Add a row (and an enum value) to introduce a new one.</summary>
    public static class ItemCatalog
    {
        /// <summary>In the order the bag lists them. Food is eaten in this order too.</summary>
        public static readonly ItemDefinition[] All=
        {
            new ItemDefinition(Item.Wood,40),
            new ItemDefinition(Item.Sticks,40),
            new ItemDefinition(Item.Stone,30),
            new ItemDefinition(Item.Fibre,40),
            new ItemDefinition(Item.Leaves,40),
            new ItemDefinition(Item.Rope,20),
            new ItemDefinition(Item.Berries,20,hunger:23,health:5),
            new ItemDefinition(Item.Coconut,8,hunger:34,health:8),
            // Tools are made in CraftCatalog; which node each one works on is in ResourceCatalog.
            new ItemDefinition(Item.StoneAxe,1),
            new ItemDefinition(Item.StonePick,1),
        };

        public static ItemDefinition Get(Item item)
        {
            foreach(var definition in All)
                if(definition.Item==item)return definition;
            throw new ArgumentOutOfRangeException(nameof(item),item,"No definition for this item");
        }

        public static bool Known(int item)
        {
            foreach(var definition in All)
                if((int)definition.Item==item)return true;
            return false;
        }

        /// <summary>Shorthand for writing yields and costs in the catalogues.</summary>
        public static ItemAmount[] List(params (Item item,int amount)[] entries)
        {
            var list=new ItemAmount[entries.Length];
            for(int i=0;i<entries.Length;i++)list[i]=new ItemAmount(entries[i].item,entries[i].amount);
            return list;
        }
    }
}
