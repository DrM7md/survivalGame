using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// One line the HUD shows near the crosshair: what pressing a key would do now ("E · open the
    /// door"), or a plain note such as why a piece cannot go here. The key is kept apart from the
    /// words so the HUD can draw it as a key cap.
    /// </summary>
    public readonly struct Prompt
    {
        /// <summary>The action whose key does it, or null for a note with no key.</summary>
        public readonly GameAction? Action;
        /// <summary>The words, in logical order.</summary>
        public readonly string Words;
        /// <summary>A refusal: shown as a warning rather than an invitation.</summary>
        public readonly bool Refused;

        public Prompt(GameAction? action,string words,bool refused=false)
        {
            Action=action;
            Words=words;
            Refused=refused;
        }

        /// <summary>A prompt from a text that begins with "{0} · ", the key's place.</summary>
        public static Prompt For(TextId text,GameAction action,params object[] values)
        {
            return new Prompt(action,ControlTexts.Words(text,values));
        }

        public static Prompt Note(string words,bool refused=false){return new Prompt(null,words,refused);}
    }
}
