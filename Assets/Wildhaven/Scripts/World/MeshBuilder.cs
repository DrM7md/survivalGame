using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// Assembles one mesh out of many coloured parts. A whole tree, or a whole patch of grass,
    /// becomes a single mesh with one material, which is far cheaper to draw than one object per
    /// part. Each vertex also records how much it may sway in the wind (read by the Lit shader).
    /// </summary>
    public sealed class MeshBuilder
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color> colors=new List<Color>();
        readonly List<Vector2> sway=new List<Vector2>();
        readonly List<int> triangles=new List<int>();
        readonly List<Vector3> sourceVertices=new List<Vector3>();
        readonly List<int> sourceTriangles=new List<int>();

        public bool IsEmpty=>vertices.Count==0;

        /// <summary>Adds a copy of a mesh.</summary>
        /// <param name="flutter">How far (metres) this part moves on its own in the wind.</param>
        /// <param name="phase">Shifts the timing, so parts do not all move together.</param>
        public void Add(Mesh source,Vector3 position,Quaternion rotation,Vector3 scale,Color linearColor,float flutter=0,float phase=0)
        {
            var placement=Matrix4x4.TRS(position,rotation,scale);
            int first=vertices.Count;
            source.GetVertices(sourceVertices);
            source.GetTriangles(sourceTriangles,0);
            foreach(var vertex in sourceVertices)
            {
                vertices.Add(placement.MultiplyPoint3x4(vertex));
                colors.Add(linearColor);
                sway.Add(new Vector2(flutter,phase));
            }
            foreach(int index in sourceTriangles)triangles.Add(first+index);
        }

        /// <summary>
        /// Adds a single vertex and returns its index, for shapes built point by point.
        /// Triangles that share a vertex are shaded smoothly across it; give each triangle its
        /// own vertices where a hard edge is wanted.
        /// </summary>
        public int AddVertex(Vector3 position,Color linearColor,float flutter=0,float phase=0)
        {
            vertices.Add(position);
            colors.Add(linearColor);
            sway.Add(new Vector2(flutter,phase));
            return vertices.Count-1;
        }

        public void AddTriangle(int a,int b,int c)
        {
            triangles.Add(a);triangles.Add(b);triangles.Add(c);
        }

        /// <summary>
        /// Produces the mesh and empties the builder for the next one.
        /// With <paramref name="bend"/> set, the whole shape also leans in the wind: not at all
        /// at the ground, by that many metres at <paramref name="bendHeight"/>.
        /// </summary>
        public Mesh Build(string name,float bend=0,float bendHeight=1)
        {
            float reach=0;
            for(int i=0;i<vertices.Count;i++)
            {
                Vector2 weights=sway[i];
                weights.x+=bend*Mathf.Pow(Mathf.Clamp01(vertices[i].y/bendHeight),1.5f);
                sway[i]=weights;
                reach=Mathf.Max(reach,weights.x);
            }

            var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(1,sway);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            // The wind moves vertices on the GPU; without this margin a swaying tree at the
            // edge of the screen would be culled while still partly visible.
            var bounds=mesh.bounds;
            bounds.Expand(reach*2);
            mesh.bounds=bounds;

            vertices.Clear();
            colors.Clear();
            sway.Clear();
            triangles.Clear();
            return mesh;
        }
    }
}
