using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Placeholder balance numbers for Prototype 0 (GDD 3.5 / 3.11). Tune in playtests.</summary>
    public static class GameRules
    {
        public static int MossPrice => Balance.P.mossPrice;
        public static int CrystalPrice => Balance.P.crystalPrice;

        /// <summary>
        /// Order list size by level = (floor - 1) + (cave - 1), GDD 3.5: the list IS the rent, so its value is the rent.
        /// Placeholder balance: about 100 at floor 1, +25 per level; plus one moss per 3 days (Buck's "innovation fees").
        /// </summary>
        public static int ListValueBase => Balance.P.listValueBase;
        public static int ListValueStep => Balance.P.listValueStep;
        public static int ListTarget(int level) => ListValueBase + ListValueStep * level;
        /// <summary>Nightly rent in money (GDD 3.24): depth formula plus an innovation fee that grows every 3 days.</summary>
        public static int Rent(int level, int day) => ListTarget(level) + Balance.P.rentNoveltyStep * ((Mathf.Max(1, day) - 1) / 3);
        public static int OrderCrystal(int level) => 1 + level / 2;
        public static int OrderMoss(int level, int day) =>
            Mathf.Max(1, Mathf.RoundToInt((ListTarget(level) - OrderCrystal(level) * CrystalPrice) / (float)MossPrice)) + (day - 1) / 3;

        public static int SpiderCount(int level, int players) => 1 + level / 2 + (players >= 3 ? 1 : 0);

        /// <summary>Welcome Crabs on a floor with shallow water (floor 3): two, three with a full team. Floors without wading water ignore it.</summary>
        public static int CrabCount(int players) => 2 + (players >= 3 ? 1 : 0);

        public static Vector3 SpawnPosition(ulong clientId) => CabinController.SpawnFor(clientId);
    }
}
