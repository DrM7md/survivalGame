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
    /// A strike is a swing (<see cref="SwingCycle"/>): the blow, and everything it does to the
    /// world, lands at the swing's moment of impact, not on the click.
    /// </summary>
    public sealed class SurvivorActions
    {
        // Using a door, crate or bed cannot be repeated faster than this.
        const float CooldownSeconds=.4f;
        const int HitChips=7,FellChips=18;
        // How fast the gestures of using something and of making something by hand play.
        const float UseGestureSpeed=1.6f,CraftGestureSpeed=2.2f;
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
        readonly ImpactFeel feel;
        readonly Action<int> openCrate;
        readonly BuildProbe probe;
        readonly List<ItemAmount> gained=new List<ItemAmount>();
        readonly SwingCycle swings=new SwingCycle();
        ResourceNode struck;
        StructurePiece usable;
        Vector3 aimPoint,strikePoint;
        float readyAt;
        int swingCount;
        HeldTool lastTool;

        /// <summary>The resource under the crosshair and within reach, or null.</summary>
        public ResourceNode Target {get;private set;}
        /// <summary>Something under the crosshair can be struck or used.</summary>
        public bool OnTarget=>Target!=null||usable!=null;

        /// <summary>Share of the normal walking pace allowed right now: less while swinging.</summary>
        public float Pace=>swings.Swinging(Time.time)?Locomotion.SwingPace:1;

        /// <param name="onProgress">Called after any action that changed the game, so it can be saved.</param>
        /// <param name="feel">The jolt and hit-stop of a blow landing.</param>
        /// <param name="openCrate">Shows what the crate with this id holds.</param>
        public SurvivorActions(SurvivalRules rules,IslandWorld world,SurvivorPawn survivor,BuildProbe probe,GameHud hud,ForestAudio audio,Action onProgress,ImpactFeel feel,Action<int> openCrate)
        {
            this.feel=feel;
            this.openCrate=openCrate;
            this.rules=rules;
            this.world=world;
            this.survivor=survivor;
            this.hud=hud;
            this.audio=audio;
            this.onProgress=onProgress;
            this.probe=probe;
            UpdateHands();
        }

        Vector3 Position=>survivor.transform.position;
        bool Warm=>rules.WarmAt(Position.x,Position.z);
        bool HasAxe=>rules.Bag.Count(Item.StoneAxe)>0;
        bool HasPick=>rules.Bag.Count(Item.StonePick)>0;

        /// <summary>Call every frame: tracks what the crosshair is on, starts queued swings and lands blows.</summary>
        public void Tick(Ray view)
        {
            Target=world.Nodes.Aimed(view,Position);
            usable=AimedUsable(view);
            // The marker steps aside while the arm swings, so the blow itself reads clearly.
            if(Target==null||swings.Swinging(Time.time))world.Marker.Hide();
            else
            {
                aimPoint=Target.PointFacing(view);
                world.Marker.Show(aimPoint-view.direction*MarkerStandOff);
            }

            float now=Time.time;
            if(swings.QueuedReady(now))Swing();
            if(swings.Lands(now))Blow();
            if(!swings.Swinging(now))UpdateHands();
        }

        /// <summary>Stops tracking, for while the survivor is busy building or in a panel.</summary>
        public void Rest()
        {
            Target=null;
            usable=null;
            world.Marker.Hide();
            swings.Cancel();
            struck=null;
        }

        /// <summary>Uses the door, crate or bed the crosshair is on.</summary>
        public void Interact()
        {
            if(usable==null||!Ready())return;
            var definition=PieceCatalog.Get(usable.Kind);
            survivor.Gesture(SurvivorMotion.Interact,UseGestureSpeed);
            if(definition.Sleepable)Sleep();
            else if(definition.Opens)ToggleDoor(usable);
            else if(definition.Stores)openCrate(usable.Id);
        }

        /// <summary>
        /// Strikes at what the crosshair is on. Held input is fine: the swings themselves pace the
        /// repeats, and a click during a swing queues the next one. The arm swings whether or not
        /// anything is there; only a swing at a target lands a blow.
        /// </summary>
        public void Strike()
        {
            if(swings.Ask(Time.time))Swing();
        }

        public void Eat()
        {
            var food=rules.NextFood;
            if(!rules.TryEat())
            {
                hud.Refuse(food==null?TextId.NoFood:TextId.Full);
                return;
            }
            audio.Eat();
            hud.Note(Loc.Format(TextId.Ate,Loc.Get(ResourceTexts.Name(food.Item)),food.Hunger),Tone.Good,food.Item);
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
                case CraftOutcome.Missing: hud.Refuse(Loc.Format(TextId.IssueCost,ResourceTexts.List(ResourceTexts.Missing(recipe.Cost,rules.Bag)))); return;
                case CraftOutcome.NoRoom: hud.Refuse(TextId.CraftNoRoom); return;
                case CraftOutcome.Refused: return;
            }
            audio.Build();
            survivor.Gesture(SurvivorMotion.Kneel,CraftGestureSpeed);
            hud.Note(Loc.Format(TextId.Crafted,Loc.Get(ResourceTexts.Name(recipe.Result))),Tone.Good,recipe.Result);
            Commit();
        }

        /// <summary>Moves a stack, or one item of it, between the bag and a crate.</summary>
        public void Transfer(int crateId,Item item,bool intoCrate,bool single)
        {
            var from=intoCrate?rules.Bag:rules.Storage(crateId);
            if(from==null||from.Count(item)==0)return;
            if(rules.Transfer(crateId,item,single?1:from.Count(item),intoCrate)==0)
            {
                hud.Refuse(TextId.TransferNoRoom);
                return;
            }
            Commit();
        }

        /// <summary>The prompt to show for what the crosshair is on, or a warning of the cold, or null.</summary>
        public Prompt? Hint(bool exposedToCold)
        {
            TextId? use=UseHint();
            if(use.HasValue)return Prompt.For(use.Value,GameAction.Interact);
            if(exposedToCold)return Prompt.Note(Loc.Get(TextId.Cold),true);
            return Target==null?(Prompt?)null:Prompt.For(ResourceTexts.Hint(Target.Kind),GameAction.Primary);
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

        // ---------- Swings ----------

        // Begins a swing at whatever the crosshair is on now: the kind of swing suits the target
        // and the tools in the bag, and the tool for it goes into the hand.
        void Swing()
        {
            float now=Time.time;
            NodeKind? kind=Target!=null?Target.Kind:(NodeKind?)null;
            StrikeStyle style=Strikes.Choose(kind,HasAxe,HasPick,lastTool,swingCount++);
            swings.Begin(style,now);
            struck=Target;
            strikePoint=aimPoint;
            HeldTool tool=Strikes.Holding(style,lastTool,HasAxe,HasPick);
            if(tool!=HeldTool.None)lastTool=tool;
            survivor.Hold(tool);
            survivor.Swing(style,struck!=null?strikePoint:(Vector3?)null);
            audio.Swing(tool!=HeldTool.None);
        }

        // The swing's moment of impact: the blow lands on what was aimed at when it began.
        void Blow()
        {
            var node=struck;
            struck=null;
            if(node==null)return;
            if(Harvest(node))Commit();
        }

        bool BareHanded=>swings.Style!=StrikeStyle.Chop&&swings.Style!=StrikeStyle.Hew;

        // ---------- The actions. Each returns true when the game state changed. ----------

        bool Harvest(ResourceNode node)
        {
            if(!node.Available)return false;
            gained.Clear();
            HarvestOutcome outcome=rules.TryHarvest(node.Id,node.Kind,gained);
            if(outcome==HarvestOutcome.Tired||outcome==HarvestOutcome.BagFull||outcome==HarvestOutcome.Refused)
            {
                // The blow still lands, it just gathers nothing.
                audio.Impact(node.Kind,BareHanded);
                feel.Glance();
                if(outcome==HarvestOutcome.Tired)return Refuse(TextId.Rest);
                if(outcome==HarvestOutcome.BagFull)return Refuse(TextId.BagFull);
                return false;
            }

            bool usedUp=outcome==HarvestOutcome.UsedUp;
            Vector3 blowDirection=node.transform.position-Position;
            world.Chips.Emit(strikePoint,-blowDirection,node.ChipColor,usedUp?FellChips:HitChips);
            if(usedUp)node.PlayDepleted(Position);
            else node.PlayHit(Position);
            audio.Impact(node.Kind,BareHanded);
            if(usedUp)audio.Fall();
            feel.Hit(usedUp);
            hud.Gained(gained);
            return true;
        }

        void Sleep()
        {
            switch(rules.TrySleep(Warm,rules.ShelteredAt(Position.x,Position.y,Position.z)))
            {
                case SleepOutcome.NotNight: hud.Refuse(TextId.SleepByDay); return;
                case SleepOutcome.Exposed: hud.Refuse(TextId.SleepExposed); return;
                case SleepOutcome.Refused: return;
            }
            hud.Note(Loc.Get(TextId.Slept),Tone.Good,glyph:Glyph.Moon);
            Commit();
        }

        void ToggleDoor(StructurePiece door)
        {
            Vector3 apart=door.Centre-Position;
            apart.y=0;
            if(door.Record.open&&apart.sqrMagnitude<DoorwayClearance*DoorwayClearance)
            {
                hud.Refuse(TextId.DoorBlocked);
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

        // Between swings the hand holds the tool last used, or the first one made.
        void UpdateHands()
        {
            HeldTool tool=Strikes.Holding(null,lastTool,HasAxe,HasPick);
            lastTool=tool;
            survivor.Hold(tool);
        }

        bool Refuse(TextId reason){hud.Refuse(reason);return false;}

        void Commit()
        {
            if(!swings.Swinging(Time.time))UpdateHands();
            hud.Refresh(rules);
            onProgress?.Invoke();
        }
    }
}
