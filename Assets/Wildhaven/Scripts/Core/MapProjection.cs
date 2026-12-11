using System;

namespace Wildhaven
{
    /// <summary>
    /// How the island is laid out on the map: north (+z) up, east (+x) right, the whole terrain
    /// square (<see cref="IslandShape.HalfSize"/> each way) filling the map from 0 to 1. The map
    /// picture, the minimap and the full map all place things through this one class.
    /// </summary>
    public static class MapProjection
    {
        const float Side=IslandShape.HalfSize*2;

        /// <summary>A place in the world as a point on the map: u from the west edge, v from the north edge, both 0 to 1.</summary>
        public static void ToMap(float x,float z,out float u,out float v)
        {
            u=(x+IslandShape.HalfSize)/Side;
            v=(IslandShape.HalfSize-z)/Side;
        }

        /// <summary>The world place under a point of the map.</summary>
        public static void ToWorld(float u,float v,out float x,out float z)
        {
            x=u*Side-IslandShape.HalfSize;
            z=IslandShape.HalfSize-v*Side;
        }

        /// <summary>
        /// Where something lies on a round map centred on the viewer, in map pixels from the centre
        /// (right and down positive), pulled in to <paramref name="edge"/> if it lies further out.
        /// Returns false when it had to be pulled in.
        /// </summary>
        /// <param name="pixelsPerMetre">The map's zoom.</param>
        public static bool OnRoundMap(float viewerX,float viewerZ,float x,float z,float pixelsPerMetre,float edge,out float right,out float down)
        {
            right=(x-viewerX)*pixelsPerMetre;
            down=(viewerZ-z)*pixelsPerMetre;
            float distance=MathF.Sqrt(right*right+down*down);
            if(distance<=edge)return true;
            right*=edge/distance;
            down*=edge/distance;
            return false;
        }

        /// <summary>The compass heading of a yaw in degrees: 0 north, 90 east, always 0 to 360.</summary>
        public static float Heading(float yaw)
        {
            float heading=yaw%360;
            return heading<0?heading+360:heading;
        }
    }
}
