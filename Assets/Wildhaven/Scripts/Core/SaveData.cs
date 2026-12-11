using System;
using System.Collections.Generic;

namespace Wildhaven
{
    [Serializable]
    public sealed class ItemRecord
    {
        /// <summary>An <see cref="Item"/> by number.</summary>
        public int item;
        public int count;
    }

    [Serializable]
    public sealed class ResourceRecord
    {
        public int id;
        public int hits;
        /// <summary>The game minute the node was used up; it grows back from then.</summary>
        public float goneAt;
    }

    [Serializable]
    public sealed class StructureRecord
    {
        /// <summary>Value of <see cref="on"/> for a piece that stands on the ground.</summary>
        public const int OnGround=-1;

        public int id;
        /// <summary>A <see cref="PieceKind"/> by number.</summary>
        public int kind;
        public float x,y,z,yaw;
        /// <summary>Id of the piece that carries this one, or <see cref="OnGround"/>.</summary>
        public int on=OnGround;
        /// <summary>A door that stands open.</summary>
        public bool open;
        /// <summary>What a storage crate holds; empty for every other piece.</summary>
        public List<ItemRecord> items=new List<ItemRecord>();
    }

    /// <summary>
    /// The saved game. Field names are the JSON schema: renaming one breaks existing saves,
    /// so bump <see cref="CurrentVersion"/> and migrate instead (see <see cref="SaveMigration"/>).
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion=3;

        public int version=CurrentVersion;
        public int nextStructureId;
        /// <summary>The quest steps reached so far, one bit per <see cref="QuestStep"/>.</summary>
        public int quest;
        public float health=Balance.MaxVital,hunger=Balance.StartHunger,stamina=Balance.MaxVital,minutes=Balance.StartMinutes;
        public float x=IslandShape.SpawnX,z=IslandShape.SpawnZ,yaw;
        public bool won;
        public List<ItemRecord> items=Inventory.Starting();
        public List<ResourceRecord> resources=new List<ResourceRecord>();
        public List<StructureRecord> structures=new List<StructureRecord>();
    }

    /// <summary>Just enough of any save file to tell which version wrote it.</summary>
    [Serializable]
    public sealed class SaveHeader
    {
        public int version;
    }
}
