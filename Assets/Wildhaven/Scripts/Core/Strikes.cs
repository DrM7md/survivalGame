using System;

namespace Wildhaven
{
    /// <summary>The ways the survivor can strike: each has its own animation and timing.</summary>
    public enum StrikeStyle { Chop, Hew, Cross, Jab, Pluck }

    /// <summary>What the survivor holds in his working hand.</summary>
    public enum HeldTool { None, Axe, Pick }

    /// <summary>The timing of one kind of swing, in seconds from its start at its playing speed.</summary>
    public readonly struct SwingProfile
    {
        /// <summary>How much faster than recorded the animation plays.</summary>
        public readonly float Speed;
        /// <summary>When the blow lands.</summary>
        public readonly float Impact;
        /// <summary>From when the next swing may begin: the arm is on its way back.</summary>
        public readonly float Recover;
        /// <summary>When the animation is over.</summary>
        public readonly float Length;

        /// <param name="clipSeconds">Length of the recorded animation.</param>
        /// <param name="impactAt">When in the recording the blow lands.</param>
        /// <param name="recoverAt">When in the recording the next swing may begin.</param>
        public SwingProfile(float clipSeconds,float impactAt,float recoverAt,float speed)
        {
            Speed=speed;
            Impact=impactAt/speed;
            Recover=recoverAt/speed;
            Length=clipSeconds/speed;
        }
    }

    /// <summary>
    /// Which swing fits what is struck, how each one is timed and which tool is in the hand.
    /// The times are read off the animations (30 frames a second): the axe and the pick share
    /// one two-handed slash, the pick's blow landing a little later, lower down.
    /// </summary>
    public static class Strikes
    {
        static readonly SwingProfile Chop=new SwingProfile(1.533f,.42f,1f,1.6f);
        static readonly SwingProfile Hew=new SwingProfile(1.533f,.47f,1f,1.45f);
        static readonly SwingProfile Cross=new SwingProfile(1f,.3f,.7f,1.35f);
        static readonly SwingProfile Jab=new SwingProfile(.867f,.2f,.5f,1.35f);
        static readonly SwingProfile Pluck=new SwingProfile(.833f,.33f,.7f,1.25f);

        public static SwingProfile Profile(StrikeStyle style)
        {
            switch(style)
            {
                case StrikeStyle.Chop: return Chop;
                case StrikeStyle.Hew: return Hew;
                case StrikeStyle.Cross: return Cross;
                case StrikeStyle.Jab: return Jab;
                default: return Pluck;
            }
        }

        /// <summary>
        /// The swing for a target (null for a swing at nothing). Trees are chopped with the axe and
        /// rocks broken with the pick when there is one; bushes are picked by hand; anything else
        /// is punched, a jab and a cross in turn. A swing at nothing uses the tool in hand.
        /// </summary>
        /// <param name="sequence">Counts the swings, so punches alternate.</param>
        public static StrikeStyle Choose(NodeKind? target,bool hasAxe,bool hasPick,HeldTool inHand,int sequence)
        {
            if(target==null)
            {
                if(inHand==HeldTool.Axe&&hasAxe)return StrikeStyle.Chop;
                if(inHand==HeldTool.Pick&&hasPick)return StrikeStyle.Hew;
                return Punch(sequence);
            }
            var definition=ResourceCatalog.Get(target.Value);
            if(definition.Tool==Item.StoneAxe&&hasAxe)return StrikeStyle.Chop;
            if(definition.Tool==Item.StonePick&&hasPick)return StrikeStyle.Hew;
            if(definition.Tool==null)return StrikeStyle.Pluck;
            return Punch(sequence);
        }

        /// <summary>
        /// The tool in hand for a swing, or between swings (style null): the one last used if it is
        /// still in the bag, else the axe, else the pick. Hands are empty while punching or picking.
        /// </summary>
        public static HeldTool Holding(StrikeStyle? style,HeldTool last,bool hasAxe,bool hasPick)
        {
            switch(style)
            {
                case StrikeStyle.Chop: return HeldTool.Axe;
                case StrikeStyle.Hew: return HeldTool.Pick;
                case null: break;
                default: return HeldTool.None;
            }
            if(last==HeldTool.Axe&&hasAxe)return HeldTool.Axe;
            if(last==HeldTool.Pick&&hasPick)return HeldTool.Pick;
            return hasAxe?HeldTool.Axe:hasPick?HeldTool.Pick:HeldTool.None;
        }

        static StrikeStyle Punch(int sequence){return sequence%2==0?StrikeStyle.Jab:StrikeStyle.Cross;}
    }

    /// <summary>
    /// Paces the swings. A swing cannot be cut short by the next one before its arm comes back,
    /// and its blow lands once, at its moment of impact. Asking for a swing while one is under
    /// way queues the next, which starts as soon as the current one allows.
    /// </summary>
    public sealed class SwingCycle
    {
        SwingProfile profile;
        float started=float.NegativeInfinity;
        bool landed=true,queued;

        /// <summary>The swing under way, or the last one.</summary>
        public StrikeStyle Style {get;private set;}

        /// <summary>A swing has begun and not yet finished.</summary>
        public bool Swinging(float now){return now<started+profile.Length;}

        /// <summary>How far through the current swing, 0 to 1 (1 when none is under way).</summary>
        public float Progress(float now){return profile.Length<=0?1:Math.Clamp((now-started)/profile.Length,0,1);}

        /// <summary>
        /// Asks for a swing. True: begin one now (call <see cref="Begin"/>). False: the swing under
        /// way is not done with yet, so the request waits for <see cref="QueuedReady"/>.
        /// </summary>
        public bool Ask(float now)
        {
            if(now>=started+profile.Recover)
            {
                queued=false;
                return true;
            }
            queued=true;
            return false;
        }

        public void Begin(StrikeStyle style,float now)
        {
            Style=style;
            profile=Strikes.Profile(style);
            started=now;
            landed=false;
            queued=false;
        }

        /// <summary>True once per swing, when its blow lands.</summary>
        public bool Lands(float now)
        {
            if(landed||now<started+profile.Impact)return false;
            landed=true;
            return true;
        }

        /// <summary>A queued swing may begin now.</summary>
        public bool QueuedReady(float now){return queued&&now>=started+profile.Recover;}

        /// <summary>Forgets a queued swing and a blow that has not landed yet.</summary>
        public void Cancel()
        {
            queued=false;
            landed=true;
        }
    }
}
