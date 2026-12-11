using UnityEngine;

namespace Wildhaven
{
    /// <summary>The animations the survivor uses, by what they are for.</summary>
    public enum SurvivorMotion
    {
        Idle, Walk, Jog, Sprint, JumpStart, JumpAir, JumpLand,
        Slash, PunchCross, PunchJab, PickUp, Interact, Kneel,
    }

    /// <summary>
    /// Everything the survivor is made of that comes from the imported character pack: the body,
    /// the hair pieces, their pictures and the animations. Written by the editor
    /// (<c>Wildhaven.Editor.SurvivorKitBuilder</c>) from the files in Assets/ThirdParty, never by
    /// hand, and read at start-up from Resources.
    /// </summary>
    public sealed class SurvivorKit : ScriptableObject
    {
        public const string ResourceName="SurvivorKit";

        [SerializeField] GameObject body;
        [SerializeField] GameObject[] hair;
        [SerializeField] Texture2D skin,skinNormal,skinRoughness,eyes,hairColour,hairNormal;
        [SerializeField] AnimationClip[] motions;

        /// <summary>The rigged body, with its eyes and eyebrows.</summary>
        public GameObject Body=>body;
        /// <summary>Hair and beard, skinned to the head bone.</summary>
        public GameObject[] Hair=>hair;
        public Texture2D Skin=>skin;
        public Texture2D SkinNormal=>skinNormal;
        public Texture2D SkinRoughness=>skinRoughness;
        public Texture2D Eyes=>eyes;
        public Texture2D HairColour=>hairColour;
        public Texture2D HairNormal=>hairNormal;

        public AnimationClip Motion(SurvivorMotion motion){return motions[(int)motion];}

        public static SurvivorKit Load()
        {
            var kit=Resources.Load<SurvivorKit>(ResourceName);
            if(kit==null)throw new System.InvalidOperationException(ResourceName+" is missing from Resources; run Wildhaven → 1. Configure project.");
            return kit;
        }

#if UNITY_EDITOR
        /// <summary>Fills the kit. Only the editor's kit builder calls this.</summary>
        public void Fill(GameObject body,GameObject[] hair,Texture2D skin,Texture2D skinNormal,Texture2D skinRoughness,Texture2D eyes,Texture2D hairColour,Texture2D hairNormal,AnimationClip[] motions)
        {
            this.body=body;
            this.hair=hair;
            this.skin=skin;
            this.skinNormal=skinNormal;
            this.skinRoughness=skinRoughness;
            this.eyes=eyes;
            this.hairColour=hairColour;
            this.hairNormal=hairNormal;
            this.motions=motions;
        }
#endif
    }
}
