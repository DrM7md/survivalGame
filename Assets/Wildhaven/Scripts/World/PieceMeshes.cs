using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The look of every building piece: poles, planks and thatch a stranded person could cut and
    /// lash together. Each piece is one mesh with its colours on the vertices, so a whole base
    /// draws with the one shared material, and each is built twice from the same recipe: in full
    /// for up close, as a few boxes for the distance (and for weaker devices). The sizes come
    /// from <see cref="PieceCatalog"/>, so the picture always matches the rules.
    /// </summary>
    public sealed class PieceMeshes : IDisposable
    {
        const int Seed=3391,LogSides=6;
        const string Bark="#7A5740",BarkDark="#5E4433",Peeled="#9A7650",LightPlank="#C3A677",DarkPlank="#AA855D";
        const string Lashing="#CDB77E",Thatch="#B9A45E",ThatchDark="#A08A4C",ThatchPale="#C9B670",Frond="#7E9A4C",FrondDark="#69853F";
        const string Stone="#949185";
        static readonly string[] PoleColors={Bark,BarkDark,Peeled};
        static readonly string[] Straw={Thatch,ThatchDark,ThatchPale};
        // How far legs, poles and posts go on below a piece's base, so no gap shows on a slope.
        const float LegLength=1.5f,PoleRoot=.5f,PillarRoot=1.4f;
        const float PoleRadius=.1f,RoofOverhang=.14f;

        readonly Dictionary<PieceKind,Mesh> near=new Dictionary<PieceKind,Mesh>(),far=new Dictionary<PieceKind,Mesh>();
        readonly MeshBuilder builder=new MeshBuilder();
        readonly Mesh box,log,stone;
        System.Random random;

        /// <param name="lowDetail">For weaker devices: only the simple version of every piece is built.</param>
        public PieceMeshes(ShapeFactory shapes,bool lowDetail)
        {
            box=LowPolyMeshes.Box();
            log=LowPolyMeshes.Prism(LogSides,1,true);
            stone=shapes.Gem;
            foreach(var definition in PieceCatalog.All)
            {
                PieceKind kind=definition.Kind;
                Mesh simple=Build(kind,false);
                if(lowDetail){near.Add(kind,simple);continue;}
                near.Add(kind,Build(kind,true));
                far.Add(kind,simple);
            }
        }

        public Mesh Near(PieceKind kind){return near[kind];}

        /// <summary>The lighter version for the distance, or null when only one version was built.</summary>
        public Mesh Far(PieceKind kind){return far.TryGetValue(kind,out var mesh)?mesh:null;}

        public void Dispose()
        {
            foreach(var mesh in near.Values)UnityEngine.Object.Destroy(mesh);
            foreach(var mesh in far.Values)UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(box);
            UnityEngine.Object.Destroy(log);
        }

        Mesh Build(PieceKind kind,bool fine)
        {
            random=new System.Random(Seed+(int)kind);
            switch(kind)
            {
                case PieceKind.Foundation: Foundation(fine); break;
                case PieceKind.Wall: Wall(fine); break;
                case PieceKind.Doorway: Doorway(fine); break;
                case PieceKind.Roof: Roof(fine); break;
                case PieceKind.Pillar: Pillar(fine); break;
                case PieceKind.Beam: Beam(fine); break;
                case PieceKind.Campfire: Campfire(fine); break;
                case PieceKind.Bed: Bed(fine); break;
                case PieceKind.Door: Door(fine); break;
                case PieceKind.Crate: Crate(fine); break;
                default: throw new ArgumentOutOfRangeException(nameof(kind),kind,"No mesh recipe for this piece");
            }
            return builder.Build(kind+(fine?"":" (far)"));
        }

        // ---------- The pieces ----------

        // A deck of split planks on a log frame, on four legs.
        void Foundation(bool fine)
        {
            const float half=PieceCatalog.HalfCell,thickness=PieceCatalog.DeckThickness,legInset=.14f,plankThickness=.08f;
            const int planks=8;
            foreach(float x in new[]{-1f,1f})
                foreach(float z in new[]{-1f,1f})
                {
                    var top=new Vector3(x*(half-legInset),-plankThickness,z*(half-legInset));
                    if(fine)Log(top+Vector3.down*LegLength,top,.11f,BarkDark);
                    else Plank(top+Vector3.down*(LegLength/2),new Vector3(.2f,LegLength,.2f),BarkDark);
                }
            if(!fine)
            {
                Plank(new Vector3(0,-thickness/2,0),new Vector3(half*2,thickness,half*2),DarkPlank);
                return;
            }
            float width=half*2/planks;
            for(int plank=0;plank<planks;plank++)
                Plank(new Vector3(-half+width*(plank+.5f),-plankThickness/2,0),new Vector3(width-.02f,plankThickness,half*2),plank%2==0?LightPlank:DarkPlank,.06f);
            float frame=half-.09f,frameY=-thickness+.085f;
            foreach(float side in new[]{-1f,1f})
            {
                Log(new Vector3(-half,frameY,side*frame),new Vector3(half,frameY,side*frame),.085f,Bark);
                Log(new Vector3(side*frame,frameY,-half),new Vector3(side*frame,frameY,half),.085f,Bark);
            }
        }

        // A palisade of upright poles lashed to two rails.
        void Wall(bool fine)
        {
            Poles(fine,-PieceCatalog.HalfCell,PieceCatalog.HalfCell);
        }

        // The same palisade with the middle left open under a lintel of two logs.
        void Doorway(bool fine)
        {
            const float half=PieceCatalog.HalfCell,opening=PieceCatalog.DoorWidth/2,top=PieceCatalog.WallHeight,under=PieceCatalog.DoorHeight;
            Poles(fine,-half,-opening);
            Poles(fine,opening,half);
            float radius=(top-under)/4;
            if(!fine)
            {
                Plank(new Vector3(0,(top+under)/2,0),new Vector3(opening*2,top-under,PieceCatalog.WallThickness),Bark);
                return;
            }
            Log(new Vector3(-half,under+radius,0),new Vector3(half,under+radius,0),radius,Peeled);
            Log(new Vector3(-half,under+radius*3,0),new Vector3(half,under+radius*3,0),radius,Bark);
        }

        // Upright poles filling the stretch from one x to another, with their two rails.
        void Poles(bool fine,float from,float to)
        {
            const float height=PieceCatalog.WallHeight,thickness=PieceCatalog.WallThickness;
            float length=to-from,middle=(from+to)/2;
            if(fine)
            {
                int count=Mathf.Max(1,Mathf.RoundToInt(length/(PoleRadius*2)));
                float spacing=length/count;
                for(int pole=0;pole<count;pole++)
                {
                    float x=from+spacing*(pole+.5f);
                    Log(new Vector3(x,-PoleRoot,0),new Vector3(x,height+random.Range(-.07f,.03f),0),spacing/2*random.Range(.9f,1),random.Pick(PoleColors));
                }
            }
            else Plank(new Vector3(middle,(height-PoleRoot)/2,0),new Vector3(length,height+PoleRoot,thickness),Bark);
            foreach(float y in new[]{.55f,height-.5f})
                Plank(new Vector3(middle,y,0),new Vector3(length+.02f,.07f,thickness+.1f),Lashing);
        }

        // Rows of thatch on stick rafters, each row lapping over the one below so rain runs off.
        void Roof(bool fine)
        {
            const float half=PieceCatalog.HalfCell+RoofOverhang,rise=PieceCatalog.RoofThickness-.12f;
            const int rows=6;
            if(!fine)
            {
                Plank(new Vector3(0,PieceCatalog.RoofThickness/2,0),new Vector3(half*2,.14f,half*2),Thatch);
                return;
            }
            foreach(float x in new[]{-.8f,0,.8f})
                Log(new Vector3(x,.04f,-half+.05f),new Vector3(x,.04f+rise,half-.05f),.04f,Bark);
            float depth=half*2/rows;
            for(int row=0;row<rows;row++)
            {
                float along=(row+.5f)/rows;
                var centre=new Vector3(0,.11f+rise*along,-half+depth*(row+.5f));
                builder.Add(box,centre,Quaternion.Euler(-9,0,0),new Vector3(half*2-random.Range(0,.08f),.07f,depth*1.35f),Tint(Straw[row%Straw.Length],.05f));
            }
        }

        void Pillar(bool fine)
        {
            const float height=PieceCatalog.WallHeight,width=PieceCatalog.PillarWidth;
            if(fine)Log(new Vector3(0,-PillarRoot,0),new Vector3(0,height,0),width/2,Bark);
            else Plank(new Vector3(0,(height-PillarRoot)/2,0),new Vector3(width*.85f,height+PillarRoot,width*.85f),Bark);
        }

        // A log from post to post, bound on at both ends.
        void Beam(bool fine)
        {
            const float half=PieceCatalog.HalfCell,thickness=PieceCatalog.BeamThickness;
            if(fine)Log(new Vector3(-half,-thickness/2,0),new Vector3(half,-thickness/2,0),thickness/2,Peeled);
            else Plank(new Vector3(0,-thickness/2,0),new Vector3(half*2,thickness*.85f,thickness*.85f),Peeled);
            foreach(float x in new[]{-half+.2f,half-.2f})
                Plank(new Vector3(x,-thickness/2,0),new Vector3(.09f,thickness+.05f,thickness+.05f),Lashing);
        }

        // The ring of stones and the crossed logs; the flames are added by Campfires.
        void Campfire(bool fine)
        {
            const float ring=PieceCatalog.CampfireRadius-.05f;
            for(int i=0;i<9;i++)
                builder.Add(stone,new Vector3(Mathf.Sin(i*7)*ring,.15f,Mathf.Cos(i*7)*ring),Quaternion.identity,Vector3.one*.23f,ShapeFactory.Linear(Stone));
            for(int i=0;i<3;i++)
            {
                Vector3 along=Quaternion.Euler(0,i*60,0)*Vector3.right*.56f;
                Log(Vector3.up*.19f-along,Vector3.up*.19f+along,.105f,BarkDark);
            }
        }

        // A stick frame off the ground with a mat of fronds and a rolled-up pillow.
        void Bed(bool fine)
        {
            const float halfWidth=PieceCatalog.BedWidth/2,halfLength=PieceCatalog.BedLength/2,height=PieceCatalog.BedHeight;
            Plank(new Vector3(0,height-.08f,0),new Vector3(halfWidth*2-.06f,.1f,halfLength*2-.06f),FrondDark);
            if(!fine)return;
            foreach(float x in new[]{-halfWidth+.05f,halfWidth-.05f})
                Log(new Vector3(x,height-.16f,-halfLength),new Vector3(x,height-.16f,halfLength),.05f,Bark);
            foreach(float z in new[]{-halfLength+.12f,0,halfLength-.12f})
                Log(new Vector3(-halfWidth,height-.24f,z),new Vector3(halfWidth,height-.24f,z),.05f,BarkDark);
            const int fronds=7;
            float depth=halfLength*2/fronds;
            for(int frond=0;frond<fronds;frond++)
                Plank(new Vector3(0,height-.02f,-halfLength+depth*(frond+.5f)),new Vector3(halfWidth*2,.03f,depth*.8f),frond%2==0?Frond:FrondDark,.06f);
            Log(new Vector3(-halfWidth+.12f,height+.03f,halfLength-.22f),new Vector3(halfWidth-.12f,height+.03f,halfLength-.22f),.09f,ThatchPale);
        }

        // Upright split planks held by two battens and a brace, with a loop of rope to pull it by.
        void Door(bool fine)
        {
            const float gap=.03f,width=PieceCatalog.DoorWidth-gap*2,height=PieceCatalog.DoorHeight-gap*2,thickness=PieceCatalog.DoorThickness;
            const int planks=4;
            if(!fine)
            {
                Plank(Vector3.zero,new Vector3(width,height,thickness),DarkPlank);
                return;
            }
            float each=width/planks;
            for(int plank=0;plank<planks;plank++)
                Plank(new Vector3(-width/2+each*(plank+.5f),0,0),new Vector3(each-.015f,height,thickness*.6f),plank%2==0?LightPlank:DarkPlank,.06f);
            foreach(float y in new[]{-height*.32f,height*.32f})
                Plank(new Vector3(0,y,0),new Vector3(width-.04f,.11f,thickness),Bark);
            builder.Add(box,Vector3.zero,Quaternion.Euler(0,0,Mathf.Atan2(height*.64f,width-.1f)*Mathf.Rad2Deg),new Vector3(Mathf.Sqrt(height*height*.41f+width*width)-.12f,.09f,thickness*.9f),Tint(BarkDark,.05f));
            foreach(float z in new[]{-1f,1f})
                Plank(new Vector3(width/2-.12f,0,z*thickness*.6f),new Vector3(.05f,.2f,.05f),Lashing);
        }

        // A box of split planks on corner posts, with a lid and two bands of rope.
        void Crate(bool fine)
        {
            const float halfWidth=PieceCatalog.CrateWidth/2,halfDepth=PieceCatalog.CrateDepth/2,height=PieceCatalog.CrateHeight,lid=.07f,post=.07f;
            if(!fine)
            {
                Plank(new Vector3(0,height/2,0),new Vector3(halfWidth*2,height,halfDepth*2),DarkPlank);
                return;
            }
            const int boards=3;
            float board=(height-lid-.04f)/boards;
            for(int row=0;row<boards;row++)
            {
                float y=.04f+board*(row+.5f);
                string color=row%2==0?LightPlank:DarkPlank;
                foreach(float side in new[]{-1f,1f})
                {
                    Plank(new Vector3(0,y,side*(halfDepth-.03f)),new Vector3(halfWidth*2-.04f,board-.015f,.04f),color,.06f);
                    Plank(new Vector3(side*(halfWidth-.03f),y,0),new Vector3(.04f,board-.015f,halfDepth*2-.04f),color,.06f);
                }
            }
            Plank(new Vector3(0,.05f,0),new Vector3(halfWidth*2-.08f,.04f,halfDepth*2-.08f),DarkPlank);
            foreach(float x in new[]{-1f,1f})
                foreach(float z in new[]{-1f,1f})
                    Plank(new Vector3(x*(halfWidth-post/2),(height-lid)/2,z*(halfDepth-post/2)),new Vector3(post,height-lid,post),Bark);
            Plank(new Vector3(0,height-lid/2,0),new Vector3(halfWidth*2+.05f,lid,halfDepth*2+.05f),LightPlank,.04f);
            foreach(float x in new[]{-halfWidth*.55f,halfWidth*.55f})
                Plank(new Vector3(x,height/2+.005f,0),new Vector3(.06f,height+.02f,halfDepth*2+.07f),Lashing);
        }

        // ---------- Parts ----------

        // A sawn or split piece: a box, its colour varied a little so that neighbours differ.
        void Plank(Vector3 centre,Vector3 size,string color,float variation=0)
        {
            builder.Add(box,centre,Quaternion.identity,size,Tint(color,variation));
        }

        void Log(Vector3 from,Vector3 to,float radius,string color)
        {
            Vector3 along=to-from;
            builder.Add(log,(from+to)/2,Quaternion.FromToRotation(Vector3.up,along),new Vector3(radius*2,along.magnitude,radius*2),Tint(color,.05f));
        }

        Color Tint(string color,float variation)
        {
            Color tinted=ShapeFactory.Linear(color)*(1+random.Range(-variation,variation));
            tinted.a=1;
            return tinted;
        }
    }
}
