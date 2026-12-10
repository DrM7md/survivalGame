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

        Transform target;
        Vector3 pivot;
        float pitch=StartPitch,wantedDistance=StartDistance,distance=StartDistance,shake;

        public float Yaw {get;private set;}

        public void Initialize(Transform follow)
        {
            target=follow;
            Yaw=follow.eulerAngles.y;
            var view=GetComponent<Camera>();
            view.fieldOfView=58;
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
            transform.SetPositionAndRotation(origin+back*distance+Random.insideUnitSphere*shake,rotation);
        }

        // Frame-rate independent smoothing factor.
        static float Ease(float rate,float deltaTime){return 1-Mathf.Exp(-rate*deltaTime);}
    }
}
