using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Director tuning (GDD 3.15). Lives in a ScriptableObject so it can be tweaked without code.</summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Director Profile")]
    public class DirectorProfile : ScriptableObject
    {
        [Header("Threat budget = max simultaneous spiders")]
        public float baseCapPerTwoPlayers = 1f;       // cap before 16:00 = ceil(base * (players / 2)) + dayBonus
        public float lateMultiplierAtEnd = 2.5f;      // multiplier at 18:00, ramps linearly from 16:00
        public int hardCap = 8;

        [Header("Spawning")]
        public float checkInterval = 6f;
        public float perPlayerCooldown = 45f;          // fairness: one director spawn near a player per 45 s
        public float minSpawnDistance = 28f;           // never closer than this to any player
        public bool requireNoLineOfSight = true;      // never spawn in a lamp's view

        [Header("Alarms (16:00, every 30 min)")]
        public float alarmStartMinutes = 16f * 60f;
        public float alarmIntervalMinutes = 30f;
        public float surgeSeconds = 60f;               // after each alarm the cap is +1 for this long
    }
}
