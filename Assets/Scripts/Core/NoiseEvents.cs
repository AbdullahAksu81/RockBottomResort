using System;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Host-side noise bus (GDD 3.15): actions emit noise, monsters listen.
    /// Player-made noise carries the source client id, so monsters can ask "who is the loudest player around here"
    /// (<see cref="NoiseTracker"/>). Noise with no source (rocks, crashes, decoys) is anonymous and never counts toward that.
    /// </summary>
    public static class NoiseEvents
    {
        public const ulong NoSource = ulong.MaxValue;

        /// <summary>Position and radius of every noise (existing listeners: Director, spider...).</summary>
        public static event Action<Vector3, float> Emitted;

        /// <summary>Same noise plus the player client id that made it (NoSource when anonymous).</summary>
        public static event Action<Vector3, float, ulong> EmittedBy;

        public static void Emit(Vector3 position, float radius) => Emit(position, radius, NoSource);

        public static void Emit(Vector3 position, float radius, ulong sourceClientId)
        {
            float r = radius * RunModifiers.NoiseRadius;
            if (sourceClientId != NoSource) NoiseTracker.Record(sourceClientId, position, r);
            Emitted?.Invoke(position, r);
            EmittedBy?.Invoke(position, r, sourceClientId);
        }
    }
}
