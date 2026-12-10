using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>The two faceted meshes every prop in the world is assembled from.</summary>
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
