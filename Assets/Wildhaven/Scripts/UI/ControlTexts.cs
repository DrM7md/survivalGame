using System.Text;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// How the keys are named on screen. Every hint takes its key from <see cref="Controls"/>,
    /// the same table the input layer reads, so a hint can never name a key that does something else.
    /// </summary>
    public static class ControlTexts
    {
        const string Separator=" · ";

        // One entry of a help line: what it does, and the actions whose keys do it.
        readonly struct Entry
        {
            public readonly TextId Label;
            public readonly GameAction[] Actions;
            /// <summary>The first and last key of the one action are shown as a range: "1-0".</summary>
            public readonly bool Range;

            public Entry(TextId label,bool range,params GameAction[] actions)
            {
                Label=label;
                Range=range;
                Actions=actions;
            }
        }

        static Entry Keys(TextId label,params GameAction[] actions){return new Entry(label,false,actions);}

        static readonly Entry[] Play=
        {
            Keys(TextId.ActMove,GameAction.MoveForward,GameAction.MoveLeft,GameAction.MoveBack,GameAction.MoveRight),
            Keys(TextId.ActJump,GameAction.Jump),
            Keys(TextId.ActSprint,GameAction.Sprint),
            Keys(TextId.ActPrimary,GameAction.Primary),
            Keys(TextId.ActInteract,GameAction.Interact),
            Keys(TextId.ActEat,GameAction.Eat),
            Keys(TextId.ActBuild,GameAction.ToggleBuild),
            Keys(TextId.ActBag,GameAction.OpenBag),
            Keys(TextId.ActMap,GameAction.OpenMap),
            Keys(TextId.ActPause,GameAction.Pause),
        };
        static readonly Entry[] Build=
        {
            Keys(TextId.ActPlace,GameAction.Place),
            new Entry(TextId.ActPick,true,GameAction.PickPiece),
            Keys(TextId.ActCycle,GameAction.NextPiece),
            Keys(TextId.ActRotate,GameAction.Rotate),
            Keys(TextId.ActDismantle,GameAction.Dismantle),
            Keys(TextId.ActFree,GameAction.FreePlace),
            Keys(TextId.ActCancel,GameAction.CancelBuild),
        };
        static readonly Entry[] Panel=
        {
            Keys(TextId.ActRows,GameAction.PanelUp,GameAction.PanelDown),
            Keys(TextId.ActSides,GameAction.PanelLeft,GameAction.PanelRight),
            Keys(TextId.ActUse,GameAction.PanelUse),
            Keys(TextId.ActSingle,GameAction.PanelSingle),
            Keys(TextId.ActClose,GameAction.ClosePanel),
        };
        static readonly Entry[] Map=
        {
            Keys(TextId.ActClose,GameAction.CloseMap),
        };

        /// <summary>How a key is written: its own name, or for the mouse a word in the current language.</summary>
        public static string Key(GameKey key)
        {
            switch(key)
            {
                case GameKey.Mouse0: return Loc.Get(TextId.KeyMouseLeft);
                case GameKey.Mouse1: return Loc.Get(TextId.KeyMouseRight);
                case GameKey.WheelUp:
                case GameKey.WheelDown: return Loc.Get(TextId.KeyWheel);
                default: return Controls.Name(key);
            }
        }

        /// <summary>The main key of an action.</summary>
        public static string Key(GameAction action){return Key(Controls.Get(action).Keys[0]);}

        /// <summary>
        /// The words of a prompt whose text begins with "{0} · ", without the key: the HUD shows
        /// the key itself, as a key cap beside the words. The other values fill {1} onwards.
        /// </summary>
        public static string Words(TextId text,params object[] values)
        {
            var all=new object[values.Length+1];
            all[0]="";
            values.CopyTo(all,1);
            return Loc.Format(text,all).TrimStart(' ','·');
        }

        /// <summary>One line listing what the keys do in a mode, as logical text.</summary>
        public static string Line(InputMode mode)
        {
            var text=new StringBuilder();
            if(!Controls.Still(mode))text.Append(Loc.Get(TextId.KeyMouse)).Append(' ').Append(Loc.Get(TextId.ActLook));
            foreach(var entry in mode==InputMode.Play?Play:mode==InputMode.Build?Build:mode==InputMode.Map?Map:Panel)
            {
                if(text.Length>0)text.Append(Separator);
                text.Append(KeysOf(entry)).Append(' ').Append(Loc.Get(entry.Label));
            }
            return text.ToString();
        }

        /// <summary>The whole key map for the menu: a titled line per mode.</summary>
        public static string Help()
        {
            return Loc.Get(TextId.HelpPlay)+": "+Line(InputMode.Play)+"\n"+
                Loc.Get(TextId.HelpBuild)+": "+Line(InputMode.Build)+"\n"+
                Loc.Get(TextId.HelpPanel)+": "+Line(InputMode.Panel)+"\n"+
                Loc.Get(TextId.HelpMap)+": "+Line(InputMode.Map);
        }

        // The four movement keys read best run together (WASD); other groups are split by a slash.
        static string KeysOf(Entry entry)
        {
            if(entry.Range)
            {
                var keys=Controls.Get(entry.Actions[0]).Keys;
                return Key(keys[0])+"-"+Key(keys[keys.Length-1]);
            }
            var text=new StringBuilder();
            foreach(var action in entry.Actions)
            {
                if(text.Length>0&&entry.Actions.Length<4)text.Append('/');
                text.Append(Key(action));
            }
            return text.ToString();
        }
    }
}
