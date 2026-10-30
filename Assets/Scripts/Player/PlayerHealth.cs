using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>Host-authoritative health. At 0 the player is down for the rest of the day (revive comes later, GDD 3.8).</summary>
    public class PlayerHealth : NetworkBehaviour
    {
        public const int MaxHealth = 100;

        /// <summary>Landing speed (m/s) above which a fall hurts: a ~4 m drop. Jumps and small steps are safe.</summary>
        public const float FallSafeSpeed = 9f;
        public const int FallMaxDamage = 30;
        const float FallDamagePerSpeed = 6f;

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

        /// <summary>Dead for the rest of the day (Stone Shark, Animatör penalty): hands cannot revive them, only a Medkit can. Also cleared by ServerReset (next morning).</summary>
        public NetworkVariable<bool> Doomed = new NetworkVariable<bool>(false);

        public bool IsDown => Health.Value <= 0;

        // ---- Status effects set by monsters (the host writes, everyone reads) ----

        /// <summary>Per-player gravity multiplier on top of RunModifiers.Gravity. 1 = normal, -1 = falls upward (Anti-Gravity Foam).</summary>
        public NetworkVariable<float> GravityMult = new NetworkVariable<float>(1f);

        /// <summary>Frozen solid (Amber Scorpion): no movement, looking or tool use; talking still works. Gravity still applies.</summary>
        public NetworkVariable<bool> Frozen = new NetworkVariable<bool>(false);

        /// <summary>Hypnotised by a Disco Eye: walked to it, dances, no tool use, no jumping. Only breaking the eye (or dying) ends it.</summary>
        public NetworkVariable<bool> Hypnotized = new NetworkVariable<bool>(false);
        public void ServerSetHypnotized(bool on) { if (IsServer) Hypnotized.Value = on && !IsDown; }

        public void ServerSetGravityMult(float mult) { if (IsServer) GravityMult.Value = mult; }
        public void ServerSetFrozen(bool frozen) { if (IsServer && !IsDown) Frozen.Value = frozen; }

        /// <summary>Instant death with no revive and the bag dropped where they stand (Stone Shark). Same rule as the Animatör penalty.</summary>
        public void ServerKillNoRevive() => ServerKillForDay();

        public void ServerKillForDay()
        {
            if (!IsServer || IsDown) return;
            Doomed.Value = true;
            int before = Health.Value;
            Health.Value = 0;
            var st = GetComponent<PlayerStats>();
            if (st != null) st.ServerAddDamage(before);
            DropBag();
        }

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
            if (before > Health.Value && GetComponent<DummyPlayer>() == null) RockBottom.World.PartItem.ServerWearFor(OwnerClientId);
            if (Health.Value <= 0) DropBag();
        }

        /// <summary>Owner reports a hard landing; the host applies non-lethal damage (at most 30, always leaves 1 HP).</summary>
        [Rpc(SendTo.Server)]
        public void FallDamageRpc(float impactSpeed)
        {
            if (IsDown || Invulnerable.Value) return;
            int dmg = Mathf.Min(FallMaxDamage, Mathf.RoundToInt((impactSpeed - FallSafeSpeed) * FallDamagePerSpeed));
            dmg = Mathf.Min(dmg, Health.Value - 1);
            if (dmg > 0) ServerDamage(dmg);
        }

        void DropBag()
        {
            var inv = GetComponent<PlayerInventory>();
            if (GetComponent<DummyPlayer>() == null) RockBottom.World.PartItem.ServerReleaseAllFor(OwnerClientId);
            if (inv == null || RockBottom.World.SampleSpawner.Instance == null) return;
            int moss = inv.Moss.Value, crystal = inv.Crystal.Value;
            var hb = GetComponent<PlayerHotbar>();
            ulong gear = 0UL, loaded = 0UL;
            if (hb != null) gear = hb.ServerTakeAllGearPacked(out loaded); // the whole hotbar (weapons included, with the rounds in them) goes in the bag
            if (moss + crystal <= 0 && gear == 0) return;
            inv.ServerConfiscate();
            RockBottom.World.SampleSpawner.Instance.ServerDropBag(transform.position, OwnerClientId, moss, crystal, gear, loaded);
        }

        public void ServerHeal(int amount)
        {
            if (!IsServer || IsDown) return;
            Health.Value = Mathf.Min(MaxHealth, Health.Value + amount);
        }

        /// <summary>Dev panel / tests: back up with low health and energy (not for the dead for the day).</summary>
        public void ServerRevive() => ServerReviveWith(ReviveHealth, false);

        /// <summary>A Pill Bottle (fainted guest) or a Medkit (liftDoom: also a guest who died for the day) finished its revive: back up with this health and at least the minimum energy.</summary>
        public void ServerReviveWith(int hp, bool liftDoom)
        {
            if (!IsServer || !IsDown || (Doomed.Value && !liftDoom)) return;
            Doomed.Value = false;
            Health.Value = Mathf.Max(1, hp);
            ReviveProgress.Value = 0f;
            var en = GetComponent<PlayerEnergy>();
            if (en != null && en.Energy.Value < ReviveMinEnergy) en.ServerRestore(ReviveMinEnergy - en.Energy.Value);
        }

        public void ServerReset()
        {
            if (!IsServer) return;
            Health.Value = MaxHealth;
            ReviveProgress.Value = 0f;
            Doomed.Value = false;
            GravityMult.Value = 1f;
            Frozen.Value = false;
            Hypnotized.Value = false;
        }
    }
}
