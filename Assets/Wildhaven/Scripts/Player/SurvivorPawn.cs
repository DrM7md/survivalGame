using UnityEngine;

namespace Wildhaven
{
    /// <summary>Moves the survivor through the world: walking, running, jumping and facing.</summary>
    public sealed class SurvivorPawn : MonoBehaviour
    {
        const float WalkSpeed=4,RunSpeed=6.2f;
        // How fast the velocity may change (m/s²): starting, stopping and while airborne.
        const float StartGrip=30,StopGrip=38,AirGrip=9;
        const float Gravity=18,MaxFallSpeed=20,GroundedPull=2,JumpSpeed=6.4f;
        const float SpawnClearance=.15f,SlopeLimitDegrees=50;
        const float TurnRate=12,WalkCadence=9,RunCadence=13,SwingRate=4;

        CharacterController controller;
        SurvivorModel model;
        Vector3 velocity;
        float verticalSpeed,walkPhase,swing;

        public void Initialize(ShapeFactory shapes,SaveData data)
        {
            // A saved spot that is no longer standable (the island changed) falls back to the beach.
            float x=data.x,z=data.z;
            if(!IslandShape.CanStand(x,z)){x=IslandShape.SpawnX;z=IslandShape.SpawnZ;}
            transform.position=new Vector3(x,IslandShape.Height(x,z)+SpawnClearance,z);
            transform.rotation=Quaternion.Euler(0,data.yaw,0);
            controller=gameObject.AddComponent<CharacterController>();
            controller.height=1.95f;
            controller.radius=.32f;
            controller.center=new Vector3(0,1,0);
            controller.stepOffset=.3f;
            controller.skinWidth=.04f;
            controller.slopeLimit=SlopeLimitDegrees;
            model=new SurvivorModel(shapes,transform);
        }

        /// <summary>Advances one frame. Input is relative to the camera yaw. Returns true while running.</summary>
        public bool Step(Vector2 input,float cameraYaw,bool sprint,bool jump,float deltaTime)
        {
            bool running=sprint&&input.sqrMagnitude>.05f;
            Vector3 direction=Quaternion.Euler(0,cameraYaw,0)*new Vector3(input.x,0,input.y);
            bool moving=direction.sqrMagnitude>.01f;
            bool grounded=controller.isGrounded;

            // Ease toward the wanted speed; less grip in the air, quicker stop than start.
            float grip=!grounded?AirGrip:moving?StartGrip:StopGrip;
            velocity=Vector3.MoveTowards(velocity,direction*(running?RunSpeed:WalkSpeed),grip*deltaTime);
            StayOutOfDeepWater(deltaTime);

            if(grounded&&verticalSpeed<0)verticalSpeed=-GroundedPull;
            if(grounded&&jump)verticalSpeed=JumpSpeed;
            verticalSpeed=Mathf.Max(-MaxFallSpeed,verticalSpeed-Gravity*deltaTime);
            controller.Move((velocity+Vector3.up*verticalSpeed)*deltaTime);

            if(moving)
            {
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),deltaTime*TurnRate);
                walkPhase+=deltaTime*(running?RunCadence:WalkCadence);
                model.Walk(walkPhase);
            }
            else model.Stand();

            swing=Mathf.Max(0,swing-deltaTime*SwingRate);
            model.Swing(swing);
            return running;
        }

        // The sea is the edge of the world: wading is fine, going deeper is refused. Movement
        // along the shore is kept, so the survivor slides along the waterline instead of sticking.
        void StayOutOfDeepWater(float deltaTime)
        {
            Vector3 here=transform.position,next=here+velocity*deltaTime;
            if(IslandShape.CanStand(next.x,next.z))return;
            if(IslandShape.CanStand(next.x,here.z))velocity.z=0;
            else if(IslandShape.CanStand(here.x,next.z))velocity.x=0;
            else velocity=Vector3.zero;
        }

        /// <summary>Starts a blow with the working arm.</summary>
        public void Swing(){swing=1;}

        /// <summary>Shows or hides the stone tool in the survivor's hand.</summary>
        public void ShowTool(bool held){model.ShowTool(held);}

        /// <summary>Turns at once to look at a point on the ground plane.</summary>
        public void Face(Vector3 point)
        {
            Vector3 direction=point-transform.position;
            direction.y=0;
            if(direction.sqrMagnitude>.0001f)transform.rotation=Quaternion.LookRotation(direction);
        }

        public void Teleport(Vector3 position)
        {
            // A CharacterController overrides direct position changes unless it is disabled.
            controller.enabled=false;
            transform.position=position;
            controller.enabled=true;
            velocity=Vector3.zero;
            verticalSpeed=0;
        }
    }
}
