using System;
using System.Globalization;
using UnityEngine;

namespace Wildhaven.Localization
{
    public enum Language { Arabic, English }

    /// <summary>Current UI language: lookup, display preparation and the saved preference.</summary>
    public static class Loc
    {
        const string PreferenceKey="Wildhaven.Language";

        public static Language Language {get;private set;}
        public static bool RightToLeft=>Language==Language.Arabic;
        /// <summary>Raised after the language changes so open UI can rebuild itself.</summary>
        public static event Action Changed;

        public static void LoadPreference()
        {
            Language=(Language)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey,(int)Language.Arabic),0,1);
        }

        public static void Toggle()
        {
            Language=Language==Language.Arabic?Language.English:Language.Arabic;
            PlayerPrefs.SetInt(PreferenceKey,(int)Language);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Text in logical order, safe to combine with numbers and other text.</summary>
        public static string Get(TextId id){return GameText.Get(id,Language);}

        /// <summary>Logical text with its {0}, {1}... placeholders filled in.</summary>
        public static string Format(TextId id,params object[] values)
        {
            return string.Format(CultureInfo.InvariantCulture,Get(id),values);
        }

        /// <summary>Converts a finished logical string into what the text renderer must receive.</summary>
        public static string Render(string logical){return RightToLeft?ArabicShaper.Shape(logical):logical;}
    }
}
