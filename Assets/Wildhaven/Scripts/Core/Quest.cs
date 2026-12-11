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
