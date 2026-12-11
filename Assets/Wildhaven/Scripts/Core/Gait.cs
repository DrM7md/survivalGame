using System;

namespace Wildhaven
{
    /// <summary>How much each locomotion cycle shows at a speed, and how fast the shared cycle turns.</summary>
    public struct GaitMix
    {
        public float Idle,Walk,Jog,Sprint;
        /// <summary>Full cycles (two steps) per second, so the feet keep pace with the ground.</summary>
        public float CycleRate;
        /// <summary>The share of the mix that is a moving cycle, 0 standing to 1 moving.</summary>
        public float Moving=>Walk+Jog+Sprint;
    }

    /// <summary>
    /// From ground speed to the walk, jog and sprint cycles. All three are recorded with the left
    /// foot planted at the start of the cycle and the right halfway, so they can share one phase
    /// and blend without the feet fighting. Each cycle is played just fast enough for its stride
    /// to cover the ground actually moved, which keeps the feet from sliding.
    /// </summary>
    public static class Gait
    {
        // Ground one full cycle of each clip covers at its own pace, in metres (measured from the
        // root-motion version of the animation library).
        public const float WalkStride=1.3f,JogStride=5f,SprintStride=5.5f;
        // Speeds (m/s) where the mix changes: standing still, walk only, walk to jog, jog to sprint.
        public const float StillBelow=.15f,WalkFrom=.6f,WalkUpTo=1.6f,JogFrom=2.8f,JogUpTo=5f,SprintFrom=5.9f;
        /// <summary>Where in the shared cycle (0..1) each foot comes down.</summary>
        public const float LeftFootfall=.03f,RightFootfall=.53f;

        public static GaitMix Mix(float speed)
        {
            speed=Math.Max(0,speed);
            float moving=Smooth(StillBelow,WalkFrom,speed);
            float toJog=Smooth(WalkUpTo,JogFrom,speed);
            float toSprint=Smooth(JogUpTo,SprintFrom,speed);
            var mix=new GaitMix
            {
                Idle=1-moving,
                Walk=moving*(1-toJog),
                Jog=moving*toJog*(1-toSprint),
                Sprint=moving*toJog*toSprint,
            };
            float stride=moving>0?(mix.Walk*WalkStride+mix.Jog*JogStride+mix.Sprint*SprintStride)/moving:WalkStride;
            mix.CycleRate=speed/stride;
            return mix;
        }

        /// <summary>
        /// Which foot came down as the cycle moved from <paramref name="before"/> to
        /// <paramref name="after"/> (both 0..1, wrapping): 1 the left, 2 the right, 0 neither.
        /// </summary>
        public static int Footfall(float before,float after)
        {
            if(after<before)after+=1;
            if(Crossed(before,after,LeftFootfall))return 1;
            if(Crossed(before,after,RightFootfall))return 2;
            return 0;
        }

        static bool Crossed(float before,float after,float mark)
        {
            return (before<mark&&after>=mark)||(before<mark+1&&after>=mark+1);
        }

        static float Smooth(float from,float to,float value)
        {
            float t=Math.Clamp((value-from)/(to-from),0,1);
            return t*t*(3-2*t);
        }
    }
}
