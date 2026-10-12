namespace RockBottom.Core
{
    /// <summary>
    /// Multipliers the systems read instead of hard-coded numbers (GDD 3.19 "Prototype 0 note"):
    /// the day-modifier system (Candlelight Experience, Cardio Challenge, Echo Day...) will just set these.
    /// </summary>
    public static class RunModifiers
    {
        public static float NoiseRadius = 1f;
        public static float LampDrain = 1f;
        public static float EnergyDrain = 1f;
        public static float FoodEnergy = 1f;
        public static float Gravity = 1f;
        public static float MushroomCount = 1f;
        public static float Hallucination = 1f;

        public static void Reset() { NoiseRadius = 1f; LampDrain = 1f; EnergyDrain = 1f; FoodEnergy = 1f; Gravity = 1f; MushroomCount = 1f; Hallucination = 1f; }
    }
}
