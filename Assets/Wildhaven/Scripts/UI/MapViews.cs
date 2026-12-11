using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// The picture of the island with its markers on it, shared by the minimap and the full map.
    /// Markers are placed in percent of the picture, so the same layer works at any size.
    /// </summary>
    public sealed class MapLayer
    {
        readonly List<MapMarker> markers=new List<MapMarker>();
        readonly List<VisualElement> views=new List<VisualElement>();
        int signature=-1;

        public VisualElement Root {get;}
        /// <summary>The survivor's arrow on this layer, or null where the arrow is drawn elsewhere.</summary>
        public VisualElement Player {get;}
        public IReadOnlyList<MapMarker> Markers=>markers;

        public MapLayer(Texture2D picture,VisualElement parent,string classes,bool withPlayer)
        {
            Root=UiKit.Element("map-layer "+classes,parent);
            Root.style.backgroundImage=new StyleBackground(picture);
            if(!withPlayer)return;
            Player=UiKit.Element("map-player",Root);
            Player.Add(new VectorIcon(Glyph.Arrow,"map-player-icon"));
        }

        /// <summary>Rebuilds the markers when the island has changed: something built or taken down, a step of the quest done.</summary>
        public void Refresh(SurvivalRules rules,QuestProgress quest)
        {
            int now=rules.Structures.Count*7919+quest.Index;
            foreach(var piece in rules.Structures)now=now*31+piece.id;
            if(now==signature)return;
            signature=now;
            MapMarkers.Collect(rules,markers);
            bool hasGoal=MapMarkers.Goal(quest,markers,out float goalX,out float goalZ);
            foreach(var view in views)view.RemoveFromHierarchy();
            views.Clear();
            foreach(var marker in markers)
            {
                bool goal=hasGoal&&Mathf.Abs(marker.X-goalX)<.5f&&Mathf.Abs(marker.Z-goalZ)<.5f;
                views.Add(Marker(marker.Kind,marker.X,marker.Z,goal));
            }
            // The player's arrow stays on top of the markers.
            Player?.BringToFront();
        }

        VisualElement Marker(MarkerKind kind,float x,float z,bool goal)
        {
            var view=UiKit.Element("map-marker marker-"+kind.ToString().ToLowerInvariant()+(goal?" goal":""),Root);
            view.Add(new VectorIcon(Symbol(kind),"map-marker-icon"));
            Place(view,x,z);
            return view;
        }

        public static void Place(VisualElement element,float x,float z)
        {
            MapProjection.ToMap(x,z,out float u,out float v);
            element.style.left=Length.Percent(u*100);
            element.style.top=Length.Percent(v*100);
        }

        public static Glyph Symbol(MarkerKind kind)
        {
            switch(kind)
            {
                case MarkerKind.Fire: return Glyph.Flame;
                case MarkerKind.Shelter: return Glyph.Hut;
                case MarkerKind.Crate: return Glyph.Crate;
                default: return Glyph.Flag;
            }
        }

        public static TextId Name(MarkerKind kind)
        {
            switch(kind)
            {
                case MarkerKind.Fire: return TextId.MapFire;
                case MarkerKind.Shelter: return TextId.MapShelter;
                case MarkerKind.Crate: return TextId.MapCrate;
                default: return TextId.MapCamp;
            }
        }
    }

    /// <summary>
    /// The round minimap in the corner: north is always up, the island slides under a fixed
    /// centre where the survivor's arrow turns with his facing. A compass rim names the four
    /// directions, and the quest's goal is pinned to the rim when it lies beyond the edge.
    /// </summary>
    public sealed class MinimapView
    {
        /// <summary>Metres of island from the centre of the minimap to its edge.</summary>
        const float Reach=55;
        // Size of the round window in the stylesheet's pixels (see .minimap).
        const float Window=164,RimInset=10;

        readonly Texture2D picture;
        MapLayer layer;
        VisualElement arrow,pointer;
        float pixelsPerMetre;
        bool hasGoal;
        float goalX,goalZ;

        public MinimapView(Texture2D picture){this.picture=picture;}

        public void Build(VisualElement parent)
        {
            var frame=UiKit.Element("minimap-frame",parent);
            var window=UiKit.Element("minimap",frame);
            pixelsPerMetre=Window/2/Reach;
            layer=new MapLayer(picture,window,"minimap-layer",false);
            float size=IslandShape.HalfSize*2*pixelsPerMetre;
            layer.Root.style.width=size;
            layer.Root.style.height=size;
            UiKit.Element("minimap-vignette",window);
            frame.Add(new CompassRim());
            Letter(frame,TextId.CompassNorth,"north");
            Letter(frame,TextId.CompassEast,"east");
            Letter(frame,TextId.CompassSouth,"south");
            Letter(frame,TextId.CompassWest,"west");
            pointer=UiKit.Element("minimap-goal",frame);
            pointer.Add(new VectorIcon(Glyph.Flag,"minimap-goal-icon"));
            arrow=UiKit.Element("minimap-player",frame);
            arrow.Add(new VectorIcon(Glyph.Arrow,"map-player-icon"));
            var key=KeyCaps.Make(GameAction.OpenMap,frame,"minimap-key");
            key?.BringToFront();
        }

        static void Letter(VisualElement frame,TextId text,string where)
        {
            UiKit.Text(Loc.Get(text),"compass-letter "+where,frame);
        }

        public void Refresh(SurvivalRules rules,QuestProgress quest)
        {
            layer.Refresh(rules,quest);
            var markers=new List<MapMarker>(layer.Markers);
            hasGoal=MapMarkers.Goal(quest,markers,out goalX,out goalZ);
        }

        /// <summary>Call every frame: slides the island under the survivor and turns his arrow.</summary>
        public void Follow(Vector3 position,float yaw)
        {
            MapProjection.ToMap(position.x,position.z,out float u,out float v);
            float size=IslandShape.HalfSize*2*pixelsPerMetre;
            layer.Root.style.left=Window/2-u*size;
            layer.Root.style.top=Window/2-v*size;
            arrow.style.rotate=new Rotate(MapProjection.Heading(yaw));

            bool inside=MapProjection.OnRoundMap(position.x,position.z,goalX,goalZ,pixelsPerMetre,Window/2-RimInset,out float right,out float down);
            UiKit.Display(pointer,hasGoal&&!inside);
            if(hasGoal&&!inside)pointer.style.translate=new Translate(right,down);
        }
    }

    /// <summary>The thin compass ring round the minimap: a tick every 30 degrees, longer at the four directions.</summary>
    public sealed class CompassRim : VisualElement
    {
        static readonly CustomStyleProperty<Color> TickColor=new CustomStyleProperty<Color>("--rim-tick");
        Color tick=new Color(1,.92f,.75f,.6f);

        public CompassRim()
        {
            AddToClassList("compass-rim");
            pickingMode=PickingMode.Ignore;
            generateVisualContent+=Paint;
            RegisterCallback<CustomStyleResolvedEvent>(_=>{if(customStyle.TryGetValue(TickColor,out var color))tick=color;MarkDirtyRepaint();});
        }

        void Paint(MeshGenerationContext context)
        {
            var box=contentRect;
            float radius=Mathf.Min(box.width,box.height)/2;
            if(radius<4)return;
            var painter=context.painter2D;
            painter.strokeColor=tick;
            painter.lineCap=LineCap.Round;
            for(int i=0;i<12;i++)
            {
                if(i%3==0)continue;
                float angle=i*30*Mathf.Deg2Rad;
                var along=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
                painter.lineWidth=1.4f;
                painter.BeginPath();
                painter.MoveTo(box.center+along*(radius-6.5f));
                painter.LineTo(box.center+along*(radius-2.5f));
                painter.Stroke();
            }
        }
    }

    /// <summary>
    /// The map of the whole island, opened with the map key: the picture with every marker and
    /// the survivor's arrow, and a legend of what the markers mean.
    /// </summary>
    public sealed class WorldMapPanel
    {
        readonly Texture2D picture;
        VisualElement root;
        MapLayer layer;

        public bool IsOpen {get;private set;}

        public WorldMapPanel(Texture2D picture){this.picture=picture;}

        public void Build(VisualElement parent,System.Action close)
        {
            root=UiKit.Element("overlay",parent);
            var card=UiKit.Element("world-map panel-card",root);
            var header=UiKit.Line("panel-header",card);
            header.Add(new VectorIcon(Glyph.Map,"panel-header-icon"));
            UiKit.Text(Loc.Get(TextId.MapTitle),"panel-title",header);
            UiKit.Element("spacer",header);
            var closer=UiKit.Button(close,header,"chip chip-button line");
            KeyCaps.Make(GameAction.CloseMap,closer);
            UiKit.Text(Loc.Get(TextId.ActClose),"chip-label",closer);

            var body=UiKit.Line("world-map-body",card);
            var frame=UiKit.Element("world-map-frame",body);
            layer=new MapLayer(picture,frame,"world-map-layer",true);
            var legend=UiKit.Element("legend",body);
            Legend(legend,Glyph.Arrow,"legend-you",TextId.MapYou);
            foreach(MarkerKind kind in System.Enum.GetValues(typeof(MarkerKind)))
                Legend(legend,MapLayer.Symbol(kind),"marker-"+kind.ToString().ToLowerInvariant(),MapLayer.Name(kind));
            Legend(legend,Glyph.Flag,"marker-camp goal",TextId.MapGoal);
            UiKit.Element("spacer",legend);
            var compass=UiKit.Line("legend-compass",legend);
            compass.Add(new VectorIcon(Glyph.Compass,"legend-compass-icon"));
            UiKit.Text(Loc.Get(TextId.CompassNorth),"legend-north",compass);
            Show();
        }

        static void Legend(VisualElement legend,Glyph glyph,string classes,TextId text)
        {
            var row=UiKit.Line("legend-row",legend);
            var swatch=UiKit.Element("legend-swatch map-marker "+classes,row);
            swatch.Add(new VectorIcon(glyph,"map-marker-icon"));
            UiKit.Text(Loc.Get(text),"legend-label",row);
        }

        public void Open(){IsOpen=true;Show();}
        public void Close(){IsOpen=false;Show();}

        void Show(){UiKit.Display(root,IsOpen);}

        public void Refresh(SurvivalRules rules,QuestProgress quest)
        {
            if(IsOpen)layer.Refresh(rules,quest);
        }

        public void Follow(Vector3 position,float yaw)
        {
            if(!IsOpen)return;
            MapLayer.Place(layer.Player,position.x,position.z);
            layer.Player.style.rotate=new Rotate(MapProjection.Heading(yaw));
        }
    }
}
