using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Placeholder balance numbers for Prototype 0 (GDD 3.5 / 3.11). Tune in playtests.</summary>
    public static class GameRules
    {
        public const int MossPrice = 8;
        public const int CrystalPrice = 35;
        /// <summary>Value of one "unit" of mechanical part (small 1, medium 2, large 4 units), GDD 3.16.</summary>
        public const int PartPrice = 30;

        /// <summary>
        /// Order list size by level = (floor - 1) + (cave - 1), GDD 3.5: the list IS the rent, so its value is the rent.
        /// Placeholder balance: about 100 at floor 1, +25 per level; plus one moss per 3 days (Buck's "innovation fees").
        /// </summary>
        public const int ListValueBase = 100;
        public const int ListValueStep = 25;
        public static int ListTarget(int level) => ListValueBase + ListValueStep * level;
        public static int OrderCrystal(int level) => 1 + level / 2;
        /// <summary>Mechanical part units on each personal list (1 at the start, +1 every 3 levels).</summary>
        public static int OrderParts(int level) => 1 + level / 3;
        public static int OrderMoss(int level, int day) =>
            Mathf.Max(1, Mathf.RoundToInt((ListTarget(level) - OrderCrystal(level) * CrystalPrice - OrderParts(level) * PartPrice) / (float)MossPrice)) + (day - 1) / 3;

        public static int SpiderCount(int level, int players) => 1 + level / 2 + (players >= 3 ? 1 : 0);

        public static Vector3 SpawnPosition(ulong clientId) => new Vector3(clientId * 2f, 0.1f, 0f);
    }
}
