using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Spa supplements (GDD 3.14). Which one a player has drunk today.</summary>
    public enum Supplement : byte { None = 0, Vitality = 1, NightSight = 2, GlowGel = 3 }

    /// <summary>All spa supplement numbers in one Inspector-editable asset (Assets/Settings/SupplementProfile.asset).</summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Supplement Profile")]
    public class SupplementProfile : ScriptableObject
    {
        [Header("Vitality Shot")]
        public int vitalityPrice = 15;
        public float vitalityRunSpeed = 1.25f;          // multiplies sprint speed
        public float vitalityEnergyDrain = 1.5f;        // side effect: passive energy drain multiplier

        [Header("Night Sight Drops")]
        public int nightSightPrice = 15;
        public float nightSightLightRange = 7f;         // a faint personal light around you
        public float nightSightLightIntensity = 1.2f;
        public float nightSightLampAngle = 0.7f;        // side effect: helmet beam angle multiplier

        [Header("Glow Gel")]
        public int glowGelPrice = 12;
        public float glowGelLightRange = 9f;            // teammates see you from far away
        public float glowGelLightIntensity = 1.6f;
        public float glowGelSpiderDetect = 1.5f;        // side effect: spiders notice you from this much farther

        public int Price(Supplement s)
        {
            switch (s)
            {
                case Supplement.Vitality: return vitalityPrice;
                case Supplement.NightSight: return nightSightPrice;
                case Supplement.GlowGel: return glowGelPrice;
                default: return 0;
            }
        }
    }
}
