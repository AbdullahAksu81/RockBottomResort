using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    public enum MushroomKind : byte { White, Red, Blue }

    /// <summary>
    /// Edible cave mushroom (GDD 3.18). Eating restores energy and health. Hallucination comes later (needs the effects pass).
    /// Looks tell the kind: plain white = small energy, red = big energy and health, glowing blue = mostly health.
    /// </summary>
    public class Mushroom : NetworkBehaviour
    {
        public NetworkVariable<byte> Kind = new NetworkVariable<byte>((byte)MushroomKind.White);

        public string DisplayName
        {
            get
            {
                switch ((MushroomKind)Kind.Value)
                {
                    case MushroomKind.Red: return "red-spotted mushroom (big energy and health)";
                    case MushroomKind.Blue: return "glowing blue mushroom (health)";
                    default: return "white mushroom (small energy)";
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            Kind.OnValueChanged += (a, b) => ApplyLook();
            ApplyLook();
        }

        void ApplyLook()
        {
            var r = GetComponentInChildren<Renderer>();
            var light = GetComponentInChildren<Light>(true);
            Color c;
            switch ((MushroomKind)Kind.Value)
            {
                case MushroomKind.Red: c = new Color(0.85f, 0.12f, 0.12f); break;
                case MushroomKind.Blue: c = new Color(0.25f, 0.65f, 1f); break;
                default: c = new Color(0.92f, 0.92f, 0.85f); break;
            }
            if (r != null) { var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); mpb.SetColor("_Color", c); r.SetPropertyBlock(mpb); }
            if (light != null)
            {
                // The dark cave: every mushroom glows a little in its own colour; the blue one the most.
                bool blue = (MushroomKind)Kind.Value == MushroomKind.Blue;
                light.enabled = true;
                light.color = c;
                light.intensity = blue ? 1.5f : 0.7f;
                light.range = blue ? 6f : 4f;
            }
        }

        /// <summary>Host only: apply the meal and remove the mushroom.</summary>
        public void ServerEat(PlayerEnergy energy, PlayerHealth health, PlayerHallucination hallucination = null)
        {
            if (!IsServer || !IsSpawned) return;
            float chance = 0f;
            switch ((MushroomKind)Kind.Value)
            {
                case MushroomKind.White: energy.ServerRestore(20f); chance = 0.10f; break;
                case MushroomKind.Red: energy.ServerRestore(45f); health.ServerHeal(25); chance = 0.35f; break;
                case MushroomKind.Blue: energy.ServerRestore(10f); health.ServerHeal(40); chance = 0.20f; break;
            }
            if (hallucination != null && Random.value < chance)
            {
                float seconds = Random.Range(PlayerHallucination.MinSeconds, PlayerHallucination.MaxSeconds);
                hallucination.ServerHallucinatingUntil = Time.time + seconds;
                hallucination.TriggerRpc(seconds);
            }
            NetworkObject.Despawn(true);
        }
    }
}
