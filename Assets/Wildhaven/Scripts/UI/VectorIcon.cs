using UnityEngine;
using UnityEngine.UIElements;

namespace Wildhaven
{
    /// <summary>The simple symbols of the HUD, each drawn from a few lines and curves.</summary>
    public enum Glyph
    {
        Heart,Food,Bolt,Hammer,Bag,Map,Sun,Moon,Check,Cross,Flame,Hut,Crate,Flag,Arrow,
        MouseLeft,MouseRight,Wheel,Rotate,Dismantle,Compass,Warning,Book,
    }

    /// <summary>
    /// A symbol drawn with UI Toolkit's vector painter, so it is crisp at any size and needs no
    /// picture files. It is painted in the element's text colour, which the stylesheet sets, so a
    /// class change (selected, lacking, low) recolours it like any text. The shapes are designed
    /// on a 24 by 24 grid and scaled to the element's size.
    /// </summary>
    public sealed class VectorIcon : VisualElement
    {
        // Declaring a custom property makes the element hear about every restyle, so a class
        // change that alters its colour also repaints it.
        static readonly CustomStyleProperty<float> Marker=new CustomStyleProperty<float>("--icon");
        const float Grid=24;

        Glyph glyph;
        Painter2D painter;
        float scale,turn;
        Vector2 offset;

        public VectorIcon(Glyph glyph,string classes=null)
        {
            this.glyph=glyph;
            pickingMode=PickingMode.Ignore;
            AddToClassList("icon");
            if(classes!=null)UiKit.AddClasses(this,classes);
            generateVisualContent+=Paint;
            RegisterCallback<CustomStyleResolvedEvent>(_=>MarkDirtyRepaint());
        }

        public Glyph Glyph
        {
            get=>glyph;
            set{if(glyph==value)return;glyph=value;MarkDirtyRepaint();}
        }

        void Paint(MeshGenerationContext context)
        {
            var box=contentRect;
            if(box.width<1||box.height<1)return;
            painter=context.painter2D;
            scale=Mathf.Min(box.width,box.height)/Grid;
            offset=new Vector2((box.width-Grid*scale)/2,(box.height-Grid*scale)/2);
            turn=0;
            Color ink=resolvedStyle.color;
            painter.fillColor=ink;
            painter.strokeColor=ink;
            painter.lineJoin=LineJoin.Round;
            painter.lineCap=LineCap.Round;
            painter.lineWidth=2.1f*scale;
            Draw(glyph);
        }

        // ---------- Drawing on the 24-unit grid ----------

        Vector2 P(float x,float y)
        {
            if(turn!=0)
            {
                float radians=turn*Mathf.Deg2Rad,cos=Mathf.Cos(radians),sin=Mathf.Sin(radians);
                float dx=x-12,dy=y-12;
                x=12+dx*cos-dy*sin;
                y=12+dx*sin+dy*cos;
            }
            return offset+new Vector2(x,y)*scale;
        }

        void Polygon(params float[] points)
        {
            painter.BeginPath();
            painter.MoveTo(P(points[0],points[1]));
            for(int i=2;i<points.Length;i+=2)painter.LineTo(P(points[i],points[i+1]));
            painter.ClosePath();
            painter.Fill();
        }

        void Polyline(params float[] points)
        {
            painter.BeginPath();
            painter.MoveTo(P(points[0],points[1]));
            for(int i=2;i<points.Length;i+=2)painter.LineTo(P(points[i],points[i+1]));
            painter.Stroke();
        }

        void Disc(float x,float y,float radius)
        {
            painter.BeginPath();
            painter.Arc(P(x,y),radius*scale,0,360);
            painter.ClosePath();
            painter.Fill();
        }

        void Ring(float x,float y,float radius)
        {
            painter.BeginPath();
            painter.Arc(P(x,y),radius*scale,0,360);
            painter.ClosePath();
            painter.Stroke();
        }

        void RoundBox(float left,float top,float right,float bottom,float radius,bool fill)
        {
            painter.BeginPath();
            painter.MoveTo(P(left+radius,top));
            painter.LineTo(P(right-radius,top));
            painter.ArcTo(P(right,top),P(right,top+radius),radius*scale);
            painter.LineTo(P(right,bottom-radius));
            painter.ArcTo(P(right,bottom),P(right-radius,bottom),radius*scale);
            painter.LineTo(P(left+radius,bottom));
            painter.ArcTo(P(left,bottom),P(left,bottom-radius),radius*scale);
            painter.LineTo(P(left,top+radius));
            painter.ArcTo(P(left,top),P(left+radius,top),radius*scale);
            painter.ClosePath();
            if(fill)painter.Fill();
            else painter.Stroke();
        }

