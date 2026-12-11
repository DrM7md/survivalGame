using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>
    /// A set of item stacks: what the survivor carries, or what a storage crate holds. One stack
    /// per item, each limited by the item's carry limit times the holder's roominess.
    /// It works directly on the item list of the save, so there is nothing to copy back.
    /// </summary>
    public sealed class Inventory
    {
        readonly List<ItemRecord> records;
        readonly int stackScale;

        /// <param name="records">The saved stacks; cleaned up here, as a save is untrusted input.</param>
        /// <param name="stackScale">How many times the carry limit one stack may hold; a crate is roomier than a bag.</param>
        public Inventory(List<ItemRecord> records,int stackScale=1)
        {
            this.records=records;
            this.stackScale=Math.Max(1,stackScale);
            records.RemoveAll(r=>r==null||!ItemCatalog.Known(r.item));
            // One stack per item, however many the file listed.
            for(int i=records.Count-1;i>=0;i--)
                if(records.FindIndex(r=>r.item==records[i].item)!=i)records.RemoveAt(i);
            foreach(var record in records)
                record.count=Math.Max(0,Math.Min(Limit((Item)record.item),record.count));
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

        /// <summary>The most of it that fits in here.</summary>
        public int Limit(Item item){return ItemCatalog.Get(item).MaxCarry*stackScale;}

        /// <summary>How many more of it fit.</summary>
        public int Room(Item item){return Limit(item)-Count(item);}

        public bool IsEmpty
        {
            get
            {
                foreach(var record in records)
                    if(record.count>0)return false;
                return true;
            }
        }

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

        /// <summary>Takes out as many as there are, up to the amount, and returns how many that was.</summary>
        public int Remove(Item item,int amount)
        {
            var record=Find(item);
            int removed=record==null?0:Math.Max(0,Math.Min(amount,record.count));
            if(removed>0)record.count-=removed;
            return removed;
        }

        /// <summary>Moves up to the amount into another holder: as many as are here and fit there. Returns how many moved.</summary>
        public int MoveTo(Inventory other,Item item,int amount)
        {
            int moved=other.Add(item,Math.Min(amount,Count(item)));
            Remove(item,moved);
            return moved;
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
