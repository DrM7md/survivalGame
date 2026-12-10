using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>The faceted building blocks every prop in the world is assembled from.</summary>
    public static class LowPolyMeshes
    {
        const int ConeSides=7;

        /// <summary>A unit cone with flat-shaded sides, used for pines, grass and flames.</summary>
        public static Mesh Cone()
        {
            var vertices=new List<Vector3>();
            var tip=new Vector3(0,.5f,0);
            var baseCentre=new Vector3(0,-.5f,0);
            for(int i=0;i<ConeSides;i++)
            {
                Vector3 edgeA=RimPoint(i),edgeB=RimPoint(i+1);
                vertices.Add(tip);vertices.Add(edgeA);vertices.Add(edgeB);
                vertices.Add(baseCentre);vertices.Add(edgeB);vertices.Add(edgeA);
            }
            var triangles=new List<int>();
            for(int i=0;i<vertices.Count;i++)triangles.Add(i);

            var mesh=new Mesh{name="Faceted pine cone"};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 RimPoint(int side)
        {
            float angle=side*Mathf.PI*2/ConeSides;
            return new Vector3(Mathf.Sin(angle)*.5f,-.5f,Mathf.Cos(angle)*.5f);
        }

        /// <summary>
        /// A unit-high column with flat sides, one unit wide at the bottom and
        /// <paramref name="topWidth"/> wide at the top. Used for trunks and logs.
        /// </summary>
        public static Mesh Prism(int sides,float topWidth)
        {
            var vertices=new List<Vector3>();
            for(int i=0;i<sides;i++)
            {
                Vector3 lowA=Ring(i,sides,-.5f,.5f),lowB=Ring(i+1,sides,-.5f,.5f);
                Vector3 highA=Ring(i,sides,.5f,topWidth*.5f),highB=Ring(i+1,sides,.5f,topWidth*.5f);
                vertices.Add(lowA);vertices.Add(highB);vertices.Add(highA);
                vertices.Add(lowA);vertices.Add(lowB);vertices.Add(highB);
                vertices.Add(new Vector3(0,.5f,0));vertices.Add(highA);vertices.Add(highB);
            }
            return Unshared("Faceted column",vertices);
        }

        /// <summary>A single three-sided blade of grass, one unit tall, standing on the origin.</summary>
        public static Mesh Blade()
        {
            const int sides=3;
            var vertices=new List<Vector3>();
            for(int i=0;i<sides;i++)
            {
                vertices.Add(new Vector3(0,1,0));vertices.Add(Ring(i,sides,0,.5f));vertices.Add(Ring(i+1,sides,0,.5f));
            }
            return Unshared("Grass blade",vertices);
        }

        static Vector3 Ring(int side,int sides,float y,float radius)
        {
            float angle=side*Mathf.PI*2/sides;
            return new Vector3(Mathf.Sin(angle)*radius,y,Mathf.Cos(angle)*radius);
        }

        // Every triangle gets its own three vertices, which is what makes the faces look flat.
        static Mesh Unshared(string name,List<Vector3> vertices)
        {
            var triangles=new int[vertices.Count];
            for(int i=0;i<triangles.Length;i++)triangles[i]=i;
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);
            mesh.triangles=triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// A unit ball whose triangles share their corners, so it shades smoothly. Each
        /// subdivision splits every triangle in four: 20, 80, 320 triangles.
        /// </summary>
        public static Mesh Sphere(int subdivisions)
        {
            float t=(1+Mathf.Sqrt(5))/2;
            var points=new List<Vector3>
            {
                new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),
                new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),
                new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1),
            };
            for(int i=0;i<points.Count;i++)points[i]=points[i].normalized;
            var faces=new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            for(int pass=0;pass<subdivisions;pass++)
            {
                var midpoints=new Dictionary<long,int>();
                var split=new List<int>(faces.Count*4);
                for(int i=0;i<faces.Count;i+=3)
                {
                    int a=faces[i],b=faces[i+1],c=faces[i+2];
                    int ab=Midpoint(points,midpoints,a,b),bc=Midpoint(points,midpoints,b,c),ca=Midpoint(points,midpoints,c,a);
                    split.AddRange(new[]{a,ab,ca, b,bc,ab, c,ca,bc, ab,bc,ca});
                }
                faces=split;
            }
            var mesh=new Mesh{name="Smooth ball"};
            mesh.SetVertices(points);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // The point halfway along an edge, created once and shared by both triangles on that edge.
        static int Midpoint(List<Vector3> points,Dictionary<long,int> known,int a,int b)
        {
            long key=a<b?((long)a<<32)|(uint)b:((long)b<<32)|(uint)a;
            if(known.TryGetValue(key,out int index))return index;
            points.Add(((points[a]+points[b])/2).normalized);
            known.Add(key,points.Count-1);
            return points.Count-1;
        }

        /// <summary>A unit icosahedron with flat faces, used for foliage, rocks and berries.</summary>
        public static Mesh Gem()
        {
            float t=(1+Mathf.Sqrt(5))/2;
            var points=new[]
            {
                new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),
                new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),
                new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1),
            };
            int[] faces=
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            var vertices=new Vector3[faces.Length];
            var triangles=new int[faces.Length];
            for(int i=0;i<faces.Length;i++)
            {
                vertices[i]=points[faces[i]].normalized;
                triangles[i]=i;
            }
            var mesh=new Mesh{name="Faceted foliage"};
            mesh.vertices=vertices;
            mesh.triangles=triangles;
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
