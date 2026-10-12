using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// How dark the cave is and how the miner's helmet lamp behaves (GDD 3.3 / 8.4). Lives in a ScriptableObject
    /// (Assets/Settings/CaveLightingProfile.asset) so it can be tuned in the Inspector, even during play, without code.
    /// </summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Cave Lighting Profile")]
    public class CaveLightingProfile : ScriptableObject
    {
        [Header("Cave darkness (0 = old bright brochure look, 1 = pitch black outside the lamp)")]
        [Range(0f, 1f)] public float caveDarkness = 0.85f;

        [Header("Bright look (hotel, and the cave at darkness 0)")]
        public Color brightAmbient = new Color(0.45f, 0.42f, 0.5f);
        public Color brightFog = new Color(0.55f, 0.5f, 0.6f);
        public float brightFogDensity = 0.022f;

        [Header("Dark look (the cave at darkness 1)")]
        public Color darkAmbient = new Color(0.012f, 0.012f, 0.02f);
        public Color darkFog = new Color(0.012f, 0.012f, 0.02f);
        public float darkFogDensity = 0.04f;

        [Header("Helmet lamp (spot light on the head)")]
        public float lampIntensity = 22f;
        public float lampRange = 24f;
        [Range(20f, 120f)] public float lampOuterAngle = 60f;
        [Range(5f, 100f)] public float lampInnerAngle = 28f;
        [Tooltip("How fast the beam catches up with where you look (higher = stiffer, lower = more helmet sway).")]
        public float lampFollowSpeed = 14f;
        [Tooltip("Battery % under which the beam flickers.")]
        public float lampFlickerBelow = 10f;
    }
}
