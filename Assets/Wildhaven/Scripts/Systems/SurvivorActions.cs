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

        readonly SurvivalRules rules;
        readonly ForestWorld world;
        readonly SurvivorPawn survivor;
        readonly GameHud hud;
        readonly ForestAudio audio;
        readonly Action onProgress;
        float readyAt;

        public Tool Selected {get;private set;}

        /// <param name="onProgress">Called after any action that changed the game, so it can be saved.</param>
        public SurvivorActions(SurvivalRules rules,ForestWorld world,SurvivorPawn survivor,GameHud hud,ForestAudio audio,Action onProgress)
        {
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

        /// <summary>Uses the selected tool. Held input is fine: a short cooldown paces repeats.</summary>
        public void Interact()
        {
            if(Time.unscaledTime<readyAt)return;
            readyAt=Time.unscaledTime+CooldownSeconds;

            bool changed=Selected==Tool.Axe?Harvest():Selected==Tool.Campfire?LightFire():BuildPiece();
            if(changed)Commit();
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
            var node=world.Nodes.Closest(Position);
            return node==null?(TextId?)null:ResourceTexts.Hint(node.Kind);
        }

        // ---------- The three tool actions. Each returns true when the game state changed. ----------

        bool Harvest()
        {
            var node=world.Nodes.Closest(Position);
            if(node==null)return Refuse(TextId.ComeCloser);
            if(!rules.TryHarvest(node.Kind))return Refuse(TextId.Rest);

            rules.RecordHit(node.Id);
            world.Nodes.RefreshDepletion(node);
            survivor.SwingAxe();
            audio.Play(Tool.Axe);
            hud.Toast(Loc.Format(TextId.Gained,node.Definition.Yield,Loc.Get(ResourceTexts.Name(node.Kind))));
            return true;
        }

        bool LightFire()
        {
            Vector3 spot=Position+survivor.transform.forward*FirePlacementDistance;
            spot.y=0;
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
