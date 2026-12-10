using UnityEngine;

namespace Wildhaven
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        Transform target;
        public float Yaw {get;private set;}=20;
        public void Initialize(Transform follow)
        {
            target=follow;var cam=GetComponent<Camera>();cam.fieldOfView=43;cam.nearClipPlane=.2f;cam.farClipPlane=160;cam.clearFlags=CameraClearFlags.SolidColor;
            Snap();
        }
        public void Rotate(float delta){Yaw+=delta;}
        Vector3 Offset=>Quaternion.Euler(0,Yaw,0)*new Vector3(0,12.5f,18);
        void Snap(){transform.position=target.position+Offset;transform.LookAt(target.position+Vector3.up);}
        void LateUpdate()
        {
            if(target==null)return;
            transform.position=Vector3.Lerp(transform.position,target.position+Offset,1-Mathf.Exp(-5*Time.unscaledDeltaTime));
            transform.LookAt(target.position+Vector3.up);
        }
    }
}
