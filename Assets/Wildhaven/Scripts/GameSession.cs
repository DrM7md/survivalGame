using UnityEngine;
using UnityEngine.SceneManagement;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// The composition root and game loop. It creates every system, wires them together and
    /// decides when the game is running; the systems themselves hold the actual behaviour.
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        const string NewJourneyKey="Wildhaven.NewJourney";
        const float HudRefreshSeconds=.15f;
        // How fast the survivor's gesture plays when he builds or takes down a piece.
        const float BuildGestureSpeed=1.8f;
        // The icons are photographed in the light of this time of day: noon.
        const float IconLightMinutes=720;

        SurvivalRules rules;
        IslandWorld world;
        SurvivorPawn survivor;
        OrbitCamera orbit;
        GameHud hud;
        IconAtlas icons;
        ForestAudio sound;
        DayNightLighting lighting;
        SurvivorActions actions;
        BuildMode build;
        AutoSaver saver;
        ImpactFeel feel;
        readonly SurvivorInput input=new SurvivorInput();

        bool paused=true,muted,wonAnnounced;
        float hudTimer;

        // ---------- What the HUD reads and calls ----------

        public SurvivalRules Rules=>rules;
        public bool Building=>build.Active;
        public PieceKind SelectedPiece=>build.Selected;
        public bool FreePlacement=>build.FreePlacement;
        public bool HasStarted {get;private set;}
        /// <summary>What the keys are for right now: an open panel takes them all, then building.</summary>
        public InputMode Mode=>hud.Panel.IsOpen?InputMode.Panel:hud.Map.IsOpen?InputMode.Map:build.Active?InputMode.Build:InputMode.Play;
        /// <summary>The key that makes a panel move one item instead of a stack is down.</summary>
        public bool SingleHeld=>input.PanelSingle;
        bool Playing=>HasStarted&&!paused&&!rules.Dead;

        /// <summary>The one button of a touch screen: places the piece while building, otherwise uses or strikes what the crosshair is on.</summary>
        public void Act()
        {
            if(!Playing)return;
            if(build.Active)build.Place();
            else actions.Act();
        }

        public void Eat(){if(Playing)actions.Eat();}
        public void ToggleBuilding(){if(Playing)build.Toggle();}
        public void SelectPiece(PieceKind kind){if(Playing)build.Select(kind);}
        public void RotatePiece(){if(Playing)build.Rotate();}
        public void Dismantle(){if(Playing)build.Dismantle();}
        public void ToggleFreePlacement(){if(Playing)build.ToggleFreePlacement();}
        public void OpenBag(){if(Playing&&!hud.Covered){hud.Panel.OpenCrafting();hud.Refresh(rules);}}
        public void ClosePanel(){hud.Panel.Close();hud.Refresh(rules);}
        public void OpenMap(){if(Playing&&!hud.Covered){hud.Map.Open();hud.Refresh(rules);}}
        public void CloseMap(){hud.Map.Close();hud.Refresh(rules);}
        public void Craft(Recipe recipe){if(Playing)actions.Craft(recipe);}
        public void Transfer(int crateId,Item item,bool intoCrate,bool single){if(Playing)actions.Transfer(crateId,item,intoCrate,single);}

        public void Resume()
        {
            if(rules.Dead)return;
            HasStarted=true;
            paused=false;
            input.Clear();
            hud.ShowMenu(false,false);
        }

        public void TogglePause()
        {
            if(rules.Dead)return;
            if(paused)Resume();
            else Pause();
        }

        public void ToggleMute()
        {
            muted=!muted;
            sound.Mute(muted);
            hud.SetMuted(muted);
        }

        public void NewJourney()
        {
            // The flag survives the scene reload and tells Awake to start from a blank save.
            PlayerPrefs.SetInt(NewJourneyKey,1);
            PlayerPrefs.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Quit()
        {
            saver.SaveNow();
            Application.Quit();
        }

        // ---------- Start-up ----------

        void Awake()
        {
            ApplyPlatformSettings();
            Loc.LoadPreference();

            var store=new SaveStore(Application.persistentDataPath);
            SaveData data=LoadOrStartNew(store);
            rules=new SurvivalRules(data);
            wonAnnounced=rules.Won;

            world=new GameObject("Island").AddComponent<IslandWorld>();
            world.Generate(rules);
            survivor=new GameObject("Survivor").AddComponent<SurvivorPawn>();
            survivor.Initialize(world.Shapes,data);

            var cameraObject=new GameObject("Main Camera"){tag="MainCamera"};
            var view=cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            orbit=cameraObject.AddComponent<OrbitCamera>();
            orbit.Initialize(survivor.transform);

            RenderSetup.Apply(view,Application.isMobilePlatform);
            lighting=new DayNightLighting();
            lighting.Apply(rules.Minutes);
            lighting.Apply(IconLightMinutes);
            icons=new IconAtlas(world.Shapes,world.Structures.Preview);
            lighting.Apply(rules.Minutes);
            sound=gameObject.AddComponent<ForestAudio>();
            sound.Initialize();
            feel=new ImpactFeel(orbit);
            // Lives on through the survivor's events it listens to.
            new Footfalls(survivor,sound,world.Dust);

            // The HUD and the actions refer to each other, so the HUD is created first and
            // initialised once the actions exist.
            hud=new GameObject("HUD").AddComponent<GameHud>();
            saver=new AutoSaver(store,rules,survivor.transform,()=>hud.Refuse(TextId.SaveFailed));
            var probe=new BuildProbe(survivor.transform);
            actions=new SurvivorActions(rules,world,survivor,probe,hud,sound,saver.SaveNow,feel,crate=>{hud.Panel.OpenCrate(crate);hud.Refresh(rules);});
            build=new BuildMode(rules,world,survivor.transform,probe,hud,sound,saver.SaveNow);
            build.Worked+=()=>survivor.Gesture(SurvivorMotion.Interact,BuildGestureSpeed);
            hud.Initialize(this,icons);

            if(!string.IsNullOrEmpty(store.Warning))hud.Note(Loc.Get(TextId.SaveRecovered),Tone.Info,glyph:Glyph.Warning);
            if(rules.Dead)hud.ShowMenu(true,true);
        }

        static void ApplyPlatformSettings()
        {
            bool mobile=Application.isMobilePlatform;
            Time.timeScale=1;
            Application.targetFrameRate=mobile?30:60;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
            if(mobile)Screen.orientation=ScreenOrientation.LandscapeLeft;
            QualitySettings.vSyncCount=mobile?0:1;
        }

        static SaveData LoadOrStartNew(SaveStore store)
        {
            bool newJourney=PlayerPrefs.GetInt(NewJourneyKey,0)==1;
            PlayerPrefs.DeleteKey(NewJourneyKey);
            PlayerPrefs.Save();
            return newJourney?new SaveData():store.Load();
        }

        // ---------- Frame loop ----------

        void Update()
        {
            // A hit-stop always ends, even if the game was paused during it.
            feel.Tick();
            input.Read(Playing,Mode);
            LockCursor(Playing&&!Controls.Still(Mode));
            if(input.Pause&&HasStarted)TogglePause();
            if(!Playing)return;

            // An open panel has the keys: the survivor stands still while it is up.
            float deltaTime=Time.deltaTime;
            orbit.Look(input.Look,input.Zoom);
            bool running=survivor.Step(input.Move,orbit.Yaw,input.Sprint&&rules.CanSprint,input.Jump,actions.Pace,deltaTime);
            orbit.Stride(survivor.SprintShare,survivor.StridePhase);

            Vector3 position=survivor.transform.position;
            bool warm=rules.WarmAt(position.x,position.z);
            bool sheltered=rules.ShelteredAt(position.x,position.y,position.z);
            rules.Tick(deltaTime,running,warm,sheltered);

            if(hud.Panel.IsOpen)HandlePanel();
            else if(hud.Map.IsOpen)HandleMap();
            else
            {
                if(input.Build)build.Toggle();
                if(build.Active)HandleBuilding();
                else HandleGathering();
                if(input.Eat)actions.Eat();
                if(input.OpenBag)OpenBag();
                else if(input.OpenMap)OpenMap();
            }
            world.Nodes.Tick(deltaTime);
            world.Fires.Animate(Time.time);
            lighting.Apply(rules.Minutes);
            hud.UpdateStick(input);
            hud.Follow(survivor.transform.position,survivor.transform.eulerAngles.y);
            RefreshHud(deltaTime,rules.Night&&!warm&&!sheltered);
            saver.Tick(deltaTime);
            CheckOutcome();
        }

        void HandleGathering()
        {
            actions.Tick(orbit.AimRay);
            if(input.Primary)actions.Strike();
            if(input.Interact)actions.Interact();
            hud.SetAiming(actions.OnTarget);
        }

        void HandlePanel()
        {
            actions.Rest();
            hud.SetAiming(false);
            if(input.ClosePanel){ClosePanel();return;}
            if(input.PanelStep!=Vector2Int.zero)hud.Panel.Step(input.PanelStep.x,input.PanelStep.y);
            if(input.PanelUse)hud.Panel.Use(input.PanelSingle);
        }

        void HandleMap()
        {
            actions.Rest();
            hud.SetAiming(false);
            if(input.CloseMap)CloseMap();
        }

        void HandleBuilding()
        {
            actions.Rest();
            if(input.Selection>=0)build.SelectSlot(input.Selection);
            if(input.Cycle!=0)build.Cycle(input.Cycle);
            if(input.Rotate)build.Rotate();
            build.Tick(orbit.AimRay,orbit.Yaw,input.FreePlace);
            if(input.Primary)build.Place();
            if(input.Dismantle)build.Dismantle();
            if(input.CancelBuild)build.Close();
            hud.SetAiming(false);
        }

        // Vitals change slowly, so the HUD text is refreshed a few times a second, not every frame.
        void RefreshHud(float deltaTime,bool exposedToCold)
        {
            hudTimer+=deltaTime;
            if(hudTimer<=HudRefreshSeconds)return;
            hudTimer=0;
            hud.Refresh(rules);
            if(build.Active)hud.SetPrompts(build.Hint(),build.TakeDownHint());
            else hud.SetPrompts(actions.Hint(exposedToCold));
        }

        void CheckOutcome()
        {
            if(rules.Won&&!wonAnnounced)
            {
                wonAnnounced=true;
                sound.Complete();
                hud.Note(Loc.Get(TextId.Won),Tone.Good,glyph:Glyph.Flag);
                saver.SaveNow();
            }
            if(rules.Dead)
            {
                paused=true;
                input.Clear();
                hud.ShowMenu(true,true);
                saver.SaveNow();
            }
        }

        static void LockCursor(bool playing)
        {
            if(Application.isMobilePlatform)return;
            Cursor.lockState=playing?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!playing;
        }

        // ---------- Interruptions ----------

        void Pause()
        {
            paused=true;
            input.Clear();
            hud.ShowMenu(true,false);
            saver.SaveNow();
        }

        // Leaving the app (or the window losing focus) pauses and saves, so nothing is lost.
        void OnApplicationPause(bool pausing)
        {
            if(!pausing||saver==null)return;
            if(Playing)Pause();
            else saver.SaveNow();
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused&&saver!=null&&Playing)Pause();
        }

        void OnApplicationQuit()
        {
            if(saver!=null)saver.SaveNow();
        }

        void OnDestroy()
        {
            build?.Dispose();
            icons?.Dispose();
        }
    }
}
