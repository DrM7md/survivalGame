using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>Why a piece cannot go where the player is pointing.</summary>
    public enum PlacementIssue { None, OutOfReach, OutOfWorld, InWater, Uneven, Overlap, NeedsSupport, Blocked, LimitReached, CannotAfford, FireUnderThatch }

    /// <summary>
    /// Where the player is pointing while building. It is a ray and the spot it lands on, which
    /// a mouse, a touch screen and a gamepad can all provide.
    /// </summary>
    public struct BuildAim
    {
        /// <summary>The spot the view ray lands on.</summary>
        public float X,Y,Z;
        /// <summary>Unit direction of the view ray.</summary>
        public float DirectionX,DirectionY,DirectionZ;
        /// <summary>Which way the builder faces, in degrees; a freely placed piece is turned to match.</summary>
        public float Yaw;
        /// <summary>How many times the rotate key has been pressed.</summary>
        public int Turns;
        /// <summary>Where the builder stands.</summary>
        public float BuilderX,BuilderZ;
        /// <summary>The builder asks for free placement: sockets are ignored by every piece that can stand on its own.</summary>
        public bool Free;
    }

    /// <summary>Where a piece would go, and whether it may.</summary>
    public struct Placement
    {
        public PieceKind Kind;
        public float X,Y,Z,Yaw;
        /// <summary>Id of the piece that carries it, or <see cref="StructureRecord.OnGround"/>.</summary>
        public int On;
        /// <summary>Found its place on another piece's socket rather than freely.</summary>
        public bool Snapped;
        public PlacementIssue Issue;

        public bool Allowed=>Issue==PlacementIssue.None;
    }

    /// <summary>
    /// The rules of free building: where a piece goes for a given aim (snapped to a socket of a
    /// nearby piece when one is close, otherwise freely on the ground) and whether it may stand
    /// there. Engine-independent; the island's shape comes from <see cref="IslandShape"/>.
    /// </summary>
    public static class BuildRules
    {
        /// <summary>A socket this close to where the player is looking takes the piece.</summary>
        public const float SnapRadius=1.3f;
        // Sockets are measured from the spot the look lands on, pulled this far back towards the
        // viewer: of two sockets either side of a wall, the one on the side being looked at wins.
        const float LookBack=.5f;
        // Boxes may sink this far into each other before it counts as overlapping: neighbours that
        // meet at a corner share a little space. But only when the shared space is a stub no longer
        // than MaxSharedStub; two walls lying along each other overlap however slightly they touch.
        const float OverlapSlack=.14f,MaxSharedStub=.3f,Touching=.02f;
        const float FreeTurnStep=15,RotateKeyStep=45,QuarterTurn=90;
        // Only pieces this close to the aim are searched for sockets.
        const float SocketSearchRadius=6;
        const float DeckEdgeTolerance=.02f;

        /// <summary>The best place for a piece of this kind given where the player is pointing.</summary>
        public static Placement Resolve(PieceKind kind,BuildAim aim,IReadOnlyList<StructureRecord> pieces)
        {
            var definition=PieceCatalog.Get(kind);
            bool standsAlone=definition.Footing!=Footing.Carried;
            // A carried piece has nowhere to go but a socket, whatever the builder asks for.
            bool snaps=!aim.Free||!standsAlone;
            Placement snap=default;
            if(snaps&&FindSnap(definition,aim,pieces,true,out snap))return WithinReach(snap,aim);

            Placement free=standsAlone?Free(definition,aim,pieces):default;
            if(standsAlone&&free.Allowed)return WithinReach(free,aim);
            // Nothing valid: show the nearest socket anyway, so the player sees what is wrong with it.
            if(snaps&&FindSnap(definition,aim,pieces,false,out snap))return snap;
            if(standsAlone)return free;
            return new Placement{Kind=kind,X=aim.X,Y=aim.Y,Z=aim.Z,Yaw=FreeYaw(aim),On=StructureRecord.OnGround,Issue=PlacementIssue.NeedsSupport};
        }

        /// <summary>Whether a piece may stand at this pose among the pieces already built.</summary>
        public static PlacementIssue Check(PieceKind kind,float x,float y,float z,float yaw,int on,IReadOnlyList<StructureRecord> pieces)
        {
            if(!Finite(x)||!Finite(y)||!Finite(z)||!Finite(yaw)||Math.Abs(x)>Balance.WorldLimit||Math.Abs(z)>Balance.WorldLimit)
                return PlacementIssue.OutOfWorld;
            var definition=PieceCatalog.Get(kind);

            if(on!=StructureRecord.OnGround)
            {
                if(!Carries(Find(pieces,on),kind,pieces))return PlacementIssue.NeedsSupport;
            }
            else
            {
                if(definition.Footing==Footing.Carried)return PlacementIssue.NeedsSupport;
                PlacementIssue ground=CheckGround(definition,x,y,z,yaw,pieces);
                if(ground!=PlacementIssue.None)return ground;
            }
            foreach(var other in pieces)
            {
                var otherDefinition=PieceCatalog.Get((PieceKind)other.kind);
                if(definition.Warms&&otherDefinition.Shelters&&ThatchOverFire(otherDefinition.Bounds,other.x,other.y,other.z,other.yaw,x,y,z))return PlacementIssue.FireUnderThatch;
                if(definition.Shelters&&otherDefinition.Warms&&ThatchOverFire(definition.Bounds,x,y,z,yaw,other.x,other.y,other.z))return PlacementIssue.FireUnderThatch;
                if(definition.Inset&&other.id==on)continue;
                if(Overlaps(definition.Bounds,x,y,z,yaw,other))return PlacementIssue.Overlap;
            }
            return PlacementIssue.None;
        }

        /// <summary>
        /// Whether a ground-standing piece has its footing on this foundation's deck, so that the
        /// foundation cannot be taken away from under it.
        /// </summary>
        public static bool StandsOn(StructureRecord piece,StructureRecord foundation)
        {
            if(piece==foundation||piece.on!=StructureRecord.OnGround||foundation.kind!=(int)PieceKind.Foundation)return false;
            if(PieceCatalog.Get((PieceKind)piece.kind).Footing!=Footing.Surface||Math.Abs(piece.y-foundation.y)>DeckEdgeTolerance)return false;
            return Within(PieceCatalog.Get(PieceKind.Foundation).Bounds,foundation.x,foundation.z,foundation.yaw,piece.x,piece.z,DeckEdgeTolerance);
        }

        /// <summary>The top of the foundation deck covering this spot, or the ground when there is none.</summary>
        public static float SurfaceHeight(float x,float z,IReadOnlyList<StructureRecord> pieces)
        {
            float height=IslandShape.Height(x,z);
            Box deck=PieceCatalog.Get(PieceKind.Foundation).Bounds;
            foreach(var piece in pieces)
            {
                if(piece.kind!=(int)PieceKind.Foundation||piece.y<height)continue;
                if(Within(deck,piece.x,piece.z,piece.yaw,x,z,DeckEdgeTolerance))height=piece.y;
            }
            return height;
        }

        /// <summary>Whether this spot is under a piece of the given footprint, such as a roof.</summary>
        public static bool Covers(StructureRecord piece,float x,float z)
        {
            return Within(PieceCatalog.Get((PieceKind)piece.kind).Bounds,piece.x,piece.z,piece.yaw,x,z,0);
        }

        // Whether a spot lies within the footprint of a box standing at a pose, grown by a margin.
        static bool Within(Box bounds,float pieceX,float pieceZ,float pieceYaw,float x,float z,float margin)
        {
            Rotate(x-pieceX,z-pieceZ,-pieceYaw,out float localX,out float localZ);
            return Math.Abs(localX-bounds.X)<=bounds.HalfX+margin&&Math.Abs(localZ-bounds.Z)<=bounds.HalfZ+margin;
        }

        // Thatch burns: a roof may not hang over any part of a fire's ring that is close below it.
        static bool ThatchOverFire(Box roof,float roofX,float roofY,float roofZ,float roofYaw,float fireX,float fireY,float fireZ)
        {
            float above=roofY-fireY;
            return above>0&&above<Balance.FireClearance&&Within(roof,roofX,roofZ,roofYaw,fireX,fireZ,PieceCatalog.CampfireRadius);
        }

        public static StructureRecord Find(IReadOnlyList<StructureRecord> pieces,int id)
        {
            foreach(var piece in pieces)
                if(piece.id==id)return piece;
            return null;
        }

        // ---------- Snapping ----------

        // The socket nearest to the look that takes this kind. With onlyAllowed set, sockets where
        // the piece may not stand are passed over.
        static bool FindSnap(PieceDefinition definition,BuildAim aim,IReadOnlyList<StructureRecord> pieces,bool onlyAllowed,out Placement best)
        {
            best=default;
            float bestScore=SnapRadius;
            bool found=false;
            foreach(var host in pieces)
            {
                float apartX=host.x-aim.X,apartZ=host.z-aim.Z;
                if(apartX*apartX+apartZ*apartZ>SocketSearchRadius*SocketSearchRadius)continue;
                foreach(var socket in PieceCatalog.Get((PieceKind)host.kind).Sockets)
                {
                    if(!socket.Takes(definition.Kind))continue;
                    ToWorld(host,socket.X,socket.Z,out float x,out float z);
                    float y=host.y+socket.Y;
                    // Of two sockets at the same spot, the one that holds the piece up wins.
                    float score=DistanceToLook(aim,x,y,z)+(socket.Carries?0:.001f);
                    if(score>=bestScore)continue;

                    float yaw=host.yaw+socket.Yaw+(definition.TurnsWhenSnapped?aim.Turns*QuarterTurn:0);
                    int on=socket.Carries?host.id:StructureRecord.OnGround;
                    PlacementIssue issue=Check(definition.Kind,x,y,z,yaw,on,pieces);
                    if(onlyAllowed&&issue!=PlacementIssue.None)continue;
                    bestScore=score;
                    found=true;
                    best=new Placement{Kind=definition.Kind,X=x,Y=y,Z=z,Yaw=Wrap(yaw),On=on,Snapped=true,Issue=issue};
                }
            }
            return found;
        }

        static float DistanceToLook(BuildAim aim,float x,float y,float z)
        {
            float offsetX=x-aim.X,offsetY=y-aim.Y,offsetZ=z-aim.Z;
            float back=-(offsetX*aim.DirectionX+offsetY*aim.DirectionY+offsetZ*aim.DirectionZ);
            back=Math.Max(0,Math.Min(LookBack,back));
            offsetX+=aim.DirectionX*back;
            offsetY+=aim.DirectionY*back;
            offsetZ+=aim.DirectionZ*back;
            return MathF.Sqrt(offsetX*offsetX+offsetY*offsetY+offsetZ*offsetZ);
        }

        // ---------- Free placement ----------

        static Placement Free(PieceDefinition definition,BuildAim aim,IReadOnlyList<StructureRecord> pieces)
        {
            float yaw=FreeYaw(aim);
            float highest=float.MinValue;
            for(int sample=0;sample<GroundSamples;sample++)
            {
                GroundSample(definition,aim.X,aim.Z,yaw,sample,out float x,out float z);
                highest=Math.Max(highest,GroundUnder(definition,x,z,pieces));
            }
            float y=highest+definition.Rise;
            return new Placement
            {
                Kind=definition.Kind,X=aim.X,Y=y,Z=aim.Z,Yaw=yaw,On=StructureRecord.OnGround,
                Issue=Check(definition.Kind,aim.X,y,aim.Z,yaw,StructureRecord.OnGround,pieces),
            };
        }

        static float FreeYaw(BuildAim aim)
        {
            return Wrap(MathF.Round(aim.Yaw/FreeTurnStep)*FreeTurnStep+aim.Turns*RotateKeyStep);
        }

        static Placement WithinReach(Placement placement,BuildAim aim)
        {
            float apartX=placement.X-aim.BuilderX,apartZ=placement.Z-aim.BuilderZ;
            if(placement.Allowed&&apartX*apartX+apartZ*apartZ>Balance.BuildReach*Balance.BuildReach)placement.Issue=PlacementIssue.OutOfReach;
            return placement;
        }

        // ---------- Ground ----------

        // The ground is sampled under the middle and the four corners of a piece's footprint.
        const int GroundSamples=5;

        static void GroundSample(PieceDefinition definition,float x,float z,float yaw,int sample,out float sampleX,out float sampleZ)
        {
            Box bounds=definition.Bounds;
            float localX=bounds.X,localZ=bounds.Z;
            if(sample>0)
            {
                localX+=(sample%2==0?-1:1)*bounds.HalfX;
                localZ+=(sample>2?-1:1)*bounds.HalfZ;
            }
            Rotate(localX,localZ,yaw,out float turnedX,out float turnedZ);
            sampleX=x+turnedX;
            sampleZ=z+turnedZ;
        }

        static float GroundUnder(PieceDefinition definition,float x,float z,IReadOnlyList<StructureRecord> pieces)
        {
            return definition.Footing==Footing.Surface?SurfaceHeight(x,z,pieces):IslandShape.Height(x,z);
        }

        static PlacementIssue CheckGround(PieceDefinition definition,float x,float y,float z,float yaw,IReadOnlyList<StructureRecord> pieces)
        {
            float lowest=float.MaxValue,highest=float.MinValue;
            for(int sample=0;sample<GroundSamples;sample++)
            {
                GroundSample(definition,x,z,yaw,sample,out float sampleX,out float sampleZ);
                if(IslandShape.Height(sampleX,sampleZ)<Balance.BuildDryHeight)return PlacementIssue.InWater;
                float ground=GroundUnder(definition,sampleX,sampleZ,pieces);
                lowest=Math.Min(lowest,ground);
                highest=Math.Max(highest,ground);
            }
            // Too high above the ground it would hang in the air; too low it would be buried.
            if(y-lowest>definition.MaxDrop+Tolerance||highest-y>definition.MaxBury+Tolerance)return PlacementIssue.Uneven;
            return PlacementIssue.None;
        }

        const float Tolerance=.001f;

        // ---------- Support ----------

        // A host holds a piece up when it has a carrying socket for it. Roof panels may hang one
        // panel out from a panel that itself rests on something solid, and no further.
        static bool Carries(StructureRecord host,PieceKind kind,IReadOnlyList<StructureRecord> pieces)
        {
            if(host==null)return false;
            bool offered=false;
            foreach(var socket in PieceCatalog.Get((PieceKind)host.kind).Sockets)
                offered|=socket.Carries&&socket.Takes(kind);
            if(!offered)return false;
            if(host.kind!=(int)PieceKind.Roof)return true;
            var below=Find(pieces,host.on);
            return below!=null&&below.kind!=(int)PieceKind.Roof;
        }

        // ---------- Overlap ----------

        static bool Overlaps(Box bounds,float x,float y,float z,float yaw,StructureRecord other)
        {
            Box otherBounds=PieceCatalog.Get((PieceKind)other.kind).Bounds;
            float centreY=y+bounds.Y,otherY=other.y+otherBounds.Y;
            if(bounds.HalfY+otherBounds.HalfY-Math.Abs(centreY-otherY)<=OverlapSlack)return false;

            Rotate(bounds.X,bounds.Z,yaw,out float offsetX,out float offsetZ);
            Rotate(otherBounds.X,otherBounds.Z,other.yaw,out float otherOffsetX,out float otherOffsetZ);
            float apartX=other.x+otherOffsetX-x-offsetX,apartZ=other.z+otherOffsetZ-z-offsetZ;
            // How deep the two rectangles reach into each other along each of their four edge
            // directions: the shallowest and the deepest of those say how they meet.
            float shallowest=float.MaxValue,deepest=float.MinValue;
            for(int axis=0;axis<4;axis++)
            {
                float depth=Depth(bounds,yaw,otherBounds,other.yaw,apartX,apartZ,(axis<2?yaw:other.yaw)+axis%2*QuarterTurn);
                shallowest=Math.Min(shallowest,depth);
                deepest=Math.Max(deepest,depth);
            }
            return shallowest>OverlapSlack||(shallowest>Touching&&deepest>MaxSharedStub);
        }

        // How far two rectangles reach into each other along an axis; negative when they are apart.
        static float Depth(Box a,float yawA,Box b,float yawB,float apartX,float apartZ,float axisYaw)
        {
            Rotate(1,0,axisYaw,out float axisX,out float axisZ);
            return Extent(a,yawA,axisX,axisZ)+Extent(b,yawB,axisX,axisZ)-Math.Abs(apartX*axisX+apartZ*axisZ);
        }

        // Half the length of a box's shadow on an axis.
        static float Extent(Box box,float yaw,float axisX,float axisZ)
        {
            Rotate(1,0,yaw,out float alongX,out float alongZ);
            Rotate(0,1,yaw,out float acrossX,out float acrossZ);
            return box.HalfX*Math.Abs(alongX*axisX+alongZ*axisZ)+box.HalfZ*Math.Abs(acrossX*axisX+acrossZ*axisZ);
        }

        // ---------- Geometry ----------

        /// <summary>Turns a point about the vertical axis the way the engine turns a piece: clockwise seen from above.</summary>
        public static void Rotate(float x,float z,float yaw,out float turnedX,out float turnedZ)
        {
            float radians=yaw*MathF.PI/180,cos=MathF.Cos(radians),sin=MathF.Sin(radians);
            turnedX=x*cos+z*sin;
            turnedZ=-x*sin+z*cos;
        }

        static void ToWorld(StructureRecord piece,float localX,float localZ,out float x,out float z)
        {
            Rotate(localX,localZ,piece.yaw,out float turnedX,out float turnedZ);
            x=piece.x+turnedX;
            z=piece.z+turnedZ;
        }

        static float Wrap(float yaw)
        {
            yaw%=360;
            return yaw<0?yaw+360:yaw;
        }

        static bool Finite(float value){return !float.IsNaN(value)&&!float.IsInfinity(value);}
    }
}
