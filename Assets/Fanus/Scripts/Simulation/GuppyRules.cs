namespace Fanus.Simulation
{
    /// <summary>
    /// Balance values for the guppy (lepistes). All times are real hours.
    /// These are first guesses from the design doc and are meant to be tuned.
    /// </summary>
    public static class GuppyRules
    {
        // Growth
        public const double JuvenileAtHours = 24;
        public const double AdultAtHours = 72;
        public const double ElderAtHours = 600;
        public const double LifespanHours = 720;

        // Hunger
        public const double SatietyDrainPerHour = 4;          // full to empty in about 25 h
        public const double FryDrainMultiplier = 0.6;
        public const double SatietyPerFood = 15;
        public const double EatsWhenSatietyBelow = 90;
        public const double HungryThreshold = 25;
        public const double MaxStarvingHours = 24;           // dies after a day without food

        // Ideal water
        public const double MinTempC = 22;
        public const double MaxTempC = 28;
        public const double MinPh = 6.8;
        public const double MaxPh = 7.8;
        public const double MinOxygenPct = 55;
        public const double MaxPollution = 40;

        // Health
        public const double HealthLossPerStressPerHour = 3;
        public const double HealthRecoveryPerHour = 2;

        // Breeding
        public const double BreedMinHealth = 60;
        public const double BreedMinSatiety = 40;
        public const double ConceiveChancePerHour = 0.03;
        public const double GestationHours = 36;
        public const int MinBrood = 2;
        public const int MaxBrood = 4;
        public const double MutationChance = 0.02;
    }

    /// <summary>Tank-wide water chemistry rules.</summary>
    public static class WaterRules
    {
        public const double PollutionPerFishPerHour = 0.25;
        public const double PollutionPerFryPerHour = 0.08;
        public const double PollutionPerDeadFishPerHour = 1.5;
        public const double FilterCleaningPerHour = 1.8;
        public const double FoodDecayPerHour = 0.10;           // share of floating food that rots each hour
        public const double PollutionPerRottenFood = 0.8;

        public const double TemperatureApproachPerHour = 0.25;
        public const double PhApproachPerHour = 0.08;
        public const double OxygenApproachPerHour = 0.5;

        public const double BasePh = 7.4;
        public const double PhDropPerPollution = 0.02;
        public const double OxygenWithPump = 96;
        public const double OxygenWithoutPump = 72;
        public const double OxygenLossPerFish = 1.5;

        public const double CleaningKeepsPollution = 0.3;      // a partial water change keeps 30 %
        public const double CleaningTemperatureShockC = 1.5;
    }
}
