using System;

namespace Wildhaven
{
    /// <summary>
    /// The pieces a base is built from. The numbers are written into saves, so never renumber
    /// or reuse one; add new pieces at the end.
    /// </summary>
    public enum PieceKind { Foundation=0, Wall=1, Doorway=2, Roof=3, Pillar=4, Beam=5, Campfire=6, Bed=7, Door=8, Crate=9 }

    /// <summary>What holds a piece up.</summary>
    public enum Footing
    {
        /// <summary>Stands on the natural ground only.</summary>
        Ground,
        /// <summary>Stands on the ground or on the deck of a foundation.</summary>
        Surface,
        /// <summary>Has to rest on another piece.</summary>
        Carried,
    }

    /// <summary>A box in a piece's own space: its centre and half its size on each axis.</summary>
    public readonly struct Box
    {
        public readonly float X,Y,Z,HalfX,HalfY,HalfZ;

        public Box(float x,float y,float z,float halfX,float halfY,float halfZ)
        {
            X=x;Y=y;Z=z;
            HalfX=halfX;HalfY=halfY;HalfZ=halfZ;
        }
    }

    /// <summary>
    /// A place on a piece where another piece fits exactly. The offset and the turn are in the
    /// host's own space; <see cref="Carries"/> says the host holds the new piece up, so the new
    /// piece needs no ground under it and the host cannot be dismantled while it is there.
    /// </summary>
    public sealed class Socket
    {
        public readonly PieceKind[] Accepts;
        public readonly float X,Y,Z,Yaw;
        public readonly bool Carries;

        public Socket(float x,float y,float z,float yaw,bool carries,params PieceKind[] accepts)
        {
            X=x;Y=y;Z=z;
            Yaw=yaw;
            Carries=carries;
            Accepts=accepts;
        }

        public bool Takes(PieceKind kind){return Array.IndexOf(Accepts,kind)>=0;}
    }

    /// <summary>Everything the rules need to know about one kind of piece.</summary>
    public sealed class PieceDefinition
    {
        public PieceKind Kind;
        public ItemAmount[] Cost;
        /// <summary>The space the piece takes up, for the overlap test. Its footprint is also where the ground is sampled.</summary>
        public Box Bounds;
        /// <summary>The boxes that block movement. A doorway has three: two sides and a lintel.</summary>
        public Box[] Solids;
        public Socket[] Sockets=new Socket[0];
        public Footing Footing;
        /// <summary>Placed freely, the piece sits this far above the highest ground under it.</summary>
        public float Rise;
        /// <summary>How far the ground may lie below the piece, and how far it may rise above its base.</summary>
        public float MaxDrop,MaxBury;
        /// <summary>The rotate key turns it a quarter turn even when it is snapped (a roof's pitch).</summary>
        public bool TurnsWhenSnapped;
        /// <summary>Gives off warmth (a campfire); counted against <see cref="Balance.MaxFires"/>.</summary>
        public bool Warms;
        /// <summary>Keeps the weather off whoever stands under it.</summary>
        public bool Shelters;
        /// <summary>A wall of some kind; the shelter goal counts these.</summary>
        public bool Encloses;
        /// <summary>The survivor can sleep on it.</summary>
        public bool Sleepable;
        /// <summary>Opens and closes (a door); shut, it blocks the way.</summary>
        public bool Opens;
        /// <summary>Holds items (a crate).</summary>
        public bool Stores;
        /// <summary>Sits inside the piece that carries it (a door in its doorway), so sharing its space is no overlap.</summary>
        public bool Inset;
        /// <summary>Covers the ground it stands on, so no grass grows through it.</summary>
        public bool CoversGround;
    }

    /// <summary>
    /// The table of building pieces: sizes, costs and how they fit together. All pieces share one
    /// grid (<see cref="Cell"/> wide, <see cref="WallHeight"/> high) so that sockets line up.
    /// Tune costs and sizes here; the meshes in PieceMeshes read the same numbers.
    /// </summary>
    public static class PieceCatalog
    {
        /// <summary>Width of a foundation, a wall and a roof panel.</summary>
        public const float Cell=2;
        public const float HalfCell=Cell/2;
        public const float WallHeight=2.4f,WallThickness=.16f;
        public const float DeckThickness=.25f,PillarWidth=.24f,BeamThickness=.2f,RoofThickness=.4f;
        /// <summary>The opening of a doorway: its width, and the height of the lintel's underside.</summary>
        public const float DoorWidth=1.04f,DoorHeight=2.1f;
        public const float CampfireRadius=.7f,CampfireHeight=.45f;
        public const float BedWidth=.95f,BedLength=1.8f,BedHeight=.3f;
        public const float DoorThickness=.07f;
        public const float CrateWidth=1.1f,CrateDepth=.75f,CrateHeight=.7f;

