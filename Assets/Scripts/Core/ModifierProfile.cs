using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Today's activity (GDD 3.19). Pre-reveal names; one per cave day from the configured day on.</summary>
    public enum DayModifier : byte { None = 0, Candlelight = 1, Acoustic = 2, Cardio = 3, MushroomFestival = 4, FloatTherapy = 5 }

    /// <summary>All day-modifier numbers in one Inspector-editable asset (Assets/Settings/ModifierProfile.asset).</summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Modifier Profile")]
    public class ModifierProfile : ScriptableObject
    {
        [Header("Schedule")]
        [Tooltip("Campaign day number of the first day that has an activity (earlier days have none).")]
        public int firstModifierDay = 3;

        [Header("Candlelight Experience (+2)")]
        public float candlelightLampDrain = 2f;          // lamp battery drain multiplier

        [Header("Acoustic Wellness (+2)")]
        public float acousticNoiseRadius = 2f;           // noise radius multiplier

        [Header("Cardio Challenge (+1)")]
        public float cardioEnergyDrain = 1.5f;           // energy drain multiplier
        public float cardioFoodEnergy = 1.5f;            // food energy multiplier

        [Header("Mushroom Festival (0)")]
        public float festivalMushroomCount = 3f;         // mushroom count multiplier
        public float festivalHallucinationChance = 2f;   // hallucination chance multiplier

        [Header("Float Therapy (-1)")]
        [Range(0.1f, 1f)] public float floatGravity = 0.35f;  // gravity multiplier (jumps get higher too)
    }
}
