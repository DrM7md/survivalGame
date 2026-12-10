using UnityEngine;

namespace Wildhaven
{
    /// <summary>Fixed geography of Pine Valley that several systems need to agree on.</summary>
    public static class Terrain
    {
        public static readonly Vector3 LakeCentre=new Vector3(-23,0,-20);
        // Half-size of the ellipse kept free of props around the lake.
        const float LakeClearX=13,LakeClearZ=11;

        public static bool NearLake(Vector3 point)
        {
            return Mathf.Pow((point.x-LakeCentre.x)/LakeClearX,2)+Mathf.Pow((point.z-LakeCentre.z)/LakeClearZ,2)<1;
        }

        public static float Range(this System.Random random,float min,float max)
        {
            return (float)random.NextDouble()*(max-min)+min;
        }
    }
}
