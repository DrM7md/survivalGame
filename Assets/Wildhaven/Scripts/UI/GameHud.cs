using System;
using UnityEngine;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// In-game HUD and menu, built in code with UI Toolkit. All text goes through <see cref="Loc"/>;
    /// when the language changes the whole tree is rebuilt, so no label keeps stale text.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        const int ToolCount=5,StickTravel=24;
        const float ToastSeconds=3;
        static readonly TextId[] ToolNames={TextId.Axe,TextId.Floor,TextId.Wall,TextId.Roof,TextId.Fire};

        GameSession game;
        PanelSettings panel;
        VisualElement root,safe,hud,menu,toast,stick,crosshair;
        Label health,hunger,stamina,wood,stone,berries,day,objective,hint,toastLabel,menuTitle,menuBody;
        VisualElement healthFill,hungerFill,staminaFill;
        Button resume,restart,mute;
        readonly Button[] tools=new Button[ToolCount];

        // State that must survive a rebuild.
        bool menuShown=true,menuDead,muted,confirmReset;
        TextId? currentHint;
        float toastUntil;
        int lastWidth,lastHeight;

        public void Initialize(GameSession session)
        {
            game=session;
            panel=ScriptableObject.CreateInstance<PanelSettings>();
            panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution=new Vector2Int(1280,720);
            panel.screenMatchMode=PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match=.5f;
            panel.themeStyleSheet=Resources.Load<ThemeStyleSheet>("WildhavenTheme");

            var document=gameObject.AddComponent<UIDocument>();
            document.panelSettings=panel;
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
            if(panel!=null)Destroy(panel);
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
            BuildToolbar();
            crosshair=Element("crosshair",hud);
            crosshair.pickingMode=PickingMode.Ignore;
            BuildTouchControls();
            BuildToast();
            BuildMenu();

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

            var quest=Element("quest card",hud);
            Text(Loc.Get(TextId.Guide),"eyebrow",quest);
            Text(Loc.Get(TextId.QuestTitle),"quest-title",quest);
            objective=Text("","objective",quest);

            Text(Loc.Get(TextId.Location),"location",hud);

            var bag=Element("bag card",hud);
            wood=Text("","resource",bag);
            stone=Text("","resource",bag);
            berries=Text("","resource",bag);
        }

        void BuildToolbar()
        {
            string woodName=Loc.Get(TextId.Wood),stoneName=Loc.Get(TextId.Stone);
            string[] costs=
            {
                Loc.Get(TextId.Harvest),
                ShelterPlan.WoodCost(Tool.Floor)+" "+woodName,
                ShelterPlan.WoodCost(Tool.Wall)+" "+woodName,
                ShelterPlan.WoodCost(Tool.Roof)+" "+woodName,
                Balance.FireWoodCost+" "+woodName+" + "+Balance.FireStoneCost+" "+stoneName,
            };

            var toolbar=Element("toolbar",hud);
            Text(Loc.Get(TextId.Tools),"toolbar-title",toolbar);
            var row=Element("tool-row",toolbar);
            for(int i=0;i<ToolCount;i++)
            {
                int index=i;
                tools[i]=Button((i+1)+"\n"+Loc.Get(ToolNames[i])+"\n"+costs[i],()=>game.Select((Tool)index),row,"tool");
            }
            hint=Text("","hint",hud);
            Text(Loc.Get(Application.isMobilePlatform?TextId.TouchHelp:TextId.DesktopHelp),"help",hud);
        }

        void BuildTouchControls()
        {
            var joystick=Element("joystick",hud);
            Text("+","stick-cross",joystick);
            stick=Element("stick",joystick);
            joystick.pickingMode=PickingMode.Ignore;
            stick.pickingMode=PickingMode.Ignore;

            var actions=Element("actions",hud);
            Button(Loc.Get(TextId.Interact),game.Interact,actions,"action primary");
            Button(Loc.Get(TextId.Eat),game.Eat,actions,"action");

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
            Text(Loc.Get(Application.isMobilePlatform?TextId.HelpTouch:TextId.HelpBody),"menu-help",card);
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

        // ---------- Element helpers ----------

        // The only place text reaches the renderer, so every string is prepared for the language.
        static void Show(TextElement element,string logical){element.text=Loc.Render(logical);}

        static VisualElement Element(string classes,VisualElement parent)
        {
            var element=new VisualElement();
            AddClasses(element,classes);
            parent.Add(element);
            return element;
        }

        static Label Text(string logical,string classes,VisualElement parent)
        {
            var label=new Label{pickingMode=PickingMode.Ignore};
            Show(label,logical);
            AddClasses(label,classes);
            parent.Add(label);
            return label;
        }

        static Button Button(string logical,Action action,VisualElement parent,string classes)
        {
            var button=new Button(action);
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
            Show(wood,Loc.Get(TextId.Wood)+"   "+rules.Wood);
            Show(stone,Loc.Get(TextId.Stone)+"   "+rules.Stone);
            Show(berries,Loc.Get(TextId.Berries)+"   "+rules.Berries);

            int minutes=(int)rules.MinuteOfDay;
            string clock=(minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
            Show(day,(rules.Night?"☾ ":"☀ ")+Loc.Get(TextId.Day)+" "+rules.Day+"  ·  "+clock);

            Show(objective,
                Goal(rules.TotalWood>=Balance.QuestWood,Loc.Format(TextId.CollectWood,Balance.QuestWood))+"\n"+
                Goal(rules.ShelterComplete,Loc.Get(TextId.BuildShelter))+"  "+rules.Pieces+"/"+ShelterPlan.PieceCount+"\n"+
                Goal(rules.Fires.Count>0,Loc.Get(TextId.LightFire))+"\n"+
                Goal(rules.Won,Loc.Get(TextId.SurviveNight)));

            for(int i=0;i<ToolCount;i++)tools[i].EnableInClassList("selected",(int)game.Selected==i);
        }

        static void ShowVital(Label label,VisualElement fill,TextId name,float value)
        {
            Show(label,Loc.Get(name)+"   "+Mathf.CeilToInt(value)+"/"+Balance.MaxVital);
            fill.style.width=Length.Percent(value/Balance.MaxVital*100);
        }

        static string Goal(bool done,string text){return (done?"✓ ":"○ ")+text;}

        /// <summary>Lights up the crosshair while something harvestable is under it.</summary>
        public void SetAiming(bool onTarget){crosshair.EnableInClassList("on-target",onTarget);}

        public void SetHint(TextId? text)
        {
            currentHint=text;
            hint.style.display=text.HasValue?DisplayStyle.Flex:DisplayStyle.None;
            if(text.HasValue)Show(hint,Loc.Get(text.Value));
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
