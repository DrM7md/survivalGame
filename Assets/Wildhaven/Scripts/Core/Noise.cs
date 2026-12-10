using System;

namespace Wildhaven
{
    /// <summary>
    /// Deterministic value noise. The same inputs give the same output on every machine, which
    /// the island's shape (and so every save) depends on.
    /// </summary>
    public static class Noise
    {
        /// <summary>Smooth noise in 0..1 with features about one unit across.</summary>
        public static float Value(float x,float z,int seed)
        {
            int cellX=(int)MathF.Floor(x),cellZ=(int)MathF.Floor(z);
            float blendX=Ease(x-cellX),blendZ=Ease(z-cellZ);
            float near=Lerp(Hash(cellX,cellZ,seed),Hash(cellX+1,cellZ,seed),blendX);
            float far=Lerp(Hash(cellX,cellZ+1,seed),Hash(cellX+1,cellZ+1,seed),blendX);
            return Lerp(near,far,blendZ);
        }

        /// <summary>Several layers of <see cref="Value"/>, each finer and fainter; still 0..1.</summary>
        public static float Fractal(float x,float z,int seed,int octaves)
        {
            float total=0,weight=1,weightSum=0;
            for(int octave=0;octave<octaves;octave++)
            {
                total+=Value(x,z,seed+octave*101)*weight;
                weightSum+=weight;
                weight*=.5f;
                x*=2;
                z*=2;
            }
            return total/weightSum;
        }

        /// <summary>A repeatable pseudo-random number in 0..1 for a grid cell.</summary>
        public static float Hash(int x,int z,int seed)
        {
            unchecked
            {
                uint hash=(uint)x*374761393u+(uint)z*668265263u+(uint)seed*1442695041u;
                hash=(hash^(hash>>13))*1274126177u;
                hash^=hash>>16;
                return (hash&0xFFFFFF)/(float)0x1000000;
            }
        }

        static float Ease(float t){return t*t*(3-2*t);}
        static float Lerp(float a,float b,float t){return a+(b-a)*t;}
    }
}
