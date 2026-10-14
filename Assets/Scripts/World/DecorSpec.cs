using UnityEngine;

namespace RockBottom.World
{
    /// <summary>Per-prefab placement settings for cave decor (see CaveGenerator.SpawnDecor): how often it is picked and how much it is scaled.</summary>
    public class DecorSpec : MonoBehaviour
    {
        [Tooltip("Relative pick chance within its list (1 = normal, 0.25 = rare).")]
        public float weight = 1f;
        public float minScale = 0.6f;
        public float maxScale = 1.6f;
    }
}
