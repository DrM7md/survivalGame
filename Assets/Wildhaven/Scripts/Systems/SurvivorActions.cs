using System;
using System.Collections.Generic;
using UnityEngine;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// What the survivor does with bare hands and stone tools: strike what the crosshair is on to
    /// gather from it, use a door, a crate or a bed, eat, make things by hand and move them in
    /// and out of crates. Each action asks <see cref="SurvivalRules"/> first, then updates the
    /// world, sound and HUD. Building is the business of <see cref="BuildMode"/>.
    /// </summary>
    public sealed class SurvivorActions
    {
        const float CooldownSeconds=.4f;
        // The blow lands when the axe reaches the bottom of its swing, not on the click.
        const float ImpactDelaySeconds=.125f;
        const float HitShake=.06f,FellShake=.16f;
        const int HitChips=7,FellChips=18;
        // The marker floats this far in front of the surface so it is never buried in it.
        const float MarkerStandOff=.45f;
        // How close the survivor must be to a door, a crate or a bed to use it.
        const float UseReach=3;
        // A door does not shut on someone standing this close to the middle of its doorway.
        const float DoorwayClearance=.6f;

        readonly SurvivalRules rules;
        readonly IslandWorld world;
        readonly SurvivorPawn survivor;
        readonly GameHud hud;
        readonly ForestAudio audio;
        readonly Action onProgress;
        readonly Action<float> shakeView;
        readonly Action<int> openCrate;
        readonly BuildProbe probe;
        readonly List<ItemAmount> gained=new List<ItemAmount>();
        ResourceNode struck;
        StructurePiece usable;
        Vector3 aimPoint,strikePoint;
        float readyAt,impactAt;

        /// <summary>The resource under the crosshair and within reach, or null.</summary>
        public ResourceNode Target {get;private set;}
        /// <summary>Something under the crosshair can be struck or used.</summary>
        public bool OnTarget=>Target!=null||usable!=null;

        /// <param name="onProgress">Called after any action that changed the game, so it can be saved.</param>
        /// <param name="shakeView">Jolts the camera by the given strength.</param>
        /// <param name="openCrate">Shows what the crate with this id holds.</param>
        public SurvivorActions(SurvivalRules rules,IslandWorld world,SurvivorPawn survivor,BuildProbe probe,GameHud hud,ForestAudio audio,Action onProgress,Action<float> shakeView,Action<int> openCrate)
        {
            this.shakeView=shakeView;
            this.openCrate=openCrate;
            this.rules=rules;
            this.world=world;
            this.survivor=survivor;
            this.hud=hud;
            this.audio=audio;
            this.onProgress=onProgress;
            this.probe=probe;
            ShowTool();
        }

        Vector3 Position=>survivor.transform.position;
        bool Warm=>rules.WarmAt(Position.x,Position.z);

        /// <summary>Call every frame: tracks what the crosshair is on and lands pending blows.</summary>
        public void Tick(Ray view)
        {
            Target=world.Nodes.Aimed(view,Position);
            usable=AimedUsable(view);
            if(Target==null)world.Marker.Hide();
            else
            {
                aimPoint=Target.PointFacing(view);
                world.Marker.Show(aimPoint-view.direction*MarkerStandOff);
            }

            if(struck==null||Time.time<impactAt)return;
            var node=struck;
            struck=null;
            if(Harvest(node))Commit();
        }

        /// <summary>Stops tracking, for while the survivor is busy building.</summary>
        public void Rest()
        {
            Target=null;
            usable=null;
            world.Marker.Hide();
        }

        /// <summary>Uses the door, crate or bed the crosshair is on.</summary>
        public void Interact()
        {
            if(usable==null||!Ready())return;
            var definition=PieceCatalog.Get(usable.Kind);
            if(definition.Sleepable)Sleep();
            else if(definition.Opens)ToggleDoor(usable);
            else if(definition.Stores)openCrate(usable.Id);
        }

        /// <summary>
        /// Strikes at what the crosshair is on. Held input is fine: a short cooldown paces repeats.
        /// The arm swings whether or not anything is there; only a swing at a target lands a blow.
        /// </summary>
        public void Strike()
        {
            if(!Ready())return;
            survivor.Swing();
            if(Target==null)return;
            survivor.Face(Target.transform.position);
            struck=Target;
            strikePoint=aimPoint;
            impactAt=Time.time+ImpactDelaySeconds;
        }

        public void Eat()
        {
            var food=rules.NextFood;
            if(!rules.TryEat())
            {
                hud.Toast(food==null?TextId.NoFood:TextId.Full);
                return;
            }
            audio.Eat();
            hud.Toast(Loc.Format(TextId.Ate,Loc.Get(ResourceTexts.Name(food.Item)),food.Hunger));
            Commit();
        }

        /// <summary>The one button of a touch screen: uses what can be used, otherwise strikes.</summary>
        public void Act()
        {
            if(usable!=null)Interact();
            else Strike();
        }

        /// <summary>Makes something by hand.</summary>
        public void Craft(Recipe recipe)
        {
            switch(rules.TryCraft(recipe))
            {
                case CraftOutcome.Missing: hud.Toast(Loc.Format(TextId.IssueCost,ResourceTexts.List(ResourceTexts.Missing(recipe.Cost,rules.Bag)))); return;
                case CraftOutcome.NoRoom: hud.Toast(TextId.CraftNoRoom); return;
                case CraftOutcome.Refused: return;
            }
            audio.Build();
            hud.Toast(Loc.Format(TextId.Crafted,Loc.Get(ResourceTexts.Name(recipe.Result))));
            Commit();
        }

        /// <summary>Moves a stack, or one item of it, between the bag and a crate.</summary>
        public void Transfer(int crateId,Item item,bool intoCrate,bool single)
        {
            var from=intoCrate?rules.Bag:rules.Storage(crateId);
            if(from==null||from.Count(item)==0)return;
            if(rules.Transfer(crateId,item,single?1:from.Count(item),intoCrate)==0)
            {
                hud.Toast(TextId.TransferNoRoom);
                return;
            }
            Commit();
        }

        /// <summary>The prompt to show for what the crosshair is on, as logical text, or null.</summary>
        public string Hint(bool exposedToCold)
        {
            TextId? use=UseHint();
            if(use.HasValue)return ControlTexts.Prompt(use.Value,GameAction.Interact);
            if(exposedToCold)return Loc.Get(TextId.Cold);
            return Target==null?null:ControlTexts.Prompt(ResourceTexts.Hint(Target.Kind),GameAction.Primary);
        }

        TextId? UseHint()
        {
            if(usable==null)return null;
            var definition=PieceCatalog.Get(usable.Kind);
            if(definition.Opens)return usable.Record.open?TextId.HintDoorClose:TextId.HintDoorOpen;
            if(definition.Stores)return TextId.HintCrate;
            return definition.Sleepable&&rules.Night?TextId.HintSleep:(TextId?)null;
        }

        bool Ready()
        {
            if(Time.unscaledTime<readyAt)return false;
            readyAt=Time.unscaledTime+CooldownSeconds;
            return true;
        }

        // ---------- The actions. Each returns true when the game state changed. ----------

        bool Harvest(ResourceNode node)
        {
            if(!node.Available)return false;
            gained.Clear();
            HarvestOutcome outcome=rules.TryHarvest(node.Id,node.Kind,gained);
            switch(outcome)
            {
                case HarvestOutcome.Tired: return Refuse(TextId.Rest);
                case HarvestOutcome.BagFull: return Refuse(TextId.BagFull);
                case HarvestOutcome.Refused: return false;
            }

            bool usedUp=outcome==HarvestOutcome.UsedUp;
            Vector3 blowDirection=node.transform.position-Position;
            world.Chips.Emit(strikePoint,-blowDirection,node.ChipColor,usedUp?FellChips:HitChips);
            if(usedUp)node.PlayDepleted(Position);
            else node.PlayHit(Position);
            audio.Chop();
            if(usedUp)audio.Fall();
            shakeView(usedUp?FellShake:HitShake);
            hud.Toast(ResourceTexts.List(gained,"+"));
            return true;
        }

        void Sleep()
        {
            switch(rules.TrySleep(Warm,rules.ShelteredAt(Position.x,Position.y,Position.z)))
            {
                case SleepOutcome.NotNight: hud.Toast(TextId.SleepByDay); return;
                case SleepOutcome.Exposed: hud.Toast(TextId.SleepExposed); return;
                case SleepOutcome.Refused: return;
            }
            hud.Toast(TextId.Slept);
            Commit();
        }

        void ToggleDoor(StructurePiece door)
        {
            Vector3 apart=door.Centre-Position;
            apart.y=0;
            if(door.Record.open&&apart.sqrMagnitude<DoorwayClearance*DoorwayClearance)
            {
                hud.Toast(TextId.DoorBlocked);
                return;
            }
            if(!rules.TryToggleDoor(door.Id))return;
            door.ShowOpen();
            audio.Build();
            Commit();
        }

        // The door, crate or bed the crosshair is on, if the survivor stands close enough to use it.
        StructurePiece AimedUsable(Ray view)
        {
            probe.LookSpot(view,out StructurePiece piece);
            if(piece==null)return null;
            var definition=PieceCatalog.Get(piece.Kind);
            if(!definition.Sleepable&&!definition.Opens&&!definition.Stores)return null;
            return (piece.Centre-Position).sqrMagnitude<=UseReach*UseReach?piece:null;
        }

        // The stone tool is in the survivor's hand from the moment one is in the bag.
        void ShowTool()
        {
            survivor.ShowTool(rules.Bag.Count(Item.StoneAxe)>0||rules.Bag.Count(Item.StonePick)>0);
        }

        bool Refuse(TextId reason){hud.Toast(reason);return false;}

        void Commit()
        {
            ShowTool();
            hud.Refresh(rules);
            onProgress?.Invoke();
        }
    }
}
