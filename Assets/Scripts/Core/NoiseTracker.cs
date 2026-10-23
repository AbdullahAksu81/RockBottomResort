using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Remembers how loud each player has been lately (host side). Every player noise adds its radius to that player's
    /// loudness, and the loudness fades with a half-life. Stone Shark and Alarm Lambası use it to pick "the loudest player".
    /// </summary>
    public static class NoiseTracker
    {
        /// <summary>Seconds for a player's loudness to halve.</summary>
        public const float HalfLife = 5f;

        struct Entry { public float loudness; public float time; public Vector3 position; }
        static readonly Dictionary<ulong, Entry> entries = new Dictionary<ulong, Entry>();

        static float Decayed(Entry e, float now) => e.loudness * Mathf.Pow(0.5f, Mathf.Max(0f, now - e.time) / HalfLife);

        public static void Record(ulong clientId, Vector3 position, float radius)
        {
            float now = Time.time;
            entries.TryGetValue(clientId, out var e);
            entries[clientId] = new Entry { loudness = Decayed(e, now) + radius, time = now, position = position };
        }

        /// <summary>Current (faded) loudness of this player; 0 if they were never loud.</summary>
        public static float LoudnessOf(ulong clientId) => entries.TryGetValue(clientId, out var e) ? Decayed(e, Time.time) : 0f;

        /// <summary>Where this player last made noise.</summary>
        public static bool TryLastPosition(ulong clientId, out Vector3 position)
        {
            if (entries.TryGetValue(clientId, out var e)) { position = e.position; return true; }
            position = default; return false;
        }

        /// <summary>
        /// Loudest player whose last noise was within range of 'near' and whose loudness is at least minLoudness.
        /// Returns false when nobody qualifies.
        /// </summary>
        public static bool TryLoudest(Vector3 near, float range, float minLoudness, out ulong clientId, out float loudness)
        {
            clientId = NoiseEvents.NoSource; loudness = 0f;
            float now = Time.time, best = minLoudness;
            foreach (var kv in entries)
            {
                if ((kv.Value.position - near).sqrMagnitude > range * range) continue;
                float l = Decayed(kv.Value, now);
                if (l >= best) { best = l; clientId = kv.Key; loudness = l; }
            }
            return clientId != NoiseEvents.NoSource;
        }

        public static void Forget(ulong clientId) => entries.Remove(clientId);

        /// <summary>New day or new session: everyone starts quiet.</summary>
        public static void Reset() => entries.Clear();
    }
}
