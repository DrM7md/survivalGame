using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Turns keyboard, mouse and touch into one frame of game intent. Which key asks for what is
    /// not decided here but in <see cref="Controls"/>; this class only looks the keys up. The
    /// rest of the game reads only these properties, so adding a device (a gamepad, say) means
    /// touching only this file.
    /// </summary>
    public sealed class SurvivorInput
    {
        const float MouseSensitivity=2.4f,WheelZoomStep=.9f,TouchLookSensitivity=.15f;
        // Touch layout, as fractions of the screen: the stick lives bottom-left, looking in the middle band.
        const float StickZoneWidth=.38f,StickZoneHeight=.52f,StickRadius=.12f,StickSprintThreshold=.95f;
        const float LookZoneLeft=.35f,LookZoneBottom=.32f,LookZoneTop=.78f;
        const int NoFinger=-1;

        public Vector2 Move {get;private set;}
        public Vector2 Look {get;private set;}
        public float Zoom {get;private set;}
        public bool Sprint {get;private set;}
        public bool Jump {get;private set;}
        /// <summary>Strike or gather; while building, place the piece. Stays true while held.</summary>
        public bool Primary {get;private set;}
        /// <summary>Use what the crosshair is on.</summary>
        public bool Interact {get;private set;}
        public bool Eat {get;private set;}
        public bool Pause {get;private set;}
        /// <summary>Opens or closes building.</summary>
        public bool Build {get;private set;}
        /// <summary>Leaves building.</summary>
        public bool CancelBuild {get;private set;}
        /// <summary>Turns the piece being placed.</summary>
        public bool Rotate {get;private set;}
        /// <summary>Takes down the built piece being looked at.</summary>
        public bool Dismantle {get;private set;}
        /// <summary>Held: the piece is placed freely, not snapped.</summary>
        public bool FreePlace {get;private set;}
        /// <summary>Slot chosen with a number key this frame, counted from zero, or -1 for none.</summary>
        public int Selection {get;private set;}=-1;
        /// <summary>Steps through the slots: +1 for the next, -1 for the previous, 0 for neither.</summary>
        public int Cycle {get;private set;}
        /// <summary>Opens the bag and crafting.</summary>
        public bool OpenBag {get;private set;}
        public bool ClosePanel {get;private set;}
        /// <summary>Opens the map of the island; closes it while it is open.</summary>
        public bool OpenMap {get;private set;}
        public bool CloseMap {get;private set;}
        /// <summary>Moves the choice in an open panel: x across its two sides, y down its rows.</summary>
        public Vector2Int PanelStep {get;private set;}
        public bool PanelUse {get;private set;}
        /// <summary>Held: a panel moves one item, not the whole stack.</summary>
        public bool PanelSingle {get;private set;}
        public Vector2 StickValue {get;private set;}

        Vector2 stickOrigin;
        int stickFinger=NoFinger,lookFinger=NoFinger;
        bool primaryHeld;
        InputMode mode;

        /// <summary>Forgets everything held down, for when play is interrupted.</summary>
        public void Clear()
        {
            ResetFrame();
            ReleaseHeld();
        }

        /// <summary>Samples the devices. While <paramref name="playing"/> is false only Pause is reported.</summary>
        /// <param name="current">What the keys are for right now.</param>
        public void Read(bool playing,InputMode current)
        {
            ResetFrame();
            mode=current;
#if ENABLE_LEGACY_INPUT_MANAGER
            if(!playing)
            {
                // The menu is closed again by the key that opened it.
                Pause=AnyDown(Controls.Get(GameAction.Pause));
                ReleaseHeld();
                return;
            }
            ReadKeys();
            if(!Application.isMobilePlatform&&!Controls.Still(mode))
                Look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*MouseSensitivity;
            ReadTouches();
#endif
        }

        void ResetFrame()
        {
            Move=Look=Vector2.zero;
            Zoom=0;
            Sprint=Jump=Primary=Interact=Eat=Pause=Build=CancelBuild=Rotate=Dismantle=FreePlace=false;
            OpenBag=ClosePanel=PanelUse=PanelSingle=OpenMap=CloseMap=false;
            PanelStep=Vector2Int.zero;
            Selection=-1;
            Cycle=0;
        }

        void ReleaseHeld()
        {
            stickFinger=lookFinger=NoFinger;
            StickValue=Vector2.zero;
            primaryHeld=false;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        // The engine's key for every GameKey that is a key or a mouse button, found by name.
        static readonly KeyCode[] Codes=FindCodes();

        static KeyCode[] FindCodes()
        {
            var keys=(GameKey[])System.Enum.GetValues(typeof(GameKey));
            var codes=new KeyCode[keys.Length];
            foreach(var key in keys)
            {
                if(key==GameKey.WheelUp||key==GameKey.WheelDown)continue;
                codes[(int)key]=(KeyCode)System.Enum.Parse(typeof(KeyCode),key.ToString());
            }
            return codes;
        }

        void ReadKeys()
        {
            Move=Vector2.ClampMagnitude(new Vector2(Axis(GameAction.MoveRight,GameAction.MoveLeft),Axis(GameAction.MoveForward,GameAction.MoveBack)),1);
            Sprint=Held(GameAction.Sprint);
            Jump=Down(GameAction.Jump);
            Interact=Down(GameAction.Interact);
            Eat=Down(GameAction.Eat);
            Pause=Down(GameAction.Pause);
            Build=Down(GameAction.ToggleBuild);
            CancelBuild=Down(GameAction.CancelBuild);
            Rotate=Down(GameAction.Rotate);
            Dismantle=Down(GameAction.Dismantle);
            FreePlace=Held(GameAction.FreePlace);
            Selection=DownIndex(GameAction.PickPiece);
            Cycle=(Down(GameAction.NextPiece)?1:0)-(Down(GameAction.PreviousPiece)?1:0);
            if(Down(GameAction.ZoomIn)||Down(GameAction.ZoomOut))Zoom=Input.mouseScrollDelta.y*WheelZoomStep;
            OpenBag=Down(GameAction.OpenBag);
            ClosePanel=Down(GameAction.ClosePanel);
            OpenMap=Down(GameAction.OpenMap);
            CloseMap=Down(GameAction.CloseMap);
            PanelStep=new Vector2Int((Down(GameAction.PanelRight)?1:0)-(Down(GameAction.PanelLeft)?1:0),(Down(GameAction.PanelDown)?1:0)-(Down(GameAction.PanelUp)?1:0));
            PanelUse=Down(GameAction.PanelUse);
            PanelSingle=Held(GameAction.PanelSingle);

            // Only a press that began during play counts, so the click that closed a menu does not
            // swing the axe or build. Striking and placing share this: whichever the mode offers.
            if(Down(GameAction.Primary)||Down(GameAction.Place))primaryHeld=true;
            if(!Held(GameAction.Primary)&&!Held(GameAction.Place))primaryHeld=false;
            Primary=primaryHeld;
        }

        float Axis(GameAction positive,GameAction negative){return (Held(positive)?1:0)-(Held(negative)?1:0);}

        bool Down(GameAction action){return DownIndex(action)>=0;}

        // Which of an action's keys went down this frame, by its place in the binding, or -1.
        // An action that is not live in the current mode never fires.
        int DownIndex(GameAction action)
        {
            var binding=Controls.Get(action);
            if(!binding.LiveIn(mode))return -1;
            for(int i=0;i<binding.Keys.Length;i++)
                if(KeyDown(binding.Keys[i]))return i;
            return -1;
        }

        bool Held(GameAction action)
        {
            var binding=Controls.Get(action);
            if(!binding.LiveIn(mode))return false;
            foreach(var key in binding.Keys)
                if(KeyHeld(key))return true;
            return false;
        }

        static bool AnyDown(Binding binding)
        {
            foreach(var key in binding.Keys)
                if(KeyDown(key))return true;
            return false;
        }

        // On a phone a finger also reports as a mouse button, which would strike at every touch.
        static bool Pointer(GameKey key){return key==GameKey.Mouse0||key==GameKey.Mouse1||key==GameKey.WheelUp||key==GameKey.WheelDown;}

        static bool KeyDown(GameKey key)
        {
            if(Pointer(key)&&Application.isMobilePlatform)return false;
            if(key==GameKey.WheelUp)return Input.mouseScrollDelta.y>0;
            if(key==GameKey.WheelDown)return Input.mouseScrollDelta.y<0;
            return Input.GetKeyDown(Codes[(int)key]);
        }

        static bool KeyHeld(GameKey key)
        {
            if(key==GameKey.WheelUp||key==GameKey.WheelDown)return KeyDown(key);
            if(Pointer(key)&&Application.isMobilePlatform)return false;
            return Input.GetKey(Codes[(int)key]);
        }

        void ReadTouches()
        {
            bool stickSeen=false,lookSeen=false;
            for(int i=0;i<Input.touchCount;i++)
            {
                Touch touch=Input.GetTouch(i);
                bool ended=touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled;
                if(touch.phase==TouchPhase.Began)ClaimFinger(touch);

                if(touch.fingerId==stickFinger)
                {
                    stickSeen=!ended;
                    if(!ended)MoveStick(touch.position);
                }
                if(touch.fingerId==lookFinger)
                {
                    lookSeen=!ended;
                    if(!ended&&!Controls.Still(mode))Look=touch.deltaPosition*TouchLookSensitivity;
                }
            }
            // A finger that vanished without an Ended event must not leave the stick stuck.
            if(!stickSeen){stickFinger=NoFinger;StickValue=Vector2.zero;}
            if(!lookSeen)lookFinger=NoFinger;
        }

        void ClaimFinger(Touch touch)
        {
            float x=touch.position.x/Screen.width,y=touch.position.y/Screen.height;
            if(x<StickZoneWidth&&y<StickZoneHeight&&stickFinger==NoFinger)
            {
                stickFinger=touch.fingerId;
                stickOrigin=touch.position;
            }
            else if(x>LookZoneLeft&&y>LookZoneBottom&&y<LookZoneTop&&lookFinger==NoFinger)lookFinger=touch.fingerId;
        }

        void MoveStick(Vector2 position)
        {
            StickValue=Vector2.ClampMagnitude((position-stickOrigin)/(Screen.height*StickRadius),1);
            if(Controls.Still(mode))return;
            Move=StickValue;
            Sprint=StickValue.magnitude>StickSprintThreshold;
        }
#endif
    }
}
