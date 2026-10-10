using System;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Host-side noise bus (GDD 3.15): actions emit noise, monsters listen. Prototype 0 only has emitters;
    /// the spider will subscribe next.
    /// </summary>
    public static class NoiseEvents
    {
        public static event Action<Vector3, float> Emitted;

        public static void Emit(Vector3 position, float radius) => Emitted?.Invoke(position, radius * RunModifiers.NoiseRadius);
    }
}
