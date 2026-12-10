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
        const float TurnRate=12,WalkCadence=9,RunCadence=13,AxeSwingRate=4;

        CharacterController controller;
        SurvivorModel model;
        Vector3 velocity;
        float verticalSpeed,walkPhase,swing;

        public void Initialize(ShapeFactory shapes,SaveData data)
        {
            transform.position=new Vector3(data.x,.3f,data.z);
            transform.rotation=Quaternion.Euler(0,data.yaw,0);
            controller=gameObject.AddComponent<CharacterController>();
            controller.height=1.95f;
            controller.radius=.32f;
            controller.center=new Vector3(0,1,0);
            controller.stepOffset=.3f;
            controller.skinWidth=.04f;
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
            StopAtWorldEdge(deltaTime);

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

            swing=Mathf.Max(0,swing-deltaTime*AxeSwingRate);
            model.SwingAxe(swing);
            return running;
        }

        void StopAtWorldEdge(float deltaTime)
        {
            Vector3 next=transform.position+velocity*deltaTime;
            if(Mathf.Abs(next.x)>Balance.WalkLimit)velocity.x=0;
            if(Mathf.Abs(next.z)>Balance.WalkLimit)velocity.z=0;
        }

        public void SwingAxe(){swing=1;}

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