        const PieceKind F=PieceKind.Foundation,W=PieceKind.Wall,D=PieceKind.Doorway,R=PieceKind.Roof,P=PieceKind.Pillar,B=PieceKind.Beam;

        public static readonly PieceDefinition[] All=
        {
            // The origin is the middle of the deck's top; legs reach down to uneven ground.
            new PieceDefinition
            {
                Kind=F,Cost=ItemCatalog.List((Item.Wood,4),(Item.Stone,2)),
                Bounds=new Box(0,-DeckThickness/2,0,HalfCell,DeckThickness/2,HalfCell),
                Footing=Footing.Ground,Rise=DeckThickness,MaxDrop=1.45f,MaxBury=-.05f,CoversGround=true,
                Sockets=Join(
                    Around(Cell,0,false,false,F),
                    Around(HalfCell,0,true,true,W,D),
                    Corners(HalfCell,0,true,P)),
            },
            // The origin of a wall is the middle of its foot; it runs along its own X axis.
            new PieceDefinition
            {
                Kind=W,Cost=ItemCatalog.List((Item.Wood,3),(Item.Sticks,2),(Item.Rope,1)),
                Bounds=WallBox(),Footing=Footing.Surface,MaxDrop=.45f,MaxBury=.25f,Encloses=true,
                Sockets=Join(WallSockets(),new[]{new Socket(0,WallHeight,0,0,true,W)}),
            },
            new PieceDefinition
            {
                Kind=D,Cost=ItemCatalog.List((Item.Wood,2),(Item.Sticks,2),(Item.Rope,1)),
                Bounds=WallBox(),Footing=Footing.Surface,MaxDrop=.45f,MaxBury=.25f,Encloses=true,
                Solids=new[]
                {
                    new Box(-(HalfCell+DoorWidth/2)/2,WallHeight/2,0,(HalfCell-DoorWidth/2)/2,WallHeight/2,WallThickness/2),
                    new Box((HalfCell+DoorWidth/2)/2,WallHeight/2,0,(HalfCell-DoorWidth/2)/2,WallHeight/2,WallThickness/2),
                    new Box(0,(WallHeight+DoorHeight)/2,0,DoorWidth/2,(WallHeight-DoorHeight)/2,WallThickness/2),
                },
                // The door hangs in the middle of the opening.
                Sockets=Join(WallSockets(),new[]{new Socket(0,DoorHeight/2,0,0,true,PieceKind.Door)}),
            },
            // A thatch panel; its origin is the middle of its underside, level with the wall tops.
            new PieceDefinition
            {
                Kind=R,Cost=ItemCatalog.List((Item.Sticks,4),(Item.Leaves,6),(Item.Rope,1)),
                Bounds=new Box(0,RoofThickness/2,0,HalfCell,RoofThickness/2,HalfCell),
                Footing=Footing.Carried,TurnsWhenSnapped=true,Shelters=true,
                Sockets=Around(Cell,0,true,false,R),
            },
            new PieceDefinition
            {
                Kind=P,Cost=ItemCatalog.List((Item.Wood,2)),
                Bounds=new Box(0,WallHeight/2,0,PillarWidth/2,WallHeight/2,PillarWidth/2),
                Footing=Footing.Surface,MaxDrop=1.3f,MaxBury=.3f,
                Sockets=Join(
                    Around(Cell,0,false,false,P),
                    Spokes(HalfCell,WallHeight,true,B),
                    Corners(HalfCell,WallHeight,true,R)),
            },
            // A beam's origin is the middle of its top, level with the wall tops; it runs along X.
            new PieceDefinition
            {
                Kind=B,Cost=ItemCatalog.List((Item.Wood,2),(Item.Rope,1)),
                Bounds=new Box(0,-BeamThickness/2,0,HalfCell,BeamThickness/2,BeamThickness/2),
                Footing=Footing.Carried,
                Sockets=new[]{new Socket(0,0,HalfCell,0,true,R),new Socket(0,0,-HalfCell,0,true,R)},
            },
            new PieceDefinition
            {
                Kind=PieceKind.Campfire,Cost=ItemCatalog.List((Item.Wood,4),(Item.Stone,2)),
                Bounds=new Box(0,CampfireHeight/2,0,CampfireRadius,CampfireHeight/2,CampfireRadius),
                Footing=Footing.Surface,MaxDrop=.45f,MaxBury=.25f,Warms=true,CoversGround=true,
            },
            // A bed lies along its own Z axis.
            new PieceDefinition
            {
                Kind=PieceKind.Bed,Cost=ItemCatalog.List((Item.Sticks,4),(Item.Leaves,8),(Item.Rope,1)),
                Bounds=new Box(0,BedHeight/2,0,BedWidth/2,BedHeight/2,BedLength/2),
                Footing=Footing.Surface,MaxDrop=.3f,MaxBury=.2f,Sleepable=true,CoversGround=true,
            },
            // A door leaf fills the opening of a doorway; its origin is the middle of that opening.
            new PieceDefinition
            {
                Kind=PieceKind.Door,Cost=ItemCatalog.List((Item.Wood,2),(Item.Sticks,2),(Item.Rope,1)),
                Bounds=new Box(0,0,0,DoorWidth/2,DoorHeight/2,DoorThickness/2),
                Footing=Footing.Carried,Opens=true,Inset=true,
            },
            // A lidded box of split planks; it stands on its base, long side along its own X axis.
            new PieceDefinition
            {
                Kind=PieceKind.Crate,Cost=ItemCatalog.List((Item.Wood,6),(Item.Sticks,2),(Item.Rope,1)),
                Bounds=new Box(0,CrateHeight/2,0,CrateWidth/2,CrateHeight/2,CrateDepth/2),
                Footing=Footing.Surface,MaxDrop=.3f,MaxBury=.2f,Stores=true,CoversGround=true,
            },
        };

