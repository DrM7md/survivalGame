using System;
using UnityEngine.UIElements;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>
    /// The card that says what to do next: which step of the guide this is, a dot for every step
    /// (done, now, to come), the step's symbol, title and a line of help, a progress bar with the
    /// count when the step counts something, and the key or button that does it. The whole list
    /// is kept in the bag (see <see cref="ItemPanel"/>).
    /// </summary>
    public sealed class QuestCard
    {
        readonly VisualElement[] dots=new VisualElement[QuestCatalog.Steps.Length];
        VisualElement card,progress,fill,action;
        VectorIcon icon;
        Label stepOf,title,hint,count;
        int shownStep=-1;

        public void Build(VisualElement parent)
        {
            card=UiKit.Element("quest panel",parent);
            var top=UiKit.Line("quest-top",card);
            stepOf=UiKit.Text("","quest-step",top);
            var row=UiKit.Line("quest-dots",top);
            for(int i=0;i<dots.Length;i++)dots[i]=UiKit.Element("quest-dot",row);

            var body=UiKit.Line("quest-body",card);
            var badge=UiKit.Element("quest-badge",body);
            icon=new VectorIcon(Glyph.Flag,"quest-icon");
            badge.Add(icon);
            var words=UiKit.Element("quest-words",body);
            title=UiKit.Text("","quest-title",words);
            hint=UiKit.Text("","quest-hint",words);

            var foot=UiKit.Line("quest-foot",card);
            progress=UiKit.Line("quest-progress",foot);
            count=UiKit.Text("","quest-count",progress);
            fill=UiKit.Element("quest-fill",UiKit.Element("quest-track",progress));
            action=UiKit.Line("quest-action",foot);
            shownStep=-1;
        }

        public void Refresh(SurvivalRules rules)
        {
            var quest=QuestProgress.Of(rules);
            int total=quest.Total;
            for(int i=0;i<dots.Length;i++)
            {
                dots[i].EnableInClassList("done",i<quest.Index);
                dots[i].EnableInClassList("now",i==quest.Index);
            }
            card.EnableInClassList("finished",quest.Finished);
            UiKit.Show(stepOf,quest.Finished?Loc.Get(TextId.QuestDone):Loc.Format(TextId.QuestStepOf,quest.Index+1,total));
            UiKit.Display(progress,quest.Counted);
            if(quest.Counted)
            {
                fill.style.width=Length.Percent(quest.Share*100);
                UiKit.Show(count,Loc.Get(CountName(quest.Step))+"  "+quest.Count+"/"+quest.Needed);
            }

            int step=quest.Finished?-2:(int)quest.Step;
            if(step==shownStep)return;
            shownStep=step;
            if(quest.Finished)
            {
                icon.Glyph=Glyph.Check;
                UiKit.Show(title,Loc.Get(TextId.QuestDone));
                UiKit.Show(hint,Loc.Get(TextId.QuestDoneHint));
                action.Clear();
                return;
            }
            icon.Glyph=Symbol(quest.Step);
            UiKit.Show(title,Loc.Get(Title(quest.Step)));
            UiKit.Show(hint,Loc.Get(Hint(quest.Step)));
            action.Clear();
            KeyCaps.Make(Action(quest.Step),action);
        }

        static Glyph Symbol(QuestStep step)
        {
            switch(step)
            {
                case QuestStep.Gather: return Glyph.Bag;
                case QuestStep.Rope:
                case QuestStep.Tool: return Glyph.Hammer;
                case QuestStep.Shelter: return Glyph.Hut;
                case QuestStep.Fire: return Glyph.Flame;
                case QuestStep.Survive: return Glyph.Moon;
                default: throw new ArgumentOutOfRangeException(nameof(step),step,null);
            }
        }

        /// <summary>The key that does the step: strike to gather, the bag to make things, build to build, use to sleep.</summary>
        static GameAction Action(QuestStep step)
        {
            switch(step)
            {
                case QuestStep.Gather: return GameAction.Primary;
                case QuestStep.Rope:
                case QuestStep.Tool: return GameAction.OpenBag;
                case QuestStep.Shelter:
                case QuestStep.Fire: return GameAction.ToggleBuild;
                case QuestStep.Survive: return GameAction.Interact;
                default: throw new ArgumentOutOfRangeException(nameof(step),step,null);
            }
        }

        static TextId Title(QuestStep step)
        {
            switch(step)
            {
                case QuestStep.Gather: return TextId.QuestGatherTitle;
                case QuestStep.Rope: return TextId.QuestRopeTitle;
                case QuestStep.Tool: return TextId.QuestToolTitle;
                case QuestStep.Shelter: return TextId.QuestShelterTitle;
                case QuestStep.Fire: return TextId.QuestFireTitle;
                case QuestStep.Survive: return TextId.QuestSurviveTitle;
                default: throw new ArgumentOutOfRangeException(nameof(step),step,null);
            }
        }

        static TextId Hint(QuestStep step)
        {
            switch(step)
            {
                case QuestStep.Gather: return TextId.QuestGatherHint;
                case QuestStep.Rope: return TextId.QuestRopeHint;
                case QuestStep.Tool: return TextId.QuestToolHint;
                case QuestStep.Shelter: return TextId.QuestShelterHint;
                case QuestStep.Fire: return TextId.QuestFireHint;
                case QuestStep.Survive: return TextId.QuestSurviveHint;
                default: throw new ArgumentOutOfRangeException(nameof(step),step,null);
            }
        }

        static TextId CountName(QuestStep step)
        {
            switch(step)
            {
                case QuestStep.Gather: return TextId.QuestGatherCount;
                case QuestStep.Rope: return TextId.QuestRopeCount;
                case QuestStep.Tool: return TextId.QuestToolCount;
                case QuestStep.Shelter: return TextId.QuestShelterCount;
                case QuestStep.Fire: return TextId.QuestFireCount;
                default: throw new ArgumentOutOfRangeException(nameof(step),step,"This step counts nothing");
            }
        }

        /// <summary>The full wording of a step, for the checklist in the bag.</summary>
        public static string Checklist(QuestStep step)
        {
            switch(step)
            {
                case QuestStep.Gather: return Loc.Format(TextId.QuestGather,ResourceTexts.List(QuestCatalog.GatherNeeds));
                case QuestStep.Rope: return Loc.Get(TextId.QuestRope);
                case QuestStep.Tool: return Loc.Get(TextId.QuestTool);
                case QuestStep.Shelter: return Loc.Get(TextId.BuildShelter);
                case QuestStep.Fire: return Loc.Get(TextId.LightFire);
                case QuestStep.Survive: return Loc.Get(TextId.SurviveNight);
                default: throw new ArgumentOutOfRangeException(nameof(step),step,null);
            }
        }
    }
}
