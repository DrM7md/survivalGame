using System;

namespace Wildhaven
{
    /// <summary>
    /// The steps of the opening quest, in the order the guide lists them. The numbers are bits
    /// of the save's quest field, so never renumber or reuse one; add new steps at the end.
    /// A step stays done once reached: spending the rope does not untick "twist a rope".
    /// </summary>
    public enum QuestStep { Gather=0, Rope=1, Tool=2, Shelter=3, Fire=4, Survive=5 }

    /// <summary>What the opening quest asks for. How each step is reached is decided by <see cref="SurvivalRules"/>.</summary>
    public static class QuestCatalog
    {
        public static readonly QuestStep[] Steps=
        {
            QuestStep.Gather,QuestStep.Rope,QuestStep.Tool,QuestStep.Shelter,QuestStep.Fire,QuestStep.Survive,
        };

        /// <summary>What the first step wants in the bag at one time: enough for a rope and a stone axe.</summary>
        public static readonly ItemAmount[] GatherNeeds=ItemCatalog.List((Item.Sticks,2),(Item.Stone,2),(Item.Fibre,3));

        /// <summary>Every bit a save may have set.</summary>
        public static int AllBits
        {
            get
            {
                int bits=0;
                foreach(var step in Steps)bits|=1<<(int)step;
                return bits;
            }
        }
    }
}

namespace Wildhaven
{
    /// <summary>Where the survivor stands on the opening quest: the step to do now and how far along it is.</summary>
    public readonly struct QuestProgress
    {
        /// <summary>The first step not yet reached; meaningless once <see cref="Finished"/>.</summary>
        public readonly QuestStep Step;
        /// <summary>The step's place in the list, counted from zero; equals <see cref="Total"/> once finished.</summary>
        public readonly int Index;
        public readonly int Total;
        /// <summary>What the step counts (things gathered, pieces built) and how many it wants; zero when it counts nothing.</summary>
        public readonly int Count,Needed;

        public QuestProgress(QuestStep step,int index,int total,int count,int needed)
        {
            Step=step;
            Index=index;
            Total=total;
            Count=count;
            Needed=needed;
        }

        public bool Finished=>Index>=Total;
        public bool Counted=>Needed>0;
        /// <summary>The share of the step done, 0 to 1; zero for a step that counts nothing.</summary>
        public float Share=>Needed>0?Math.Min(1f,Count/(float)Needed):0;

        /// <summary>Reads the quest off the rules. A step that counts only ever counts up to what it needs.</summary>
        public static QuestProgress Of(SurvivalRules rules)
        {
            var steps=QuestCatalog.Steps;
            for(int i=0;i<steps.Length;i++)
            {
                if(rules.Reached(steps[i]))continue;
                Measure(rules,steps[i],out int count,out int needed);
                return new QuestProgress(steps[i],i,steps.Length,Math.Min(count,needed),needed);
            }
            return new QuestProgress(steps[steps.Length-1],steps.Length,steps.Length,0,0);
        }

        static void Measure(SurvivalRules rules,QuestStep step,out int count,out int needed)
        {
            count=needed=0;
            switch(step)
            {
                case QuestStep.Gather:
                    foreach(var need in QuestCatalog.GatherNeeds)
                    {
                        needed+=need.Amount;
                        count+=Math.Min(need.Amount,rules.Bag.Count(need.Item));
                    }
                    return;
                case QuestStep.Rope: needed=1; count=rules.Bag.Count(Item.Rope); return;
                case QuestStep.Tool: needed=1; count=rules.Bag.Count(Item.StoneAxe)+rules.Bag.Count(Item.StonePick); return;
                case QuestStep.Shelter:
                    needed=Balance.ShelterWalls+Balance.ShelterRoofs;
                    count=Math.Min(Balance.ShelterWalls,rules.Count(d=>d.Encloses))+Math.Min(Balance.ShelterRoofs,rules.Count(d=>d.Shelters));
                    return;
                case QuestStep.Fire: needed=1; count=rules.Count(d=>d.Warms); return;
            }
        }
    }
}
