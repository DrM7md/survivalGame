using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The stone axe and the stone pick held in the right hand, the same models the bag shows
    /// (see <see cref="ItemModels"/>). Each is built along its own up axis (handle below, head on
    /// top, cutting edge forwards) and
    /// turned once to fit the hand. The fit comes from the hand's own bones, so it does not
    /// depend on the pose the body stands in: a gripped handle runs across the knuckles from
    /// the little finger towards the index finger, and the edge faces the way the fingers point.
    /// </summary>
    public sealed class HandTools
    {
        // Where the grip sits from the hand bone: along the hand towards the fingers and down
        // towards the palm, in metres.
        const float GripAlongHand=.075f,GripBelowHand=.035f;

        readonly Transform hand,holder;
        readonly GameObject axe,pick;
        readonly ItemModels models;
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
            models=new ItemModels(shapes);
            axe=Tool("Stone axe");
            models.Axe(axe.transform);
            pick=Tool("Stone pick");
            models.Pick(pick.transform);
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

        public void Dispose()
        {
            models.Dispose();
        }
    }
}
