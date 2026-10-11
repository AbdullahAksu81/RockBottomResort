using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Placeholder balance numbers for Prototype 0 (GDD 3.5 / 3.11). Tune in playtests.</summary>
    public static class GameRules
    {
        public const int MossPrice = 8;
        public const int CrystalPrice = 35;

        /// <summary>Placeholder personal order list that grows slowly with the day number.</summary>
        public static int OrderMoss(int day) => 3 + (day - 1) / 2;
        public static int OrderCrystal(int day) => 1 + (day - 1) / 3;

        public static int SpiderCount(int day, int players) => 1 + (day - 1) / 3 + (players >= 3 ? 1 : 0);

        public static Vector3 SpawnPosition(ulong clientId) => new Vector3(clientId * 2f, 0.1f, 0f);
    }
}
