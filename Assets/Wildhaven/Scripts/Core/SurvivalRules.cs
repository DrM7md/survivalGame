using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>
    /// The gameplay state and every rule that changes it. Engine-independent, so it is tested
    /// outside Unity; the scene and the UI only read it and ask it to act.
    /// </summary>
    public sealed class SurvivalRules
    {
        readonly SaveData data;

        public SurvivalRules(SaveData save)
        {
            if(save==null||save.version!=SaveData.CurrentVersion)throw new ArgumentException("Unsupported save version");
            data=save;
            Sanitize();
        }

        // ---------- State ----------

        public int Wood=>data.wood;
        public int Stone=>data.stone;
        public int Berries=>data.berries;
        public int Pieces=>data.pieces;
        public int TotalWood=>data.totalWood;
        public float Health=>data.health;
        public float Hunger=>data.hunger;
        public float Stamina=>data.stamina;
        public float Minutes=>data.minutes;
        public IReadOnlyList<FireRecord> Fires=>data.fires;

        public bool Dead=>data.health<=0;
        public bool Won=>data.won;
        public int Day=>(int)(data.minutes/Balance.MinutesPerDay)+1;
        public float MinuteOfDay=>data.minutes%Balance.MinutesPerDay;
        public bool Night=>MinuteOfDay>=Balance.NightStartMinutes||MinuteOfDay<Balance.NightEndMinutes;

        public bool ShelterComplete=>data.pieces>=ShelterPlan.PieceCount;
        public Tool RequiredPiece=>ShelterPlan.PieceAt(data.pieces);
        public int NextCost=>ShelterPlan.WoodCost(RequiredPiece);
        public bool CanSprint=>data.stamina>Balance.MinSprintStamina;

        // ---------- Actions ----------

        public bool TryHarvest(ResourceKind kind)
        {
            if(Dead||data.stamina<Balance.HarvestStaminaCost)return false;
            data.stamina-=Balance.HarvestStaminaCost;
            int yield=ResourceCatalog.Get(kind).Yield;
            switch(kind)
            {
                case ResourceKind.Wood:
                    data.wood=AddToStack(data.wood,yield);
                    data.totalWood+=yield;
                    break;
                case ResourceKind.Stone:
                    data.stone=AddToStack(data.stone,yield);
                    break;
                case ResourceKind.Berries:
                    data.berries=AddToStack(data.berries,yield);
                    break;
            }
            return true;
        }

        public bool TryBuild(Tool selected)
        {
            if(Dead||ShelterComplete||selected!=RequiredPiece||data.wood<NextCost)return false;
            data.wood-=NextCost;
            data.pieces++;
            return true;
        }

        public bool TryFire(float x,float z)
        {
            bool affordable=data.wood>=Balance.FireWoodCost&&data.stone>=Balance.FireStoneCost;
            if(Dead||data.fires.Count>=Balance.MaxFires||!affordable||!InsideWorld(x,z))return false;
            data.wood-=Balance.FireWoodCost;
            data.stone-=Balance.FireStoneCost;
            data.fires.Add(new FireRecord{x=x,z=z});
            return true;
        }

        public bool TryEat()
        {
            if(Dead||data.berries<=0||data.hunger>=Balance.MaxVital)return false;
            data.berries--;
            data.hunger=Math.Min(Balance.MaxVital,data.hunger+Balance.BerryHunger);
            data.health=Math.Min(Balance.MaxVital,data.health+Balance.BerryHealth);
            return true;
        }

        /// <summary>Advances the clock and the vitals by a slice of real time.</summary>
        public void Tick(float seconds,bool running,bool warm,bool sheltered)
        {
            if(Dead||!Finite(seconds)||seconds<=0)return;
            seconds=Math.Min(seconds,Balance.MaxTickSeconds);

            data.minutes+=seconds*Balance.GameMinutesPerSecond;
            data.hunger=Math.Max(0,data.hunger-seconds*Balance.HungerLossPerSecond);
            float staminaRate=running?-Balance.SprintStaminaPerSecond:Balance.StaminaRecoveryPerSecond;
            data.stamina=ClampVital(data.stamina+seconds*staminaRate);

            bool starving=data.hunger<=0;
            float damage=starving?Balance.StarvationDamagePerSecond:0;
            if(Night&&!warm&&!sheltered)damage+=Balance.ColdDamagePerSecond;
            float healthRate=warm&&!starving?Balance.FireHealingPerSecond:-damage;
            data.health=ClampVital(data.health+seconds*healthRate);

            if(Day>=Balance.WinDay&&ShelterComplete&&data.fires.Count>0&&!Dead)data.won=true;
        }

        // ---------- Resource nodes ----------

        public int Hits(int id)
        {
            var record=data.resources.Find(r=>r.id==id);
            return record==null?0:record.hits;
        }

        public void RecordHit(int id)
        {
            var record=data.resources.Find(r=>r.id==id);
            if(record==null)data.resources.Add(new ResourceRecord{id=id,hits=1});
            else record.hits++;
        }

        // ---------- Saving ----------

        /// <summary>Stores where the survivor stands and returns the data ready to be written.</summary>
        public SaveData Capture(float x,float z,float yaw)
        {
            data.x=x;
            data.z=z;
            data.yaw=yaw;
            return data;
        }

        // A save file is untrusted input: clamp every value into its legal range.
        void Sanitize()
        {
            data.wood=Clamp(data.wood,0,Balance.MaxStack);
            data.stone=Clamp(data.stone,0,Balance.MaxStack);
            data.berries=Clamp(data.berries,0,Balance.MaxStack);
            data.pieces=Clamp(data.pieces,0,ShelterPlan.PieceCount);
            data.health=Safe(data.health,Balance.MaxVital,0,Balance.MaxVital);
            data.hunger=Safe(data.hunger,Balance.StartHunger,0,Balance.MaxVital);
            data.stamina=Safe(data.stamina,Balance.MaxVital,0,Balance.MaxVital);
            data.minutes=Safe(data.minutes,Balance.StartMinutes,0,Balance.MaxMinutes);
            data.x=Safe(data.x,IslandShape.SpawnX,-Balance.WorldLimit,Balance.WorldLimit);
            data.z=Safe(data.z,IslandShape.SpawnZ,-Balance.WorldLimit,Balance.WorldLimit);
            data.yaw=Safe(data.yaw,0,-3600,3600);

            if(data.resources==null)data.resources=new List<ResourceRecord>();
            if(data.fires==null)data.fires=new List<FireRecord>();
            if(data.fires.Count>Balance.MaxFires)data.fires.RemoveRange(Balance.MaxFires,data.fires.Count-Balance.MaxFires);
            data.resources.RemoveAll(r=>r==null||r.id<0||r.hits<0||r.hits>ResourceCatalog.MaxHitsOfAnyKind);
            data.fires.RemoveAll(f=>f==null||!InsideWorld(f.x,f.z));
        }

        // ---------- Helpers ----------

        static bool InsideWorld(float x,float z)
        {
            return Finite(x)&&Finite(z)&&Math.Abs(x)<=Balance.WorldLimit&&Math.Abs(z)<=Balance.WorldLimit;
        }
        static int AddToStack(int current,int amount){return Math.Min(Balance.MaxStack,current+amount);}
        static float ClampVital(float value){return Math.Max(0,Math.Min(Balance.MaxVital,value));}
        static bool Finite(float value){return !float.IsNaN(value)&&!float.IsInfinity(value);}
        static float Safe(float value,float fallback,float min,float max){return Finite(value)?Math.Max(min,Math.Min(max,value)):fallback;}
        static int Clamp(int value,int min,int max){return Math.Max(min,Math.Min(max,value));}
    }
}
