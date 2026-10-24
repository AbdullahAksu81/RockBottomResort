using System;
using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Hand-made corrections for how each item sits in another player's (or a dummy's) hand: move, turn (around the grip point) and scale per item.
    /// Edited live in the F1 panel (Dummies tab); "Save" writes Resources/HandSocketTuning.json, which is loaded at start.
    /// </summary>
    public static class HandHoldTuning
    {
        [Serializable] public class Entry { public int kind; public Vector3 pos; public Vector3 euler; public float scale = 1f; }
        [Serializable] class File { public List<Entry> items = new List<Entry>(); }

        static readonly Dictionary<GearKind, Entry> map = new Dictionary<GearKind, Entry>();
        static bool loaded;
        /// <summary>Bumped on every edit so holders know to re-apply.</summary>
        public static int Version { get; private set; }

        static void Load()
        {
            if (loaded) return; loaded = true;
            var ta = Resources.Load<TextAsset>("HandSocketTuning");
            if (ta == null) return;
            var f = JsonUtility.FromJson<File>(ta.text);
            if (f != null) foreach (var e in f.items) map[(GearKind)e.kind] = e;
        }

        public static Entry Get(GearKind k)
        {
            Load();
            if (!map.TryGetValue(k, out var e)) { e = new Entry { kind = (int)k, scale = 1f }; map[k] = e; }
            return e;
        }

        public static void Touch() { Version++; }
        public static void Reset(GearKind k) { var e = Get(k); e.pos = Vector3.zero; e.euler = Vector3.zero; e.scale = 1f; Version++; }

        /// <summary>Writes the values next to the project's Resources so they survive play mode and ship with the game. Editor only.</summary>
        public static string Save()
        {
#if UNITY_EDITOR
            Load();
            var f = new File();
            foreach (var kv in map) f.items.Add(kv.Value);
            string path = System.IO.Path.Combine(Application.dataPath, "Resources/HandSocketTuning.json");
            System.IO.File.WriteAllText(path, JsonUtility.ToJson(f, true));
            UnityEditor.AssetDatabase.Refresh();
            return "Saved: Assets/Resources/HandSocketTuning.json";
#else
            return "Saving works in the editor only";
#endif
        }
    }
}
