using System;

namespace Wildhaven
{
    /// <summary>What kind of ground a spot is; decides its colour and what grows there.</summary>
    public enum Biome { Sea, Beach, Meadow, Forest, Highland, Cliff, Peak }

    /// <summary>
    /// The island as pure maths: the height of the ground at any point, and what follows from it.
    /// The terrain mesh, the sea, plant placement and movement limits all ask this one class, so
    /// they can never disagree. Sea level is height zero. Saves store positions on this island,
    /// so changing the numbers here moves the ground under existing saves.
    /// </summary>
    public static class IslandShape
    {
        /// <summary>The terrain mesh covers -HalfSize..HalfSize on both axes.</summary>
        public const float HalfSize=192;
        /// <summary>How deep the survivor may wade before the sea turns them back.</summary>
        public const float WadeDepth=.75f;

        const int Seed=4729;
        const float Radius=150,CoastWobble=.36f,CoastScale=110;
        // Off the beach the seabed shelves gently, then drops away into deep water.
        const float SeaFloor=-45,SeaSlope=34,ShelfWidth=.08f,DropOff=520;
        const float BeachWidth=.13f,BeachTop=1.5f,InlandFull=.45f;
        const float HillScale=70,HillBase=2.5f,HillHeight=13;
        const float MountainX=38,MountainZ=58,MountainHeight=46,MountainSpread=40,CragScale=38;
        const float CampInland=24,CampFlatRadius=7,CampBlendRadius=15;
        const float ForestScale=55,ForestShare=.5f;
        const float BeachMaxHeight=1.9f,HighlandFrom=21,PeakFrom=36,CliffSlope=.85f;

        /// <summary>Where a new journey begins: on the southern beach, facing inland.</summary>
        public static readonly float SpawnX,SpawnZ;
        /// <summary>The levelled camp plot a short walk inland from the spawn.</summary>
        public static readonly float CampX,CampZ,CampHeight;

        static IslandShape()
        {
            // Walk south from the middle of the island until the ground drops to beach level.
            const float directionX=.22f,directionZ=-.975f,beachHeight=1;
            float distance=0;
            while(distance<HalfSize&&NaturalHeight(directionX*distance,directionZ*distance)>beachHeight)distance+=.5f;
            SpawnX=directionX*distance;
            SpawnZ=directionZ*distance;
            CampX=directionX*(distance-CampInland);
            CampZ=directionZ*(distance-CampInland);
            CampHeight=NaturalHeight(CampX,CampZ);
        }

        /// <summary>Height of the ground in metres; negative under the sea.</summary>
        public static float Height(float x,float z)
        {
            float natural=NaturalHeight(x,z);
            float fromCamp=MathF.Sqrt((x-CampX)*(x-CampX)+(z-CampZ)*(z-CampZ));
            if(fromCamp>=CampBlendRadius)return natural;
            return Lerp(CampHeight,natural,SmoothStep(CampFlatRadius,CampBlendRadius,fromCamp));
        }

        /// <summary>Steepness as rise over run: 0 is flat, 1 is a 45 degree slope.</summary>
        public static float Slope(float x,float z)
        {
            Gradient(x,z,out float alongX,out float alongZ);
            return MathF.Sqrt(alongX*alongX+alongZ*alongZ);
        }

        /// <summary>How fast the ground rises towards +x and towards +z, as rise over run.</summary>
        public static void Gradient(float x,float z,out float alongX,out float alongZ)
        {
            const float step=1;
            alongX=(Height(x+step,z)-Height(x-step,z))/(2*step);
            alongZ=(Height(x,z+step)-Height(x,z-step))/(2*step);
        }

        public static Biome BiomeAt(float x,float z)
        {
            return BiomeFor(x,z,Height(x,z),Slope(x,z));
        }

        /// <summary>The same answer as <see cref="BiomeAt"/> for a caller that already knows the height and slope.</summary>
        public static Biome BiomeFor(float x,float z,float height,float slope)
        {
            if(height<0)return Biome.Sea;
            if(height<BeachMaxHeight)return Biome.Beach;
            if(slope>CliffSlope)return Biome.Cliff;
            if(height>PeakFrom)return Biome.Peak;
            if(height>HighlandFrom)return Biome.Highland;
            return Noise.Fractal(x/ForestScale,z/ForestScale,Seed+7,2)>ForestShare?Biome.Forest:Biome.Meadow;
        }

        /// <summary>Dry land or water shallow enough to wade through.</summary>
        public static bool CanStand(float x,float z)
        {
            return MathF.Abs(x)<HalfSize&&MathF.Abs(z)<HalfSize&&Height(x,z)>-WadeDepth;
        }

        // The island before the camp plot is levelled.
        static float NaturalHeight(float x,float z)
        {
            // The coast is a circle whose radius wobbles, so the shoreline has bays and headlands.
            float coast=Radius*(1-CoastWobble/2+CoastWobble*Noise.Fractal(x/CoastScale+31,z/CoastScale+17,Seed,3));
            float inland=1-MathF.Sqrt(x*x+z*z)/coast;
            if(inland<=0)
            {
                float pastShelf=MathF.Max(0,-inland-ShelfWidth);
                return MathF.Max(SeaFloor,inland*SeaSlope-pastShelf*pastShelf*DropOff);
            }

            float beach=MathF.Min(inland,BeachWidth)/BeachWidth*BeachTop;
            float rise=SmoothStep(BeachWidth,InlandFull,inland);
            float hills=HillBase+HillHeight*Noise.Fractal(x/HillScale,z/HillScale,Seed+1,4);
            float fromPeakSquared=(x-MountainX)*(x-MountainX)+(z-MountainZ)*(z-MountainZ);
            float crags=.7f+.6f*Noise.Fractal(x/CragScale,z/CragScale,Seed+2,3);
            float mountain=MountainHeight*MathF.Exp(-fromPeakSquared/(2*MountainSpread*MountainSpread))*crags;
            return beach+rise*(hills+mountain);
        }

        static float SmoothStep(float from,float to,float value)
        {
            float t=Math.Clamp((value-from)/(to-from),0,1);
            return t*t*(3-2*t);
        }

        static float Lerp(float a,float b,float t){return a+(b-a)*t;}
    }
}
