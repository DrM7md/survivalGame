using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// What the survivor's feet do to the world: a step sound for the ground underfoot and a
    /// puff of sand on the beach, at each footfall and, harder, at each landing.
    /// </summary>
    public sealed class Footfalls
    {
        /// <summary>The colour of the dust a foot kicks up on the beach.</summary>
        public const string SandColor="#D9C49A";
        const int StepPuffs=2,LandingPuffs=6;
        // A foot (its ankle bone) this far above the island's ground is on something built.
        const float OnPlanks=.3f,AnkleHeight=.08f;
        // How hard a landing has to be (m/s down) to sound and kick up sand.
        const float FeltLanding=3,HardLanding=10;

        readonly ForestAudio sound;
        readonly DustPuffs dust;

        public Footfalls(SurvivorPawn survivor,ForestAudio sound,DustPuffs dust)
        {
            this.sound=sound;
            this.dust=dust;
            survivor.Stepped+=(foot,loudness)=>Land(foot,loudness,StepPuffs);
            survivor.Landed+=(where,falling)=>
            {
                if(falling>=FeltLanding)Land(where,Mathf.Clamp01(falling/HardLanding),LandingPuffs);
            };
        }

        void Land(Vector3 point,float loudness,int puffs)
        {
            FootSurface surface=SurfaceAt(point);
            sound.Step(surface,loudness);
            if(surface==FootSurface.Sand)dust.Emit(point+Vector3.down*AnkleHeight,Mathf.Max(1,Mathf.RoundToInt(puffs*(.5f+loudness))));
        }

        static FootSurface SurfaceAt(Vector3 point)
        {
            float ground=IslandShape.Height(point.x,point.z);
            if(ground<0)return FootSurface.Water;
            if(point.y>ground+OnPlanks)return FootSurface.Wood;
            switch(IslandShape.BiomeAt(point.x,point.z))
            {
                case Biome.Sea: return FootSurface.Water;
                case Biome.Beach: return FootSurface.Sand;
                case Biome.Meadow:
                case Biome.Forest: return FootSurface.Grass;
                default: return FootSurface.Rock;
            }
        }
    }
}
