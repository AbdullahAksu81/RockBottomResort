using System;
using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// One place that knows how to count and spawn each monster type by id.
    /// The Director, the F1 panel and the test tools read this instead of hard-coding "spider" / "bellboy".
    /// A new monster registers itself once (see <see cref="Register"/>), for example from a [RuntimeInitializeOnLoadMethod].
    /// </summary>
    public static class MonsterRegistry
    {
        public sealed class Def
        {
            public string id;
            public string label;            // F1 panel button text
            public Func<int> count;         // how many are alive right now
            public Action<Vector3> spawn;   // host only: spawn one at this point
            public bool directorSpawns = true; // false: only the F1 panel / special scripts spawn it
        }

        static readonly Dictionary<string, Def> defs = new Dictionary<string, Def>();
        static readonly List<Def> ordered = new List<Def>();

        static MonsterRegistry()
        {
            Register("spider", "Spider",
                () => UnityEngine.Object.FindObjectsByType<SpiderAI>(FindObjectsSortMode.None).Length,
                p => { var s = RockBottom.World.SampleSpawner.Instance; if (s != null) s.SpawnSpiderAt(p); });
            Register("bellboy", "Bellboy",
                () => UnityEngine.Object.FindObjectsByType<BellboyAI>(FindObjectsSortMode.None).Length,
                p => { var s = RockBottom.World.SampleSpawner.Instance; if (s != null) s.SpawnBellboyAt(p); });
        }

        /// <summary>Add (or replace) a monster type. Safe to call more than once for the same id.</summary>
        public static void Register(string id, string label, Func<int> count, Action<Vector3> spawn, bool directorSpawns = true)
        {
            var d = new Def { id = id, label = label, count = count, spawn = spawn, directorSpawns = directorSpawns };
            if (defs.TryGetValue(id, out var old)) ordered.Remove(old);
            defs[id] = d; ordered.Add(d);
        }

        public static bool TryGet(string id, out Def def) => defs.TryGetValue(id, out def);

        public static IReadOnlyList<Def> All => ordered;

        public static bool Has(string id) => defs.ContainsKey(id);

        /// <summary>Alive count for this id (0 for unknown ids).</summary>
        public static int CountOf(string id) => defs.TryGetValue(id, out var d) && d.count != null ? d.count() : 0;

        /// <summary>Host only. False when the id is unknown.</summary>
        public static bool Spawn(string id, Vector3 position)
        {
            if (!defs.TryGetValue(id, out var d) || d.spawn == null) return false;
            d.spawn(position);
            return true;
        }
    }
}
