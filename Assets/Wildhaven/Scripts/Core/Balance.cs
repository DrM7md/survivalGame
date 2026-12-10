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

        // Inventory.
        public const int MaxStack=9999;
        public const int StartWood=8;
        public const int StartStone=4;
        public const int StartBerries=3;

        // Actions.
        public const float HarvestStaminaCost=5;
        public const float BerryHunger=23;
        public const float BerryHealth=5;

        // Campfires.
        public const int FireWoodCost=4;
        public const int FireStoneCost=2;
        public const int MaxFires=6;

        // Goals.
        public const int QuestWood=12;
        public const int WinDay=2;
    }
}
