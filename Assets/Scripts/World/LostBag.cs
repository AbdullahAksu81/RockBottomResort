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
        public NetworkVariable<ulong> Gear = new NetworkVariable<ulong>(); // 4 bits per GearKind (index = kind, kinds 1-15)
        /// <summary>Rounds loaded in the guns of this bag, same 4-bits-per-kind layout as <see cref="Gear"/>.</summary>
        public NetworkVariable<ulong> Loaded = new NetworkVariable<ulong>();
        public int LoadedOf(GearKind k) => (int)((Loaded.Value >> (4 * (int)k)) & 0xFUL);
        public NetworkVariable<ulong> OriginalOwner = new NetworkVariable<ulong>();
        /// <summary>Money inside (only secret-room stashes carry any).</summary>
        public NetworkVariable<int> Cash = new NetworkVariable<int>();
        /// <summary>A forgotten staff stash found in a secret room, not a downed player's bag.</summary>
        public const ulong StashOwner = ulong.MaxValue;
        public bool IsStash => OriginalOwner.Value == StashOwner;

        public int GearCount(GearKind k) => (int)((Gear.Value >> (4 * (int)k)) & 0xFUL);
        public int GearTotal { get { int n = 0; for (int k = 1; k <= 15; k++) n += GearCount((GearKind)k); return n; } }

        /// <summary>Host: move everything in the bag to the taker and remove the bag. Gear that does not fit on the hotbar stays in the bag.</summary>
        public void ServerTakeAll(PlayerInventory taker, PlayerHotbar hotbar = null)
        {
            if (!IsServer || !IsSpawned || taker == null) return;
            if (Moss.Value > 0) taker.ServerAdd(ItemType.Moss, Moss.Value);
            if (Crystal.Value > 0) taker.ServerAdd(ItemType.Crystal, Crystal.Value);
            Moss.Value = 0; Crystal.Value = 0;
            if (Cash.Value > 0)
            {
                var led = taker.GetComponent<PlayerLedger>();
                if (led != null) led.Money.Value += Cash.Value;
                Cash.Value = 0;
            }
            ulong left = Gear.Value;
            if (hotbar != null)
            {
                left = 0;
                for (int k = 1; k <= 15; k++)
                {
                    int n = GearCount((GearKind)k);
                    if (n > 0) n = RockBottom.Player.Gear.IsGun((GearKind)k) ? hotbar.ServerAddGun((GearKind)k, n, LoadedOf((GearKind)k)) : hotbar.ServerAdd((GearKind)k, n);
                    left += (ulong)n << (4 * k);
                }
            }
            Gear.Value = left;
            if (left == 0) NetworkObject.Despawn(true);
        }
    }
}
