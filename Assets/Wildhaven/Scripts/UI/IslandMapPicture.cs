using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Paints the map of the island from <see cref="IslandShape"/>: the same heights and biomes
    /// the terrain is built from, so the map can never disagree with the ground. Sea darkens with
    /// depth and lightens over the shallows, a pale line of surf rings the beach, land is shaded
    /// as if lit from the north-west, with faint contour lines every few metres. Laid out by
    /// <see cref="MapProjection"/>: north up.
    /// </summary>
    public static class IslandMapPicture
    {
        const int Size=512;
        const float ContourStep=6,ContourWidth=.22f;
        // Map colours: close to the terrain's own, a touch richer so they read small.
        static readonly Color Deep=Hex("#1D4E6B"),Open=Hex("#2E7393"),Shallow=Hex("#5DB3B8"),Surf=Hex("#E9F1E6");
        static readonly Color Sand=Hex("#E6D4A4"),Meadow=Hex("#8DB05A"),Forest=Hex("#5C8243"),Highland=Hex("#8A9470"),Cliff=Hex("#8A8375"),Peak=Hex("#D3D6CF");

        public static Texture2D Paint()
        {
            // Heights one texel past every edge, so slopes can be measured at the border.
            var heights=new float[Size+2,Size+2];
            for(int row=0;row<Size+2;row++)
                for(int column=0;column<Size+2;column++)
                {
                    World(column-1,row-1,out float x,out float z);
                    heights[row,column]=IslandShape.Height(x,z);
                }

            float metresPerTexel=IslandShape.HalfSize*2/Size;
            var pixels=new Color32[Size*Size];
            for(int row=0;row<Size;row++)
                for(int column=0;column<Size;column++)
                {
                    World(column,row,out float x,out float z);
                    float height=heights[row+1,column+1];
                    // Rows run north to south, so the height "below" in the array is to the south.
                    float alongX=(heights[row+1,column+2]-heights[row+1,column])/(2*metresPerTexel);
                    float alongZ=(heights[row,column+1]-heights[row+2,column+1])/(2*metresPerTexel);
                    Color color=height<0?Sea(height):Land(x,z,height,alongX,alongZ);
                    // Texture rows count from the bottom; the map's first row is the north edge.
                    pixels[(Size-1-row)*Size+column]=color;
                }

            var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,true){name="Island map",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2};
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        static void World(int column,int row,out float x,out float z)
        {
            MapProjection.ToWorld((column+.5f)/Size,(row+.5f)/Size,out x,out z);
        }

        static Color Sea(float height)
        {
            float depth=-height;
            if(depth<.35f)return Color.Lerp(Surf,Shallow,depth/.35f);
            if(depth<6)return Color.Lerp(Shallow,Open,Mathf.SmoothStep(0,1,(depth-.35f)/5.65f));
            return Color.Lerp(Open,Deep,Mathf.Clamp01((depth-6)/30));
        }

        static Color Land(float x,float z,float height,float alongX,float alongZ)
        {
            float slope=Mathf.Sqrt(alongX*alongX+alongZ*alongZ);
            Color color;
            switch(IslandShape.BiomeFor(x,z,height,slope))
            {
                case Biome.Beach: color=Sand; break;
                case Biome.Forest: color=Forest; break;
                case Biome.Highland: color=Highland; break;
                case Biome.Cliff: color=Cliff; break;
                case Biome.Peak: color=Peak; break;
                default: color=Meadow; break;
            }
            // Light from the north-west: slopes facing it brighten, the far sides darken.
            float facing=(alongX-alongZ)*.7f;
            float shade=Mathf.Clamp(1+facing*.9f,.62f,1.25f);
            color*=shade;
            // Thin contour lines, stronger every fifth one.
            float level=height/ContourStep;
            float nearLine=Mathf.Abs(level-Mathf.Round(level))*ContourStep;
            float width=ContourWidth*Mathf.Max(1,slope*2.2f);
            if(height>2.5f&&nearLine<width)color=Color.Lerp(color,color*.72f,Mathf.Round(level)%5==0?.75f:.4f);
            color.a=1;
            return color;
        }

        static Color Hex(string html){return ShapeFactory.Hex(html);}
    }
}
