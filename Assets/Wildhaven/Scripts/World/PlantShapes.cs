using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// How finely a plant or rock is modelled. The same recipe is built twice, once fine for up
    /// close and once coarse for the distance (and for weaker devices).
    /// </summary>
    public sealed class Tessellation
    {
        /// <summary>The ball that leaf clumps and rocks are shaped from.</summary>
        public Mesh Ball,RockBall;
        public int TubeSides,TubeRings,FrondSegments,SkirtPoints;
    }

    /// <summary>
    /// The organic building blocks plants and rocks are made of: bent tubes for trunks and
    /// branches, lumpy balls for leaf clumps and stones, fronds, and the tiers of a pine.
    /// Each one writes straight into a <see cref="MeshBuilder"/> with a colour gradient baked in,
    /// dark where light would not reach and bright at the tips, which is what gives the shapes depth.
    /// </summary>
    public static class PlantShapes
    {
        /// <summary>A tube following a path, with its own radius at every point. Closed at the far end.</summary>
        public static void Tube(MeshBuilder builder,IList<Vector3> path,IList<float> radii,int sides,Color low,Color high,float flutter=0,float phase=0)
        {
            int first=-1;
            for(int ring=0;ring<path.Count;ring++)
            {
                Vector3 along=(path[Mathf.Min(ring+1,path.Count-1)]-path[Mathf.Max(ring-1,0)]).normalized;
                // Two directions square to the tube give the circle its plane.
                Vector3 side=Vector3.Cross(along,Mathf.Abs(along.x)>.9f?Vector3.forward:Vector3.right).normalized;
                Vector3 other=Vector3.Cross(along,side);
                float progress=ring/(float)(path.Count-1);
                Color color=Color.Lerp(low,high,progress);
                for(int step=0;step<sides;step++)
                {
                    float angle=step*Mathf.PI*2/sides;
                    int index=builder.AddVertex(path[ring]+(side*Mathf.Cos(angle)+other*Mathf.Sin(angle))*radii[ring],color,flutter*progress,phase);
                    if(first<0)first=index;
                }
            }
            for(int ring=0;ring<path.Count-1;ring++)
                for(int step=0;step<sides;step++)
                {
                    int a=first+ring*sides+step,b=first+ring*sides+(step+1)%sides,c=a+sides,d=b+sides;
                    builder.AddTriangle(a,b,d);
                    builder.AddTriangle(a,d,c);
                }
            int last=path.Count-1;
            int tip=builder.AddVertex(path[last]+(path[last]-path[last-1]).normalized*radii[last]*.5f,high,flutter,phase);
            for(int step=0;step<sides;step++)
                builder.AddTriangle(first+last*sides+step,first+last*sides+(step+1)%sides,tip);
        }

        /// <summary>
        /// A ball pushed in and out by noise. Each of <paramref name="cuts"/> slices a piece off
        /// it flat: xyz is the direction the slice faces, w how far from the centre it lies
        /// (0 = through the middle, 1 = barely touching), measured before the ball is stretched.
        /// </summary>
        public static void Blob(MeshBuilder builder,Mesh ball,Vector3 centre,Vector3 radii,Quaternion rotation,float lumpiness,int seed,
            Color low,Color high,float flutter=0,float phase=0,IList<Vector4> cuts=null)
        {
            var points=new List<Vector3>();
            var faces=new List<int>();
            ball.GetVertices(points);
            ball.GetTriangles(faces,0);
            int first=-1;
            foreach(var point in points)
            {
                float bump=Noise.Fractal(point.x*2.6f+point.y*3.1f+seed*.37f,point.z*2.6f-point.y*2.7f+seed*.11f,seed,2);
                Vector3 shaped=point*(1+(bump-.5f)*2*lumpiness);
                if(cuts!=null)
                    foreach(var cut in cuts)
                    {
                        var facing=new Vector3(cut.x,cut.y,cut.z);
                        float beyond=Vector3.Dot(shaped,facing)-cut.w;
                        if(beyond>0)shaped-=facing*beyond;
                    }
                Vector3 local=Vector3.Scale(shaped,radii);
                // Bright where the surface faces the sky, dark underneath, with a little noise.
                float lit=Mathf.Clamp01((rotation*point).y*.5f+.5f)*.8f+bump*.2f;
                int index=builder.AddVertex(centre+rotation*local,Color.Lerp(low,high,lit),flutter,phase);
                if(first<0)first=index;
            }
            for(int i=0;i<faces.Count;i+=3)builder.AddTriangle(first+faces[i],first+faces[i+1],first+faces[i+2]);
        }

        /// <summary>
        /// A leaf that arcs up from its base and droops at the tip, folded along its rib and
        /// serrated along the edges. Visible from both sides.
        /// </summary>
        public static void Frond(MeshBuilder builder,Vector3 root,Vector3 direction,float length,float width,float lift,float droop,int segments,
            Color rib,Color edge,float flutter,float phase)
        {
            Vector3 across=Vector3.Cross(Vector3.up,direction).normalized;
            for(int face=0;face<2;face++)
            {
                int first=-1;
                for(int ring=0;ring<=segments;ring++)
                {
                    float along=ring/(float)segments;
                    Vector3 centre=root+direction*(length*along)+Vector3.up*(length*(lift*along-droop*along*along));
                    // Widest a third of the way out; every other ring is narrower, which notches the edge.
                    // Never quite zero: a leaf that closes to a point would leave triangles with no area.
                    float half=Mathf.Max(.012f,width*.5f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*(.12f+.88f*along))),.7f)*(ring%2==1?.62f:1));
                    Vector3 fold=Vector3.down*(half*.45f);
                    float moves=flutter*along;
                    int centreIndex=builder.AddVertex(centre,rib,moves,phase);
                    builder.AddVertex(centre-across*half+fold,edge,moves,phase);
                    builder.AddVertex(centre+across*half+fold,edge,moves,phase);
                    if(first<0)first=centreIndex;
                }
                for(int ring=0;ring<segments;ring++)
                {
                    int centre=first+ring*3,left=centre+1,right=centre+2,nextCentre=centre+3,nextLeft=centre+4,nextRight=centre+5;
                    if(face==0)
                    {
                        builder.AddTriangle(centre,nextCentre,nextLeft);builder.AddTriangle(centre,nextLeft,left);
                        builder.AddTriangle(centre,right,nextRight);builder.AddTriangle(centre,nextRight,nextCentre);
                    }
                    else
                    {
                        builder.AddTriangle(centre,nextLeft,nextCentre);builder.AddTriangle(centre,left,nextLeft);
                        builder.AddTriangle(centre,nextRight,right);builder.AddTriangle(centre,nextCentre,nextRight);
                    }
                }
            }
        }

        /// <summary>
        /// A blade of grass: a narrow strip that tapers to a point and bends over towards
        /// <paramref name="lean"/>. Both faces use the same points, so their normals cancel and
        /// the Lit shader lights the blade as if it faced the sky, evenly, like the ground under it.
        /// </summary>
        public static void GrassBlade(MeshBuilder builder,Vector3 root,Vector3 lean,float height,float width,Color low,Color high,float flutter,float phase)
        {
            Vector3 across=Vector3.Cross(Vector3.up,lean).normalized*(width*.5f);
            Vector3 middle=root+lean*.3f+Vector3.up*(height*.55f);
            Color between=Color.Lerp(low,high,.55f);
            int left=builder.AddVertex(root-across,low,0,phase),right=builder.AddVertex(root+across,low,0,phase);
            int midLeft=builder.AddVertex(middle-across*.7f,between,flutter*.4f,phase),midRight=builder.AddVertex(middle+across*.7f,between,flutter*.4f,phase);
            int tip=builder.AddVertex(root+lean+Vector3.up*height,high,flutter,phase);
            builder.AddTriangle(left,right,midRight);builder.AddTriangle(left,midRight,midLeft);builder.AddTriangle(midLeft,midRight,tip);
            builder.AddTriangle(left,midRight,right);builder.AddTriangle(left,midLeft,midRight);builder.AddTriangle(midLeft,tip,midRight);
        }

        /// <summary>One tier of a pine: a cone whose rim is cut into drooping points, dark underneath.</summary>
        public static void PineSkirt(MeshBuilder builder,Vector3 centre,float radius,float height,int points,float turn,Color inner,Color tips,Color under,float flutter,float phase)
        {
            int rim=points*2;
            int apex=builder.AddVertex(centre+Vector3.up*height,inner,0,phase);
            int firstTop=-1,firstUnder=-1;
            for(int pass=0;pass<2;pass++)
                for(int step=0;step<rim;step++)
                {
                    bool point=step%2==0;
                    float angle=turn+step*Mathf.PI*2/rim,reach=radius*(point?1:.66f);
                    var position=centre+new Vector3(Mathf.Sin(angle)*reach,point?-height*.22f:0,Mathf.Cos(angle)*reach);
                    int index=builder.AddVertex(position,pass==0?(point?tips:Color.Lerp(inner,tips,.45f)):under,point?flutter:flutter*.4f,phase);
                    if(pass==0&&firstTop<0)firstTop=index;
                    if(pass==1&&firstUnder<0)firstUnder=index;
                }
            int belly=builder.AddVertex(centre+Vector3.up*(height*.18f),under,0,phase);
            for(int step=0;step<rim;step++)
            {
                int next=(step+1)%rim;
                builder.AddTriangle(apex,firstTop+step,firstTop+next);
                builder.AddTriangle(belly,firstUnder+next,firstUnder+step);
            }
        }
    }
}
