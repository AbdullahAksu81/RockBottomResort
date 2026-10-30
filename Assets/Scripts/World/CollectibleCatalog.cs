using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    public enum Rarity : byte { Common, Rare, Epic, Legendary }

    /// <summary>A cave collectible that can be sold in the lobby. Id = prefab name in Resources/Collectibles.</summary>
    public class CollectibleDef
    {
        public readonly string Id, Name;
        public readonly Rarity Rarity;
        public readonly int Value;
        public CollectibleDef(string id, string name, Rarity rarity, int value) { Id = id; Name = name; Rarity = rarity; Value = value; }
        public GameObject LoadPrefab() => Resources.Load<GameObject>("Collectibles/" + Id);

        Vector3? box;
        /// <summary>Real-world size in metres (the prefab's box collider; the prefab pivot is the middle of its base).</summary>
        public Vector3 Box()
        {
            if (box == null)
            {
                var p = LoadPrefab(); var bc = p != null ? p.GetComponent<BoxCollider>() : null;
                box = bc != null ? bc.size : new Vector3(0.3f, 0.3f, 0.3f);
            }
            return box.Value;
        }
        /// <summary>Longest side in metres.</summary>
        public float Longest() { var b = Box(); return Mathf.Max(b.x, Mathf.Max(b.y, b.z)); }
    }

    /// <summary>
    /// All collectibles with their sell value and rarity (placeholder balance, GDD rent: 100 a day, +20 every 3 days).
    /// Values are the base price before the shared market drop; a tier is worth roughly: Common 12-36, Rare 48-96, Epic 136-208, Legendary 280-360.
    /// </summary>
    public static class CollectibleCatalog
    {
        public static readonly IReadOnlyList<CollectibleDef> All = new[]
        {
            new CollectibleDef("wooden_hand_brush", "Wooden Hand Brush", Rarity.Common, 12),
            new CollectibleDef("tire_wheel", "Tire", Rarity.Common, 16),
            new CollectibleDef("black_kitchen_pan", "Black Kitchen Pan", Rarity.Common, 20),
            new CollectibleDef("vhs_tape", "VHS Tape", Rarity.Common, 20),
            new CollectibleDef("dumbbell", "Dumbbell", Rarity.Common, 24),
            new CollectibleDef("danger_sign", "Danger Sign", Rarity.Common, 24),
            new CollectibleDef("black_duffel_bag", "Black Duffel Bag", Rarity.Common, 28),
            new CollectibleDef("car_steering_wheel", "Car Steering Wheel", Rarity.Common, 32),
            new CollectibleDef("radiator", "Radiator", Rarity.Common, 36),
            new CollectibleDef("car_side_mirror", "Car Side Mirror", Rarity.Rare, 48),
            new CollectibleDef("kettle", "Kettle", Rarity.Rare, 52),
            new CollectibleDef("vintage_thermos", "Vintage Thermos", Rarity.Rare, 56),
            new CollectibleDef("toy_car", "Toy Car", Rarity.Rare, 60),
            new CollectibleDef("glasses", "Glasses", Rarity.Rare, 64),
            new CollectibleDef("lifebuoy", "Lifebuoy", Rarity.Rare, 64),
            new CollectibleDef("vintage_desk_fan", "Vintage Desk Fan", Rarity.Rare, 68),
            new CollectibleDef("rusty_red_alarm_clock", "Rusty Red Alarm Clock", Rarity.Rare, 72),
            new CollectibleDef("pink_pressure_pump", "Pink Pressure Pump", Rarity.Rare, 72),
            new CollectibleDef("telephone", "Telephone", Rarity.Rare, 80),
            new CollectibleDef("vintage_computer_monitor", "Vintage Computer Monitor", Rarity.Rare, 80),
            new CollectibleDef("vintage_radio", "Vintage Radio", Rarity.Rare, 84),
            new CollectibleDef("retro_crt_monitor", "Retro CRT Monitor", Rarity.Rare, 88),
            new CollectibleDef("water_cooler", "Water Cooler", Rarity.Rare, 96),
            new CollectibleDef("rugged_handheld_gps", "Rugged Handheld GPS", Rarity.Epic, 136),
            new CollectibleDef("aurix_headphone", "Aurix Headphones", Rarity.Epic, 144),
            new CollectibleDef("gaming_console", "Gaming Console", Rarity.Epic, 152),
            new CollectibleDef("futuristic_ufo_toy", "Futuristic UFO Toy", Rarity.Epic, 160),
            new CollectibleDef("handheld_camera", "Handheld Camera", Rarity.Epic, 176),
            new CollectibleDef("retro_boombox", "Retro Boombox", Rarity.Epic, 192),
            new CollectibleDef("drone_quadcopter", "Drone Quadcopter", Rarity.Epic, 208),
            new CollectibleDef("gold_rim_plate", "Gold Rim Plate", Rarity.Legendary, 280),
            new CollectibleDef("ancient_pottery_vase", "Ancient Pottery Vase", Rarity.Legendary, 320),
            new CollectibleDef("gold_horseshoe_pendant", "Gold Horseshoe Pendant", Rarity.Legendary, 360)
        };

        // Rarity weights per floor (Common, Rare, Epic, Legendary); secret rooms roll a better table.
        static readonly int[][] FloorWeights =
        {
            new[] { 60, 35, 5, 0 }, new[] { 45, 38, 14, 3 }, new[] { 30, 42, 21, 7 }, new[] { 20, 40, 28, 12 }, new[] { 10, 35, 35, 20 }
        };
        static readonly int[] SecretWeights = { 0, 25, 45, 30 };

        /// <summary>Catalog index of a random item for this floor (GDD 3.28). Items already in <paramref name="used"/> are avoided while the tier still has others.</summary>
        public static int Roll(System.Random rng, int floor, bool secret, HashSet<int> used)
        {
            var w = secret ? SecretWeights : FloorWeights[Mathf.Clamp(floor, 1, 5) - 1];
            int total = 0; foreach (var x in w) total += x;
            int r = rng.Next(total), tier = 0;
            while (tier < 3 && r >= w[tier]) { r -= w[tier]; tier++; }
            var pool = new List<int>();
            for (int i = 0; i < All.Count; i++) if ((int)All[i].Rarity == tier && (used == null || !used.Contains(i))) pool.Add(i);
            if (pool.Count == 0) for (int i = 0; i < All.Count; i++) if ((int)All[i].Rarity == tier) pool.Add(i);
            int pick = pool[rng.Next(pool.Count)];
            if (used != null) used.Add(pick);
            return pick;
        }

        /// <summary>Share of the base value lost per wear step (chipped, then broken).</summary>
        public const float WearLoss = 0.25f;
        public static string WearTag(int wear) => wear <= 0 ? "" : wear == 1 ? " (chipped)" : " (broken)";

        static Dictionary<string, CollectibleDef> byId;
        public static CollectibleDef Get(string id)
        {
            if (byId == null) { byId = new Dictionary<string, CollectibleDef>(); foreach (var d in All) byId[d.Id] = d; }
            return byId.TryGetValue(id, out var def) ? def : null;
        }

        public static Color Color(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return new Color(0.35f, 0.65f, 1f);
                case Rarity.Epic: return new Color(0.75f, 0.45f, 1f);
                case Rarity.Legendary: return new Color(1f, 0.75f, 0.2f);
                default: return new Color(0.85f, 0.85f, 0.85f);
            }
        }
    }
}
