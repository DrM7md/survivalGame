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

        // Degrees an open door stands turned from its doorway.
        const float OpenDegrees=-100;
        Transform leaf;

        /// <param name="leaf">The part that swings on its hinge, for a piece that opens; otherwise null.</param>
        public void Initialize(StructureRecord record,Transform leaf)
        {
            Record=record;
            this.leaf=leaf;
            Box bounds=PieceCatalog.Get(Kind).Bounds;
            Centre=transform.TransformPoint(new Vector3(bounds.X,bounds.Y,bounds.Z));
            ShowOpen();
        }

        /// <summary>Swings the leaf to match the record: open or shut.</summary>
        public void ShowOpen()
        {
            if(leaf!=null)leaf.localRotation=Quaternion.Euler(0,Record.open?OpenDegrees:0,0);
        }

        /// <summary>The built piece a collider belongs to, or null.</summary>
        public static StructurePiece Of(Collider collider){return collider.GetComponentInParent<StructurePiece>();}
    }

    /// <summary>
    /// Everything the player has built, as scene objects: one mesh, its distance version and its
    /// blocking boxes per piece, and the grass cleared from under it. Which pieces exist is
    /// decided by <see cref="SurvivalRules"/>; this class only shows them.
    /// </summary>
    public sealed class Structures : IDisposable
    {
        readonly Dictionary<int,StructurePiece> built=new Dictionary<int,StructurePiece>();
        readonly ShapeFactory shapes;
        readonly PieceMeshes meshes;
        readonly Campfires fires;
        readonly Transform parent;
        readonly GroundClearing clearing=new GroundClearing();
        readonly List<StructureRecord> standing=new List<StructureRecord>();
        bool groundChanged;

        public Structures(ShapeFactory shapes,Transform parent,Campfires fires,bool lowDetail)
        {
            this.shapes=shapes;
            this.parent=parent;
            this.fires=fires;
            meshes=new PieceMeshes(shapes,lowDetail);
        }

        public void Dispose()
        {
            meshes.Dispose();
            clearing.Dispose();
        }

        /// <summary>Call once a frame: after pieces came or went, clears or frees the grass under them.</summary>
        public void Tick()
        {
            if(!groundChanged)return;
            groundChanged=false;
            standing.Clear();
            foreach(var piece in built.Values)standing.Add(piece.Record);
            clearing.Show(standing);
        }

        /// <summary>The built piece with this id, or null.</summary>
        public StructurePiece Find(int id){return built.TryGetValue(id,out var piece)?piece:null;}

        /// <summary>The mesh to preview a piece with before it is built.</summary>
        public Mesh Preview(PieceKind kind){return meshes.Near(kind);}

        public static Quaternion Rotation(float yaw){return Quaternion.Euler(0,yaw,0);}

        public StructurePiece Add(StructureRecord record)
        {
            var kind=(PieceKind)record.kind;
            var definition=PieceCatalog.Get(kind);
            string name=kind+" "+record.id;
            Transform root,leaf=null;
            if(definition.Opens)
            {
                // The leaf hangs on a hinge at its edge; its mesh and its blocking box swing with it.
                root=new GameObject(name).transform;
                root.SetParent(parent,false);
                leaf=new GameObject("Leaf").transform;
                leaf.SetParent(root,false);
                var hinge=new Vector3(definition.Bounds.X-definition.Bounds.HalfX,0,0);
                leaf.localPosition=hinge;
                Prop.Show(shapes,"Planks",leaf,meshes.Near(kind),meshes.Far(kind)).localPosition=-hinge;
                AddSolids(leaf.gameObject,definition,-hinge);
            }
            else
            {
                root=Prop.Show(shapes,name,parent,meshes.Near(kind),meshes.Far(kind));
                AddSolids(root.gameObject,definition,Vector3.zero);
            }
            root.SetPositionAndRotation(new Vector3(record.x,record.y,record.z),Rotation(record.yaw));
            if(definition.Warms)fires.Light(root);

            var piece=root.gameObject.AddComponent<StructurePiece>();
            piece.Initialize(record,leaf);
            built.Add(record.id,piece);
            groundChanged|=definition.CoversGround;
            return piece;
        }

        static void AddSolids(GameObject holder,PieceDefinition definition,Vector3 offset)
        {
            foreach(var solid in definition.Solids)
            {
                var collider=holder.AddComponent<BoxCollider>();
                collider.center=new Vector3(solid.X,solid.Y,solid.Z)+offset;
                collider.size=new Vector3(solid.HalfX,solid.HalfY,solid.HalfZ)*2;
            }
        }

        public void Remove(int id)
        {
            if(!built.TryGetValue(id,out var piece))return;
            built.Remove(id);
            groundChanged|=PieceCatalog.Get(piece.Kind).CoversGround;
            fires.PutOut(piece.transform);
            UnityEngine.Object.Destroy(piece.gameObject);
        }
    }
}
