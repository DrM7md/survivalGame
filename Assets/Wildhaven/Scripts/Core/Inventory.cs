using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>
    /// What the survivor carries: one stack per item, each limited by the item's carry limit.
    /// It works directly on the item list of the save, so there is nothing to copy back.
    /// </summary>
    public sealed class Inventory
    {
        readonly List<ItemRecord> records;

        /// <param name="records">The saved stacks; cleaned up here, as a save is untrusted input.</param>
        public Inventory(List<ItemRecord> records)
        {
            this.records=records;
            records.RemoveAll(r=>r==null||!ItemCatalog.Known(r.item));
            // One stack per item, however many the file listed.
            for(int i=records.Count-1;i>=0;i--)
                if(records.FindIndex(r=>r.item==records[i].item)!=i)records.RemoveAt(i);
            foreach(var record in records)
                record.count=Math.Max(0,Math.Min(ItemCatalog.Get((Item)record.item).MaxCarry,record.count));
        }

        /// <summary>The stacks a new journey starts with.</summary>
        public static List<ItemRecord> Starting()
        {
            return new List<ItemRecord>
            {
                new ItemRecord{item=(int)Item.Wood,count=Balance.StartWood},
                new ItemRecord{item=(int)Item.Stone,count=Balance.StartStone},
                new ItemRecord{item=(int)Item.Berries,count=Balance.StartBerries},
            };
        }

        public int Count(Item item)
        {
            var record=Find(item);
            return record==null?0:record.count;
        }

        /// <summary>How many more of it fit.</summary>
        public int Room(Item item){return ItemCatalog.Get(item).MaxCarry-Count(item);}

        /// <summary>Adds as many as fit and returns how many that was.</summary>
        public int Add(Item item,int amount)
        {
            int added=Math.Max(0,Math.Min(amount,Room(item)));
            if(added==0)return 0;
            var record=Find(item);
            if(record==null)records.Add(record=new ItemRecord{item=(int)item});
            record.count+=added;
            return added;
        }

        public bool Has(ItemAmount[] cost)
        {
            foreach(var entry in cost)
                if(Count(entry.Item)<entry.Amount)return false;
            return true;
        }

        /// <summary>Takes the whole cost, or nothing when any part of it is missing.</summary>
        public bool Spend(ItemAmount[] cost)
        {
            if(!Has(cost))return false;
            foreach(var entry in cost)Find(entry.Item).count-=entry.Amount;
            return true;
        }

        ItemRecord Find(Item item){return records.Find(r=>r.item==(int)item);}
    }
}
