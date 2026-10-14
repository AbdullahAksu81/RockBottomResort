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
                    default: return "green mushroom (small energy)";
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
            // Real model: 4 shapes per kind (picked by id so every peer sees the same one). The root primitive stays as collider.
            string colour = (MushroomKind)Kind.Value == MushroomKind.Red ? "Red" : (MushroomKind)Kind.Value == MushroomKind.Blue ? "Blue" : "Green";
            ModelVisual.Attach(transform, "NatureModels/Mushroom_" + colour + "_" + (int)(NetworkObjectId % 4));
            var r = GetComponentInChildren<Renderer>();
            var light = GetComponentInChildren<Light>(true);
            Color c;
            switch ((MushroomKind)Kind.Value)
            {
                case MushroomKind.Red: c = new Color(0.85f, 0.12f, 0.12f); break;
                case MushroomKind.Blue: c = new Color(0.25f, 0.65f, 1f); break;
                default: c = new Color(0.55f, 0.9f, 0.4f); break;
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
                case MushroomKind.White: energy.ServerRestore(RockBottom.Core.Balance.P.whiteEnergy); chance = RockBottom.Core.Balance.P.whiteHallucinationChance; break;
                case MushroomKind.Red: energy.ServerRestore(RockBottom.Core.Balance.P.redEnergy); health.ServerHeal(RockBottom.Core.Balance.P.redHeal); chance = RockBottom.Core.Balance.P.redHallucinationChance; break;
                case MushroomKind.Blue: energy.ServerRestore(RockBottom.Core.Balance.P.blueEnergy); health.ServerHeal(RockBottom.Core.Balance.P.blueHeal); chance = RockBottom.Core.Balance.P.blueHallucinationChance; break;
            }
            chance = Mathf.Clamp01(chance * RockBottom.Core.RunModifiers.Hallucination);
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
