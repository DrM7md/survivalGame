namespace Wildhaven
{
    /// <summary>The fixed build order of the shelter and what each piece costs.</summary>
    public static class ShelterPlan
    {
        static readonly Tool[] Order={Tool.Floor,Tool.Wall,Tool.Wall,Tool.Wall,Tool.Wall,Tool.Roof};

        public static int PieceCount=>Order.Length;

        /// <summary>The piece built at this position; past the end it stays on the last one.</summary>
        public static Tool PieceAt(int index)
        {
            return Order[index<0?0:index>=Order.Length?Order.Length-1:index];
        }

        /// <summary>Wood needed for one piece of this type.</summary>
        public static int WoodCost(Tool piece)
        {
            return piece==Tool.Wall?2:3;
        }
    }
}
