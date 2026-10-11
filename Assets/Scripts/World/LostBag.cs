using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Lost bag (GDD 3.8): when a player goes down, their carried samples drop here. Anyone can take it
    /// the same day; it is cleaned up with the day (SampleSpawner tracks it).
    /// </summary>
    public class LostBag : NetworkBehaviour
    {
        public NetworkVariable<int> Moss = new NetworkVariable<int>();
        public NetworkVariable<int> Crystal = new NetworkVariable<int>();
        public NetworkVariable<ulong> OriginalOwner = new NetworkVariable<ulong>();

        /// <summary>Host: move everything in the bag to the taker and remove the bag.</summary>
        public void ServerTakeAll(PlayerInventory taker)
        {
            if (!IsServer || !IsSpawned || taker == null) return;
            if (Moss.Value > 0) taker.ServerAdd(ItemType.Moss, Moss.Value);
            if (Crystal.Value > 0) taker.ServerAdd(ItemType.Crystal, Crystal.Value);
            Moss.Value = 0; Crystal.Value = 0;
            NetworkObject.Despawn(true);
        }
    }
}
