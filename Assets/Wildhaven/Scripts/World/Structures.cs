using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>Marks a scene object as a built piece and ties it to its record in the save.</summary>
    public sealed class StructurePiece : MonoBehaviour
    {
        public StructureRecord Record {get;private set;}
        public int Id=>Record.id;
        public PieceKind Kind=>(PieceKind)Record.kind;
        /// <summary>Where chips fly from and markers point to: the middle of the piece.</summary>
        public Vector3 Centre {get;private set;}

        public void Initialize(StructureRecord record)
        {
            Record=record;
            Box bounds=PieceCatalog.Get(Kind).Bounds;
            Centre=transform.TransformPoint(new Vector3(bounds.X,bounds.Y,bounds.Z));
        }

        /// <summary>The built piece a collider belongs to, or null.</summary>
        public static StructurePiece Of(Collider collider){return collider.GetComponentInParent<StructurePiece>();}
    }

    /// <summary>
    /// Everything the player has built, as scene objects: one mesh, its distance version and its
    /// blocking boxes per piece. Which pieces exist is decided by <see cref="SurvivalRules"/>;
    /// this class only shows them.
    /// </summary>
    public sealed class Structures : IDisposable
    {
        readonly Dictionary<int,StructurePiece> built=new Dictionary<int,StructurePiece>();
        readonly ShapeFactory shapes;
        readonly PieceMeshes meshes;
        readonly Campfires fires;
        readonly Transform parent;

        public Structures(ShapeFactory shapes,Transform parent,Campfires fires,bool lowDetail)
        {
            this.shapes=shapes;
            this.parent=parent;
            this.fires=fires;
            meshes=new PieceMeshes(shapes,lowDetail);
        }

        public void Dispose(){meshes.Dispose();}

        /// <summary>The mesh to preview a piece with before it is built.</summary>
        public Mesh Preview(PieceKind kind){return meshes.Near(kind);}

        public static Quaternion Rotation(float yaw){return Quaternion.Euler(0,yaw,0);}

        public StructurePiece Add(StructureRecord record)
        {
            var kind=(PieceKind)record.kind;
            var definition=PieceCatalog.Get(kind);
            Transform root=Prop.Show(shapes,kind+" "+record.id,parent,meshes.Near(kind),meshes.Far(kind));
            root.SetPositionAndRotation(new Vector3(record.x,record.y,record.z),Rotation(record.yaw));
            foreach(var solid in definition.Solids)
            {
                var collider=root.gameObject.AddComponent<BoxCollider>();
                collider.center=new Vector3(solid.X,solid.Y,solid.Z);
                collider.size=new Vector3(solid.HalfX,solid.HalfY,solid.HalfZ)*2;
            }
            if(definition.Warms)fires.Light(root);

            var piece=root.gameObject.AddComponent<StructurePiece>();
            piece.Initialize(record);
            built.Add(record.id,piece);
            return piece;
        }

        public void Remove(int id)
        {
            if(!built.TryGetValue(id,out var piece))return;
            built.Remove(id);
            fires.PutOut(piece.transform);
            UnityEngine.Object.Destroy(piece.gameObject);
        }
    }
}
