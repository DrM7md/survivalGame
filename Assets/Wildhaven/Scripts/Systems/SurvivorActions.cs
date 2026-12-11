using System;
using System.Collections.Generic;
using UnityEngine;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// What the survivor does with bare hands and the axe: gather from what the crosshair is on,
    /// eat, and sleep on a bed. Each action asks <see cref="SurvivalRules"/> first, then updates
    /// the world, sound and HUD. Building is the business of <see cref="BuildMode"/>.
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
        // How close the survivor must be to a bed to lie down on it.
        const float BedReach=3;

        readonly SurvivalRules rules;
        readonly IslandWorld world;
        readonly SurvivorPawn survivor;
        readonly GameHud hud;
        readonly ForestAudio audio;
        readonly Action onProgress;
        readonly Action<float> shakeView;
        readonly BuildProbe probe;
        readonly List<ItemAmount> gained=new List<ItemAmount>();
        ResourceNode struck;
        StructurePiece bed;
        Vector3 aimPoint,strikePoint;
        float readyAt,impactAt;

        /// <summary>The resource under the crosshair and within reach, or null.</summary>
        public ResourceNode Target {get;private set;}
        /// <summary>Something under the crosshair can be used: a resource or a bed.</summary>
        public bool OnTarget=>Target!=null||bed!=null;

        /// <param name="onProgress">Called after any action that changed the game, so it can be saved.</param>
        /// <param name="shakeView">Jolts the camera by the given strength.</param>
        public SurvivorActions(SurvivalRules rules,IslandWorld world,SurvivorPawn survivor,BuildProbe probe,GameHud hud,ForestAudio audio,Action onProgress,Action<float> shakeView)
        {
            this.shakeView=shakeView;
            this.rules=rules;
            this.world=world;
            this.survivor=survivor;
            this.hud=hud;
            this.audio=audio;
            this.onProgress=onProgress;
            this.probe=probe;
        }

        Vector3 Position=>survivor.transform.position;
        bool Warm=>rules.WarmAt(Position.x,Position.z);

        /// <summary>Call every frame: tracks what the crosshair is on and lands pending blows.</summary>
        public void Tick(Ray view)
        {
            Target=world.Nodes.Aimed(view,Position);
            bed=Target==null?AimedBed(view):null;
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
            bed=null;
            world.Marker.Hide();
        }

        /// <summary>Uses what the crosshair is on. Held input is fine: a short cooldown paces repeats.</summary>
        public void Interact()
        {
            if(Time.unscaledTime<readyAt)return;
            readyAt=Time.unscaledTime+CooldownSeconds;
            if(bed!=null)Sleep();
            else SwingAxe();
        }

        // Swings whether or not anything is in the way; only a swing at a target lands a blow.
        void SwingAxe()
        {
            survivor.SwingAxe();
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

        /// <summary>The prompt to show for what the crosshair is on, or null.</summary>
        public TextId? Hint(bool exposedToCold)
        {
            if(bed!=null&&rules.Night)return TextId.HintSleep;
            if(exposedToCold)return TextId.Cold;
            return Target==null?(TextId?)null:ResourceTexts.Hint(Target.Kind);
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

        // The bed the crosshair is on, if the survivor stands close enough to lie down on it.
        StructurePiece AimedBed(Ray view)
        {
            probe.LookSpot(view,out StructurePiece piece);
            if(piece==null||!PieceCatalog.Get(piece.Kind).Sleepable)return null;
            return (piece.Centre-Position).sqrMagnitude<=BedReach*BedReach?piece:null;
        }

        bool Refuse(TextId reason){hud.Toast(reason);return false;}

        void Commit()
        {
            hud.Refresh(rules);
            onProgress?.Invoke();
        }
    }
}
