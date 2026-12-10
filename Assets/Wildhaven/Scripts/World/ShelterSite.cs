using UnityEngine;

namespace Wildhaven
{
    /// <summary>The marked building plot and the shelter that grows on it piece by piece.</summary>
    public sealed class ShelterSite
    {
        /// <summary>How close the survivor must stand to build.</summary>
        public const float BuildReach=6;

        const string LightPlank="#C3A677",DarkPlank="#AA855D",Stake="#DBBC7A";
        // Shared wall geometry: planks stacked from PlankBase, walls WallOffset from the centre.
        const int PlanksPerWall=11;
        const float PlankBase=.4f,PlankStep=.24f,PlankHeight=.21f,PlankThickness=.18f;
        const float Width=3.5f,WallOffset=1.65f,WallCentreY=1.5f,WallHeight=2.8f;

        readonly ShapeFactory shapes;
        readonly Transform root;

        public Vector3 Position=>root.position;
        /// <summary>Just outside the doorway, where the survivor is moved so a new wall cannot trap them.</summary>
        public Vector3 EntrancePoint=>Position+new Vector3(0,.35f,3.8f);

        public ShelterSite(ShapeFactory shapes,Transform parent,Vector3 position)
        {
            this.shapes=shapes;
            root=new GameObject("Shelter • build piece by piece").transform;
            root.SetParent(parent);
            root.position=position;

            var stakes=new GameObject("Construction markers").transform;
            stakes.SetParent(root,false);
            foreach(float x in new[]{-1.8f,1.8f})
                foreach(float z in new[]{-1.8f,1.8f})
                    shapes.Primitive(PrimitiveType.Cube,stakes,new Vector3(x,.38f,z),new Vector3(.09f,.76f,.09f),Stake);
        }

        // ---------- Queries ----------

        /// <summary>Inside the walls, where a finished shelter protects from the cold.</summary>
        public bool Contains(Vector3 point){return WithinSquare(point,1.5f);}

        /// <summary>Too close to the plot for a campfire.</summary>
        public bool BlocksFire(Vector3 point){return WithinSquare(point,2.8f);}

        /// <summary>The trampled patch where no grass grows.</summary>
        public bool InClearing(Vector3 point)
        {
            // Literal bounds on purpose: world generation skips random draws here, so a
            // rounding difference would reshuffle the whole meadow.
            return Mathf.Abs(point.x)<2.2f&&point.z>-5.3f&&point.z<-.7f;
        }

        bool WithinSquare(Vector3 point,float halfSize)
        {
            return Mathf.Abs(point.x-Position.x)<halfSize&&Mathf.Abs(point.z-Position.z)<halfSize;
        }

        // ---------- Construction ----------

        /// <summary>Adds the piece at this position of <see cref="ShelterPlan"/>.</summary>
        public void AddPiece(int index)
        {
            if(index<0||index>=ShelterPlan.PieceCount)return;
            var piece=new GameObject("Piece "+(index+1)).transform;
            piece.SetParent(root,false);
            switch(index)
            {
                case 0: BuildFloor(piece); break;
                case 1: BuildWall(piece,new Vector3(0,0,-WallOffset),true); break;
                case 2: BuildWall(piece,new Vector3(-WallOffset,0,0),false); break;
                case 3: BuildWall(piece,new Vector3(WallOffset,0,0),false); break;
                case 4: BuildFront(piece); break;
                default: BuildRoof(piece); break;
            }
        }

        void BuildFloor(Transform piece)
        {
            for(int i=0;i<10;i++)Plank(piece,new Vector3(-1.55f+i*.345f,.12f,0),new Vector3(.33f,.18f,Width),i%2==0);
            Collider(piece,new Vector3(0,.12f,0),new Vector3(Width,.18f,Width));
        }

        // A wall runs along X when alongX is set, otherwise along Z.
        void BuildWall(Transform piece,Vector3 offset,bool alongX)
        {
            Vector3 plank=alongX?new Vector3(Width,PlankHeight,PlankThickness):new Vector3(PlankThickness,PlankHeight,Width);
            for(int i=0;i<PlanksPerWall;i++)Plank(piece,offset+Vector3.up*PlankY(i),plank,i%2==0);
            Vector3 size=alongX?new Vector3(Width,WallHeight,PlankThickness):new Vector3(PlankThickness,WallHeight,Width);
            Collider(piece,offset+Vector3.up*WallCentreY,size);
        }

        // The entrance stays open so the survivor can actually enter the shelter.
        void BuildFront(Transform piece)
        {
            const float sideX=1.23f,sideWidth=.98f,lintelWidth=1.5f;
            const int lintelFromPlank=8;
            for(int i=0;i<PlanksPerWall;i++)
            {
                float y=PlankY(i);
                bool light=i%2==0;
                Plank(piece,new Vector3(-sideX,y,WallOffset),new Vector3(sideWidth,PlankHeight,PlankThickness),light);
                Plank(piece,new Vector3(sideX,y,WallOffset),new Vector3(sideWidth,PlankHeight,PlankThickness),light);
                if(i>=lintelFromPlank)Plank(piece,new Vector3(0,y,WallOffset),new Vector3(lintelWidth,PlankHeight,PlankThickness),light);
            }
            Collider(piece,new Vector3(-sideX,WallCentreY,WallOffset),new Vector3(sideWidth,WallHeight,PlankThickness));
            Collider(piece,new Vector3(sideX,WallCentreY,WallOffset),new Vector3(sideWidth,WallHeight,PlankThickness));
        }

        void BuildRoof(Transform piece)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var slope=Quaternion.Euler(0,0,-side*24);
                Plank(piece,new Vector3(side*.93f,3.2f,0),new Vector3(2.12f,.16f,3.95f),true).localRotation=slope;
                for(int i=0;i<11;i++)
                    Plank(piece,new Vector3(side*.93f,3.3f,-1.8f+i*.36f),new Vector3(2.12f,.05f,.055f),false).localRotation=slope;
            }
        }

        static float PlankY(int index){return PlankBase+index*PlankStep;}

        Transform Plank(Transform piece,Vector3 position,Vector3 scale,bool light)
        {
            return shapes.Primitive(PrimitiveType.Cube,piece,position,scale,light?LightPlank:DarkPlank).transform;
        }

        static void Collider(Transform piece,Vector3 centre,Vector3 size)
        {
            var box=piece.gameObject.AddComponent<BoxCollider>();
            box.center=centre;
            box.size=size;
        }
    }
}
