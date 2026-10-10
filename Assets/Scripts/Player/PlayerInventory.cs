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
            if (IsServer)
            {
                // Placeholder list. Later: generated per player per day (GDD 3.11).
                OrderMoss.Value = 3;
                OrderCrystal.Value = 1;
            }
        }

        public void ServerAdd(ItemType type, int amount)
        {
            if (!IsServer) return;
            if (type == ItemType.Moss) Moss.Value += amount; else Crystal.Value += amount;
        }

        public bool OrderComplete => Moss.Value >= OrderMoss.Value && Crystal.Value >= OrderCrystal.Value;
    }
}
