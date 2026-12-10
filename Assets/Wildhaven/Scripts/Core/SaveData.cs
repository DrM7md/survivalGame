using System;
using System.Collections.Generic;

namespace Wildhaven
{
    [Serializable]
    public sealed class ResourceRecord
    {
        public int id;
        public int hits;
    }

    [Serializable]
    public sealed class FireRecord
    {
        public float x;
        public float z;
    }

    /// <summary>
    /// The saved game. Field names are the JSON schema: renaming one breaks existing saves,
    /// so bump <see cref="CurrentVersion"/> and migrate instead.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion=1;

        public int version=CurrentVersion;
        public int wood=Balance.StartWood,stone=Balance.StartStone,berries=Balance.StartBerries,pieces,totalWood;
        public float health=Balance.MaxVital,hunger=Balance.StartHunger,stamina=Balance.MaxVital,minutes=Balance.StartMinutes;
        public float x=IslandShape.SpawnX,z=IslandShape.SpawnZ,yaw;
        public bool won;
        public List<ResourceRecord> resources=new List<ResourceRecord>();
        public List<FireRecord> fires=new List<FireRecord>();
    }
}
