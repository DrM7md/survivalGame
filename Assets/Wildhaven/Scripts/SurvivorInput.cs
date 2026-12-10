using UnityEngine;

namespace Wildhaven
{
    public sealed class SurvivorInput
    {
        public Vector2 Move { get; private set; }
        public float Orbit { get; private set; }
        public bool Sprint { get; private set; }
        public bool Interact { get; private set; }
        public bool Eat { get; private set; }
        public bool Pause { get; private set; }
        public int Selection { get; private set; } = -1;
        public Vector2 StickOrigin { get; private set; }
        public Vector2 StickValue { get; private set; }
        public bool StickActive => stickFinger >= 0;
        int stickFinger=-1,lookFinger=-1;
        bool mouseDrag;
        float previousMouseX;
        public void Clear()
        {
            Move=Vector2.zero;Orbit=0;Sprint=Interact=Eat=Pause=false;Selection=-1;
            stickFinger=lookFinger=-1;StickValue=Vector2.zero;mouseDrag=false;
        }
        public void Read(bool gameplay)
        {
            Move=Vector2.zero;Orbit=0;Sprint=Interact=Eat=Pause=false;Selection=-1;
#if ENABLE_LEGACY_INPUT_MANAGER
            Pause=Input.GetKeyDown(KeyCode.Escape);
            if(!gameplay){stickFinger=lookFinger=-1;StickValue=Vector2.zero;mouseDrag=false;return;}
            float x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            float y=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            Move=Vector2.ClampMagnitude(new Vector2(x,y),1);Sprint=Input.GetKey(KeyCode.LeftShift);
            Interact=Input.GetKeyDown(KeyCode.E);Eat=Input.GetKeyDown(KeyCode.F);
            for(int i=0;i<5;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Selection=i;
            if(Input.GetKeyDown(KeyCode.B))Selection=5;
            if(!Application.isMobilePlatform)
            {
                if(Input.GetMouseButtonDown(1)){mouseDrag=true;previousMouseX=Input.mousePosition.x;}
                if(Input.GetMouseButtonUp(1))mouseDrag=false;
                if(mouseDrag){Orbit=(Input.mousePosition.x-previousMouseX)*.22f;previousMouseX=Input.mousePosition.x;}
            }
            bool stickSeen=false,lookSeen=false;
            for(int i=0;i<Input.touchCount;i++)
            {
                Touch t=Input.GetTouch(i);bool end=t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled;
                if(t.phase==TouchPhase.Began)
                {
                    if(t.position.x<Screen.width*.38f&&t.position.y<Screen.height*.52f&&stickFinger<0){stickFinger=t.fingerId;StickOrigin=t.position;}
                    else if(t.position.x>Screen.width*.35f&&t.position.y>Screen.height*.32f&&t.position.y<Screen.height*.78f&&lookFinger<0)lookFinger=t.fingerId;
                }
                if(t.fingerId==stickFinger)
                {
                    stickSeen=!end;
                    if(end){stickFinger=-1;StickValue=Vector2.zero;}else{StickValue=Vector2.ClampMagnitude((t.position-StickOrigin)/(Screen.height*.12f),1);Move=StickValue;Sprint=StickValue.magnitude>.95f;}
                }
                if(t.fingerId==lookFinger){lookSeen=!end;if(end)lookFinger=-1;else Orbit=t.deltaPosition.x*.15f;}
            }
            if(!stickSeen){stickFinger=-1;StickValue=Vector2.zero;}if(!lookSeen)lookFinger=-1;
#endif
        }
    }
}
