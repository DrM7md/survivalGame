using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// Keeps grass from growing through what the player has built. It paints the footprint of
    /// every piece that covers its ground into a small map of the island, and the Lit shader
    /// tucks away any grass standing on a painted spot. Taking a piece down unpaints it, so the
    /// grass comes back.
    /// </summary>
    public sealed class GroundClearing : IDisposable
    {
        // One texel covers this much ground; the footprint is painted this much wider than the piece.
        const float TexelSize=.5f,Margin=.3f;
        const int Size=(int)(IslandShape.HalfSize*2/TexelSize);
        static readonly int MapProperty=Shader.PropertyToID("_WildClearMap"),AreaProperty=Shader.PropertyToID("_WildClearMapArea");

        readonly Texture2D map;
        readonly byte[] texels=new byte[Size*Size];

        public GroundClearing()
        {
            map=new Texture2D(Size,Size,TextureFormat.R8,false,true){name="Cleared ground",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            Upload();
            Shader.SetGlobalTexture(MapProperty,map);
            // xy = the world position of the map's corner, z = 1 / its width in metres.
            Shader.SetGlobalVector(AreaProperty,new Vector4(-IslandShape.HalfSize,-IslandShape.HalfSize,1/(Size*TexelSize),0));
        }

        public void Dispose(){UnityEngine.Object.Destroy(map);}

        /// <summary>Repaints the map for the pieces that stand now.</summary>
        public void Show(IEnumerable<StructureRecord> pieces)
        {
            Array.Clear(texels,0,texels.Length);
            foreach(var piece in pieces)
            {
                var definition=PieceCatalog.Get((PieceKind)piece.kind);
                if(definition.CoversGround)Paint(piece,definition.Bounds);
            }
            Upload();
        }

        void Upload()
        {
            map.SetPixelData(texels,0);
            map.Apply(false);
        }

        void Paint(StructureRecord piece,Box bounds)
        {
            float halfX=bounds.HalfX+Margin,halfZ=bounds.HalfZ+Margin,reach=Mathf.Sqrt(halfX*halfX+halfZ*halfZ);
            BuildRules.Rotate(bounds.X,bounds.Z,piece.yaw,out float offsetX,out float offsetZ);
            float centreX=piece.x+offsetX,centreZ=piece.z+offsetZ;
            int left=Texel(centreX-reach),right=Texel(centreX+reach),bottom=Texel(centreZ-reach),top=Texel(centreZ+reach);
            for(int z=bottom;z<=top;z++)
                for(int x=left;x<=right;x++)
                {
                    BuildRules.Rotate(World(x)-centreX,World(z)-centreZ,-piece.yaw,out float localX,out float localZ);
                    if(Mathf.Abs(localX)<=halfX&&Mathf.Abs(localZ)<=halfZ)texels[z*Size+x]=255;
                }
        }

        static int Texel(float world){return Mathf.Clamp(Mathf.FloorToInt((world+IslandShape.HalfSize)/TexelSize),0,Size-1);}

        // The world position of the middle of a texel.
        static float World(int texel){return (texel+.5f)*TexelSize-IslandShape.HalfSize;}
    }
}
