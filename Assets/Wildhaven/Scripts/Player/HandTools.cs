using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The stone axe and the stone pick, made from simple shapes and held in the right hand.
    /// Each is built along its own up axis (handle below, head on top, cutting edge forwards) and
    /// turned once to fit the hand. The fit comes from the hand's own bones, so it does not
    /// depend on the pose the body stands in: a gripped handle runs across the knuckles from
    /// the little finger towards the index finger, and the edge faces the way the fingers point.
    /// </summary>
    public sealed class HandTools
    {
        const string Handle="#7E5B3A",Stone="#8A877D",DarkStone="#6E6B63",Lashing="#B79F72";
        // Where the grip sits from the hand bone: along the hand towards the fingers and down
        // towards the palm, in metres.
        const float GripAlongHand=.075f,GripBelowHand=.035f;

        readonly Transform hand,holder;
        readonly GameObject axe,pick;
        // A straight eight-sided rod for handles and lashing. Unity's own cylinder is not used:
        // its second UV set would read as wind sway in the world shader.
        readonly Mesh rod=LowPolyMeshes.Prism(8,1,true);
        // The grip relative to the hand bone, turning only: the bone may carry the model's scale
        // (and animated bones a little stretch), so the tools follow it instead of hanging under it.
        readonly Quaternion grip;
        readonly Vector3 gripOffset;

        /// <param name="parent">What the tools are kept under, at the scale of the world.</param>
        public HandTools(ShapeFactory shapes,Animator body,Transform parent)
        {
            hand=body.GetBoneTransform(HumanBodyBones.RightHand);
            Quaternion toHand=Quaternion.Inverse(hand.rotation);
            Vector3 fingers=(toHand*(body.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position-hand.position)).normalized;
            Vector3 knuckles=toHand*(body.GetBoneTransform(HumanBodyBones.RightIndexProximal).position
                -body.GetBoneTransform(HumanBodyBones.RightLittleProximal).position);
            Vector3 handle=Vector3.ProjectOnPlane(knuckles,fingers).normalized;
            // For a right hand, fingers × thumb side points out of the palm.
            Vector3 palm=Vector3.Cross(fingers,handle);
            grip=Quaternion.LookRotation(fingers,handle);
            gripOffset=fingers*GripAlongHand+palm*GripBelowHand;

            holder=new GameObject("Hand tools").transform;
            holder.SetParent(parent,false);
            holder.localScale=Vector3.one/parent.lossyScale.x;
            axe=Tool("Stone axe");
            Rod(shapes,axe.transform,new Vector3(0,.2f,0),new Vector3(.034f,.6f,.034f),Handle);
            shapes.Detail(shapes.Gem,axe.transform,new Vector3(0,.44f,.05f),new Vector3(.025f,.05f,.085f),Stone);
            Rod(shapes,axe.transform,new Vector3(0,.44f,0),new Vector3(.046f,.07f,.046f),Lashing);

            pick=Tool("Stone pick");
            Rod(shapes,pick.transform,new Vector3(0,.21f,0),new Vector3(.034f,.62f,.034f),Handle);
            shapes.Detail(shapes.Gem,pick.transform,new Vector3(0,.47f,0),new Vector3(.024f,.03f,.17f),DarkStone);
            Rod(shapes,pick.transform,new Vector3(0,.47f,0),new Vector3(.046f,.08f,.046f),Lashing);
            Show(HeldTool.None);
            Follow();
        }

        /// <summary>Moves the tools to the hand; call once the frame's pose is final.</summary>
        public void Follow()
        {
            holder.SetPositionAndRotation(hand.position+hand.rotation*gripOffset,hand.rotation*grip);
        }

        public void Show(HeldTool tool)
        {
            if(axe.activeSelf!=(tool==HeldTool.Axe))axe.SetActive(tool==HeldTool.Axe);
            if(pick.activeSelf!=(tool==HeldTool.Pick))pick.SetActive(tool==HeldTool.Pick);
        }

        GameObject Tool(string name)
        {
            var tool=new GameObject(name);
            tool.transform.SetParent(holder,false);
            return tool;
        }

        void Rod(ShapeFactory shapes,Transform parent,Vector3 position,Vector3 scale,string color)
        {
            shapes.Detail(rod,parent,position,scale,color);
        }

        public void Dispose()
        {
            Object.Destroy(rod);
        }
    }
}
