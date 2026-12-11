using UnityEngine;

namespace Wildhaven
{
    /// <summary>Third-person over-the-shoulder camera: free look, wheel zoom, obstacle avoidance.</summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        const float MinPitch=-12,MaxPitch=68,StartPitch=16;
        const float MinDistance=2.4f,MaxDistance=11,StartDistance=5.5f,MinBlockedDistance=.6f;
        // The camera looks at a point at head height, shifted sideways for the over-the-shoulder view.
        const float PivotHeight=1.55f,ShoulderOffset=.45f,FullShoulderDistance=5;
        // Far enough to see the sea meet the sky; fog hides everything long before this.
        const float FarClip=2800;
        const float ProbeRadius=.28f,VerticalFollowRate=12,ZoomOutRate=6,ShakeDecayRate=14;
        // Sprinting widens the view a little and bobs it gently in step with the feet.
        const float FieldOfView=58,SprintWidening=7,WideningRate=4,BobHeight=.035f,BobSway=.02f;
        // A blow tips the view down by a degree or two, which springs back.
        const float KickReturnRate=16;

        Transform target;
        Camera view;
        Vector3 pivot;
        float pitch=StartPitch,wantedDistance=StartDistance,distance=StartDistance,shake;
        float sprint,stride,kick;

        public float Yaw {get;private set;}

        public void Initialize(Transform follow)
        {
            target=follow;
            Yaw=follow.eulerAngles.y;
            view=GetComponent<Camera>();
            view.fieldOfView=FieldOfView;
            view.nearClipPlane=.12f;
            view.farClipPlane=FarClip;
            view.clearFlags=CameraClearFlags.Skybox;
            pivot=Anchor;
            Place(1);
        }

        /// <summary>Turns by a look delta in degrees and zooms by a distance in metres.</summary>
        public void Look(Vector2 delta,float zoom)
        {
            Yaw=Mathf.Repeat(Yaw+delta.x,360);
            pitch=Mathf.Clamp(pitch-delta.y,MinPitch,MaxPitch);
            wantedDistance=Mathf.Clamp(wantedDistance-zoom,MinDistance,MaxDistance);
        }

        /// <summary>The ray through the crosshair at the centre of the screen.</summary>
        public Ray AimRay=>new Ray(transform.position,transform.forward);

        /// <summary>Jolts the view; strength is the starting offset in metres and fades quickly.</summary>
        public void Shake(float strength){shake=Mathf.Max(shake,strength);}

        /// <summary>Tips the view down by this many degrees; it springs back at once.</summary>
        public void Kick(float degrees){kick=Mathf.Max(kick,degrees);}

        /// <summary>How much of a sprint the survivor is in (0..1) and where his stride is (0..1).</summary>
        public void Stride(float sprinting,float phase)
        {
            sprint=sprinting;
            stride=phase;
        }

        Vector3 Anchor=>target.position+Vector3.up*PivotHeight;

        void LateUpdate()
        {
            if(target==null)return;
            float deltaTime=Time.unscaledDeltaTime;
            // Follow horizontally at once, soften vertical motion so jumps do not jolt the view.
            Vector3 anchor=Anchor;
            pivot=new Vector3(anchor.x,Mathf.Lerp(pivot.y,anchor.y,Ease(VerticalFollowRate,deltaTime)),anchor.z);
            Place(deltaTime);
        }

        void Place(float deltaTime)
        {
            Quaternion rotation=Quaternion.Euler(pitch,Yaw,0);
            // The shoulder offset shrinks as the camera zooms in so the character stays framed.
            float shoulder=ShoulderOffset*Mathf.InverseLerp(MinDistance,FullShoulderDistance,wantedDistance);
            Vector3 origin=pivot+rotation*Vector3.right*shoulder;
            Vector3 back=rotation*Vector3.back;

            float reach=wantedDistance;
            if(Physics.SphereCast(origin,ProbeRadius,back,out RaycastHit hit,wantedDistance,~0,QueryTriggerInteraction.Ignore))
                reach=Mathf.Max(MinBlockedDistance,hit.distance);
            // Pull in instantly when blocked, ease back out when the way is clear.
            distance=reach<distance?reach:Mathf.Lerp(distance,reach,Ease(ZoomOutRate,deltaTime));
            shake=Mathf.Lerp(shake,0,Ease(ShakeDecayRate,deltaTime));
            kick=Mathf.Lerp(kick,0,Ease(KickReturnRate,deltaTime));
            view.fieldOfView=Mathf.Lerp(view.fieldOfView,FieldOfView+SprintWidening*sprint,Ease(WideningRate,deltaTime));
            // Two steps to a stride: the view dips at each footfall and sways once from side to side.
            float angle=stride*2*Mathf.PI;
            Vector3 bob=(Vector3.up*(Mathf.Cos(angle*2)*BobHeight)+rotation*Vector3.right*(Mathf.Sin(angle)*BobSway))*sprint;
            transform.SetPositionAndRotation(origin+back*distance+bob+Random.insideUnitSphere*shake,rotation*Quaternion.Euler(kick,0,0));
        }

        // Frame-rate independent smoothing factor.
        static float Ease(float rate,float deltaTime){return 1-Mathf.Exp(-rate*deltaTime);}
    }
}
