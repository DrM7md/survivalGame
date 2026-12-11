using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>What the keys are for at a given moment. A key means one thing only within a mode.</summary>
    [Flags]
    public enum InputMode
    {
        /// <summary>Walking about, gathering and using things.</summary>
        Play=1,
        /// <summary>Placing and dismantling pieces.</summary>
        Build=2,
        /// <summary>The bag, crafting or a crate is open.</summary>
        Panel=4,
        /// <summary>The map of the island fills the screen.</summary>
        Map=8,
    }

    /// <summary>
    /// The keys and mouse buttons the game listens to. The keyboard and button names are the
    /// engine's own key names, so the input layer can look them up by name; the two wheel
    /// directions are read from the scroll wheel.
    /// </summary>
    public enum GameKey
    {
        W,A,S,D,UpArrow,DownArrow,LeftArrow,RightArrow,
        Space,LeftShift,LeftAlt,E,F,B,R,X,I,C,M,Tab,Escape,Return,
        Alpha1,Alpha2,Alpha3,Alpha4,Alpha5,Alpha6,Alpha7,Alpha8,Alpha9,Alpha0,
        Mouse0,Mouse1,WheelUp,WheelDown,
    }

    /// <summary>Everything the player can ask for with a key.</summary>
    public enum GameAction
    {
        MoveForward,MoveBack,MoveLeft,MoveRight,Jump,Sprint,
        /// <summary>Strike or gather what the crosshair is on.</summary>
        Primary,
        /// <summary>Use what the crosshair is on: a door, a crate, a bed.</summary>
        Interact,
        Eat,ToggleBuild,OpenBag,Pause,ZoomIn,ZoomOut,
        Place,CancelBuild,Rotate,Dismantle,
        /// <summary>Held: the piece is placed freely instead of snapping to a socket.</summary>
        FreePlace,
        PreviousPiece,NextPiece,
        /// <summary>One key per slot of the build menu, in order.</summary>
        PickPiece,
        PanelUp,PanelDown,PanelLeft,PanelRight,
        /// <summary>Make the chosen recipe, or move the chosen stack across.</summary>
        PanelUse,
        /// <summary>Held: move one item instead of the whole stack.</summary>
        PanelSingle,
        ClosePanel,
        /// <summary>Opens the map of the island.</summary>
        OpenMap,
        CloseMap,
    }

    /// <summary>One row of the key map: an action, the modes it is live in and the keys that ask for it.</summary>
    public sealed class Binding
    {
        public readonly GameAction Action;
        public readonly InputMode Modes;
        public readonly GameKey[] Keys;

        public Binding(GameAction action,InputMode modes,params GameKey[] keys)
        {
            Action=action;
            Modes=modes;
            Keys=keys;
        }

        public bool LiveIn(InputMode mode){return (Modes&mode)!=0;}
    }

    /// <summary>
    /// The key map: the one place that says which key does what. The input layer reads keys
    /// through it and the on-screen hints take their key names from it, so the two cannot
    /// drift apart. It follows what players of PC survival games expect: WASD, Space to jump,
    /// left mouse to strike or place, E to use, B to build, Tab for the bag.
    /// </summary>
    public static class Controls
    {
        const InputMode Afoot=InputMode.Play|InputMode.Build;

        public static readonly Binding[] Bindings=
        {
            new Binding(GameAction.MoveForward,Afoot,GameKey.W,GameKey.UpArrow),
            new Binding(GameAction.MoveBack,Afoot,GameKey.S,GameKey.DownArrow),
            new Binding(GameAction.MoveLeft,Afoot,GameKey.A,GameKey.LeftArrow),
            new Binding(GameAction.MoveRight,Afoot,GameKey.D,GameKey.RightArrow),
            new Binding(GameAction.Jump,Afoot,GameKey.Space),
            new Binding(GameAction.Sprint,Afoot,GameKey.LeftShift),
            new Binding(GameAction.Eat,Afoot,GameKey.F),
            new Binding(GameAction.ToggleBuild,Afoot,GameKey.B),
            new Binding(GameAction.OpenBag,Afoot,GameKey.Tab,GameKey.I,GameKey.C),
            new Binding(GameAction.Pause,Afoot,GameKey.Escape),
            new Binding(GameAction.OpenMap,Afoot,GameKey.M),

            new Binding(GameAction.Primary,InputMode.Play,GameKey.Mouse0),
            new Binding(GameAction.Interact,InputMode.Play,GameKey.E),
            new Binding(GameAction.ZoomIn,InputMode.Play,GameKey.WheelUp),
            new Binding(GameAction.ZoomOut,InputMode.Play,GameKey.WheelDown),

            new Binding(GameAction.Place,InputMode.Build,GameKey.Mouse0),
            new Binding(GameAction.CancelBuild,InputMode.Build,GameKey.Mouse1),
            new Binding(GameAction.Rotate,InputMode.Build,GameKey.R),
            new Binding(GameAction.Dismantle,InputMode.Build,GameKey.X),
            new Binding(GameAction.FreePlace,InputMode.Build,GameKey.LeftAlt),
            new Binding(GameAction.PreviousPiece,InputMode.Build,GameKey.WheelUp),
            new Binding(GameAction.NextPiece,InputMode.Build,GameKey.WheelDown),
            new Binding(GameAction.PickPiece,InputMode.Build,
                GameKey.Alpha1,GameKey.Alpha2,GameKey.Alpha3,GameKey.Alpha4,GameKey.Alpha5,
                GameKey.Alpha6,GameKey.Alpha7,GameKey.Alpha8,GameKey.Alpha9,GameKey.Alpha0),

            new Binding(GameAction.PanelUp,InputMode.Panel,GameKey.W,GameKey.UpArrow),
            new Binding(GameAction.PanelDown,InputMode.Panel,GameKey.S,GameKey.DownArrow),
            new Binding(GameAction.PanelLeft,InputMode.Panel,GameKey.A,GameKey.LeftArrow),
            new Binding(GameAction.PanelRight,InputMode.Panel,GameKey.D,GameKey.RightArrow),
            new Binding(GameAction.PanelUse,InputMode.Panel,GameKey.E,GameKey.Return),
            new Binding(GameAction.PanelSingle,InputMode.Panel,GameKey.LeftShift),
            new Binding(GameAction.ClosePanel,InputMode.Panel,GameKey.Escape,GameKey.Tab,GameKey.I,GameKey.C),

            new Binding(GameAction.CloseMap,InputMode.Map,GameKey.M,GameKey.Escape),
        };

        public static readonly InputMode[] Modes={InputMode.Play,InputMode.Build,InputMode.Panel,InputMode.Map};

        /// <summary>A mode in which the survivor stands still and the view does not turn: something fills the screen.</summary>
        public static bool Still(InputMode mode){return mode==InputMode.Panel||mode==InputMode.Map;}

        public static Binding Get(GameAction action)
        {
            foreach(var binding in Bindings)
                if(binding.Action==action)return binding;
            throw new ArgumentOutOfRangeException(nameof(action),action,"No binding for this action");
        }

        /// <summary>The action a key asks for in a mode, or null when the key does nothing there.</summary>
        public static GameAction? ActionOf(GameKey key,InputMode mode)
        {
            foreach(var binding in Bindings)
                if(binding.LiveIn(mode)&&Array.IndexOf(binding.Keys,key)>=0)return binding.Action;
            return null;
        }

        /// <summary>Every key that is given two jobs in one mode, as text; empty when the map is sound.</summary>
        public static List<string> Conflicts()
        {
            var conflicts=new List<string>();
            foreach(var mode in Modes)
            {
                var taken=new Dictionary<GameKey,GameAction>();
                foreach(var binding in Bindings)
                {
                    if(!binding.LiveIn(mode))continue;
                    foreach(var key in binding.Keys)
                    {
                        if(taken.TryGetValue(key,out var other))conflicts.Add(mode+": "+key+" = "+other+" and "+binding.Action);
                        else taken.Add(key,binding.Action);
                    }
                }
            }
            return conflicts;
        }

        /// <summary>How a key is written on screen. The mouse has no universal name; the UI words it per language.</summary>
        public static string Name(GameKey key)
        {
            switch(key)
            {
                case GameKey.LeftShift: return "Shift";
                case GameKey.LeftAlt: return "Alt";
                case GameKey.Escape: return "Esc";
                case GameKey.Return: return "Enter";
                case GameKey.UpArrow: return "Up";
                case GameKey.DownArrow: return "Down";
                case GameKey.LeftArrow: return "Left";
                case GameKey.RightArrow: return "Right";
                default:
                    string name=key.ToString();
                    return name.StartsWith("Alpha",StringComparison.Ordinal)?name.Substring(5):name;
            }
        }
    }
}
