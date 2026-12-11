using UnityEngine;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// Health, hunger and stamina as three rounded bars, each behind its own symbol (heart, fruit,
    /// bolt) in its own colour. A bar that runs low turns to its warning look and pulses gently.
    /// </summary>
    public sealed class VitalsView
    {
        const float Low=25;
        // Pulses per second of a low bar.
        const float PulseRate=1.6f;

        readonly VisualElement[] rows=new VisualElement[3],fills=new VisualElement[3];
        readonly Label[] values=new Label[3];

        public void Build(VisualElement parent)
        {
            var card=UiKit.Element("vitals panel",parent);
            Row(card,0,Glyph.Heart,"vital-health");
            Row(card,1,Glyph.Food,"vital-hunger");
            Row(card,2,Glyph.Bolt,"vital-stamina");
        }

        void Row(VisualElement card,int index,Glyph glyph,string kind)
        {
            var row=UiKit.Line("vital "+kind,card);
            var badge=UiKit.Element("vital-badge",row);
            badge.Add(new VectorIcon(glyph,"vital-icon"));
            var track=UiKit.Element("vital-track",row);
            fills[index]=UiKit.Element("vital-fill",track);
            UiKit.Element("vital-shine",fills[index]);
            values[index]=UiKit.Text("","vital-value",row);
            rows[index]=row;
        }

        public void Refresh(SurvivalRules rules)
        {
            Show(0,rules.Health);
            Show(1,rules.Hunger);
            Show(2,rules.Stamina);
        }

        /// <summary>Call every frame: drives the pulse of a low bar.</summary>
        public void Animate(float time)
        {
            bool beat=Mathf.Repeat(time*PulseRate,1)<.5f;
            foreach(var row in rows)row.EnableInClassList("beat",beat&&row.ClassListContains("low"));
        }

        void Show(int index,float value)
        {
            fills[index].style.width=Length.Percent(Mathf.Clamp(value/Balance.MaxVital*100,0,100));
            UiKit.Show(values[index],Mathf.CeilToInt(value).ToString());
            rows[index].EnableInClassList("low",value<Low);
        }
    }

    /// <summary>
    /// The time of day: a round dial in which the sun and the moon (in its real phase) turn
    /// across the sky above a dark horizon, beside the day number and the clock.
    /// </summary>
    public sealed class ClockView
    {
        DayDial dial;
        Label day,time;

        public void Build(VisualElement parent)
        {
            var clock=UiKit.Element("clock",parent);
            dial=new DayDial();
            clock.Add(dial);
            var words=UiKit.Element("clock-words",clock);
            day=UiKit.Text("","clock-day",words);
            time=UiKit.Text("","clock-time",words);
        }

        public void Refresh(SurvivalRules rules)
        {
            int minutes=(int)rules.MinuteOfDay;
            UiKit.Show(day,Loc.Get(TextId.Day)+" "+rules.Day);
            UiKit.Show(time,(minutes/60).ToString("00")+":"+(minutes%60).ToString("00"));
            dial.Set(rules.MinuteOfDay,MoonCycle.Phase(rules.Minutes));
        }
    }

    /// <summary>The dial itself, painted with the vector API. Its colours come from the stylesheet's custom properties.</summary>
    public sealed class DayDial : VisualElement
    {
        static readonly CustomStyleProperty<Color> DaySky=new CustomStyleProperty<Color>("--dial-day"),NightSky=new CustomStyleProperty<Color>("--dial-night");
        static readonly CustomStyleProperty<Color> Ground=new CustomStyleProperty<Color>("--dial-ground"),SunColor=new CustomStyleProperty<Color>("--dial-sun");
        static readonly CustomStyleProperty<Color> MoonColor=new CustomStyleProperty<Color>("--dial-moon"),Rim=new CustomStyleProperty<Color>("--dial-rim");

        Color daySky=new Color(.45f,.7f,.92f),nightSky=new Color(.08f,.12f,.24f),ground=new Color(.12f,.1f,.08f);
        Color sun=new Color(1,.82f,.4f),moon=new Color(.92f,.94f,1),rim=new Color(1,.9f,.7f,.4f);
        float minuteOfDay,moonPhase;

        public DayDial()
        {
            AddToClassList("dial");
            pickingMode=PickingMode.Ignore;
            generateVisualContent+=Paint;
            RegisterCallback<CustomStyleResolvedEvent>(_=>ReadColors());
        }

        public void Set(float minute,float phase)
        {
            if(Mathf.Abs(minute-minuteOfDay)<.5f&&Mathf.Abs(phase-moonPhase)<.001f)return;
            minuteOfDay=minute;
            moonPhase=phase;
            MarkDirtyRepaint();
        }

        void ReadColors()
        {
            customStyle.TryGetValue(DaySky,out daySky);
            customStyle.TryGetValue(NightSky,out nightSky);
            customStyle.TryGetValue(Ground,out ground);
            customStyle.TryGetValue(SunColor,out sun);
            customStyle.TryGetValue(MoonColor,out moon);
            customStyle.TryGetValue(Rim,out rim);
            MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext context)
        {
            var box=contentRect;
            float radius=Mathf.Min(box.width,box.height)/2;
            if(radius<2)return;
            var centre=box.center;
            var painter=context.painter2D;

            // The sun rises at the left at six, stands at the top at noon and sets at the right at
            // six in the evening; the moon is always across the dial from it.
            float sunAngle=180+(minuteOfDay-Balance.NightEndMinutes)/720f*180;
            float height=-Mathf.Sin(sunAngle*Mathf.Deg2Rad);
            float daylight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.25f,.35f,height));

            painter.fillColor=Color.Lerp(nightSky,daySky,daylight);
            painter.BeginPath();
            painter.Arc(centre,radius,0,360);
            painter.Fill();

            if(daylight<.6f)
            {
                // A few stars in the night half.
                var star=Color.Lerp(moon,nightSky,daylight/.6f);
                painter.fillColor=star;
                Vector2[] stars={new Vector2(-.5f,-.35f),new Vector2(.3f,-.6f),new Vector2(.55f,-.25f),new Vector2(-.15f,-.7f),new Vector2(.05f,-.3f)};
                foreach(var spot in stars)
                {
                    painter.BeginPath();
                    painter.Arc(centre+spot*radius,radius*.05f,0,360);
                    painter.Fill();
                }
            }

            float orbit=radius*.6f,body=radius*.24f;
            Vector2 sunAt=centre+Towards(sunAngle)*orbit,moonAt=centre+Towards(sunAngle+180)*orbit;
            painter.fillColor=sun;
            painter.BeginPath();
            painter.Arc(sunAt,body,0,360);
            painter.Fill();
            // The moon's face dark first, then its lit part on top.
            painter.fillColor=Color.Lerp(nightSky,Color.black,.35f);
            painter.BeginPath();
            painter.Arc(moonAt,body,0,360);
            painter.Fill();
            painter.fillColor=moon;
            VectorIcon.MoonShape(painter,moonAt,body,MoonCycle.LitShare(moonPhase),moonPhase<.5f);

            // The ground hides the lower half.
            painter.fillColor=ground;
            painter.BeginPath();
            painter.Arc(centre,radius,0,180);
            painter.ClosePath();
            painter.Fill();
            painter.strokeColor=rim;
            painter.lineWidth=1.2f;
            painter.BeginPath();
            painter.MoveTo(centre+new Vector2(-radius,0));
            painter.LineTo(centre+new Vector2(radius,0));
            painter.Stroke();
        }

        static Vector2 Towards(float degrees)
        {
            float radians=degrees*Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians),Mathf.Sin(radians));
        }
    }
}
