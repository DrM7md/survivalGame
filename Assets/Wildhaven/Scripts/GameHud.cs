using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wildhaven
{
    public sealed class GameHud : MonoBehaviour
    {
        VisualElement root,safe,hud,menu,card,toast,joystick,stick;
        Label health,hunger,stamina,wood,stone,berries,day,objective,hint,message,menuTitle,menuBody;
        VisualElement healthFill,hungerFill,staminaFill;
        Button resume,restart,mute;
        readonly Button[] tools=new Button[5];
        PanelSettings panel;
        GameSession game;
        float toastUntil;
        bool confirmReset;
        int lastWidth,lastHeight;
        public void Initialize(GameSession session)
        {
            game=session;panel=ScriptableObject.CreateInstance<PanelSettings>();panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;panel.referenceResolution=new Vector2Int(1280,720);panel.screenMatchMode=PanelScreenMatchMode.MatchWidthOrHeight;panel.match=.5f;
            panel.themeStyleSheet=Resources.Load<ThemeStyleSheet>("WildhavenTheme");
            var doc=gameObject.AddComponent<UIDocument>();doc.panelSettings=panel;root=doc.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("WildhavenUI"));root.AddToClassList("root");
            var font=Resources.Load<Font>("Arabic");if(font!=null)root.style.unityFontDefinition=FontDefinition.FromFont(font);
            safe=new VisualElement();safe.AddToClassList("safe");root.Add(safe);
            hud=new VisualElement();hud.AddToClassList("hud");safe.Add(hud);
            var top=Element("top",hud);var brand=Text("WILDHAVEN","brand",top);Text(Ar.Tagline,"tagline",brand);
            var time=Element("time card",top);day=Text("","day",time);Button(Ar.Pause,()=>game.TogglePause(),time,"small-button");
            var vitals=Element("vitals card",hud);
            health=Bar(vitals,Ar.Health,"health",out healthFill);hunger=Bar(vitals,Ar.Hunger,"hunger",out hungerFill);stamina=Bar(vitals,Ar.Stamina,"stamina",out staminaFill);
            var quest=Element("quest card",hud);Text(Ar.Guide,"eyebrow",quest);Text(Ar.QuestTitle,"quest-title",quest);objective=Text("","objective",quest);
            Text(Ar.Location,"location",hud);
            var bag=Element("bag card",hud);wood=Text("","resource",bag);stone=Text("","resource",bag);berries=Text("","resource",bag);
            var toolbar=Element("toolbar",hud);Text(Ar.Tools,"toolbar-title",toolbar);var row=Element("tool-row",toolbar);
            string[] titles={Ar.Axe,Ar.Floor,Ar.Wall,Ar.Roof,Ar.Fire};string[] costs={Ar.Harvest,"3 "+Ar.Wood,"2 "+Ar.Wood,"3 "+Ar.Wood,"4 "+Ar.Wood+" + 2 "+Ar.Stone};
            for(int i=0;i<5;i++){int index=i;tools[i]=Button((i+1)+"\n"+titles[i]+"\n"+costs[i],()=>game.Select((Tool)index),row,"tool");}
            hint=Text("","hint",hud);message=Text(Ar.DesktopHelp,"help",hud);
            joystick=Element("joystick",hud);Text("+","stick-cross",joystick);stick=Element("stick",joystick);joystick.pickingMode=PickingMode.Ignore;stick.pickingMode=PickingMode.Ignore;
            var actions=Element("actions",hud);Button(Ar.Interact,()=>game.Interact(),actions,"action primary");Button(Ar.Eat,()=>game.Eat(),actions,"action");
            if(!Application.isMobilePlatform){joystick.style.display=DisplayStyle.None;actions.style.display=DisplayStyle.None;}
            else message.text=Ar.TouchHelp;
            toast=Element("toast card",safe);Text("","toast-label",toast);toast.style.display=DisplayStyle.None;
            menu=Element("menu",safe);card=Element("menu-card card",menu);Text("WILDHAVEN","menu-brand",card);Text(Ar.Welcome,"eyebrow",card);menuTitle=Text(Ar.MenuTitle,"menu-title",card);menuBody=Text(Ar.MenuBody,"menu-body",card);
            Text(Ar.HelpBody,"menu-help",card);
            resume=Button(Ar.Start,()=>game.Resume(),card,"menu-button primary");
            restart=Button(Ar.NewJourney,()=>{if(!confirmReset){confirmReset=true;restart.text=Ar.ConfirmReset;return;}game.NewJourney();},card,"menu-button");
            mute=Button(Ar.Mute,()=>game.ToggleMute(),card,"menu-button");Button(Ar.Quit,()=>game.Quit(),card,"menu-button");
            Refresh(game.Rules);ShowMenu(true,false);Resize();
        }
        static VisualElement Element(string classes,VisualElement parent){var e=new VisualElement();foreach(string c in classes.Split(' '))e.AddToClassList(c);parent.Add(e);return e;}
        static Label Text(string text,string classes,VisualElement parent){var e=new Label(text);foreach(string c in classes.Split(' '))e.AddToClassList(c);parent.Add(e);e.pickingMode=PickingMode.Ignore;return e;}
        static Button Button(string text,Action action,VisualElement parent,string classes){var b=new Button(action){text=text};foreach(string c in classes.Split(' '))b.AddToClassList(c);parent.Add(b);return b;}
        static Label Bar(VisualElement parent,string title,string type,out VisualElement fill)
        {
            var row=Element("vital",parent);var label=Text(title,"vital-label",row);var track=Element("track",row);fill=Element("fill "+type,track);return label;
        }
        public void Refresh(SurvivalRules rules)
        {
            health.text=Mathf.CeilToInt(rules.Health)+" / 100   "+Ar.Health;healthFill.style.width=Length.Percent(rules.Health);
            hunger.text=Mathf.CeilToInt(rules.Hunger)+" / 100   "+Ar.Hunger;hungerFill.style.width=Length.Percent(rules.Hunger);
            stamina.text=Mathf.CeilToInt(rules.Stamina)+" / 100   "+Ar.Stamina;staminaFill.style.width=Length.Percent(rules.Stamina);
            wood.text=rules.Wood+"   "+Ar.Wood;stone.text=rules.Stone+"   "+Ar.Stone;berries.text=rules.Berries+"   "+Ar.Berries;
            int minutes=(int)rules.Minutes%1440;day.text=(rules.Night?"☾ ":"☀ ")+Ar.Day+" "+rules.Day+"  ·  "+(minutes/60).ToString("00")+":"+(minutes%60).ToString("00");
            objective.text=(rules.TotalWood>=12?"✓ ":"○ ")+Ar.CollectWood+"\n"+(rules.Pieces==6?"✓ ":"○ ")+Ar.BuildShelter+"  "+rules.Pieces+" / 6\n"+(rules.Fires.Count>0?"✓ ":"○ ")+Ar.LightFire+"\n"+(rules.Won?"✓ ":"○ ")+Ar.SurviveNight;
            for(int i=0;i<tools.Length;i++)tools[i].EnableInClassList("selected",(int)game.Selected==i);
        }
        public void SetHint(string text){hint.text=text;hint.style.display=string.IsNullOrEmpty(text)?DisplayStyle.None:DisplayStyle.Flex;}
        public void Toast(string text){toast.Q<Label>().text=text;toast.style.display=DisplayStyle.Flex;toastUntil=Time.unscaledTime+3;}
        public void ShowMenu(bool show,bool dead)
        {
            menu.style.display=show?DisplayStyle.Flex:DisplayStyle.None;hud.style.display=show?DisplayStyle.None:DisplayStyle.Flex;confirmReset=false;restart.text=Ar.NewJourney;
            menuTitle.text=dead?Ar.Died:Ar.MenuTitle;menuBody.text=dead?Ar.DiedBody:Ar.MenuBody;resume.style.display=dead?DisplayStyle.None:DisplayStyle.Flex;
            resume.text=game.HasStarted?Ar.Continue:Ar.Start;
        }
        public void SetMuted(bool value){mute.text=value?Ar.Unmute:Ar.Mute;}
        public void UpdateStick(SurvivorInput input)
        {
            if(!Application.isMobilePlatform)return;
            stick.style.translate=new Translate(input.StickValue.x*24,-input.StickValue.y*24);
        }
        void Resize()
        {
            lastWidth=Screen.width;lastHeight=Screen.height;Rect area=Screen.safeArea;
            safe.style.left=Length.Percent(area.xMin/Screen.width*100);safe.style.right=Length.Percent((Screen.width-area.xMax)/Screen.width*100);
            safe.style.top=Length.Percent((Screen.height-area.yMax)/Screen.height*100);safe.style.bottom=Length.Percent(area.yMin/Screen.height*100);
        }
        void Update(){if(root==null)return;if(Screen.width!=lastWidth||Screen.height!=lastHeight)Resize();if(Time.unscaledTime>toastUntil)toast.style.display=DisplayStyle.None;}
        void OnDestroy(){if(panel!=null)Destroy(panel);}
    }
}