        void Draw(Glyph shape)
        {
            switch(shape)
            {
                case Glyph.Heart:
                    painter.BeginPath();
                    painter.MoveTo(P(12,21));
                    painter.LineTo(P(4,13));
                    painter.Arc(P(7.6f,8.8f),5f*scale,135,330);
                    painter.LineTo(P(12,7.3f));
                    painter.Arc(P(16.4f,8.8f),5f*scale,210,405);
                    painter.ClosePath();
                    painter.Fill();
                    break;
                case Glyph.Food:
                    Disc(9.4f,14.6f,6.4f);
                    Disc(14.6f,14.6f,6.4f);
                    painter.lineWidth=1.8f*scale;
                    Polyline(12,9,12.8f,4.2f);
                    painter.BeginPath();
                    painter.MoveTo(P(13.4f,6.2f));
                    painter.QuadraticCurveTo(P(17,2.4f),P(20.4f,4.6f));
                    painter.QuadraticCurveTo(P(17.6f,8.4f),P(13.4f,6.2f));
                    painter.Fill();
                    break;
                case Glyph.Bolt:
                    Polygon(14.5f,1.5f,4.5f,13.8f,11,13.8f,9.2f,22.5f,19.5f,9.6f,13,9.6f);
                    break;
                case Glyph.Hammer:
                    turn=-38;
                    RoundBox(10.4f,9,13.6f,22.5f,1.4f,true);
                    Polygon(5,3.4f,15.5f,3.4f,18.6f,5.2f,18.6f,8.8f,15.5f,10,5,10);
                    break;
                case Glyph.Bag:
                    RoundBox(4.5f,7.5f,19.5f,21.5f,3.5f,true);
                    painter.lineWidth=2.2f*scale;
                    painter.BeginPath();
                    painter.Arc(P(12,7.6f),4.2f*scale,180,360);
                    painter.Stroke();
                    break;
                case Glyph.Map:
                    painter.lineWidth=1.9f*scale;
                    painter.BeginPath();
                    painter.MoveTo(P(3,5.5f));painter.LineTo(P(9,3.5f));painter.LineTo(P(15,5.5f));painter.LineTo(P(21,3.5f));
                    painter.LineTo(P(21,18.5f));painter.LineTo(P(15,20.5f));painter.LineTo(P(9,18.5f));painter.LineTo(P(3,20.5f));
                    painter.ClosePath();
                    painter.Stroke();
                    Polyline(9,3.5f,9,18.5f);
                    Polyline(15,5.5f,15,20.5f);
                    break;
                case Glyph.Sun:
                    Disc(12,12,4.6f);
                    painter.lineWidth=2*scale;
                    for(int i=0;i<8;i++)
                    {
                        float angle=i*45*Mathf.Deg2Rad,cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);
                        Polyline(12+cos*7.4f,12+sin*7.4f,12+cos*10,12+sin*10);
                    }
                    break;
                case Glyph.Moon:
                    MoonShape(painter,P(12,12),9*scale,.28f,false);
                    break;
                case Glyph.Check:
                    painter.lineWidth=3*scale;
                    Polyline(5,12.5f,10,17.5f,19.5f,6.5f);
                    break;
                case Glyph.Cross:
                    painter.lineWidth=2.8f*scale;
                    Polyline(6,6,18,18);
                    Polyline(18,6,6,18);
                    break;
                case Glyph.Flame:
                    painter.BeginPath();
                    painter.MoveTo(P(12.5f,1.8f));
                    painter.BezierCurveTo(P(15,7),P(19.5f,10),P(19.5f,15));
                    painter.BezierCurveTo(P(19.5f,19.5f),P(16,22.4f),P(12,22.4f));
                    painter.BezierCurveTo(P(8,22.4f),P(4.5f,19.5f),P(4.5f,15.2f));
                    painter.BezierCurveTo(P(4.5f,11.6f),P(7,9.6f),P(8.4f,7.6f));
                    painter.BezierCurveTo(P(9,10.4f),P(10.4f,11.6f),P(11.2f,11.6f));
                    painter.BezierCurveTo(P(11,8.4f),P(11,5),P(12.5f,1.8f));
                    painter.Fill();
                    break;
                case Glyph.Hut:
                    Polygon(1.8f,12.6f,12,3,22.2f,12.6f,19.6f,12.6f,12,5.8f,4.4f,12.6f);
                    painter.BeginPath();
                    painter.MoveTo(P(5.6f,12));painter.LineTo(P(12,6.6f));painter.LineTo(P(18.4f,12));
                    painter.LineTo(P(18.4f,21));painter.LineTo(P(14.2f,21));painter.LineTo(P(14.2f,15.2f));
                    painter.LineTo(P(9.8f,15.2f));painter.LineTo(P(9.8f,21));painter.LineTo(P(5.6f,21));
                    painter.ClosePath();
                    painter.Fill();
                    break;
                case Glyph.Crate:
                    painter.lineWidth=2*scale;
                    RoundBox(3.5f,5,20.5f,20,1.5f,false);
                    Polyline(3.5f,10,20.5f,10);
                    Polyline(6.5f,10.5f,17.5f,19.5f);
                    break;
                case Glyph.Flag:
                    Polyline(6,3,6,22);
                    Polygon(6.5f,3.4f,19.5f,7.6f,6.5f,12.2f);
                    break;
                case Glyph.Arrow:
                    Polygon(12,1.8f,20.2f,21.2f,12,16.6f,3.8f,21.2f);
                    break;
                case Glyph.MouseLeft:
                case Glyph.MouseRight:
                case Glyph.Wheel:
                    painter.lineWidth=1.8f*scale;
                    RoundBox(5.5f,2,18.5f,22,6.5f,false);
                    Polyline(5.5f,10,18.5f,10);
                    if(shape==Glyph.Wheel){RoundBox(10.8f,4.6f,13.2f,8.6f,1.2f,true);break;}
                    Polyline(12,2.4f,12,10);
                    bool left=shape==Glyph.MouseLeft;
                    painter.BeginPath();
                    painter.MoveTo(P(12,10));
                    painter.LineTo(P(12,2));
                    painter.Arc(P(12,8.5f),6.5f*scale,270,left?180:360,left?ArcDirection.CounterClockwise:ArcDirection.Clockwise);
                    painter.LineTo(P(left?5.5f:18.5f,10));
                    painter.ClosePath();
                    painter.Fill();
                    break;
                case Glyph.Rotate:
                    painter.lineWidth=2.4f*scale;
                    painter.BeginPath();
                    painter.Arc(P(12,12.5f),7.2f*scale,-40,215);
                    painter.Stroke();
                    Polygon(14.6f,2.6f,21.6f,6.2f,15,10.6f);
                    break;
                case Glyph.Dismantle:
                    painter.lineWidth=2.2f*scale;
                    turn=-30;
                    RoundBox(3,9,10.5f,15,1,false);
                    RoundBox(13.5f,9,21,15,1,false);
                    turn=0;
                    Polyline(12,2.5f,12,5.5f);
                    Polyline(12,18.5f,12,21.5f);
                    break;
                case Glyph.Compass:
                    painter.lineWidth=1.8f*scale;
                    Ring(12,12,9.5f);
                    Polygon(12,4.5f,14.4f,12,12,19.5f,9.6f,12);
                    break;
                case Glyph.Warning:
                    painter.lineWidth=2*scale;
                    painter.BeginPath();
                    painter.MoveTo(P(12,3));painter.LineTo(P(22,20.5f));painter.LineTo(P(2,20.5f));
                    painter.ClosePath();
                    painter.Stroke();
                    Polyline(12,9.5f,12,14.5f);
                    Disc(12,17.6f,1.2f);
                    break;
                case Glyph.Book:
                    painter.lineWidth=1.9f*scale;
                    painter.BeginPath();
                    painter.MoveTo(P(12,6));
                    painter.QuadraticCurveTo(P(7,3.6f),P(2.5f,4.6f));
                    painter.LineTo(P(2.5f,19));
                    painter.QuadraticCurveTo(P(7,18),P(12,20.4f));
                    painter.QuadraticCurveTo(P(17,18),P(21.5f,19));
                    painter.LineTo(P(21.5f,4.6f));
                    painter.QuadraticCurveTo(P(17,3.6f),P(12,6));
                    painter.LineTo(P(12,20.4f));
                    painter.Stroke();
                    break;
            }
        }

