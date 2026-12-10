using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Turns keyboard, mouse and touch into one frame of game intent. The rest of the game reads
    /// only these properties, so adding a device (a gamepad, say) means touching only this file.
    /// </summary>
    public sealed class SurvivorInput
    {
        /// <summary>Selection value meaning "the next shelter piece" rather than a tool slot.</summary>
        public const int NextPieceSelection=5;

        const int ToolSlots=5;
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
        public bool Interact {get;private set;}
        public bool Eat {get;private set;}
        public bool Pause {get;private set;}
        /// <summary>Tool slot chosen this frame, <see cref="NextPieceSelection"/>, or -1 for none.</summary>
        public int Selection {get;private set;}=-1;
        public Vector2 StickValue {get;private set;}

        Vector2 stickOrigin;
        int stickFinger=NoFinger,lookFinger=NoFinger;
        bool interactHeld;

        /// <summary>Forgets everything held down, for when play is interrupted.</summary>
        public void Clear()
        {
            ResetFrame();
            ReleaseHeld();
        }

        /// <summary>Samples the devices. While <paramref name="playing"/> is false only Pause is reported.</summary>
        public void Read(bool playing)
        {
            ResetFrame();
#if ENABLE_LEGACY_INPUT_MANAGER
            Pause=Input.GetKeyDown(KeyCode.Escape);
            if(!playing){ReleaseHeld();return;}
            ReadKeyboard();
            if(!Application.isMobilePlatform)ReadMouse();
            ReadTouches();
#endif
        }

        void ResetFrame()
        {
            Move=Look=Vector2.zero;
            Zoom=0;
            Sprint=Jump=Interact=Eat=Pause=false;
            Selection=-1;
        }

        void ReleaseHeld()
        {
            stickFinger=lookFinger=NoFinger;
            StickValue=Vector2.zero;
            interactHeld=false;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        void ReadKeyboard()
        {
            float x=Axis(KeyCode.D,KeyCode.RightArrow)-Axis(KeyCode.A,KeyCode.LeftArrow);
            float y=Axis(KeyCode.W,KeyCode.UpArrow)-Axis(KeyCode.S,KeyCode.DownArrow);
            Move=Vector2.ClampMagnitude(new Vector2(x,y),1);
            Sprint=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            Jump=Input.GetKeyDown(KeyCode.Space);
            Interact=Input.GetKeyDown(KeyCode.E);
            Eat=Input.GetKeyDown(KeyCode.F);
            for(int slot=0;slot<ToolSlots;slot++)
                if(Input.GetKeyDown(KeyCode.Alpha1+slot))Selection=slot;
            if(Input.GetKeyDown(KeyCode.B))Selection=NextPieceSelection;
        }

        static float Axis(KeyCode key,KeyCode alternative)
        {
            return Input.GetKey(key)||Input.GetKey(alternative)?1:0;
        }

        // The cursor is locked during play, so the mouse steers the camera directly.
        void ReadMouse()
        {
            Look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*MouseSensitivity;
            Zoom=Input.mouseScrollDelta.y*WheelZoomStep;
            // Only a press that began during play counts, so the menu click does not swing the axe.
            if(Input.GetMouseButtonDown(0))interactHeld=true;
            if(!Input.GetMouseButton(0))interactHeld=false;
            if(interactHeld)Interact=true;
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
                    if(!ended)Look=touch.deltaPosition*TouchLookSensitivity;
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
            Move=StickValue;
            Sprint=StickValue.magnitude>StickSprintThreshold;
        }
#endif
    }
}
