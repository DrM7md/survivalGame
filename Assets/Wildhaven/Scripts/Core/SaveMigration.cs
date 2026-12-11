using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>
    /// The first save format, from before free building: three resource counters, a shelter
    /// counted in pieces on a fixed plot, and campfires as bare positions. Only read, never written.
    /// </summary>
    [Serializable]
    public sealed class SaveDataV1
    {
        [Serializable]
        public sealed class Fire
        {
            public float x,z;
        }

        public const int Version=1;

        public int version;
        public int wood,stone,berries,pieces,totalWood;
        public float health,hunger,stamina,minutes;
        public float x,z,yaw;
        public bool won;
        public List<ResourceRecord> resources=new List<ResourceRecord>();
        public List<Fire> fires=new List<Fire>();
    }

    /// <summary>Brings saves written by older versions of the game up to the current format.</summary>
    public static class SaveMigration
    {
        /// <summary>The format of free building before doors, crates, crafting and the quest steps.</summary>
        public const int Version2=2;

        /// <summary>
        /// The second format reads as the current one: everything added since has a sensible
        /// default (doors shut, crates empty, quest steps worked out from what the save holds).
        /// Its counter of wood ever gathered is no longer used and is dropped.
        /// </summary>
        public static SaveData FromV2(SaveData old)
        {
            old.version=SaveData.CurrentVersion;
            return old;
        }

        // What the six pieces of the old fixed shelter cost in wood, in building order.
        static readonly int[] OldShelterWood={3,2,2,2,2,3};

        /// <summary>
        /// Nothing the player earned is lost: counters become item stacks, campfires become
        /// campfire pieces where they stood, and the old fixed shelter, which no longer exists,
        /// is paid back in wood.
        /// </summary>
        public static SaveData FromV1(SaveDataV1 old)
        {
            var data=new SaveData
            {
                health=old.health,hunger=old.hunger,stamina=old.stamina,minutes=old.minutes,
                x=old.x,z=old.z,yaw=old.yaw,won=old.won,
                resources=old.resources??new List<ResourceRecord>(),
            };
            int wood=old.wood;
            for(int piece=0;piece<Math.Min(Math.Max(old.pieces,0),OldShelterWood.Length);piece++)wood+=OldShelterWood[piece];
            data.items=new List<ItemRecord>
            {
                new ItemRecord{item=(int)Item.Wood,count=wood},
                new ItemRecord{item=(int)Item.Stone,count=old.stone},
                new ItemRecord{item=(int)Item.Berries,count=old.berries},
            };
            if(old.fires!=null)
                foreach(var fire in old.fires)
                {
                    if(fire==null||float.IsNaN(fire.x)||float.IsNaN(fire.z))continue;
                    data.structures.Add(new StructureRecord
                    {
                        id=data.nextStructureId++,kind=(int)PieceKind.Campfire,
                        x=fire.x,y=IslandShape.Height(fire.x,fire.z),z=fire.z,
                    });
                }
            return data;
        }
    }
}