        /// <summary>
        /// The lit part of the moon: a half disc on the lit side and, across the middle, half an
        /// ellipse whose width follows the phase (a crescent bites into the half disc, a gibbous
        /// moon bulges past it). Shared with the day dial, which shows the real phase.
        /// </summary>
        /// <param name="lit">Share of the face lit, 0 to 1.</param>
        /// <param name="waxing">Lit on the right, as the moon grows; on the left as it wanes.</param>
        public static void MoonShape(Painter2D painter,Vector2 centre,float radius,float lit,bool waxing)
        {
            if(lit<.02f)return;
            float side=waxing?1:-1;
            // The terminator's half-width: positive bulges into the dark side (gibbous).
            float terminator=radius*(2*lit-1);
            const float Bezier=.5523f;
            Vector2 top=centre+new Vector2(0,-radius),bottom=centre+new Vector2(0,radius);
            painter.BeginPath();
            painter.MoveTo(top);
            // The outer edge: half a circle on the lit side.
            painter.Arc(centre,radius,270,90,waxing?ArcDirection.Clockwise:ArcDirection.CounterClockwise);
            // Back up along the terminator: two quarter ellipses.
            float x=-side*terminator;
            painter.BezierCurveTo(bottom+new Vector2(x*Bezier,0),centre+new Vector2(x,radius*Bezier),centre+new Vector2(x,0));
            painter.BezierCurveTo(centre+new Vector2(x,-radius*Bezier),top+new Vector2(x*Bezier,0),top);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
