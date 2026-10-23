using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>One spawnable monster type in a floor's pool (power-level budget, GDD 3.15).</summary>
    [System.Serializable]
    public class MonsterEntry
    {
        public string id = "spider";
        public float power = 1f;      // cost against the Director budget (budget = cap, 1 power = one spider)
        public int maxCount = 8;      // never more than this many alive at once
        public float weight = 1f;     // relative chance when several entries fit
        public int minPlayers = 1;
    }

    /// <summary>Director tuning (GDD 3.15). Lives in a ScriptableObject so it can be tweaked without code.</summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Director Profile")]
    public class DirectorProfile : ScriptableObject
    {
        [Header("Threat budget = max simultaneous spiders")]
        public float baseCapPerTwoPlayers = 1f;       // cap before 16:00 = ceil(base * (players / 2)) + dayBonus
        public float lateMultiplierAtEnd = 2.5f;      // multiplier at 18:00, ramps linearly from 16:00
        public int hardCap = 8;

        [Header("Monster pool (this floor). Entries without a spawner are skipped.")]
        public MonsterEntry[] pool = { new MonsterEntry { id = "spider", power = 1f, maxCount = 8, weight = 1f } };

        [Header("Spawning")]
        public float checkInterval = 6f;
        public float perPlayerCooldown = 45f;          // fairness: one director spawn near a player per 45 s
        public float minSpawnDistance = 28f;           // never closer than this to any player
        public bool requireNoLineOfSight = true;      // never spawn in a lamp's view

        [Header("Alarms (16:00, every 30 min)")]
        public float alarmStartMinutes = 16f * 60f;
        public float alarmIntervalMinutes = 30f;
        public float surgeSeconds = 60f;               // after each real alarm the cap is +1 for this long

        [Header("Tier 2: four-state cycle (seconds: x = min, y = max)")]
        public Vector2 calmSeconds = new Vector2(40f, 70f);
        public Vector2 buildSeconds = new Vector2(30f, 50f);
        public Vector2 peakSeconds = new Vector2(20f, 35f);
        public Vector2 relaxSeconds = new Vector2(25f, 45f);
        public float capMultiplierCalm = 0.5f;
        public float capMultiplierBuild = 1f;
        public float capMultiplierPeak = 1.6f;
        public float capMultiplierRelax = 0.3f;
        public float peakCooldownMultiplier = 0.6f;    // director spawns come faster during a Peak
        public float calmExtendBelowStress = 15f;      // a relaxed team gets a longer Calm...
        public float calmExtendFactor = 1.5f;          // ...by this factor, once
        public float minBuildSeconds = 8f;             // high stress cannot skip Build faster than this

        [Header("Tier 2: surprises")]
        [Range(0f, 1f)] public float falseAlarmChance = 0.25f;
        [Range(0f, 1f)] public float falseAlarmChanceWhileHallucinating = 0.1f;
        [Range(0f, 1f)] public float ambushChance = 0.15f;   // rolled once when a Peak begins
        public int ambushSpiders = 2;
        public float ambushMinDistance = 14f;
        public float ambushMaxDistance = 30f;
        public float ambushWarnSeconds = 1f;           // scratching sound before the ambush spiders appear

        [Header("Tier 3: hidden stress (0-100)")]
        public float stressMax = 100f;
        public float peakStress = 60f;                 // Build jumps to Peak early at this stress
        public float stressDecayPerSecond = 1.5f;
        public float darkPerSecond = 1.5f;             // per player whose lamp is (almost) dead
        public float darkLampBelow = 10f;              // lamp battery under this counts as dark
        public float lowVitalsPerSecond = 1f;          // per player with low health or energy
        public float lowHealthFraction = 0.4f;
        public float lowEnergy = 25f;
        public float spreadPerSecond = 0.8f;           // team scattered far from its centre
        public float spreadDistance = 30f;
        public float noiseStressPerMeter = 0.4f;      // stress per metre of noise radius
        public float noiseStressCap = 8f;
        public float alarmStress = 15f;                // added by a real alarm
        public float relaxStressDrop = 40f;            // removed when Relax begins

        [Header("Mercy")]
        public float mercyLowHealthFraction = 0.3f;    // if over half of the living are below this, the Peak is cancelled
    }
}
