using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// Free building: while it is on, a see-through preview of the chosen piece follows the
    /// centre of the view, green where it may stand and red where it may not. Where the piece
    /// goes and whether it may is decided by <see cref="BuildRules"/> and
    /// <see cref="SurvivalRules"/>; this class feeds them the aim, shows the answer and carries
    /// out placing and dismantling in the world, the sound and the HUD.
    /// </summary>
    public sealed class BuildMode
    {
        const string GhostShaderName="WildhavenGhost";
        const float CooldownSeconds=.3f;
        const int PlaceChips=10,DismantleChips=14;
        const string ChipColor="#C3A677";
        static readonly Color Allowed=new Color(.45f,1,.55f,.42f),Refused=new Color(1,.32f,.25f,.42f);
        // The preview is drawn a hair larger than the piece, so it never flickers against a neighbour.
        const float GhostScale=1.01f;

        readonly SurvivalRules rules;
        readonly IslandWorld world;
        readonly Transform survivor;
        readonly GameHud hud;
        readonly ForestAudio audio;
        readonly Action onProgress;
        readonly BuildProbe probe;
        readonly Transform ghost;
        readonly MeshFilter ghostMesh;
        readonly Material ghostMaterial;
        readonly List<ItemAmount> returned=new List<ItemAmount>();

        Placement placement;
        PlacementIssue issue;
        StructurePiece aimed;
        int turns;
        float readyAt;

        public bool Active {get;private set;}
        /// <summary>Switched on, pieces that can stand alone ignore sockets until it is switched off again.</summary>
        public bool FreePlacement {get;private set;}
        public PieceKind Selected {get;private set;}

        /// <param name="onProgress">Called after anything was built or dismantled, so it can be saved.</param>
        /// <summary>A piece was built or taken down, for the survivor to gesture at it.</summary>
        public event Action Worked;

        public BuildMode(SurvivalRules rules,IslandWorld world,Transform survivor,BuildProbe probe,GameHud hud,ForestAudio audio,Action onProgress)
        {
            this.rules=rules;
            this.world=world;
            this.survivor=survivor;
            this.hud=hud;
            this.audio=audio;
            this.onProgress=onProgress;
            this.probe=probe;

            var shader=Resources.Load<Shader>(GhostShaderName);
            if(shader==null)throw new InvalidOperationException(GhostShaderName+" shader is missing from Resources.");
            ghostMaterial=new Material(shader);
            var holder=new GameObject("Build preview");
            holder.transform.SetParent(world.transform,false);
            holder.transform.localScale=Vector3.one*GhostScale;
            ghost=holder.transform;
            ghostMesh=holder.AddComponent<MeshFilter>();
            var renderer=holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=ghostMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            Selected=PieceCatalog.All[0].Kind;
            ghostMesh.sharedMesh=world.Structures.Preview(Selected);
            holder.SetActive(false);
        }

        public void Dispose(){UnityEngine.Object.Destroy(ghostMaterial);}

        // ---------- Choosing ----------

        public void Toggle()
        {
            Active=!Active;
            ghost.gameObject.SetActive(Active);
            if(!Active)aimed=null;
            hud.Refresh(rules);
        }

        public void Select(PieceKind kind)
        {
            Selected=kind;
            turns=0;
            ghostMesh.sharedMesh=world.Structures.Preview(kind);
            hud.Refresh(rules);
        }

        /// <summary>Chooses by position in the build menu; positions past the end are ignored.</summary>
        public void SelectSlot(int slot)
        {
            if(slot>=0&&slot<PieceCatalog.All.Length)Select(PieceCatalog.All[slot].Kind);
        }

        /// <summary>Steps to the next (+1) or previous (-1) piece of the build menu, wrapping round.</summary>
        public void Cycle(int step)
        {
            int count=PieceCatalog.All.Length;
            int slot=Array.FindIndex(PieceCatalog.All,definition=>definition.Kind==Selected);
            SelectSlot(((slot+step)%count+count)%count);
        }

        public void Rotate(){turns++;}

        public void ToggleFreePlacement()
        {
            FreePlacement=!FreePlacement;
            hud.Refresh(rules);
        }

        /// <summary>Leaves building, if it is on.</summary>
        public void Close()
        {
            if(Active)Toggle();
        }

        // ---------- Every frame ----------

        /// <summary>Works out where the piece would go for this view and shows it.</summary>
        /// <param name="facing">The way the builder looks, in degrees; a freely placed piece is turned to match.</param>
        /// <param name="freeHeld">The free-placement key is down, which does for a moment what the switch does for good.</param>
        public void Tick(Ray view,float facing,bool freeHeld=false)
        {
            Vector3 spot=probe.LookSpot(view,out aimed);
            if(aimed!=null&&!WithinReach(aimed.Centre))aimed=null;

            Vector3 builder=survivor.position;
            var aim=new BuildAim
            {
                X=spot.x,Y=spot.y,Z=spot.z,
                DirectionX=view.direction.x,DirectionY=view.direction.y,DirectionZ=view.direction.z,
                Yaw=facing,Turns=turns,BuilderX=builder.x,BuilderZ=builder.z,Free=FreePlacement||freeHeld,
            };
            placement=BuildRules.Resolve(Selected,aim,rules.Structures);
            if(placement.Allowed&&probe.Obstructed(placement))placement.Issue=PlacementIssue.Blocked;
            issue=rules.Judge(placement);

            ghost.SetPositionAndRotation(new Vector3(placement.X,placement.Y,placement.Z),Structures.Rotation(placement.Yaw));
            ghostMaterial.color=issue==PlacementIssue.None?Allowed:Refused;
        }

        /// <summary>What to tell the player about the piece in hand: how to place it, or why it cannot go here.</summary>
        public Prompt Hint()
        {
            if(issue!=PlacementIssue.None)return Prompt.Note(BuildTexts.Issue(issue,Selected,rules.Bag),true);
            return Prompt.For(TextId.BuildPlace,GameAction.Place,Loc.Get(BuildTexts.Name(Selected)));
        }

        /// <summary>How to take down the built piece being looked at, if there is one within reach.</summary>
        public Prompt? TakeDownHint()
        {
            return aimed==null?(Prompt?)null:Prompt.For(TextId.BuildTakeDown,GameAction.Dismantle,Loc.Get(BuildTexts.Name(aimed.Kind)));
        }

        // ---------- Acting ----------

        /// <summary>Builds the previewed piece. Held input is fine: a short cooldown paces repeats.</summary>
        public void Place()
        {
            if(!Active||Time.unscaledTime<readyAt)return;
            readyAt=Time.unscaledTime+CooldownSeconds;
            if(issue!=PlacementIssue.None)
            {
                hud.Refuse(BuildTexts.Issue(issue,Selected,rules.Bag));
                return;
            }
            var record=rules.TryPlace(placement);
            if(record==null)return;

            var piece=world.Structures.Add(record);
            world.Chips.Emit(piece.Centre,Vector3.up,ChipColor,PlaceChips);
            audio.Build();
            hud.Note(Loc.Format(TextId.Built,Loc.Get(BuildTexts.Name(Selected))),Tone.Good,Selected);
            Worked?.Invoke();
            Commit();
        }

        /// <summary>Takes down the built piece under the crosshair and returns part of its cost.</summary>
        public void Dismantle()
        {
            if(!Active||aimed==null)return;
            returned.Clear();
            PieceKind kind=aimed.Kind;
            switch(rules.TryDismantle(aimed.Id,returned))
            {
                case DismantleOutcome.Carrying: hud.Refuse(TextId.DismantleCarrying); return;
                case DismantleOutcome.NotEmpty: hud.Refuse(TextId.DismantleNotEmpty); return;
                case DismantleOutcome.Refused: return;
            }
            world.Chips.Emit(aimed.Centre,Vector3.up,ChipColor,DismantleChips);
            world.Structures.Remove(aimed.Id);
            aimed=null;
            audio.Build();
            hud.Note(Loc.Format(TextId.Dismantled,Loc.Get(BuildTexts.Name(kind)),ResourceTexts.List(returned)),Tone.Info,kind);
            hud.Gained(returned);
            Worked?.Invoke();
            Commit();
        }

        bool WithinReach(Vector3 point)
        {
            Vector3 apart=point-survivor.position;
            apart.y=0;
            return apart.sqrMagnitude<=Balance.BuildReach*Balance.BuildReach;
        }

        void Commit()
        {
            hud.Refresh(rules);
            onProgress?.Invoke();
        }
    }
}
