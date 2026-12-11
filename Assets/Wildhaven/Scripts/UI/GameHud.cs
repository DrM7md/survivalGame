using System;
using UnityEngine;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// In-game HUD and menu, built in code with UI Toolkit. All text goes through <see cref="Loc"/>;
    /// when the language changes the whole tree is rebuilt, so no label keeps stale text.
    /// No button here ever takes keyboard focus: the keyboard belongs to the game, which reads it
    /// through <see cref="SurvivorInput"/>, so a key can never press a button behind the player's back.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        const int StickTravel=24;
        const float ToastSeconds=3;

        GameSession game;
        PanelSettings panelSettings;
        VisualElement root,safe,hud,menu,toast,stick,crosshair,buildBar,buildClosed;
        Label health,hunger,stamina,day,objective,hint,help,toastLabel,menuTitle,menuBody;
        VisualElement healthFill,hungerFill,staminaFill;
        Button resume,restart,mute,freePlacement;
        ItemPanel panel;
        // One line of the bag per item and one button of the build menu per piece, in catalogue order.
        readonly Label[] bag=new Label[ItemCatalog.All.Length];
        readonly Button[] pieces=new Button[PieceCatalog.All.Length];

        // State that must survive a rebuild.
        bool menuShown=true,menuDead,muted,confirmReset;
        string currentHint;
        InputMode? helpMode;
        float toastUntil;
        int lastWidth,lastHeight;

        /// <summary>The bag, crafting and crate panel.</summary>
        public ItemPanel Panel=>panel;

        public void Initialize(GameSession session)
        {
            game=session;
            panel=new ItemPanel(session);
            panelSettings=ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.scaleMode=PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution=new Vector2Int(1280,720);
            panelSettings.screenMatchMode=PanelScreenMatchMode.MatchWidthOrHeight;
            panelSettings.match=.5f;
            panelSettings.themeStyleSheet=Resources.Load<ThemeStyleSheet>("WildhavenTheme");

            var document=gameObject.AddComponent<UIDocument>();
            document.panelSettings=panelSettings;
            root=document.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("WildhavenUI"));
            root.AddToClassList("root");
            var font=Resources.Load<Font>("Arabic");
            if(font!=null)root.style.unityFontDefinition=FontDefinition.FromFont(font);

            Loc.Changed+=Rebuild;
            Rebuild();
        }

        void OnDestroy()
        {
            Loc.Changed-=Rebuild;
            if(panelSettings!=null)Destroy(panelSettings);
        }

        // ---------- Construction ----------

        void Rebuild()
        {
            root.Clear();
            root.languageDirection=Loc.RightToLeft?LanguageDirection.RTL:LanguageDirection.LTR;
            root.EnableInClassList("rtl",Loc.RightToLeft);
            root.EnableInClassList("ltr",!Loc.RightToLeft);

            safe=Element("safe",root);
            hud=Element("hud",safe);
            BuildTopBar();
            BuildStatusPanels();
            BuildBuildMenu();
            crosshair=Element("crosshair",hud);
            crosshair.pickingMode=PickingMode.Ignore;
            BuildTouchControls();
            BuildToast();
            panel.Build(safe);
            BuildMenu();
            helpMode=null;

            Refresh(game.Rules);
            SetHint(currentHint);
            ShowMenu(menuShown,menuDead);
            SetMuted(muted);
            Resize();
        }

        void BuildTopBar()
        {
            var top=Element("top",hud);
            var brand=Element("brand-block",top);
            Text("WILDHAVEN","brand",brand);
            Text(Loc.Get(TextId.Tagline),"tagline",brand);
            var time=Element("time card",top);
            day=Text("","day",time);
            Button(Loc.Get(TextId.Pause),game.TogglePause,time,"small-button");
        }

        void BuildStatusPanels()
        {
            var vitals=Element("vitals card",hud);
            health=Bar(vitals,"health",out healthFill);
            hunger=Bar(vitals,"hunger",out hungerFill);
            stamina=Bar(vitals,"stamina",out staminaFill);

            // The guide and the bag share the right edge as one column, so neither can cover the other
            // however long either grows.
            var side=Element("side",hud);
            var quest=Element("quest card",side);
            Text(Loc.Get(TextId.Guide),"eyebrow",quest);
            Text(Loc.Get(TextId.QuestTitle),"quest-title",quest);
            objective=Text("","objective",quest);

            Text(Loc.Get(TextId.Location),"location",hud);

            // The bag card lists only what the survivor carries; the panel shows everything.
            var card=Element("bag card",side);
            for(int i=0;i<bag.Length;i++)bag[i]=Text("","resource",card);
        }

        // The build menu sits where a tool belt would: closed, it is a button beside the bag's;
        // open, it lists every piece with its number key and cost, and the keys that act on a piece.
        void BuildBuildMenu()
        {
            var toolbar=Element("toolbar",hud);
            buildClosed=Element("toolbar-closed",toolbar);
            Button(ControlTexts.Prompt(TextId.BuildOpen,GameAction.ToggleBuild),game.ToggleBuilding,buildClosed,"build-open");
            Button(ControlTexts.Prompt(TextId.BagOpen,GameAction.OpenBag),game.OpenBag,buildClosed,"build-open");

            buildBar=Element("build-bar",toolbar);
            Text(Loc.Get(TextId.BuildTitle),"toolbar-title",buildBar);
            var row=Element("tool-row",buildBar);
            var slots=Controls.Get(GameAction.PickPiece).Keys;
            for(int i=0;i<pieces.Length;i++)
            {
                var definition=PieceCatalog.All[i];
                string label=(i<slots.Length?ControlTexts.Key(slots[i])+"\n":"")+Loc.Get(BuildTexts.Name(definition.Kind))+"\n"+ResourceTexts.List(definition.Cost,lines:true);
                pieces[i]=Button(label,()=>game.SelectPiece(definition.Kind),row,"tool");
            }
            var keys=Element("build-keys",buildBar);
            Button(ControlTexts.Prompt(TextId.BuildRotate,GameAction.Rotate),game.RotatePiece,keys,"build-key");
            Button(ControlTexts.Prompt(TextId.BuildDismantle,GameAction.Dismantle),game.Dismantle,keys,"build-key");
            freePlacement=Button("",game.ToggleFreePlacement,keys,"build-key");
            Button(ControlTexts.Prompt(TextId.BuildExit,GameAction.ToggleBuild),game.ToggleBuilding,keys,"build-key");
            hint=Text("","hint",hud);
            help=Text("","help",hud);
        }

        void BuildTouchControls()
        {
            var joystick=Element("joystick",hud);
            Text("+","stick-cross",joystick);
            stick=Element("stick",joystick);
            joystick.pickingMode=PickingMode.Ignore;
            stick.pickingMode=PickingMode.Ignore;

            var actions=Element("actions",hud);
            Button(Loc.Get(TextId.Interact),game.Act,actions,"action primary");
            Button(Loc.Get(TextId.Eat),game.Eat,actions,"action");
            Button(Loc.Get(TextId.BuildTouch),game.ToggleBuilding,actions,"action");
            Button(Loc.Get(TextId.BagTouch),game.OpenBag,actions,"action");

            if(Application.isMobilePlatform)return;
            joystick.style.display=DisplayStyle.None;
            actions.style.display=DisplayStyle.None;
        }

        void BuildToast()
        {
            toast=Element("toast card",safe);
            toastLabel=Text("","toast-label",toast);
            toast.style.display=DisplayStyle.None;
        }

        void BuildMenu()
        {
            menu=Element("menu",safe);
            var card=Element("menu-card card",menu);
            Text("WILDHAVEN","menu-brand",card);
            Text(Loc.Get(TextId.Welcome),"eyebrow",card);
            menuTitle=Text("","menu-title",card);
            menuBody=Text("","menu-body",card);
            Text(Application.isMobilePlatform?Loc.Get(TextId.HelpTouch):ControlTexts.Help(),"menu-help",card);
            resume=Button("",game.Resume,card,"menu-button primary");
            restart=Button("",OnRestartClicked,card,"menu-button");
            mute=Button("",game.ToggleMute,card,"menu-button");
            // Deferred: switching rebuilds the tree, which must not happen inside this click.
            Button(Loc.Get(TextId.Language),()=>root.schedule.Execute(Loc.Toggle),card,"menu-button");
            Button(Loc.Get(TextId.Quit),game.Quit,card,"menu-button");
        }

        void OnRestartClicked()
        {
            if(confirmReset){game.NewJourney();return;}
            confirmReset=true;
            Show(restart,Loc.Get(TextId.ConfirmReset));
        }

        // ---------- Element helpers, shared with the panel ----------

        // The only place text reaches the renderer, so every string is prepared for the language.
        internal static void Show(TextElement element,string logical){element.text=Loc.Render(logical);}

        internal static VisualElement Element(string classes,VisualElement parent)
        {
            var element=new VisualElement();
            AddClasses(element,classes);
            parent.Add(element);
            return element;
        }

        internal static Label Text(string logical,string classes,VisualElement parent)
        {
            var label=new Label{pickingMode=PickingMode.Ignore};
            Show(label,logical);
            AddClasses(label,classes);
            parent.Add(label);
            return label;
        }

        internal static Button Button(string logical,Action action,VisualElement parent,string classes)
        {
            // Never focusable: a focused button would be pressed by Space or Enter and walked to by
            // the arrow keys, which are the game's keys.
            var button=new Button(action){focusable=false};
            Show(button,logical);
            AddClasses(button,classes);
            parent.Add(button);
            return button;
        }

        static Label Bar(VisualElement parent,string type,out VisualElement fill)
        {
            var row=Element("vital",parent);
            var label=Text("","vital-label",row);
            fill=Element("fill "+type,Element("track",row));
            return label;
        }

        static void AddClasses(VisualElement element,string classes)
        {
            foreach(string name in classes.Split(' '))element.AddToClassList(name);
        }

        // ---------- Updates from the game ----------

        public void Refresh(SurvivalRules rules)
        {
            ShowVital(health,healthFill,TextId.Health,rules.Health);
            ShowVital(hunger,hungerFill,TextId.Hunger,rules.Hunger);
            ShowVital(stamina,staminaFill,TextId.Stamina,rules.Stamina);
            for(int i=0;i<bag.Length;i++)
            {
                var item=ItemCatalog.All[i];
                int count=rules.Bag.Count(item.Item);
                Show(bag[i],Loc.Get(ResourceTexts.Name(item.Item))+"   "+count+"/"+item.MaxCarry);
                bag[i].style.display=count==0?DisplayStyle.None:DisplayStyle.Flex;
            }

            int minutes=(int)rules.MinuteOfDay;
            string clock=(minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
            Show(day,(rules.Night?"☾ ":"☀ ")+Loc.Get(TextId.Day)+" "+rules.Day+"  ·  "+clock);

            var goals=new System.Text.StringBuilder();
            foreach(var step in QuestCatalog.Steps)
            {
                if(goals.Length>0)goals.Append('\n');
                goals.Append(rules.Reached(step)?"✓ ":"○ ").Append(QuestText(step));
            }
            Show(objective,goals.ToString());

            bool building=game.Building;
            // While building, the guide steps aside and the bag narrows to leave the build menu its room.
            hud.EnableInClassList("building",building);
            buildBar.style.display=building?DisplayStyle.Flex:DisplayStyle.None;
            buildClosed.style.display=building?DisplayStyle.None:DisplayStyle.Flex;
            Show(freePlacement,ControlTexts.Prompt(game.FreePlacement?TextId.BuildFreeOn:TextId.BuildFreeOff,GameAction.FreePlace));
            freePlacement.EnableInClassList("selected",game.FreePlacement);
            ShowHelp(game.Mode);
            panel.Refresh(rules);
            for(int i=0;i<pieces.Length;i++)
            {
                var definition=PieceCatalog.All[i];
                pieces[i].EnableInClassList("selected",building&&game.SelectedPiece==definition.Kind);
                pieces[i].EnableInClassList("lacking",!rules.Bag.Has(definition.Cost));
            }
        }

        static void ShowVital(Label label,VisualElement fill,TextId name,float value)
        {
            Show(label,Loc.Get(name)+"   "+Mathf.CeilToInt(value)+"/"+Balance.MaxVital);
            fill.style.width=Length.Percent(value/Balance.MaxVital*100);
        }

        static string QuestText(QuestStep step)
        {
            switch(step)
            {
                case QuestStep.Gather: return Loc.Format(TextId.QuestGather,ResourceTexts.List(QuestCatalog.GatherNeeds));
                case QuestStep.Rope: return Loc.Get(TextId.QuestRope);
                case QuestStep.Tool: return Loc.Get(TextId.QuestTool);
                case QuestStep.Shelter: return Loc.Get(TextId.BuildShelter);
                case QuestStep.Fire: return Loc.Get(TextId.LightFire);
                case QuestStep.Survive: return Loc.Get(TextId.SurviveNight);
                default: throw new ArgumentOutOfRangeException(nameof(step),step,null);
            }
        }

        // The line at the foot of the screen names the keys of whatever the player is doing now.
        void ShowHelp(InputMode mode)
        {
            if(helpMode==mode)return;
            helpMode=mode;
            Show(help,Application.isMobilePlatform?Loc.Get(TextId.TouchHelp):ControlTexts.Line(mode==InputMode.Panel?InputMode.Play:mode));
        }

        /// <summary>Lights up the crosshair while something harvestable is under it.</summary>
        public void SetAiming(bool onTarget){crosshair.EnableInClassList("on-target",onTarget);}

        /// <summary>Shows a prompt built by the caller, in logical order; null hides it.</summary>
        public void SetHint(string logical)
        {
            currentHint=logical;
            hint.style.display=logical!=null?DisplayStyle.Flex:DisplayStyle.None;
            if(logical!=null)Show(hint,logical);
        }

        public void Toast(TextId text){Toast(Loc.Get(text));}

        /// <summary>Shows a message built by the caller, in logical order.</summary>
        public void Toast(string logical)
        {
            Show(toastLabel,logical);
            toast.style.display=DisplayStyle.Flex;
            toastUntil=Time.unscaledTime+ToastSeconds;
        }

        public void ShowMenu(bool show,bool dead)
        {
            menuShown=show;
            menuDead=dead;
            if(show)panel.Close();
            confirmReset=false;
            menu.style.display=show?DisplayStyle.Flex:DisplayStyle.None;
            hud.style.display=show?DisplayStyle.None:DisplayStyle.Flex;
            Show(menuTitle,Loc.Get(dead?TextId.Died:TextId.MenuTitle));
            Show(menuBody,Loc.Get(dead?TextId.DiedBody:TextId.MenuBody));
            Show(resume,Loc.Get(game.HasStarted?TextId.Continue:TextId.Start));
            Show(restart,Loc.Get(TextId.NewJourney));
            resume.style.display=dead?DisplayStyle.None:DisplayStyle.Flex;
        }

        public void SetMuted(bool value)
        {
            muted=value;
            Show(mute,Loc.Get(value?TextId.Unmute:TextId.Mute));
        }

        public void UpdateStick(SurvivorInput input)
        {
            if(!Application.isMobilePlatform)return;
            stick.style.translate=new Translate(input.StickValue.x*StickTravel,-input.StickValue.y*StickTravel);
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
            if(Time.unscaledTime>toastUntil)toast.style.display=DisplayStyle.None;
        }
    }
}
