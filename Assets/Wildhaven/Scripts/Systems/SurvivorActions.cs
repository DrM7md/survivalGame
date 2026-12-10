using System;
using UnityEngine;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// What the survivor can do with the selected tool: harvest, light a fire, build, eat.
    /// Each action asks <see cref="SurvivalRules"/> first, then updates the world, sound and HUD.
    /// </summary>
    public sealed class SurvivorActions
    {
        const float CooldownSeconds=.4f,FirePlacementDistance=1.9f;
        // The blow lands when the axe reaches the bottom of its swing, not on the click.
        const float ImpactDelaySeconds=.125f;
        const float HitShake=.06f,FellShake=.16f;
        const int HitChips=7,FellChips=18;
        // The marker floats this far in front of the surface so it is never buried in it.
        const float MarkerStandOff=.45f;

        readonly SurvivalRules rules;
        readonly IslandWorld world;
        readonly SurvivorPawn survivor;
        readonly GameHud hud;
        readonly ForestAudio audio;
        readonly Action onProgress;
        readonly Action<float> shakeView;
        ResourceNode struck;
        Vector3 aimPoint,strikePoint;
        float readyAt,impactAt;

        public Tool Selected {get;private set;}
        /// <summary>The resource under the crosshair and within reach, or null.</summary>
        public ResourceNode Target {get;private set;}

        /// <param name="onProgress">Called after any action that changed the game, so it can be saved.</param>
        /// <param name="shakeView">Jolts the camera by the given strength.</param>
        public SurvivorActions(SurvivalRules rules,IslandWorld world,SurvivorPawn survivor,GameHud hud,ForestAudio audio,Action onProgress,Action<float> shakeView)
        {
            this.shakeView=shakeView;
            this.rules=rules;
            this.world=world;
            this.survivor=survivor;
            this.hud=hud;
            this.audio=audio;
            this.onProgress=onProgress;
        }

        Vector3 Position=>survivor.transform.position;

        public void Select(Tool tool)
        {
            Selected=tool;
            hud.Refresh(rules);
        }

        public void SelectNextPiece(){Select(rules.RequiredPiece);}

        /// <summary>Call every frame: tracks what the crosshair is on and lands pending blows.</summary>
        public void Tick(Ray view)
        {
            Target=Selected==Tool.Axe?world.Nodes.Aimed(view,Position):null;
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

        /// <summary>Uses the selected tool. Held input is fine: a short cooldown paces repeats.</summary>
        public void Interact()
        {
            if(Time.unscaledTime<readyAt)return;
            readyAt=Time.unscaledTime+CooldownSeconds;

            if(Selected==Tool.Axe){SwingAxe();return;}
            bool changed=Selected==Tool.Campfire?LightFire():BuildPiece();
            if(changed)Commit();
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
            if(!rules.TryEat())
            {
                hud.Toast(rules.Berries==0?TextId.NoBerries:TextId.Full);
                return;
            }
            audio.Eat();
            hud.Toast(Loc.Format(TextId.Ate,Balance.BerryHunger));
            Commit();
        }

        /// <summary>The prompt to show for the current tool and surroundings, or null.</summary>
        public TextId? Hint(bool exposedToCold)
        {
            if(exposedToCold)return TextId.Cold;
            if(Selected==Tool.Campfire)return TextId.HintFire;
            if(Selected!=Tool.Axe)return rules.ShelterComplete?(TextId?)null:TextId.HintBuild;
            return Target==null?(TextId?)null:ResourceTexts.Hint(Target.Kind);
        }

        // ---------- The tool actions. Each returns true when the game state changed. ----------

        bool Harvest(ResourceNode node)
        {
            if(!node.Available)return false;
            if(!rules.TryHarvest(node.Kind))return Refuse(TextId.Rest);

            rules.RecordHit(node.Id);
            bool usedUp=world.Nodes.IsDepleted(node);
            Vector3 blowDirection=node.transform.position-Position;
            world.Chips.Emit(strikePoint,-blowDirection,node.ChipColor,usedUp?FellChips:HitChips);
            if(usedUp)node.PlayDepleted(Position);
            else node.PlayHit(Position);
            audio.Play(Tool.Axe);
            if(usedUp)audio.Fall();
            shakeView(usedUp?FellShake:HitShake);
            hud.Toast(Loc.Format(TextId.Gained,node.Definition.Yield,Loc.Get(ResourceTexts.Name(node.Kind))));
            return true;
        }

        bool LightFire()
        {
            Vector3 spot=Position+survivor.transform.forward*FirePlacementDistance;
            spot.y=IslandShape.Height(spot.x,spot.z);
            if(!world.CanPlaceFire(spot))return Refuse(TextId.FireSpace);
            if(!rules.TryFire(spot.x,spot.z))
                return Refuse(Loc.Format(TextId.FireCost,Balance.FireWoodCost,Balance.FireStoneCost,Balance.MaxFires));

            world.Fires.Add(spot);
            audio.Play(Tool.Campfire);
            hud.Toast(TextId.FireBuilt);
            return true;
        }

        bool BuildPiece()
        {
            if(Vector3.Distance(Position,world.Shelter.Position)>ShelterSite.BuildReach)return Refuse(TextId.NearShelter);
            if(rules.ShelterComplete)return Refuse(TextId.ShelterReady);
            if(Selected!=rules.RequiredPiece)
            {
                // Be helpful: switch to the right piece so the next press builds it.
                hud.Toast(TextId.WrongPiece);
                SelectNextPiece();
                return false;
            }
            if(!rules.TryBuild(Selected))return Refuse(TextId.NeedWood);

            world.Shelter.AddPiece(rules.Pieces-1);
            audio.Play(Selected);
            hud.Toast(rules.ShelterComplete?TextId.ShelterReady:TextId.PieceBuilt);
            // Building must never imprison the survivor inside a newly placed wall.
            survivor.Teleport(world.Shelter.EntrancePoint);
            if(!rules.ShelterComplete)Selected=rules.RequiredPiece;
            return true;
        }

        bool Refuse(TextId reason){hud.Toast(reason);return false;}
        bool Refuse(string reason){hud.Toast(reason);return false;}

        void Commit()
        {
            hud.Refresh(rules);
            onProgress?.Invoke();
        }
    }
}
