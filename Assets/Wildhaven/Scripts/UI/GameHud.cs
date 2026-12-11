using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// In-game HUD and menu, built in code with UI Toolkit and styled by WildhavenUI.uss. The
    /// screen is laid out as: the clock and the vitals top left, the minimap and the quest card
    /// top right, the building menu or the key hints along the foot, prompts under the
    /// crosshair, messages high in the middle and gains down the left. Each part is its own view
    /// class; this one puts them together and passes the game's state on. All text goes through
    /// <see cref="Loc"/>; when the language changes the whole tree is rebuilt.
    /// No button here ever takes keyboard focus: the keyboard belongs to the game, which reads it
    /// through <see cref="SurvivorInput"/>, so a key can never press a button behind the player's back.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        const int StickTravel=24;
        // The panel is laid out for a screen this many logical pixels high, whatever its real size.
        const int ReferenceHeight=720;

        GameSession game;
        IconAtlas icons;
        Texture2D mapPicture;
        PanelSettings panelSettings;
        VisualElement root,safe,hud,menu,stick,crosshair,quickKeys;
        Label menuTitle,menuBody;
        Button resume,restart,mute;

        readonly VitalsView vitals=new VitalsView();
        readonly ClockView clock=new ClockView();
        readonly QuestCard quest=new QuestCard();
        readonly PromptView prompts=new PromptView();
        BuildBar buildBar;
        MinimapView minimap;
        FeedbackViews feedback;

        // State that must survive a rebuild.
        bool menuShown=true,menuDead,muted,confirmReset;
        Prompt? firstPrompt,secondPrompt;
        int lastWidth,lastHeight;

        /// <summary>The bag, crafting and crate panel.</summary>
        public ItemPanel Panel {get;private set;}
        /// <summary>The map of the whole island.</summary>
        public WorldMapPanel Map {get;private set;}
        /// <summary>Something fills the screen: the HUD under it steps aside.</summary>
        public bool Covered=>menuShown||Panel.IsOpen||Map.IsOpen;

        public void Initialize(GameSession session,IconAtlas atlas)
        {
            game=session;
            icons=atlas;
            mapPicture=IslandMapPicture.Paint();
            Panel=new ItemPanel(session,atlas);
            Map=new WorldMapPanel(mapPicture);
            buildBar=new BuildBar(session,atlas);
            minimap=new MinimapView(mapPicture);
            feedback=new FeedbackViews(atlas);

            panelSettings=ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.scaleMode=PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution=new Vector2Int(1280,ReferenceHeight);
            panelSettings.screenMatchMode=PanelScreenMatchMode.MatchWidthOrHeight;
            // Matched on height: a wider screen gets more room across, never smaller type.
            panelSettings.match=1;
            panelSettings.themeStyleSheet=Resources.Load<ThemeStyleSheet>("WildhavenTheme");

            var document=gameObject.AddComponent<UIDocument>();
            document.panelSettings=panelSettings;
            root=document.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("WildhavenUI"));
            root.AddToClassList("root");
            root.EnableInClassList("touch",Application.isMobilePlatform);
            var font=Resources.Load<Font>("Arabic");
            if(font!=null)root.style.unityFontDefinition=FontDefinition.FromFont(font);

            Loc.Changed+=Rebuild;
            Rebuild();
        }

        void OnDestroy()
        {
            Loc.Changed-=Rebuild;
            if(panelSettings!=null)Destroy(panelSettings);
            if(mapPicture!=null)Destroy(mapPicture);
        }

        // ---------- Construction ----------

        void Rebuild()
        {
            root.Clear();
            root.languageDirection=Loc.RightToLeft?LanguageDirection.RTL:LanguageDirection.LTR;
            root.EnableInClassList("rtl",Loc.RightToLeft);
            root.EnableInClassList("ltr",!Loc.RightToLeft);

            safe=UiKit.Element("safe",root);
            hud=UiKit.Element("hud",safe);
            crosshair=UiKit.Element("crosshair",hud);

            var status=UiKit.Element("status-column",hud);
            clock.Build(status);
            vitals.Build(status);
            var guide=UiKit.Element("guide-column",hud);
            minimap.Build(guide);
            quest.Build(guide);

            prompts.Build(hud);
            buildBar.Build(hud);
            BuildQuickKeys();
            BuildTouchControls();
            feedback.Build(hud);

            Panel.Build(safe);
            Map.Build(safe,game.CloseMap);
            BuildMenu();

            Refresh(game.Rules);
            prompts.Set(firstPrompt,secondPrompt);
            ShowMenu(menuShown,menuDead);
            SetMuted(muted);
            Resize();
        }

        // The everyday keys, as key caps along the foot of the screen while not building.
        void BuildQuickKeys()
        {
            quickKeys=UiKit.Line("quick-keys",hud);
            if(!KeyCaps.Shown)return;
            QuickKey(GameAction.ToggleBuild,TextId.ActBuild,game.ToggleBuilding);
            QuickKey(GameAction.OpenBag,TextId.ActBag,game.OpenBag);
            QuickKey(GameAction.OpenMap,TextId.ActMap,game.OpenMap);
            QuickKey(GameAction.Eat,TextId.ActEat,game.Eat);
            QuickKey(GameAction.Pause,TextId.ActPause,game.TogglePause);
        }

        void QuickKey(GameAction action,TextId text,System.Action press)
        {
            var chip=UiKit.Button(press,quickKeys,"chip chip-button line");
            KeyCaps.Make(action,chip);
            UiKit.Text(Loc.Get(text),"chip-label",chip);
        }

        void BuildTouchControls()
        {
            if(!Application.isMobilePlatform)return;
            var joystick=UiKit.Element("joystick",hud);
            stick=UiKit.Element("stick",joystick);

            var actions=UiKit.Element("actions",hud);
            TouchButton(actions,Glyph.Hammer,TextId.BuildTouch,game.ToggleBuilding,"");
            TouchButton(actions,Glyph.Bag,TextId.BagTouch,game.OpenBag,"");
            TouchButton(actions,Glyph.Map,TextId.ActMap,game.OpenMap,"");
            TouchButton(actions,Glyph.Food,TextId.Eat,game.Eat,"");
            TouchButton(actions,null,TextId.Interact,game.Act,"primary");
        }

        static void TouchButton(VisualElement parent,Glyph? glyph,TextId text,System.Action press,string classes)
        {
            var button=UiKit.Button(press,parent,"action line "+classes);
            if(glyph.HasValue)button.Add(new VectorIcon(glyph.Value,"action-icon"));
            UiKit.Text(Loc.Get(text),"action-label",button);
        }

        void BuildMenu()
        {
            menu=UiKit.Element("menu",safe);
            var card=UiKit.Element("menu-card panel-card",menu);
            UiKit.Text("WILDHAVEN","menu-brand",card);
            UiKit.Text(Loc.Get(TextId.Tagline),"menu-tagline",card);
            menuTitle=UiKit.Text("","menu-title",card);
            menuBody=UiKit.Text("","menu-body",card);
            var buttons=UiKit.Element("menu-buttons",card);
            resume=UiKit.Button("",game.Resume,buttons,"menu-button primary");
            restart=UiKit.Button("",OnRestartClicked,buttons,"menu-button");
            mute=UiKit.Button("",game.ToggleMute,buttons,"menu-button");
            // Deferred: switching rebuilds the tree, which must not happen inside this click.
            UiKit.Button(Loc.Get(TextId.Language),()=>root.schedule.Execute(Loc.Toggle),buttons,"menu-button");
            UiKit.Button(Loc.Get(TextId.Quit),game.Quit,buttons,"menu-button");
            UiKit.Text(Application.isMobilePlatform?Loc.Get(TextId.HelpTouch):ControlTexts.Help(),"menu-help",card);
        }

        void OnRestartClicked()
        {
            if(confirmReset){game.NewJourney();return;}
            confirmReset=true;
            UiKit.Show(restart,Loc.Get(TextId.ConfirmReset));
        }

        // ---------- Updates from the game ----------

        public void Refresh(SurvivalRules rules)
        {
            var progress=QuestProgress.Of(rules);
            vitals.Refresh(rules);
            clock.Refresh(rules);
            quest.Refresh(rules);
            minimap.Refresh(rules,progress);
            Map.Refresh(rules,progress);
            bool building=game.Building;
            buildBar.Refresh(rules,building);
            UiKit.Display(quickKeys,!building);
            hud.EnableInClassList("building",building);
            hud.EnableInClassList("covered",Covered);
            Panel.Refresh(rules);
        }

        /// <summary>Lights up the crosshair while something can be struck or used.</summary>
        public void SetAiming(bool onTarget){crosshair.EnableInClassList("on-target",onTarget);}

        /// <summary>The prompts under the crosshair; null hides a line.</summary>
        public void SetPrompts(Prompt? first,Prompt? second=null)
        {
            firstPrompt=first;
            secondPrompt=second;
            prompts.Set(first,second);
        }

        public void Toast(TextId text){Note(Loc.Get(text),Tone.Info);}
        public void Toast(string logical){Note(logical,Tone.Info);}
        public void Refuse(TextId text){Note(Loc.Get(text),Tone.Refused);}
        public void Refuse(string logical){Note(logical,Tone.Refused);}

        /// <summary>A message with its tone and, if there is one, a picture of what it is about.</summary>
        public void Note(string logical,Tone tone,StyleBackground? picture=null,Glyph? glyph=null)
        {
            feedback.Note(logical,tone,picture,glyph);
        }

        /// <summary>A message about an item, carrying its picture.</summary>
        public void Note(string logical,Tone tone,Item item){Note(logical,tone,icons.ItemImage(item));}
        /// <summary>A message about a building piece, carrying its picture.</summary>
        public void Note(string logical,Tone tone,PieceKind kind){Note(logical,tone,icons.PieceImage(kind));}

        /// <summary>Items that arrived in the bag, each shown with its picture.</summary>
        public void Gained(IEnumerable<ItemAmount> amounts){feedback.Gained(amounts);}

        public void ShowMenu(bool show,bool dead)
        {
            menuShown=show;
            menuDead=dead;
            if(show){Panel.Close();Map.Close();}
            confirmReset=false;
            UiKit.Display(menu,show);
            // A class, not an inline style, so it never overrides the panels' own "covered".
            hud.EnableInClassList("covered",Covered);
            UiKit.Show(menuTitle,Loc.Get(dead?TextId.Died:TextId.MenuTitle));
            UiKit.Show(menuBody,Loc.Get(dead?TextId.DiedBody:TextId.MenuBody));
            UiKit.Show(resume,Loc.Get(game.HasStarted?TextId.Continue:TextId.Start));
            UiKit.Show(restart,Loc.Get(TextId.NewJourney));
            UiKit.Display(resume,!dead);
        }

        public void SetMuted(bool value)
        {
            muted=value;
            UiKit.Show(mute,Loc.Get(value?TextId.Unmute:TextId.Mute));
        }

        public void UpdateStick(SurvivorInput input)
        {
            if(stick==null)return;
            stick.style.translate=new Translate(input.StickValue.x*StickTravel,-input.StickValue.y*StickTravel);
        }

        /// <summary>Call every frame with where the survivor is and which way he faces (degrees).</summary>
        public void Follow(Vector3 position,float yaw)
        {
            minimap.Follow(position,yaw);
            Map.Follow(position,yaw);
        }

        // ---------- Layout ----------

        void Resize()
        {
            lastWidth=Screen.width;
            lastHeight=Screen.height;
            Rect area=Screen.safeArea;
            safe.style.left=Length.Percent(area.xMin/Screen.width*100);
            safe.style.right=Length.Percent((Screen.width-area.xMax)/Screen.width*100);
            safe.style.top=Length.Percent((Screen.height-area.yMax)/Screen.height*100);
            safe.style.bottom=Length.Percent(area.yMin/Screen.height*100);
        }

        void Update()
        {
            if(root==null)return;
            if(Screen.width!=lastWidth||Screen.height!=lastHeight)Resize();
            vitals.Animate(Time.unscaledTime);
            feedback.Tick();
        }
    }
}
