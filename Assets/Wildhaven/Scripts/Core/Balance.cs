namespace Wildhaven
{
    /// <summary>
    /// Every tuning number of the survival rules in one place. Change gameplay feel here,
    /// not in the systems that read these values.
    /// </summary>
    public static class Balance
    {
        // World bounds, in metres from the centre: the square the island sits in.
        public const float WorldLimit=IslandShape.HalfSize;

        // Clock. One game day lasts three real minutes.
        public const float MinutesPerDay=1440;
        public const float GameMinutesPerSecond=8;
        public const float StartMinutes=480;
        public const float NightStartMinutes=1080;
        public const float NightEndMinutes=360;
        public const float MaxMinutes=525600;
        public const float MaxTickSeconds=.25f;

        // Vitals, all on a 0..MaxVital scale and changing per real second.
        public const float MaxVital=100;
        public const float StartHunger=85;
        public const float HungerLossPerSecond=.14f;
        public const float StaminaRecoveryPerSecond=6;
        public const float SprintStaminaPerSecond=7;
        public const float MinSprintStamina=1;
        public const float StarvationDamagePerSecond=2;
        public const float ColdDamagePerSecond=.35f;
        public const float FireHealingPerSecond=.8f;

        // What a new journey starts with. Carry limits are in ItemCatalog.
        public const int StartWood=8;
        public const int StartStone=4;
        public const int StartBerries=3;

        // Actions. What food restores is in ItemCatalog, what nodes yield in ResourceCatalog.
        public const float HarvestStaminaCost=5;
        /// <summary>How many bare-handed blows one blow with the right tool is worth.</summary>
        public const int ToolStrikes=2;
        /// <summary>Hunger a night's sleep costs.</summary>
        public const float SleepHunger=12;

        // Building. Piece sizes and costs are in PieceCatalog.
        /// <summary>How far from the survivor a piece can be placed or dismantled.</summary>
        public const float BuildReach=7;
        /// <summary>Ground lower than this is too wet to build on.</summary>
        public const float BuildDryHeight=.35f;
        public const int MaxPieces=300;
        public const int MaxFires=6;
        /// <summary>Share of a piece's cost given back when it is dismantled, rounded down.</summary>
        public const float DismantleRefundShare=.5f;
        /// <summary>A campfire warms everything within this distance.</summary>
        public const float WarmRadius=4;
        /// <summary>A roof shelters whoever stands under it, up to this far below.</summary>
        public const float ShelterHeadroom=6;
        /// <summary>Thatch this close above a fire would catch: no fire under it, no thatch over a fire.</summary>
        public const float FireClearance=6;
        /// <summary>How many times the carry limit of an item one crate holds.</summary>
        public const int CrateStackScale=3;

        // Goals.
        /// <summary>What counts as a shelter for the first goal: this many walls or doorways, and roof panels.</summary>
        public const int ShelterWalls=2,ShelterRoofs=1;
        public const int WinDay=2;
    }
}
