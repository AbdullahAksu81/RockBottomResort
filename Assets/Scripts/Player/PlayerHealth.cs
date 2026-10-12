using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>Host-authoritative health. At 0 the player is down for the rest of the day (revive comes later, GDD 3.8).</summary>
    public class PlayerHealth : NetworkBehaviour
    {
        public const int MaxHealth = 100;

        public NetworkVariable<int> Health = new NetworkVariable<int>(MaxHealth);

        /// <summary>
        /// Test convenience (owner-written): a player whose window is not focused cannot be hurt, so the idle
        /// second window of a two-copy test does not die. F8 toggles manual god mode on the focused window.
        /// </summary>
        public NetworkVariable<bool> Invulnerable = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Server-written 0..1 progress of a revive in progress on this (down) player, for the HUD.</summary>
        public NetworkVariable<float> ReviveProgress = new NetworkVariable<float>(0f);

        public static int ReviveHealth => RockBottom.Core.Balance.P.reviveHealth;
        public static float ReviveMinEnergy => RockBottom.Core.Balance.P.reviveMinEnergy;

        /// <summary>Test convenience (developer panel): this window's player takes no damage.</summary>
        public bool GodMode;

        public bool IsDown => Health.Value <= 0;

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            bool want = GodMode || !Application.isFocused;
            if (Invulnerable.Value != want) Invulnerable.Value = want;
        }

        public void ServerDamage(int amount)
        {
            if (!IsServer || IsDown || Invulnerable.Value) return;
            int before = Health.Value;
            Health.Value = Mathf.Max(0, Health.Value - amount);
            var st = GetComponent<PlayerStats>();
            if (st != null) st.ServerAddDamage(before - Health.Value);
            if (Health.Value <= 0) DropBag();
        }

        void DropBag()
        {
            var inv = GetComponent<PlayerInventory>();
            RockBottom.World.PartItem.ServerReleaseAllFor(OwnerClientId);
            if (inv == null || RockBottom.World.SampleSpawner.Instance == null) return;
            int moss = inv.Moss.Value, crystal = inv.Crystal.Value;
            var hb = GetComponent<PlayerHotbar>();
            ulong gear = hb != null ? hb.ServerTakeAllGearPacked() : 0UL; // everything but the pickaxe goes in the bag
            if (moss + crystal <= 0 && gear == 0) return;
            inv.ServerConfiscate();
            RockBottom.World.SampleSpawner.Instance.ServerDropBag(transform.position, OwnerClientId, moss, crystal, gear);
        }

        public void ServerHeal(int amount)
        {
            if (!IsServer || IsDown) return;
            Health.Value = Mathf.Min(MaxHealth, Health.Value + amount);
        }

        /// <summary>Teammate finished the 5 s revive (GDD 3.8): back up with low health and energy.</summary>
        public void ServerRevive()
        {
            if (!IsServer || !IsDown) return;
            Health.Value = ReviveHealth;
            ReviveProgress.Value = 0f;
            var en = GetComponent<PlayerEnergy>();
            if (en != null && en.Energy.Value < ReviveMinEnergy) en.ServerRestore(ReviveMinEnergy - en.Energy.Value);
        }

        public void ServerReset()
        {
            if (!IsServer) return;
            Health.Value = MaxHealth;
            ReviveProgress.Value = 0f;
        }
    }
}
