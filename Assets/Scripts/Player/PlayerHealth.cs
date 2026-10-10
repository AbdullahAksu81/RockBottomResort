using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>Host-authoritative health. At 0 the player is down for the rest of the day (revive comes later, GDD 3.8).</summary>
    public class PlayerHealth : NetworkBehaviour
    {
        public const int MaxHealth = 100;

        public NetworkVariable<int> Health = new NetworkVariable<int>(MaxHealth);

        public bool IsDown => Health.Value <= 0;

        public void ServerDamage(int amount)
        {
            if (!IsServer || IsDown) return;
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
