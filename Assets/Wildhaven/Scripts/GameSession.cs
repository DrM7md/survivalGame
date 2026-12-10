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
        AutoSaver saver;
        readonly SurvivorInput input=new SurvivorInput();

        bool paused=true,muted,wonAnnounced;
        float hudTimer;

        // ---------- What the HUD reads and calls ----------

        public SurvivalRules Rules=>rules;
        public Tool Selected=>actions.Selected;
        public bool HasStarted {get;private set;}
        bool Playing=>HasStarted&&!paused&&!rules.Dead;

        public void Select(Tool tool){actions.Select(tool);}
        public void Interact(){if(Playing)actions.Interact();}
        public void Eat(){if(Playing)actions.Eat();}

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
            lighting.Apply(rules.MinuteOfDay);
            sound=gameObject.AddComponent<ForestAudio>();
            sound.Initialize();

            // The HUD and the actions refer to each other, so the HUD is created first and
            // initialised once the actions exist.
            hud=new GameObject("HUD").AddComponent<GameHud>();
            saver=new AutoSaver(store,rules,survivor.transform,()=>hud.Toast(TextId.SaveFailed));
            actions=new SurvivorActions(rules,world,survivor,hud,sound,saver.SaveNow,orbit.Shake);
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
            bool warm=world.Fires.WarmAt(position);
            bool sheltered=rules.ShelterComplete&&world.Shelter.Contains(position);
            rules.Tick(deltaTime,running,warm,sheltered);

            actions.Tick(orbit.AimRay);
            HandleActions();
            hud.SetAiming(actions.Target!=null);
            world.Fires.Animate(Time.time);
            lighting.Apply(rules.MinuteOfDay);
            hud.UpdateStick(input);
            RefreshHud(deltaTime,rules.Night&&!warm&&!sheltered);
            saver.Tick(deltaTime);
            CheckOutcome();
        }

        void HandleActions()
        {
            if(input.Selection==SurvivorInput.NextPieceSelection)actions.SelectNextPiece();
            else if(input.Selection>=0)actions.Select((Tool)input.Selection);
            if(input.Interact)actions.Interact();
            if(input.Eat)actions.Eat();
        }

        // Vitals change slowly, so the HUD text is refreshed a few times a second, not every frame.
        void RefreshHud(float deltaTime,bool exposedToCold)
        {
            hudTimer+=deltaTime;
            if(hudTimer<=HudRefreshSeconds)return;
            hudTimer=0;
            hud.Refresh(rules);
            hud.SetHint(actions.Hint(exposedToCold));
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
    }
}
