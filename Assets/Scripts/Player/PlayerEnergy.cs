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
        public static float SwingCost => Balance.P.pickaxeSwingCost;

        static float passiveDrainPerSecond => Balance.P.energyPassiveDrain;
        static float lampDrainPerSecond => Balance.P.lampDrain;

        public NetworkVariable<int> Energy = new NetworkVariable<int>(Max);
        public NetworkVariable<int> Lamp = new NetworkVariable<int>(Max);

        float energyAcc = Max, lampAcc = Max;
        PlayerHealth health;
        PlayerSupplement supplement;

        public bool Exhausted => Energy.Value <= 0;

        void Awake()
        {
            health = GetComponent<PlayerHealth>();
            supplement = GetComponent<PlayerSupplement>();
        }

        public void ServerReset(float energyFraction = 1f)
        {
            if (!IsServer) return;
            lampAcc = Max;
            energyAcc = Max * Mathf.Clamp01(energyFraction);
            Energy.Value = Mathf.RoundToInt(energyAcc); Lamp.Value = Max;
        }

        /// <summary>Spare Lamp Battery: the lamp is full again.</summary>
        public void ServerRechargeLamp()
        {
            if (!IsServer) return;
            lampAcc = Max; Lamp.Value = Max;
        }

        float lastRunTick;

        /// <summary>Owner reports a running step; host charges energy and emits noise (cave day only).</summary>
        [Rpc(SendTo.Server)]
        public void RunTickRpc()
        {
            var clock = DayClock.Instance;
            if (clock == null || !clock.Running || Exhausted || (health != null && health.IsDown)) return;
            float interval = Balance.P.runNoiseInterval;
            if (Time.time - lastRunTick < interval * 0.5f) return; // rate limit
            lastRunTick = Time.time;
            ServerSpend(Balance.P.runEnergyPerSecond * interval * (supplement != null ? supplement.EnergyDrainMult : 1f));
            NoiseEvents.Emit(transform.position, Balance.P.runNoiseRadius, OwnerClientId);
            var st = GetComponent<PlayerStats>();
            if (st != null) { st.ServerAddRun(interval); st.ServerAddNoise(Balance.P.runNoiseRadius); }
        }

        float lastStepNoise;

        /// <summary>Owner reports a noisy step that costs no energy (wading, a creaking bridge); host emits the noise (cave day only).</summary>
        [Rpc(SendTo.Server)]
        public void StepNoiseRpc(float radius)
        {
            var clock = DayClock.Instance;
            if (clock == null || !clock.Running || (health != null && health.IsDown)) return;
            if (Time.time - lastStepNoise < 0.3f) return; // rate limit
            lastStepNoise = Time.time;
            radius = Mathf.Clamp(radius, 0f, 12f);
            NoiseEvents.Emit(transform.position, radius, OwnerClientId);
            var st = GetComponent<PlayerStats>();
            if (st != null) st.ServerAddNoise(radius);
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
                energyAcc = Mathf.Max(0f, energyAcc - passiveDrainPerSecond * RunModifiers.EnergyDrain * (supplement != null ? supplement.EnergyDrainMult : 1f) * dt);
                lampAcc = Mathf.Max(0f, lampAcc - lampDrainPerSecond * RunModifiers.LampDrain * (RockBottom.World.DarkZone.At(transform.position + Vector3.up) ? Balance.P.darkLampDrainMult : 1f) * dt);
                int e = Mathf.RoundToInt(energyAcc), l = Mathf.RoundToInt(lampAcc);
                if (e != Energy.Value) Energy.Value = e;
                if (l != Lamp.Value) Lamp.Value = l;
            }
        }
    }
}
