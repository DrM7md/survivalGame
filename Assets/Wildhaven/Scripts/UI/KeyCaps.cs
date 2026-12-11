using UnityEngine;
using UnityEngine.UIElements;

namespace Wildhaven
{
    /// <summary>
    /// Keys drawn as key caps: the key's name in a small raised box, or for the mouse a little
    /// mouse with the button to press lit up. The names come from <see cref="ControlTexts"/>, so a
    /// cap never shows a key that does something else. A touch screen has no keys: there the
    /// caps are left out and only the words remain.
    /// </summary>
    public static class KeyCaps
    {
        public static bool Shown=>!Application.isMobilePlatform;

        /// <summary>A cap for a key, or null on a touch screen.</summary>
        public static VisualElement Make(GameKey key,VisualElement parent,string classes="")
        {
            if(!Shown)return null;
            var cap=UiKit.Element("key "+classes,parent);
            Glyph? mouse=key==GameKey.Mouse0?Glyph.MouseLeft:key==GameKey.Mouse1?Glyph.MouseRight:
                key==GameKey.WheelUp||key==GameKey.WheelDown?Glyph.Wheel:(Glyph?)null;
            if(mouse.HasValue)
            {
                cap.AddToClassList("key-mouse");
                cap.Add(new VectorIcon(mouse.Value,"key-glyph"));
            }
            else UiKit.Text(Controls.Name(key),"key-label",cap);
            return cap;
        }

        /// <summary>A cap for the main key of an action.</summary>
        public static VisualElement Make(GameAction action,VisualElement parent,string classes="")
        {
            return Make(Controls.Get(action).Keys[0],parent,classes);
        }

        /// <summary>A chip: a key cap followed by what it does, in reading order.</summary>
        public static VisualElement Chip(GameAction action,string words,VisualElement parent,string classes="")
        {
            var chip=UiKit.Line("chip "+classes,parent);
            Make(action,chip);
            UiKit.Text(words,"chip-label",chip);
            return chip;
        }
    }
}
