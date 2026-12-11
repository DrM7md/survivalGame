using System;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Moves the survivor through the world (walking, sprinting, jumping, facing) and keeps his
    /// body's animation in step with it: the gait follows the speed actually moved, he leans
    /// into turns and forwards as he speeds up, and footsteps and landings are reported.
    /// </summary>
    public sealed class SurvivorPawn : MonoBehaviour
    {
        const float Gravity=18,MaxFallSpeed=20,GroundedPull=2,JumpSpeed=6.4f;
        const float SpawnClearance=.15f,SlopeLimitDegrees=50;
        // Turning: how fast the body turns to face the way it moves or a target (per second),
        // and how fast the way it moves turns, on the ground and in the air (radians per second).
        const float TurnRate=12,FaceRate=16,SteerRate=14,AirSteerRate=3;
        // Moving against the way he is going this much (a dot product) brakes before turning.
        const float ReverseDot=-.3f;
        // Off the ground this long before it counts as airborne (steps and slopes do not).
        const float AirborneAfter=.14f;
        // A landing this fast (m/s down) plays the crouch, and is felt as a thud.
        const float HardLanding=7;
        // Leaning: degrees per (degree per second of turning × m/s), the most, and how fast it settles.
        const float LeanPerTurn=.0045f,MaxLean=11,TiltPerAcceleration=.35f,MaxTilt=5,LeanRate=7;
        // How far the body bends to reach a low target, per metre below waist height, and the most.
        const float BendPerMetre=30,MaxBend=32,WaistHeight=1.05f;

        CharacterController controller;
        SurvivorModel model;
        Vector3 heading=Vector3.forward;
        float speed,verticalSpeed,airTime,fallSpeed,lean,tilt,lastYaw,lastSpeed;
        bool airborne;
        // A target to face and bend towards while a swing is under way.
        Vector3 faceTarget;
        float faceUntil,bendDepth,bendStarted,bendSeconds;

        /// <summary>Ground speed actually moved this frame, m/s.</summary>
        public float Speed {get;private set;}
        /// <summary>How much of a sprint the survivor is in, 0 to 1.</summary>
        public float SprintShare=>Mathf.InverseLerp(Locomotion.WalkSpeed,Locomotion.RunSpeed,Speed);
        /// <summary>Where the walking cycle is, 0..1.</summary>
        public float StridePhase=>model.Animation.Phase;
        /// <summary>A foot came down at this point; the number is how hard, 0 to 1.</summary>
        public event Action<Vector3,float> Stepped;
        /// <summary>Came down from a jump or a fall at this point, this fast (m/s).</summary>
        public event Action<Vector3,float> Landed;

        public void Initialize(ShapeFactory shapes,SaveData data)
        {
            // A saved spot that is no longer standable (the island changed) falls back to the beach.
            float x=data.x,z=data.z;
            if(!IslandShape.CanStand(x,z)){x=IslandShape.SpawnX;z=IslandShape.SpawnZ;}
            transform.position=new Vector3(x,IslandShape.Height(x,z)+SpawnClearance,z);
            transform.rotation=Quaternion.Euler(0,data.yaw,0);
            heading=transform.forward;
            lastYaw=data.yaw;
            controller=gameObject.AddComponent<CharacterController>();
            controller.height=1.9f;
            controller.radius=.32f;
            controller.center=new Vector3(0,.97f,0);
            controller.stepOffset=.3f;
            controller.skinWidth=.04f;
            // Every step counts, however small: at a high frame rate a frame's move can be under
            // the default minimum, and the measured speed would then never let him get going.
            controller.minMoveDistance=0;
            controller.slopeLimit=SlopeLimitDegrees;
            model=new SurvivorModel(shapes,transform,Application.isMobilePlatform);
            model.Animation.Footfall+=foot=>Stepped?.Invoke((foot==1?model.LeftFoot:model.RightFoot).position,Mathf.Clamp01(Speed/Locomotion.RunSpeed));
        }

        /// <summary>Advances one frame. Input is relative to the camera yaw. Returns true while sprinting.</summary>
        /// <param name="pace">Share of the normal pace allowed (lower while swinging).</param>
        public bool Step(Vector2 input,float cameraYaw,bool sprint,bool jump,float pace,float deltaTime)
        {
            Vector3 wish=Quaternion.Euler(0,cameraYaw,0)*new Vector3(input.x,0,input.y);
            float push=Mathf.Clamp01(wish.magnitude);
            bool moving=push>.1f;
            bool running=sprint&&moving&&pace>=1;
            bool grounded=controller.isGrounded;
            float wanted=moving?push*(running?Locomotion.RunSpeed:Locomotion.WalkSpeed)*pace:0;

            // Steer the way of travel towards the wish; turning right round brakes first.
            if(moving)
            {
                Vector3 direction=wish/wish.magnitude;
                if(speed>.5f&&Vector3.Dot(heading,direction)<ReverseDot)wanted=0;
                else heading=Vector3.RotateTowards(heading,direction,(grounded?SteerRate:AirSteerRate)*deltaTime,0);
            }
            speed=Locomotion.NextSpeed(speed,wanted,deltaTime,grounded);
            Vector3 velocity=heading*speed;
            velocity=StayOutOfDeepWater(velocity,deltaTime);

            if(grounded&&verticalSpeed<0)verticalSpeed=-GroundedPull;
            if(grounded&&jump)
            {
                verticalSpeed=JumpSpeed;
                model.Animation.Jump();
                airTime=AirborneAfter;
            }
            verticalSpeed=Mathf.Max(-MaxFallSpeed,verticalSpeed-Gravity*deltaTime);
            Vector3 before=transform.position;
            controller.Move((velocity+Vector3.up*verticalSpeed)*deltaTime);
            Vector3 moved=transform.position-before;
            moved.y=0;
            Speed=deltaTime>0?moved.magnitude/deltaTime:Speed;
            // Walking into something stops the push, so speed does not build up against a wall.
            speed=Mathf.Min(speed,Speed+.5f);

            TrackGround(deltaTime);
            Turn(moving,deltaTime);
            Lean(deltaTime);
            model.Animation.Advance(Speed,airborne,deltaTime);
            return running;
        }

        /// <summary>Starts a swing, turning to face (and bending to reach) the target if there is one.</summary>
        public void Swing(StrikeStyle style,Vector3? target)
        {
            var profile=Strikes.Profile(style);
            model.Animation.Swing(style);
            bendDepth=0;
            if(target.HasValue)
            {
                faceTarget=target.Value;
                faceUntil=Time.time+profile.Impact;
                float below=WaistHeight-(target.Value.y-transform.position.y);
                bendDepth=Mathf.Clamp(below*BendPerMetre,0,MaxBend);
            }
            bendStarted=Time.time;
            bendSeconds=profile.Length;
        }

        /// <summary>A gesture of using, building or crafting. Moving off cancels it.</summary>
        public void Gesture(SurvivorMotion motion,float speed){model.Animation.Gesture(motion,speed);}

        public void Hold(HeldTool tool){model.Tools.Show(tool);}

        public void Teleport(Vector3 position)
        {
            // A CharacterController overrides direct position changes unless it is disabled.
            controller.enabled=false;
            transform.position=position;
            controller.enabled=true;
            speed=0;
            verticalSpeed=0;
        }

        void LateUpdate()
        {
            if(model==null)return;
            // The bend swells and fades over the swing, deepest at the blow.
            float progress=bendSeconds>0?(Time.time-bendStarted)/bendSeconds:1;
            model.Bend(progress<1?bendDepth*Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI):0);
            model.ApplyBend();
            model.Tools.Follow();
        }

        void OnDestroy(){model?.Dispose();}

        // Airborne only after a moment off the ground, so steps and bumps do not count; a landing
        // is reported once, with how fast he was falling.
        void TrackGround(float deltaTime)
        {
            if(controller.isGrounded)
            {
                if(airborne)
                {
                    airborne=false;
                    Landed?.Invoke(transform.position,fallSpeed);
                    if(fallSpeed>=HardLanding)model.Animation.Land(Speed);
                }
                airTime=0;
                fallSpeed=0;
                return;
            }
            airTime+=deltaTime;
            fallSpeed=Mathf.Max(fallSpeed,-verticalSpeed);
            if(airTime>=AirborneAfter)airborne=true;
        }

        void Turn(bool moving,float deltaTime)
        {
            Vector3 facing=heading;
            float rate=TurnRate;
            if(Time.time<faceUntil)
            {
                facing=faceTarget-transform.position;
                facing.y=0;
                rate=FaceRate;
            }
            else if(!moving||Speed<.1f)return;
            if(facing.sqrMagnitude>.0001f)
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(facing),1-Mathf.Exp(-rate*deltaTime));
        }

        void Lean(float deltaTime)
        {
            if(deltaTime<=0)return;
            float yaw=transform.eulerAngles.y;
            float turning=Mathf.DeltaAngle(lastYaw,yaw)/deltaTime;
            float speeding=(Speed-lastSpeed)/deltaTime;
            lastYaw=yaw;
            lastSpeed=Speed;
            float ease=1-Mathf.Exp(-LeanRate*deltaTime);
            lean=Mathf.Lerp(lean,airborne?0:Mathf.Clamp(turning*Speed*LeanPerTurn,-MaxLean,MaxLean),ease);
            tilt=Mathf.Lerp(tilt,airborne?0:Mathf.Clamp(speeding*TiltPerAcceleration,-MaxTilt,MaxTilt),ease);
            model.Lean(lean,tilt);
        }

        // The sea is the edge of the world: wading is fine, going deeper is refused. Movement
        // along the shore is kept, so the survivor slides along the waterline instead of sticking.
        Vector3 StayOutOfDeepWater(Vector3 velocity,float deltaTime)
        {
            Vector3 here=transform.position,next=here+velocity*deltaTime;
            if(IslandShape.CanStand(next.x,next.z))return velocity;
            if(IslandShape.CanStand(next.x,here.z))velocity.z=0;
            else if(IslandShape.CanStand(here.x,next.z))velocity.x=0;
            else velocity=Vector3.zero;
            return velocity;
        }
    }
}
