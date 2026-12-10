using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The small repeating textures the terrain and water shaders use for fine detail: grain in
    /// the sand, ripples on the sea, caustics on the seabed. They are generated at start-up, so
    /// the game still ships without a single image file.
    /// </summary>
    public sealed class DetailTextures
    {
        const int Size=256,Seed=611;
        const float NormalStrength=5;
        static readonly int NoiseProperty=Shader.PropertyToID("_WildNoise"),WaterNormalProperty=Shader.PropertyToID("_WildWaterNormal");

        readonly Texture2D noise,waterNormal;

        public DetailTextures()
        {
            noise=BuildNoise();
            waterNormal=BuildWaterNormal();
            Shader.SetGlobalTexture(NoiseProperty,noise);
            Shader.SetGlobalTexture(WaterNormalProperty,waterNormal);
        }

        public void Dispose()
        {
            Object.Destroy(noise);
            Object.Destroy(waterNormal);
        }

        // Three unrelated noise patterns, one per colour channel: coarse, medium and fine.
        static Texture2D BuildNoise()
        {
            var pixels=new Color32[Size*Size];
            for(int y=0;y<Size;y++)
                for(int x=0;x<Size;x++)
                {
                    byte coarse=ToByte(Fractal(x,y,4,4,Seed)),medium=ToByte(Fractal(x,y,8,4,Seed+50)),fine=ToByte(Fractal(x,y,32,3,Seed+90));
                    pixels[y*Size+x]=new Color32(coarse,medium,fine,255);
                }
            return Create("Detail noise",pixels);
        }

        // A normal map of small ripples: the slope of a noise height field, stored in red and green.
        static Texture2D BuildWaterNormal()
        {
            var heights=new float[Size,Size];
            for(int y=0;y<Size;y++)
                for(int x=0;x<Size;x++)
                    heights[x,y]=Fractal(x,y,6,5,Seed+200);

            var pixels=new Color32[Size*Size];
            for(int y=0;y<Size;y++)
                for(int x=0;x<Size;x++)
                {
                    float slopeX=heights[(x+1)%Size,y]-heights[(x+Size-1)%Size,y];
                    float slopeY=heights[x,(y+1)%Size]-heights[x,(y+Size-1)%Size];
                    var normal=new Vector3(-slopeX*NormalStrength,-slopeY*NormalStrength,1).normalized;
                    pixels[y*Size+x]=new Color32(ToByte(normal.x*.5f+.5f),ToByte(normal.y*.5f+.5f),255,255);
                }
            return Create("Water ripples",pixels);
        }

        static Texture2D Create(string name,Color32[] pixels)
        {
            // Linear data, not colours: the shaders use the numbers as they are.
            var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,true,true){name=name,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        // Layered value noise that repeats exactly at the texture edge, so tiling shows no seam.
        static float Fractal(int x,int y,int cells,int octaves,int seed)
        {
            float total=0,weight=1,weightSum=0;
            for(int octave=0;octave<octaves;octave++)
            {
                total+=Tileable(x*cells/(float)Size,y*cells/(float)Size,cells,seed+octave*31)*weight;
                weightSum+=weight;
                weight*=.5f;
                cells*=2;
            }
            return total/weightSum;
        }

        static float Tileable(float x,float y,int period,int seed)
        {
            int cellX=Mathf.FloorToInt(x),cellY=Mathf.FloorToInt(y);
            float blendX=Mathf.SmoothStep(0,1,x-cellX),blendY=Mathf.SmoothStep(0,1,y-cellY);
            int nextX=(cellX+1)%period,nextY=(cellY+1)%period;
            cellX%=period;
            cellY%=period;
            float low=Mathf.Lerp(Noise.Hash(cellX,cellY,seed),Noise.Hash(nextX,cellY,seed),blendX);
            float high=Mathf.Lerp(Noise.Hash(cellX,nextY,seed),Noise.Hash(nextX,nextY,seed),blendX);
            return Mathf.Lerp(low,high,blendY);
        }

        static byte ToByte(float value){return (byte)Mathf.RoundToInt(Mathf.Clamp01(value)*255);}
    }
}
