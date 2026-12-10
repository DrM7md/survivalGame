using System;
using System.Collections.Generic;

namespace Wildhaven
{
    public enum Tool { Axe, Floor, Wall, Roof, Campfire }
    public enum ResourceKind { Wood, Stone, Berries }

    [Serializable]
    public sealed class ResourceRecord { public int id; public int hits; }
    [Serializable]
    public sealed class FireRecord { public float x; public float z; }
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int wood = 8, stone = 4, berries = 3, pieces, totalWood;
        public float health = 100, hunger = 85, stamina = 100, minutes = 480;
        public float x = 1, z = 4, yaw;
        public bool won;
        public List<ResourceRecord> resources = new List<ResourceRecord>();
        public List<FireRecord> fires = new List<FireRecord>();
    }

    // Engine-independent rules: the scene and UI share this single state owner.
    public sealed class SurvivalRules
    {
        readonly SaveData data;
        public int Wood => data.wood;
        public int Stone => data.stone;
        public int Berries => data.berries;
        public int Pieces => data.pieces;
        public int TotalWood => data.totalWood;
        public float Health => data.health;
        public float Hunger => data.hunger;
        public float Stamina => data.stamina;
        public float Minutes => data.minutes;
        public bool Dead => data.health <= 0;
        public bool Won => data.won;
        public bool Night => data.minutes % 1440 >= 1080 || data.minutes % 1440 < 360;
        public int Day => (int)(data.minutes / 1440) + 1;
        public Tool RequiredPiece => data.pieces == 0 ? Tool.Floor : data.pieces == 5 ? Tool.Roof : Tool.Wall;
        public int NextCost => data.pieces == 0 || data.pieces == 5 ? 3 : 2;
        public SurvivalRules(SaveData save)
        {
            if (save == null || save.version != 1) throw new ArgumentException("Unsupported save version");
            data = save;
            data.wood = Clamp(data.wood, 0, 9999); data.stone = Clamp(data.stone, 0, 9999);
            data.berries = Clamp(data.berries, 0, 9999); data.pieces = Clamp(data.pieces, 0, 6);
            data.health = Safe(data.health, 100, 0, 100); data.hunger = Safe(data.hunger, 85, 0, 100);
            data.stamina = Safe(data.stamina, 100, 0, 100); data.minutes = Safe(data.minutes, 480, 0, 525600);
            data.x = Safe(data.x, 1, -65, 65); data.z = Safe(data.z, 4, -65, 65);
            data.yaw = Safe(data.yaw, 0, -3600, 3600);
            if (data.resources == null) data.resources = new List<ResourceRecord>();
            if (data.fires == null) data.fires = new List<FireRecord>();
            if (data.fires.Count > 6) data.fires.RemoveRange(6, data.fires.Count - 6);
            data.resources.RemoveAll(r => r == null || r.id < 0 || r.hits < 0 || r.hits > 5);
            data.fires.RemoveAll(f => f == null || !Finite(f.x) || !Finite(f.z) || Math.Abs(f.x) > 65 || Math.Abs(f.z) > 65);
        }
        public bool TryHarvest(ResourceKind kind)
        {
            if (Dead || data.stamina < 5) return false;
            data.stamina -= 5;
            switch (kind)
            {
                case ResourceKind.Wood: data.wood = Math.Min(9999, data.wood + 3); data.totalWood += 3; break;
                case ResourceKind.Stone: data.stone = Math.Min(9999, data.stone + 2); break;
                case ResourceKind.Berries: data.berries = Math.Min(9999, data.berries + 2); break;
            }
            return true;
        }
        public bool TryBuild(Tool selected)
        {
            if (Dead || data.pieces >= 6 || selected != RequiredPiece || data.wood < NextCost) return false;
            data.wood -= NextCost; data.pieces++; return true;
        }
        public bool TryFire(float x, float z)
        {
            if (Dead || data.fires.Count >= 6 || data.wood < 4 || data.stone < 2 || !Finite(x) || !Finite(z) || Math.Abs(x)>65 || Math.Abs(z)>65) return false;
            data.wood -= 4; data.stone -= 2; data.fires.Add(new FireRecord {x=x,z=z}); return true;
        }
        public bool TryEat()
        {
            if (Dead || data.berries <= 0 || data.hunger >= 100) return false;
            data.berries--; data.hunger = Math.Min(100, data.hunger + 23); data.health = Math.Min(100, data.health + 5); return true;
        }
        public void Tick(float seconds, bool running, bool warm, bool sheltered)
        {
            if (Dead || !Finite(seconds) || seconds <= 0) return;
            seconds = Math.Min(seconds, .25f);
            data.minutes += seconds * 8; // One game day lasts three real minutes.
            data.hunger = Math.Max(0, data.hunger - seconds * .14f);
            data.stamina = Math.Max(0, Math.Min(100, data.stamina + seconds * (running ? -7 : 6)));
            float damage = data.hunger <= 0 ? 2f : 0f;
            if (Night && !warm && !sheltered) damage += .35f;
            data.health = Math.Max(0, Math.Min(100, data.health + seconds * (warm && data.hunger > 0 ? .8f : -damage)));
            if (Day >= 2 && data.pieces == 6 && data.fires.Count > 0 && !Dead) data.won = true;
        }
        public int Hits(int id) { var r = data.resources.Find(v => v.id == id); return r == null ? 0 : r.hits; }
        public void RecordHit(int id)
        {
            var r = data.resources.Find(v => v.id == id);
            if (r == null) data.resources.Add(new ResourceRecord {id=id,hits=1}); else r.hits++;
        }
        public SaveData Capture(float x, float z, float yaw)
        {
            data.x=x; data.z=z; data.yaw=yaw;
            return data;
        }
        public IReadOnlyList<FireRecord> Fires => data.fires;
        static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        static float Safe(float value,float fallback,float min,float max) => Finite(value) ? Math.Max(min,Math.Min(max,value)) : fallback;
        static int Clamp(int v,int min,int max) => Math.Max(min,Math.Min(max,v));
    }
}
