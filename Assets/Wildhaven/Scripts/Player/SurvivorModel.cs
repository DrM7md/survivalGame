using UnityEngine;

namespace Wildhaven
{
    /// <summary>The survivor's blocky body and its simple procedural animations.</summary>
    public sealed class SurvivorModel
    {
        const string Shirt="#D18645",Sleeve="#C98142",Skin="#DDB383",Hat="#E1A450",Pack="#955734",Strap="#DEBC89";
        const string Trousers="#3D4C40",Boot="#494234",Handle="#83603E",Blade="#8E8B80";
        const float LegSwingDegrees=25,StepBob=.035f,ArmSwingDegrees=65;
        static readonly Vector3 Shoulder=new Vector3(-.43f,1.33f,0);

        readonly ShapeFactory shapes;
        readonly Transform root,arm;
        readonly GameObject tool;
        readonly Transform[] legs=new Transform[2];

        public SurvivorModel(ShapeFactory shapes,Transform parent)
        {
            this.shapes=shapes;
            root=new GameObject("Survivor model").transform;
            root.SetParent(parent,false);
            Cube(root,new Vector3(0,1.04f,0),new Vector3(.62f,.8f,.4f),Shirt);
            shapes.Primitive(PrimitiveType.Cylinder,root,new Vector3(0,1.68f,0),new Vector3(.45f,.2f,.45f),Skin);
            shapes.Primitive(PrimitiveType.Cylinder,root,new Vector3(0,1.91f,0),new Vector3(.56f,.08f,.56f),Hat);
            Cube(root,new Vector3(0,1.87f,.22f),new Vector3(.5f,.055f,.35f),Hat);
            Cube(root,new Vector3(0,1.12f,-.33f),new Vector3(.54f,.65f,.3f),Pack);
            Cube(root,new Vector3(0,1.18f,-.49f),new Vector3(.42f,.08f,.04f),Strap);

            for(int i=0;i<legs.Length;i++)
            {
                float side=i==0?-1:1;
                var leg=new GameObject("Leg").transform;
                leg.SetParent(root,false);
                leg.localPosition=new Vector3(side*.19f,.62f,0);
                legs[i]=leg;
                Cube(leg,new Vector3(0,-.24f,0),new Vector3(.24f,.5f,.25f),Trousers);
                Cube(leg,new Vector3(0,-.53f,.08f),new Vector3(.26f,.17f,.39f),Boot);
            }
            Cube(root,new Vector3(.43f,1.03f,0),new Vector3(.2f,.65f,.23f),Sleeve);

            // The working arm turns at the shoulder, and the stone tool, once made, swings with it.
            arm=new GameObject("Working arm").transform;
            arm.SetParent(root,false);
            arm.localPosition=Shoulder;
            Cube(arm,new Vector3(0,-.3f,0),new Vector3(.2f,.65f,.23f),Sleeve);
            tool=new GameObject("Stone tool");
            tool.transform.SetParent(arm,false);
            tool.transform.localPosition=new Vector3(-.09f,-.47f,.23f);
            Cube(tool.transform,Vector3.zero,new Vector3(.07f,.72f,.07f),Handle);
            Cube(tool.transform,new Vector3(-.12f,.27f,0),new Vector3(.32f,.2f,.1f),Blade);
            tool.SetActive(false);
        }

        /// <summary>Shows or hides the stone tool in the survivor's hand.</summary>
        public void ShowTool(bool held)
        {
            if(tool.activeSelf!=held)tool.SetActive(held);
        }

        /// <summary>Poses the legs for a point in the walk cycle (radians).</summary>
        public void Walk(float phase)
        {
            float swing=Mathf.Sin(phase)*LegSwingDegrees;
            legs[0].localRotation=Quaternion.Euler(swing,0,0);
            legs[1].localRotation=Quaternion.Euler(-swing,0,0);
            root.localPosition=Vector3.up*(Mathf.Abs(Mathf.Sin(phase))*StepBob);
        }

        public void Stand()
        {
            legs[0].localRotation=legs[1].localRotation=Quaternion.identity;
            root.localPosition=Vector3.zero;
        }

        /// <summary>Poses the working arm; progress runs from 1 (swing started) down to 0 (at rest).</summary>
        public void Swing(float progress)
        {
            arm.localRotation=Quaternion.Euler(-Mathf.Sin(progress*Mathf.PI)*ArmSwingDegrees,0,0);
        }

        void Cube(Transform parent,Vector3 position,Vector3 scale,string color)
        {
            shapes.Primitive(PrimitiveType.Cube,parent,position,scale,color);
        }
    }
}
