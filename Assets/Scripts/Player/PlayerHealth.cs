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

        bool godMode;

        public bool IsDown => Health.Value <= 0;

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            if (Keyboard.current != null && Application.isFocused && Keyboard.current.f8Key.wasPressedThisFrame) godMode = !godMode;
            bool want = godMode || !Application.isFocused;
            if (Invulnerable.Value != want) Invulnerable.Value = want;
        }

        public void ServerDamage(int amount)
        {
            if (!IsServer || IsDown || Invulnerable.Value) return;
            Health.Value = Mathf.Max(0, Health.Value - amount);
        }

        public void ServerHeal(int amount)
        {
            if (!IsServer || IsDown) return;
            Health.Value = Mathf.Min(MaxHealth, Health.Value + amount);
        }

        public void ServerReset()
        {
            if (!IsServer) return;
            Health.Value = MaxHealth;
        }
    }
}
