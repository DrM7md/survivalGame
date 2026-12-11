using System;

namespace Wildhaven
{
    /// <summary>
    /// How the survivor's ground speed changes: a quick push off that eases as he nears full
    /// pace, a firmer stop the faster he was going, and little control in the air. Pure maths,
    /// so the feel can be tuned and tested here.
    /// </summary>
    public static class Locomotion
    {
        /// <summary>Normal pace and sprinting pace on the ground, in m/s.</summary>
        public const float WalkSpeed=4,RunSpeed=6.2f;
        /// <summary>Share of normal pace kept while swinging a tool or a fist.</summary>
        public const float SwingPace=.5f;
        // Speeding up (m/s²): strongest from a standstill, easing off near the wanted pace.
        const float PushOff=26,PushNearTop=9;
        // Slowing down (m/s²): a gentle stop from a walk, a firmer one from a sprint.
        const float StopFromWalk=22,StopFromSprint=34;
        // In the air speed changes slowly either way.
        const float AirControl=7;

        /// <summary>The ground speed after one step of <paramref name="deltaTime"/> seconds.</summary>
        public static float NextSpeed(float speed,float wanted,float deltaTime,bool grounded)
        {
            speed=Math.Max(0,speed);
            wanted=Math.Max(0,wanted);
            float rate;
            if(!grounded)rate=AirControl;
            else if(wanted>speed)
            {
                // How close to the wanted pace he already is, 0 at a standstill to 1 at it.
                float near=speed/wanted;
                rate=PushOff+(PushNearTop-PushOff)*near*near;
            }
            else rate=StopFromWalk+(StopFromSprint-StopFromWalk)*Math.Clamp(speed/RunSpeed,0,1);
            float change=rate*deltaTime;
            return wanted>speed?Math.Min(wanted,speed+change):Math.Max(wanted,speed-change);
        }
    }
}
