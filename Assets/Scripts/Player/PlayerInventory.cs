using RockBottom.Core;
using RockBottom.World;
using Unity.Netcode;

namespace RockBottom.Player
{
    /// <summary>
    /// Per-player carried samples + this day's personal order list.
    /// Host writes; everyone can read (simple for Prototype 0).
    /// </summary>
    public class PlayerInventory : NetworkBehaviour
    {
        public NetworkVariable<int> Moss = new NetworkVariable<int>();
        public NetworkVariable<int> Crystal = new NetworkVariable<int>();
        public NetworkVariable<int> OrderMoss = new NetworkVariable<int>();
        public NetworkVariable<int> OrderCrystal = new NetworkVariable<int>();

        public override void OnNetworkSpawn()
        {
            if (IsServer && DayManager.Instance != null) DayManager.Instance.OnPlayerSpawned(this);
        }

        public void ServerAdd(ItemType type, int amount)
        {
            if (!IsServer) return;
            if (type == ItemType.Moss) Moss.Value += amount; else Crystal.Value += amount;
        }

        /// <summary>Host only: remove items if the player has them (used by hand-to-hand giving).</summary>
        public bool ServerTryTake(ItemType type, int amount)
        {
            if (!IsServer || amount <= 0) return false;
            if (type == ItemType.Moss) { if (Moss.Value < amount) return false; Moss.Value -= amount; }
            else { if (Crystal.Value < amount) return false; Crystal.Value -= amount; }
            return true;
        }

        public void ServerNewDay(int orderMoss, int orderCrystal)
        {
            if (!IsServer) return;
            Moss.Value = 0;      // leftovers are consumed by the end-of-day count
            Crystal.Value = 0;
            OrderMoss.Value = orderMoss;
            OrderCrystal.Value = orderCrystal;
        }

        /// <summary>Host only: took the samples away (missed the elevator); returns how many were lost.</summary>
        public int ServerConfiscate()
        {
            if (!IsServer) return 0;
            int lost = Moss.Value + Crystal.Value;
            Moss.Value = 0; Crystal.Value = 0;
            return lost;
        }

        public bool OrderComplete => Moss.Value >= OrderMoss.Value && Crystal.Value >= OrderCrystal.Value;
    }
}
