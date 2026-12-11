using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>How a message is meant: news, good news, or a refusal (why something cannot be done).</summary>
    public enum Tone { Info, Good, Refused }

    /// <summary>
    /// Short-lived messages. Notes ("made: stone axe", "you cannot carry more") appear one at a
    /// time high in the middle, tinted by their tone and with a picture when there is one.
    /// What a blow or a dismantle yields arrives down the side instead: a chip per item with its
    /// picture and amount, sliding in and fading away, several at once.
    /// </summary>
    public sealed class FeedbackViews
    {
        const float NoteSeconds=3.2f,GainSeconds=2.6f,LeaveSeconds=.35f;
        const int MostGains=5;

        struct Gain
        {
            public VisualElement View;
            public float Until;
        }

        readonly IconAtlas icons;
        readonly List<Gain> gains=new List<Gain>();
        VisualElement note,noteIcon,gainColumn;
        VectorIcon noteGlyph;
        Label noteText;
        float noteUntil;

        public FeedbackViews(IconAtlas icons){this.icons=icons;}

        public void Build(VisualElement parent)
        {
            note=UiKit.Line("note",parent);
            noteIcon=UiKit.Element("note-picture",note);
            noteGlyph=new VectorIcon(Glyph.Warning,"note-glyph");
            note.Add(noteGlyph);
            noteText=UiKit.Text("","note-text",note);
            UiKit.Display(note,false);
            gainColumn=UiKit.Element("gains",parent);
            gains.Clear();
        }

        /// <summary>A message in logical order, with a picture from the atlas or a symbol.</summary>
        public void Note(string logical,Tone tone,StyleBackground? picture=null,Glyph? glyph=null)
        {
            UiKit.Show(noteText,logical);
            note.EnableInClassList("good",tone==Tone.Good);
            note.EnableInClassList("refused",tone==Tone.Refused);
            UiKit.Display(noteIcon,picture.HasValue);
            if(picture.HasValue)noteIcon.style.backgroundImage=picture.Value;
            Glyph? symbol=glyph??(tone==Tone.Refused&&!picture.HasValue?Glyph.Warning:(Glyph?)null);
            UiKit.Display(noteGlyph,symbol.HasValue);
            if(symbol.HasValue)noteGlyph.Glyph=symbol.Value;
            UiKit.Display(note,true);
            // Restart the entrance so a new note is seen to arrive even over an old one.
            note.RemoveFromClassList("shown");
            note.schedule.Execute(()=>note.AddToClassList("shown")).StartingIn(16);
            noteUntil=Time.unscaledTime+NoteSeconds;
        }

        /// <summary>One chip per item gained: its picture, "+3" and its name.</summary>
        public void Gained(IEnumerable<ItemAmount> amounts,string sign="+")
        {
            foreach(var amount in amounts)
            {
                while(gains.Count>=MostGains){gains[0].View.RemoveFromHierarchy();gains.RemoveAt(0);}
                var chip=UiKit.Line("gain",gainColumn);
                UiKit.Element("gain-picture",chip).style.backgroundImage=icons.ItemImage(amount.Item);
                UiKit.Text(sign+amount.Amount,"gain-amount",chip);
                UiKit.Text(Loc.Get(ResourceTexts.Name(amount.Item)),"gain-name",chip);
                chip.schedule.Execute(()=>chip.AddToClassList("shown")).StartingIn(16);
                gains.Add(new Gain{View=chip,Until=Time.unscaledTime+GainSeconds});
            }
        }

        /// <summary>Call every frame: lets messages leave when their time is up.</summary>
        public void Tick()
        {
            float now=Time.unscaledTime;
            if(note.ClassListContains("shown")&&now>noteUntil)note.RemoveFromClassList("shown");
            if(now>noteUntil+LeaveSeconds)UiKit.Display(note,false);
            for(int i=gains.Count-1;i>=0;i--)
            {
                var gain=gains[i];
                if(now>gain.Until)gain.View.RemoveFromClassList("shown");
                if(now>gain.Until+LeaveSeconds){gain.View.RemoveFromHierarchy();gains.RemoveAt(i);}
            }
        }
    }

    /// <summary>
    /// The prompts near the crosshair: what the key would do ("E · open the door") as a key cap
    /// beside the words, or a red-tinted note when something cannot be done here. Up to two lines.
    /// </summary>
    public sealed class PromptView
    {
        readonly VisualElement[] lines=new VisualElement[2];
        readonly Prompt?[] shown=new Prompt?[2];
        VisualElement root;

        public void Build(VisualElement parent)
        {
            root=UiKit.Element("prompts",parent);
            for(int i=0;i<lines.Length;i++)
            {
                lines[i]=UiKit.Line("prompt",root);
                UiKit.Display(lines[i],false);
                shown[i]=null;
            }
        }

        public void Set(Prompt? first,Prompt? second)
        {
            Show(0,first);
            Show(1,second);
        }

        void Show(int index,Prompt? prompt)
        {
            if(Same(shown[index],prompt))return;
            shown[index]=prompt;
            var line=lines[index];
            line.Clear();
            UiKit.Display(line,prompt.HasValue);
            if(!prompt.HasValue)return;
            var value=prompt.Value;
            line.EnableInClassList("refused",value.Refused);
            if(value.Refused)line.Add(new VectorIcon(Glyph.Warning,"prompt-glyph"));
            if(value.Action.HasValue)KeyCaps.Make(value.Action.Value,line);
            UiKit.Text(value.Words,"prompt-text",line);
        }

        static bool Same(Prompt? a,Prompt? b)
        {
            if(a.HasValue!=b.HasValue)return false;
            if(!a.HasValue)return true;
            return a.Value.Action==b.Value.Action&&a.Value.Words==b.Value.Words&&a.Value.Refused==b.Value.Refused;
        }
    }
}
