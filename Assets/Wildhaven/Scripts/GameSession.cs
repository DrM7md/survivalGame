using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wildhaven
{
    public sealed class GameSession : MonoBehaviour
    {
        public SurvivalRules Rules {get;private set;}
        public Tool Selected {get;private set;}
        public bool HasStarted {get;private set;}
        ForestWorld world;
        SurvivorPawn player;
        OrbitCamera orbit;
        GameHud hud;
        ForestAudio audioFx;
        Light sunlight;
        Camera view;
        readonly SurvivorInput input=new SurvivorInput();
        SaveStore saves;
        bool paused=true,muted,wasWon;
        float nextAction,saveTimer,hudTimer;
        const string ResetKey="Wildhaven.NewJourney";

        void Awake()
        {
            Time.timeScale=1;
            Application.targetFrameRate=Application.isMobilePlatform?30:60;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
            if(Application.isMobilePlatform)Screen.orientation=ScreenOrientation.LandscapeLeft;
            QualitySettings.vSyncCount=Application.isMobilePlatform?0:1;
            QualitySettings.shadowDistance=Application.isMobilePlatform?28:55;
            QualitySettings.shadows=ShadowQuality.HardOnly;
            saves=new SaveStore(Application.persistentDataPath);
            bool reset=PlayerPrefs.GetInt(ResetKey,0)==1;
            var data=reset?new SaveData():saves.Load();PlayerPrefs.DeleteKey(ResetKey);PlayerPrefs.Save();
            Rules=new SurvivalRules(data);wasWon=Rules.Won;
            var forest=new GameObject("Pine Valley");world=forest.AddComponent<ForestWorld>();world.Generate(Rules);
            var actor=new GameObject("Survivor");player=actor.AddComponent<SurvivorPawn>();player.Initialize(world,data);
            var cameraObject=new GameObject("Main Camera");cameraObject.tag="MainCamera";view=cameraObject.AddComponent<Camera>();cameraObject.AddComponent<AudioListener>();orbit=cameraObject.AddComponent<OrbitCamera>();orbit.Initialize(actor.transform);
            var lightObject=new GameObject("Sun");sunlight=lightObject.AddComponent<Light>();sunlight.type=LightType.Directional;sunlight.shadows=LightShadows.Soft;sunlight.shadowStrength=.7f;
            RenderSettings.skybox=null;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.012f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            audioFx=gameObject.AddComponent<ForestAudio>();audioFx.Initialize();
            var ui=new GameObject("Arabic HUD");hud=ui.AddComponent<GameHud>();hud.Initialize(this);
            UpdateLighting();
            if(!string.IsNullOrEmpty(saves.Warning))hud.Toast(Ar.SaveRecovered);
            if(Rules.Dead)hud.ShowMenu(true,true);
        }
        void Update()
        {
            input.Read(HasStarted&&!paused&&!Rules.Dead);
            if(input.Pause&&HasStarted&&!Rules.Dead)TogglePause();
            if(paused||!HasStarted||Rules.Dead)return;
            float dt=Time.deltaTime;
            orbit.Rotate(input.Orbit);
            bool running=player.Step(input.Move,orbit.Yaw,input.Sprint&&Rules.Stamina>1,true,dt);
            bool warm=world.WarmAt(player.transform.position),sheltered=Rules.Pieces==6&&world.ShelteredAt(player.transform.position);
            Rules.Tick(dt,running,warm,sheltered);
            if(input.Selection>=0)Select(input.Selection==5?Rules.RequiredPiece:(Tool)input.Selection);
            if(input.Interact)Interact();if(input.Eat)Eat();
            world.AnimateFires(Time.time);UpdateLighting();
            hud.UpdateStick(input);
            hudTimer+=dt;if(hudTimer>.15f){hudTimer=0;hud.Refresh(Rules);UpdateHint();}
            saveTimer+=dt;if(saveTimer>=20){saveTimer=0;Save();}
            if(Rules.Won&&!wasWon){wasWon=true;audioFx.Complete();hud.Toast(Ar.Won);Save();}
            if(Rules.Dead){paused=true;input.Clear();hud.ShowMenu(true,true);Save();}
        }
        void UpdateLighting()
        {
            float hour=Rules.Minutes%1440/60;
            float daylight=Mathf.Clamp01(Mathf.Sin((hour-6)/12*Mathf.PI));
            sunlight.transform.rotation=Quaternion.Euler((hour-6)/24*360, -32,0);
            sunlight.intensity=Mathf.Lerp(.13f,1.25f,daylight);
            sunlight.color=Color.Lerp(new Color(.45f,.57f,.76f),new Color(1,.94f,.79f),daylight);
            RenderSettings.ambientLight=Color.Lerp(new Color(.19f,.25f,.32f),new Color(.65f,.73f,.61f),daylight);
            var sky=Color.Lerp(new Color(.08f,.14f,.21f),world.SkyColor,daylight);RenderSettings.fogColor=sky;view.backgroundColor=sky;
        }
        public void Select(Tool tool){Selected=tool;if(hud!=null)hud.Refresh(Rules);}
        public void Interact()
        {
            if(paused||!HasStarted||Rules.Dead||Time.unscaledTime<nextAction)return;
            nextAction=Time.unscaledTime+.4f;
            if(Selected==Tool.Axe)
            {
                var node=world.Closest(player.transform.position);
                if(node==null){hud.Toast(Ar.ComeCloser);return;}
                if(!Rules.TryHarvest(node.Kind)){hud.Toast(Ar.Rest);return;}
                Rules.RecordHit(node.Id);player.Swing();audioFx.Play(Tool.Axe);
                hud.Toast(node.Kind==ResourceKind.Wood?Ar.GotWood:node.Kind==ResourceKind.Stone?Ar.GotStone:Ar.GotBerries);
                if(Rules.Hits(node.Id)>=node.MaxHits)node.gameObject.SetActive(false);
            }
            else if(Selected==Tool.Campfire)
            {
                var p=player.transform.position+player.transform.forward*1.9f;p.y=0;
                if(!world.CanPlaceFire(p)){hud.Toast(Ar.FireSpace);return;}
                if(!Rules.TryFire(p.x,p.z)){hud.Toast(Ar.FireCost);return;}
                world.AddFire(p);audioFx.Play(Selected);hud.Toast(Ar.FireBuilt);
            }
            else
            {
                if(Vector3.Distance(player.transform.position,world.ShelterPosition)>6){hud.Toast(Ar.NearShelter);return;}
                if(Rules.Pieces>=6){hud.Toast(Ar.ShelterReady);return;}
                if(Selected!=Rules.RequiredPiece){hud.Toast(Ar.WrongPiece);Select(Rules.RequiredPiece);return;}
                if(!Rules.TryBuild(Selected)){hud.Toast(Ar.NeedWood);return;}
                world.AddShelterPiece(Rules.Pieces-1);audioFx.Play(Selected);hud.Toast(Rules.Pieces==6?Ar.ShelterReady:Ar.PieceBuilt);
                // Building must never imprison the player inside a newly placed wall.
                player.Teleport(world.ShelterPosition+new Vector3(0,.35f,3.8f));
                if(Rules.Pieces<6)Select(Rules.RequiredPiece);
            }
            hud.Refresh(Rules);Save();
        }
        public void Eat()
        {
            if(paused||!HasStarted||Rules.Dead)return;
            if(!Rules.TryEat()){hud.Toast(Rules.Berries==0?Ar.NoBerries:Ar.Full);return;}
            audioFx.Eat();hud.Toast(Ar.Ate);hud.Refresh(Rules);Save();
        }
        void UpdateHint()
        {
            string text="";
            if(Selected==Tool.Axe){var node=world.Closest(player.transform.position);if(node!=null)text=node.Kind==ResourceKind.Wood?Ar.HintWood:node.Kind==ResourceKind.Stone?Ar.HintStone:Ar.HintBerries;}
            else if(Selected==Tool.Campfire)text=Ar.HintFire;
            else if(Rules.Pieces<6)text=Ar.HintBuild;
            if(Rules.Night&&!world.WarmAt(player.transform.position)&&!(Rules.Pieces==6&&world.ShelteredAt(player.transform.position)))text=Ar.Cold;
            hud.SetHint(text);
        }
        public void Resume()
        {
            if(Rules.Dead)return;
            HasStarted=true;paused=false;input.Clear();hud.ShowMenu(false,false);
        }
        public void TogglePause(){if(Rules.Dead)return;paused=!paused;input.Clear();hud.ShowMenu(paused,false);if(paused)Save();}
        public void ToggleMute(){muted=!muted;audioFx.Mute(muted);hud.SetMuted(muted);}
        public void NewJourney()
        {
            PlayerPrefs.SetInt(ResetKey,1);PlayerPrefs.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        public void Quit(){Save();Application.Quit();}
        void Save()
        {
            if(Rules==null||player==null||saves==null)return;
            Vector3 p=player.transform.position;
            if(!saves.Save(Rules.Capture(p.x,p.z,player.transform.eulerAngles.y))&&hud!=null)hud.Toast(Ar.SaveFailed);
        }
        void OnApplicationPause(bool value){if(value){Save();if(HasStarted&&!Rules.Dead){paused=true;input.Clear();if(hud!=null)hud.ShowMenu(true,false);}}}
        void OnApplicationFocus(bool value){if(!value&&HasStarted&&!Rules.Dead){paused=true;input.Clear();if(hud!=null)hud.ShowMenu(true,false);Save();}}
        void OnApplicationQuit(){Save();}
    }
}
