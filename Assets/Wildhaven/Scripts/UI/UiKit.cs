using System;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// The few ways the HUD makes its elements. Every string reaches the screen through
    /// <see cref="Show"/>, so all text is prepared for the current language in one place, and
    /// every look comes from a USS class (see WildhavenUI.uss), never from colours in code.
    /// </summary>
    public static class UiKit
    {
        /// <summary>The only place text reaches the renderer, so every string is prepared for the language.</summary>
        public static void Show(TextElement element,string logical){element.text=Loc.Render(logical);}

        public static VisualElement Element(string classes,VisualElement parent)
        {
            var element=new VisualElement{pickingMode=PickingMode.Ignore};
            AddClasses(element,classes);
            parent?.Add(element);
            return element;
        }

        /// <summary>
        /// A row whose children follow the reading direction: first on the right in Arabic.
        /// UI Toolkit lays rows out left to right whatever the language, so the stylesheet turns
        /// <c>.line</c> round under <c>.rtl</c>.
        /// </summary>
        public static VisualElement Line(string classes,VisualElement parent){return Element("line "+classes,parent);}

        public static Label Text(string logical,string classes,VisualElement parent)
        {
            var label=new Label{pickingMode=PickingMode.Ignore};
            Show(label,logical);
            AddClasses(label,classes);
            parent?.Add(label);
            return label;
        }

        /// <summary>A clickable element. Never focusable: a focused button would be pressed by Space or Enter and walked to by the arrow keys, which are the game's keys.</summary>
        public static Button Button(Action action,VisualElement parent,string classes)
        {
            var button=new Button(action){focusable=false};
            AddClasses(button,classes);
            parent?.Add(button);
            return button;
        }

        /// <summary>A button with only words on it.</summary>
        public static Button Button(string logical,Action action,VisualElement parent,string classes)
        {
            var button=Button(action,parent,classes);
            Show(button,logical);
            return button;
        }

        public static void Display(VisualElement element,bool shown)
        {
            var display=shown?DisplayStyle.Flex:DisplayStyle.None;
            if(element.style.display!=display)element.style.display=display;
        }

        public static void AddClasses(VisualElement element,string classes)
        {
            foreach(string name in classes.Split(' '))
                if(name.Length>0)element.AddToClassList(name);
        }
    }
}
