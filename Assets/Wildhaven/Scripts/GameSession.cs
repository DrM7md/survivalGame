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

        SurvivalRules rules;
        IslandWorld world;
        SurvivorPawn survivor;
        OrbitCamera orbit;
        GameHud hud;
        ForestAudio sound;
        DayNightLighting lighting;
        SurvivorActions actions;
        BuildMode build;
        AutoSaver saver;
        readonly SurvivorInput input=new SurvivorInput();

        bool paused=true,muted,wonAnnounced;
        float hudTimer;

        // ---------- What the HUD reads and calls ----------

        public SurvivalRules Rules=>rules;
        public bool Building=>build.Active;
        public PieceKind SelectedPiece=>build.Selected;
        public bool HasStarted {get;private set;}
        bool Playing=>HasStarted&&!paused&&!rules.Dead;

        /// <summary>Gathers or uses what the crosshair is on; while building, places the piece.</summary>
        public void Interact()
        {
            if(!Playing)return;
            if(build.Active)build.Place();
            else actions.Interact();
        }

        public void Eat(){if(Playing)actions.Eat();}
        public void ToggleBuilding(){if(Playing)build.Toggle();}
        public void SelectPiece(PieceKind kind){if(Playing)build.Select(kind);}
        public void RotatePiece(){if(Playing)build.Rotate();}
        public void Dismantle(){if(Playing)build.Dismantle();}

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
            sound=gameObject.AddComponent<ForestAudio>();
            sound.Initialize();

            // The HUD and the actions refer to each other, so the HUD is created first and
            // initialised once the actions exist.
            hud=new GameObject("HUD").AddComponent<GameHud>();
            saver=new AutoSaver(store,rules,survivor.transform,()=>hud.Toast(TextId.SaveFailed));
            var probe=new BuildProbe(survivor.transform);
            actions=new SurvivorActions(rules,world,survivor,probe,hud,sound,saver.SaveNow,orbit.Shake);
            build=new BuildMode(rules,world,survivor.transform,probe,hud,sound,saver.SaveNow);
            hud.Initialize(this);

            if(!string.IsNullOrEmpty(store.Warning))hud.Toast(TextId.SaveRecovered);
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
            input.Read(Playing);
            LockCursor(Playing);
            if(input.Pause&&HasStarted)TogglePause();
            if(!Playing)return;

            float deltaTime=Time.deltaTime;
            orbit.Look(input.Look,input.Zoom);
            bool running=survivor.Step(input.Move,orbit.Yaw,input.Sprint&&rules.CanSprint,input.Jump,deltaTime);

            Vector3 position=survivor.transform.position;
            bool warm=rules.WarmAt(position.x,position.z);
            bool sheltered=rules.ShelteredAt(position.x,position.y,position.z);
            rules.Tick(deltaTime,running,warm,sheltered);

            if(input.Build)build.Toggle();
            if(build.Active)HandleBuilding();
            else HandleGathering();
            if(input.Eat)actions.Eat();
            world.Nodes.Tick(deltaTime);
            world.Fires.Animate(Time.time);
            lighting.Apply(rules.Minutes);
            hud.UpdateStick(input);
            RefreshHud(deltaTime,rules.Night&&!warm&&!sheltered);
            saver.Tick(deltaTime);
            CheckOutcome();
        }

        void HandleGathering()
        {
            actions.Tick(orbit.AimRay);
            if(input.Interact)actions.Interact();
            hud.SetAiming(actions.OnTarget);
        }

        void HandleBuilding()
        {
            actions.Rest();
            if(input.Selection>=0)build.SelectSlot(input.Selection);
            if(input.Cycle!=0)build.Cycle(input.Cycle);
            if(input.Rotate)build.Rotate();
            build.Tick(orbit.AimRay,orbit.Yaw);
            if(input.Interact)build.Place();
            if(input.Dismantle)build.Dismantle();
            hud.SetAiming(false);
        }

        // Vitals change slowly, so the HUD text is refreshed a few times a second, not every frame.
        void RefreshHud(float deltaTime,bool exposedToCold)
        {
            hudTimer+=deltaTime;
            if(hudTimer<=HudRefreshSeconds)return;
            hudTimer=0;
            hud.Refresh(rules);
            if(build.Active)hud.SetHint(build.Hint());
            else hud.SetHint(actions.Hint(exposedToCold));
        }

        void CheckOutcome()
        {
            if(rules.Won&&!wonAnnounced)
            {
                wonAnnounced=true;
                sound.Complete();
                hud.Toast(TextId.Won);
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
        }
    }
}
