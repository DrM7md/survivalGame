using System;

namespace Wildhaven
{
    /// <summary>
    /// The moon's phases as pure maths. The moon falls a little further behind the sun every
    /// day, which is what makes it wax and wane; the sky and the night light both read this.
    /// </summary>
    public static class MoonCycle
    {
        /// <summary>Game days from one new moon to the next.</summary>
        public const float Days=8;
        // Where in the cycle a new journey begins: just short of full, so the first night is moonlit.
        const float PhaseAtStart=.4f;

        /// <summary>Where the moon is in its cycle at a game time: 0 is new, 0.5 is full, 1 is new again.</summary>
        public static float Phase(float minutes)
        {
            float phase=PhaseAtStart+minutes/(Days*Balance.MinutesPerDay);
            return phase-MathF.Floor(phase);
        }

        /// <summary>The share of the moon's face that is lit at a phase, 0 to 1.</summary>
        public static float LitShare(float phase){return (1-MathF.Cos(phase*2*MathF.PI))/2;}
    }
}
