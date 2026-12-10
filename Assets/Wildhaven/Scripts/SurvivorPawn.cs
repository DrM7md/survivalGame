using UnityEngine;

namespace Wildhaven
{
    public sealed class SurvivorPawn : MonoBehaviour
    {
        CharacterController controller;
        Transform model,axe;
        Transform[] legs;
        float gravity,walk,swing;
        public void Initialize(ForestWorld world,SaveData data)
        {
            transform.position=new Vector3(data.x,.3f,data.z);transform.rotation=Quaternion.Euler(0,data.yaw,0);
            controller=gameObject.AddComponent<CharacterController>();controller.height=1.95f;controller.radius=.32f;controller.center=new Vector3(0,1,0);controller.stepOffset=.3f;controller.skinWidth=.04f;
            model=world.CreateSurvivor(transform,out legs,out axe);
        }
        public bool Step(Vector2 input,float orbit,bool sprint,bool allowed,float dt)
        {
            bool running=allowed&&sprint&&input.sqrMagnitude>.05f;
            Vector3 movement=Quaternion.Euler(0,orbit,0)*new Vector3(input.x,0,input.y);
            if(!allowed)movement=Vector3.zero;
            float speed=running?5.8f:3.7f;
            Vector3 next=transform.position+movement*speed*dt;
            if(Mathf.Abs(next.x)>64)movement.x=0;if(Mathf.Abs(next.z)>64)movement.z=0;
            if(controller.isGrounded&&gravity<0)gravity=-2;
            gravity=Mathf.Max(-20,gravity-18*dt);
            controller.Move((movement*speed+Vector3.up*gravity)*dt);
            if(movement.sqrMagnitude>.01f)
            {
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(movement),dt*12);
                walk+=dt*(running?13:9);
                legs[0].localRotation=Quaternion.Euler(Mathf.Sin(walk)*25,0,0);legs[1].localRotation=Quaternion.Euler(-Mathf.Sin(walk)*25,0,0);
                model.localPosition=Vector3.up*(Mathf.Abs(Mathf.Sin(walk))*.035f);
            }
            else {legs[0].localRotation=legs[1].localRotation=Quaternion.identity;model.localPosition=Vector3.zero;}
            swing=Mathf.Max(0,swing-dt*4);axe.localRotation=Quaternion.Euler(-Mathf.Sin(swing*Mathf.PI)*65,0,0);
            return running;
        }
        public void Swing(){swing=1;}
        public void Teleport(Vector3 position){controller.enabled=false;transform.position=position;controller.enabled=true;gravity=0;}
    }
}
