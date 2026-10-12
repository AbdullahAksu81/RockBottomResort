using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Energy (GDD 3.2) and lamp battery (GDD 3.3). Host drains and refills; everyone reads the synced ints.
    /// Swinging the pickaxe costs energy; at 0 the player can neither mine nor fight. The lamp dims as its battery drains.
    /// </summary>
    public class PlayerEnergy : NetworkBehaviour
    {
        public const int Max = 100;
        public const float SwingCost = 2f;

        [SerializeField] float passiveDrainPerSecond = 0.06f;   // ~58 per 16-minute day
        [SerializeField] float lampDrainPerSecond = 0.1f;        // lasts ~16 min: slightly short of a full day on purpose

        public NetworkVariable<int> Energy = new NetworkVariable<int>(Max);
        public NetworkVariable<int> Lamp = new NetworkVariable<int>(Max);

        float energyAcc = Max, lampAcc = Max;
        Light lamp;
        float baseIntensity = 3f;
        PlayerHealth health;

        public bool Exhausted => Energy.Value <= 0;

        void Awake()
        {
            health = GetComponent<PlayerHealth>();
            lamp = transform.Find("CameraPivot/Lamp") != null ? transform.Find("CameraPivot/Lamp").GetComponent<Light>() : null;
            if (lamp != null) baseIntensity = lamp.intensity;
        }

        public void ServerReset()
        {
            if (!IsServer) return;
            energyAcc = lampAcc = Max;
            Energy.Value = Max; Lamp.Value = Max;
        }

        /// <summary>Spare Lamp Battery: the lamp is full again.</summary>
        public void ServerRechargeLamp()
        {
            if (!IsServer) return;
            lampAcc = Max; Lamp.Value = Max;
        }

        public void ServerSpend(float amount)
        {
            if (!IsServer) return;
            energyAcc = Mathf.Max(0f, energyAcc - amount * RunModifiers.EnergyDrain);
            Energy.Value = Mathf.RoundToInt(energyAcc);
        }

        public void ServerRestore(float amount)
        {
            if (!IsServer) return;
            energyAcc = Mathf.Min(Max, energyAcc + amount * RunModifiers.FoodEnergy);
            Energy.Value = Mathf.RoundToInt(energyAcc);
        }

        void Update()
        {
            if (IsServer && DayClock.Instance != null && DayClock.Instance.Running && (health == null || !health.IsDown))
            {
                float dt = Time.deltaTime;
                energyAcc = Mathf.Max(0f, energyAcc - passiveDrainPerSecond * RunModifiers.EnergyDrain * dt);
                lampAcc = Mathf.Max(0f, lampAcc - lampDrainPerSecond * RunModifiers.LampDrain * dt);
                int e = Mathf.RoundToInt(energyAcc), l = Mathf.RoundToInt(lampAcc);
                if (e != Energy.Value) Energy.Value = e;
                if (l != Lamp.Value) Lamp.Value = l;
            }
            // Everyone sees every lamp dim as its battery runs low.
            if (lamp != null) lamp.intensity = baseIntensity * Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(Lamp.Value / 40f));
        }
    }
}
