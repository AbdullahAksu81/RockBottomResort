using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// The one spa supplement a player may drink per day (GDD 3.14). It lasts until the next morning. The host owns the state;
    /// every peer applies the visible part (lights) and the owner/host apply the numbers (speed, drain, beam, spider sight).
    /// </summary>
    public class PlayerSupplement : NetworkBehaviour
    {
        [SerializeField] SupplementProfile profile;

        public NetworkVariable<byte> Active = new NetworkVariable<byte>(0);

        Light nightLight, gelLight;

        public SupplementProfile Profile => profile;
        public Supplement Current => (Supplement)Active.Value;

        public float RunSpeedMult => profile != null && Current == Supplement.Vitality ? profile.vitalityRunSpeed : 1f;
        public float EnergyDrainMult => profile != null && Current == Supplement.Vitality ? profile.vitalityEnergyDrain : 1f;
        public float LampAngleMult => profile != null && Current == Supplement.NightSight ? profile.nightSightLampAngle : 1f;
        public float SpiderDetectMult => profile != null && Current == Supplement.GlowGel ? profile.glowGelSpiderDetect : 1f;

        public static string Name(Supplement s)
        {
            switch (s)
            {
                case Supplement.Vitality: return "Vitality Shot";
                case Supplement.NightSight: return "Night Sight Drops";
                case Supplement.GlowGel: return "Glow Gel";
                default: return "";
            }
        }

        /// <summary>Benefit first, then the "fine print" side effect, in the resort's own words.</summary>
        public string Describe(Supplement s)
        {
            if (profile == null) return "";
            switch (s)
            {
                case Supplement.Vitality:
                    return $"+{Mathf.RoundToInt((profile.vitalityRunSpeed - 1f) * 100f)}% run speed. Fine print: you tire {Mathf.RoundToInt((profile.vitalityEnergyDrain - 1f) * 100f)}% faster";
                case Supplement.NightSight:
                    return "a faint glow around you. Fine print: your helmet beam narrows";
                case Supplement.GlowGel:
                    return "teammates see you from afar. Fine print: so do the spiders";
                default: return "";
            }
        }

        /// <summary>Host: drink it (one per day). The caller has already taken the money.</summary>
        public bool ServerDrink(Supplement s)
        {
            if (!IsServer || s == Supplement.None || Active.Value != 0) return false;
            Active.Value = (byte)s;
            return true;
        }

        public void ServerClear() { if (IsServer) Active.Value = 0; }

        Light MakeLight(string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.shadows = LightShadows.None;
            return l;
        }

        void LateUpdate()
        {
            if (profile == null || !IsSpawned) return;
            var cur = Current;
            if (cur == Supplement.NightSight)
            {
                if (nightLight == null) nightLight = MakeLight("NightSightLight", new Color(0.75f, 0.85f, 1f));
                nightLight.range = profile.nightSightLightRange; nightLight.intensity = profile.nightSightLightIntensity;
            }
            if (cur == Supplement.GlowGel)
            {
                if (gelLight == null) gelLight = MakeLight("GlowGelLight", new Color(0.5f, 1f, 0.55f));
                gelLight.range = profile.glowGelLightRange; gelLight.intensity = profile.glowGelLightIntensity;
            }
            if (nightLight != null) nightLight.enabled = cur == Supplement.NightSight;
            if (gelLight != null) gelLight.enabled = cur == Supplement.GlowGel;
        }
    }
}
