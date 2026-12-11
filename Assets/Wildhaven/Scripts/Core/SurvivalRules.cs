using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>How an attempt to harvest a node ended.</summary>
    public enum HarvestOutcome { Gathered, UsedUp, Tired, BagFull, Refused }

    /// <summary>How an attempt to dismantle a piece ended.</summary>
    public enum DismantleOutcome { Done, Carrying, Refused, NotEmpty }

    /// <summary>How an attempt to sleep ended.</summary>
    public enum SleepOutcome { Slept, NotNight, Exposed, Refused }

    /// <summary>
    /// The gameplay state and every rule that changes it. Engine-independent, so it is tested
    /// outside Unity; the scene and the UI only read it and ask it to act.
    /// </summary>
    public sealed class SurvivalRules
    {
        readonly SaveData data;
        readonly Dictionary<int,Inventory> storages=new Dictionary<int,Inventory>();

        public SurvivalRules(SaveData save)
        {
            if(save==null||save.version!=SaveData.CurrentVersion)throw new ArgumentException("Unsupported save version");
            data=save;
            Sanitize();
            Bag=new Inventory(data.items);
            UpdateQuest();
        }

        // ---------- State ----------

        public Inventory Bag {get;}
        public float Health=>data.health;
        public float Hunger=>data.hunger;
        public float Stamina=>data.stamina;
        public float Minutes=>data.minutes;
        public IReadOnlyList<StructureRecord> Structures=>data.structures;

        public bool Dead=>data.health<=0;
        public bool Won=>data.won;
        public int Day=>(int)(data.minutes/Balance.MinutesPerDay)+1;
        public float MinuteOfDay=>data.minutes%Balance.MinutesPerDay;
        public bool Night=>MinuteOfDay>=Balance.NightStartMinutes||MinuteOfDay<Balance.NightEndMinutes;
        public bool CanSprint=>data.stamina>Balance.MinSprintStamina;

        /// <summary>Enough walls and roof stand for the first goal.</summary>
        public bool HasShelter=>Count(d=>d.Encloses)>=Balance.ShelterWalls&&Count(d=>d.Shelters)>=Balance.ShelterRoofs;
        public bool HasFire=>Count(d=>d.Warms)>0;

        /// <summary>How many pieces of the kinds picked out by <paramref name="match"/> stand.</summary>
        public int Count(Func<PieceDefinition,bool> match)
        {
            int count=0;
            foreach(var piece in data.structures)
                if(match(PieceCatalog.Get((PieceKind)piece.kind)))count++;
            return count;
        }

        /// <summary>Within the warmth of a campfire.</summary>
        public bool WarmAt(float x,float z)
        {
            foreach(var piece in data.structures)
            {
                if(!PieceCatalog.Get((PieceKind)piece.kind).Warms)continue;
                float apartX=piece.x-x,apartZ=piece.z-z;
                if(apartX*apartX+apartZ*apartZ<Balance.WarmRadius*Balance.WarmRadius)return true;
            }
            return false;
        }

        /// <summary>Under a roof, for someone whose feet are at height <paramref name="y"/>.</summary>
        public bool ShelteredAt(float x,float y,float z)
        {
            foreach(var piece in data.structures)
            {
                if(!PieceCatalog.Get((PieceKind)piece.kind).Shelters)continue;
                if(piece.y>y&&piece.y-y<Balance.ShelterHeadroom&&BuildRules.Covers(piece,x,z))return true;
            }
            return false;
        }

        // ---------- Gathering ----------

        /// <summary>
        /// One blow on a node. What was gained is added to <paramref name="gained"/>; a full bag
        /// keeps what fits, and refuses the blow only when nothing would fit at all.
        /// </summary>
        public HarvestOutcome TryHarvest(int id,NodeKind kind,List<ItemAmount> gained=null)
        {
            var definition=ResourceCatalog.Get(kind);
            if(Dead||id<0||IsUsedUp(id,kind))return HarvestOutcome.Refused;
            if(data.stamina<Balance.HarvestStaminaCost)return HarvestOutcome.Tired;
            // The right tool lands several bare-handed blows in one, as far as the node has them left.
            bool tooled=HasToolFor(kind);
            int strikes=Math.Min(tooled?Balance.ToolStrikes:1,definition.MaxHits-Hits(id));
            bool last=Hits(id)+strikes>=definition.MaxHits;
            if(!AnyFits(definition.PerHit)&&!(last&&AnyFits(definition.WhenUsedUp)))return HarvestOutcome.BagFull;

            data.stamina-=Balance.HarvestStaminaCost;
            for(int strike=0;strike<strikes;strike++)Collect(definition.PerHit,gained);
            if(tooled)Collect(definition.ToolBonus,gained);
            if(last)Collect(definition.WhenUsedUp,gained);

            var record=data.resources.Find(r=>r.id==id);
            if(record==null)data.resources.Add(record=new ResourceRecord{id=id});
            record.hits+=strikes;
            if(last)record.goneAt=data.minutes;
            UpdateQuest();
            return last?HarvestOutcome.UsedUp:HarvestOutcome.Gathered;
        }

        /// <summary>The bag holds the tool that works this kind of node faster than bare hands.</summary>
        public bool HasToolFor(NodeKind kind)
        {
            Item? tool=ResourceCatalog.Get(kind).Tool;
            return tool.HasValue&&Bag.Count(tool.Value)>0;
        }

        public int Hits(int id)
        {
            var record=data.resources.Find(r=>r.id==id);
            return record==null?0:record.hits;
        }

        public bool IsUsedUp(int id,NodeKind kind){return Hits(id)>=ResourceCatalog.Get(kind).MaxHits;}

        /// <summary>Brings a used-up node back once it has had its time to grow. True when it just returned.</summary>
        public bool TryRegrow(int id,NodeKind kind)
        {
            var definition=ResourceCatalog.Get(kind);
            if(!definition.Regrows||!IsUsedUp(id,kind))return false;
            var record=data.resources.Find(r=>r.id==id);
            if(data.minutes-record.goneAt<definition.RegrowDays*Balance.MinutesPerDay)return false;
            data.resources.Remove(record);
            return true;
        }

        bool AnyFits(ItemAmount[] yields)
        {
            foreach(var yield in yields)
                if(Bag.Room(yield.Item)>0)return true;
            return false;
        }

        void Collect(ItemAmount[] yields,List<ItemAmount> gained)
        {
            foreach(var yield in yields)
            {
                int added=Bag.Add(yield.Item,yield.Amount);
                if(added>0&&gained!=null)Tally(gained,yield.Item,added);
            }
        }

        // Adds to the entry the list already has for an item, so one blow reports each item once.
        static void Tally(List<ItemAmount> list,Item item,int amount)
        {
            int index=list.FindIndex(entry=>entry.Item==item);
            if(index<0)list.Add(new ItemAmount(item,amount));
            else list[index]=new ItemAmount(item,list[index].Amount+amount);
        }

        // ---------- Crafting ----------

        /// <summary>Makes something by hand from what the bag holds.</summary>
        public CraftOutcome TryCraft(Recipe recipe)
        {
            if(Dead||recipe==null)return CraftOutcome.Refused;
            if(!Bag.Has(recipe.Cost))return CraftOutcome.Missing;
            if(Bag.Room(recipe.Result)<recipe.Amount)return CraftOutcome.NoRoom;
            Bag.Spend(recipe.Cost);
            Bag.Add(recipe.Result,recipe.Amount);
            UpdateQuest();
            return CraftOutcome.Made;
        }

        // ---------- Doors and storage ----------

        /// <summary>Opens a shut door or shuts an open one. False when the piece is no door.</summary>
        public bool TryToggleDoor(int id)
        {
            var piece=BuildRules.Find(data.structures,id);
            if(Dead||piece==null||!PieceCatalog.Get((PieceKind)piece.kind).Opens)return false;
            piece.open=!piece.open;
            return true;
        }

        /// <summary>What a storage crate holds, or null when the piece is not one.</summary>
        public Inventory Storage(int id)
        {
            if(storages.TryGetValue(id,out var storage))return storage;
            var piece=BuildRules.Find(data.structures,id);
            if(piece==null||!PieceCatalog.Get((PieceKind)piece.kind).Stores)return null;
            storage=new Inventory(piece.items,Balance.CrateStackScale);
            storages.Add(id,storage);
            return storage;
        }

        /// <summary>
        /// Moves items between the bag and a crate: as many of the amount as one side has and the
        /// other has room for. Returns how many moved.
        /// </summary>
        public int Transfer(int crateId,Item item,int amount,bool intoCrate)
        {
            var storage=Storage(crateId);
            if(Dead||storage==null||amount<=0)return 0;
            int moved=intoCrate?Bag.MoveTo(storage,item,amount):storage.MoveTo(Bag,item,amount);
            UpdateQuest();
            return moved;
        }

        // ---------- The opening quest ----------

        public bool Reached(QuestStep step){return (data.quest&1<<(int)step)!=0;}

        // Ticks off every step the survivor has reached. A later step vouches for the ones it
        // needed: whoever holds a tool has gathered its parts and twisted its rope.
        void UpdateQuest()
        {
            Reach(QuestStep.Tool,Bag.Count(Item.StoneAxe)>0||Bag.Count(Item.StonePick)>0);
            Reach(QuestStep.Rope,Bag.Count(Item.Rope)>0||Reached(QuestStep.Tool));
            Reach(QuestStep.Gather,Bag.Has(QuestCatalog.GatherNeeds)||Reached(QuestStep.Tool));
            Reach(QuestStep.Shelter,HasShelter);
            Reach(QuestStep.Fire,HasFire);
            Reach(QuestStep.Survive,data.won);
        }

        void Reach(QuestStep step,bool reached)
        {
            if(reached)data.quest|=1<<(int)step;
        }

        // ---------- Eating and sleeping ----------

        /// <summary>The food that would be eaten next, or null when the bag holds none.</summary>
        public ItemDefinition NextFood
        {
            get
            {
                foreach(var definition in ItemCatalog.All)
                    if(definition.Edible&&Bag.Count(definition.Item)>0)return definition;
                return null;
            }
        }

        public bool TryEat()
        {
            var food=NextFood;
            if(Dead||food==null||data.hunger>=Balance.MaxVital)return false;
            Bag.Spend(new[]{new ItemAmount(food.Item,1)});
            data.hunger=Math.Min(Balance.MaxVital,data.hunger+food.Hunger);
            data.health=Math.Min(Balance.MaxVital,data.health+food.Health);
            return true;
        }

        /// <summary>Sleeps through the rest of the night. Needs a roof overhead or a fire close by.</summary>
        public SleepOutcome TrySleep(bool warm,bool sheltered)
        {
            if(Dead)return SleepOutcome.Refused;
            if(!Night)return SleepOutcome.NotNight;
            if(!warm&&!sheltered)return SleepOutcome.Exposed;
            float untilMorning=Balance.NightEndMinutes-MinuteOfDay;
            if(untilMorning<=0)untilMorning+=Balance.MinutesPerDay;
            data.minutes=Math.Min(Balance.MaxMinutes,data.minutes+untilMorning);
            data.hunger=Math.Max(0,data.hunger-Balance.SleepHunger);
            data.stamina=Balance.MaxVital;
            CheckWon();
            return SleepOutcome.Slept;
        }

        // ---------- Building ----------

        /// <summary>
        /// The full verdict on a placement: the reason found by <see cref="BuildRules"/>, or a
        /// limit, or the bag not holding its cost.
        /// </summary>
        public PlacementIssue Judge(Placement placement)
        {
            if(!placement.Allowed)return placement.Issue;
            var definition=PieceCatalog.Get(placement.Kind);
            if(data.structures.Count>=Balance.MaxPieces||(definition.Warms&&Count(d=>d.Warms)>=Balance.MaxFires))return PlacementIssue.LimitReached;
            return Bag.Has(definition.Cost)?PlacementIssue.None:PlacementIssue.CannotAfford;
        }

        /// <summary>Builds the piece and takes its cost. Returns the new piece, or null when it may not be built.</summary>
        public StructureRecord TryPlace(Placement placement)
        {
            if(Dead||Judge(placement)!=PlacementIssue.None)return null;
            // The world may have changed since the placement was worked out.
            if(BuildRules.Check(placement.Kind,placement.X,placement.Y,placement.Z,placement.Yaw,placement.On,data.structures)!=PlacementIssue.None)return null;
            Bag.Spend(PieceCatalog.Get(placement.Kind).Cost);
            var piece=new StructureRecord
            {
                id=data.nextStructureId++,kind=(int)placement.Kind,
                x=placement.X,y=placement.Y,z=placement.Z,yaw=placement.Yaw,on=placement.On,
            };
            data.structures.Add(piece);
            UpdateQuest();
            return piece;
        }

        /// <summary>What dismantling a piece of this kind gives back.</summary>
        public static void Refund(PieceKind kind,List<ItemAmount> refund)
        {
            foreach(var entry in PieceCatalog.Get(kind).Cost)
            {
                int back=(int)(entry.Amount*Balance.DismantleRefundShare);
                if(back>0)refund.Add(new ItemAmount(entry.Item,back));
            }
        }

        /// <summary>
        /// Takes a piece down and returns part of its cost. A piece that carries others, or a
        /// foundation that something stands on, stays up until they are taken down first; a crate
        /// has to be emptied first, so nothing in it is lost.
        /// </summary>
        public DismantleOutcome TryDismantle(int id,List<ItemAmount> returned=null)
        {
            var piece=BuildRules.Find(data.structures,id);
            if(Dead||piece==null)return DismantleOutcome.Refused;
            foreach(var other in data.structures)
                if(other.on==id||BuildRules.StandsOn(other,piece))return DismantleOutcome.Carrying;
            var storage=Storage(id);
            if(storage!=null&&!storage.IsEmpty)return DismantleOutcome.NotEmpty;

            data.structures.Remove(piece);
            storages.Remove(id);
            var refund=new List<ItemAmount>();
            Refund((PieceKind)piece.kind,refund);
            foreach(var entry in refund)
            {
                int added=Bag.Add(entry.Item,entry.Amount);
                if(added>0)returned?.Add(new ItemAmount(entry.Item,added));
            }
            return DismantleOutcome.Done;
        }

        // ---------- Time ----------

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
            CheckWon();
        }

        void CheckWon()
        {
            if(data.won||Day<Balance.WinDay||!HasShelter||!HasFire||Dead)return;
            data.won=true;
            UpdateQuest();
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
            data.quest&=QuestCatalog.AllBits;
            data.health=Safe(data.health,Balance.MaxVital,0,Balance.MaxVital);
            data.hunger=Safe(data.hunger,Balance.StartHunger,0,Balance.MaxVital);
            data.stamina=Safe(data.stamina,Balance.MaxVital,0,Balance.MaxVital);
            data.minutes=Safe(data.minutes,Balance.StartMinutes,0,Balance.MaxMinutes);
            data.x=Safe(data.x,IslandShape.SpawnX,-Balance.WorldLimit,Balance.WorldLimit);
            data.z=Safe(data.z,IslandShape.SpawnZ,-Balance.WorldLimit,Balance.WorldLimit);
            data.yaw=Safe(data.yaw,0,-3600,3600);

            if(data.items==null)data.items=new List<ItemRecord>();
            if(data.resources==null)data.resources=new List<ResourceRecord>();
            data.resources.RemoveAll(r=>r==null||r.id<0||r.hits<0||r.hits>ResourceCatalog.MaxHitsOfAnyKind);
            foreach(var record in data.resources)record.goneAt=Safe(record.goneAt,0,0,Balance.MaxMinutes);
            SanitizeStructures();
        }

        void SanitizeStructures()
        {
            if(data.structures==null)data.structures=new List<StructureRecord>();
            var pieces=data.structures;
            pieces.RemoveAll(p=>p==null||p.id<0||!PieceCatalog.Known(p.kind)||!Finite(p.x)||!Finite(p.y)||!Finite(p.z)||!Finite(p.yaw)
                ||Math.Abs(p.x)>Balance.WorldLimit||Math.Abs(p.z)>Balance.WorldLimit);
            // Ids must be unique, and a carried piece is nothing without the piece under it.
            for(int i=pieces.Count-1;i>=0;i--)
                if(pieces.FindIndex(p=>p.id==pieces[i].id)!=i)pieces.RemoveAt(i);
            while(pieces.RemoveAll(p=>p.on!=StructureRecord.OnGround&&(p.on==p.id||BuildRules.Find(pieces,p.on)==null))>0){}
            if(pieces.Count>Balance.MaxPieces)pieces.RemoveRange(Balance.MaxPieces,pieces.Count-Balance.MaxPieces);
            while(pieces.RemoveAll(p=>p.on!=StructureRecord.OnGround&&BuildRules.Find(pieces,p.on)==null)>0){}
            foreach(var piece in pieces)
            {
                data.nextStructureId=Math.Max(data.nextStructureId,piece.id+1);
                var definition=PieceCatalog.Get((PieceKind)piece.kind);
                // Only doors open and only crates hold things, whatever the file says.
                piece.open&=definition.Opens;
                if(piece.items==null||!definition.Stores)piece.items=new List<ItemRecord>();
            }
            data.nextStructureId=Math.Max(0,data.nextStructureId);
        }

        // ---------- Helpers ----------

        static float ClampVital(float value){return Math.Max(0,Math.Min(Balance.MaxVital,value));}
        static bool Finite(float value){return !float.IsNaN(value)&&!float.IsInfinity(value);}
        static float Safe(float value,float fallback,float min,float max){return Finite(value)?Math.Max(min,Math.Min(max,value)):fallback;}
    }
}
