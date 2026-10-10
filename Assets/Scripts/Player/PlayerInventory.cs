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

        public void ServerNewDay(int orderMoss, int orderCrystal)
        {
            if (!IsServer) return;
            Moss.Value = 0;      // leftovers are consumed by the end-of-day count
            Crystal.Value = 0;
            OrderMoss.Value = orderMoss;
            OrderCrystal.Value = orderCrystal;
        }

        public bool OrderComplete => Moss.Value >= OrderMoss.Value && Crystal.Value >= OrderCrystal.Value;
    }
}