        static PieceCatalog()
        {
            // A piece blocks movement with its whole bounds unless it says otherwise.
            foreach(var definition in All)
                if(definition.Solids==null)definition.Solids=new[]{definition.Bounds};
        }

        public static PieceDefinition Get(PieceKind kind)
        {
            foreach(var definition in All)
                if(definition.Kind==kind)return definition;
            throw new ArgumentOutOfRangeException(nameof(kind),kind,"No definition for this piece");
        }

        public static bool Known(int kind)
        {
            foreach(var definition in All)
                if((int)definition.Kind==kind)return true;
            return false;
        }

        // ---------- Shared shapes ----------

        static Box WallBox(){return new Box(0,WallHeight/2,0,HalfCell,WallHeight/2,WallThickness/2);}

        // What fits on any wall: the next wall along it or round the corner (standing on its own
        // footing), and a roof panel on either side of its top.
        static Socket[] WallSockets()
        {
            return new[]
            {
                new Socket(Cell,0,0,0,false,W,D),
                new Socket(-Cell,0,0,0,false,W,D),
                new Socket(HalfCell,0,HalfCell,90,false,W,D),
                new Socket(HalfCell,0,-HalfCell,90,false,W,D),
                new Socket(-HalfCell,0,HalfCell,90,false,W,D),
                new Socket(-HalfCell,0,-HalfCell,90,false,W,D),
                new Socket(0,WallHeight,HalfCell,0,true,R),
                new Socket(0,WallHeight,-HalfCell,0,true,R),
            };
        }

        // Four sockets, one on each side at this distance. With facing set, each is turned to
        // run along its side, as a wall on the edge of a foundation must.
        static Socket[] Around(float distance,float height,bool carries,bool facing,params PieceKind[] accepts)
        {
            return new[]
            {
                new Socket(0,height,distance,0,carries,accepts),
                new Socket(distance,height,0,facing?90:0,carries,accepts),
                new Socket(0,height,-distance,facing?180:0,carries,accepts),
                new Socket(-distance,height,0,facing?270:0,carries,accepts),
            };
        }

        // Four sockets for pieces that run outwards from the middle, as beams do from a pillar's top.
        static Socket[] Spokes(float distance,float height,bool carries,params PieceKind[] accepts)
        {
            return new[]
            {
                new Socket(distance,height,0,0,carries,accepts),
                new Socket(-distance,height,0,0,carries,accepts),
                new Socket(0,height,distance,90,carries,accepts),
                new Socket(0,height,-distance,90,carries,accepts),
            };
        }

        static Socket[] Corners(float distance,float height,bool carries,params PieceKind[] accepts)
        {
            return new[]
            {
                new Socket(distance,height,distance,0,carries,accepts),
                new Socket(distance,height,-distance,0,carries,accepts),
                new Socket(-distance,height,-distance,0,carries,accepts),
                new Socket(-distance,height,distance,0,carries,accepts),
            };
        }

        static Socket[] Join(params Socket[][] groups)
        {
            int count=0;
            foreach(var group in groups)count+=group.Length;
            var all=new Socket[count];
            int next=0;
            foreach(var group in groups)
            {
                group.CopyTo(all,next);
                next+=group.Length;
            }
            return all;
        }
    }
}
