using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>Personal money and rent status (GDD 3.24: rent is a personal nightly money amount, no debt).</summary>
    public class PlayerLedger : NetworkBehaviour
    {
        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            RoomOpen.OnValueChanged += OnRoomOpenChanged;
            AssignRoom();
            SaveSystem.RestorePlayer(this);
            HasBed.Value = !Unpaid.Value;
            var clock = DayClock.Instance;
            RoomOpen.Value = clock == null || !clock.DayOver.Value;   // joining in the evening: the door is locked like everyone's
        }

        public override void OnNetworkDespawn() { RoomOpen.OnValueChanged -= OnRoomOpenChanged; }

        /// <summary>Locking the room also shuts its door; unlocking never opens it (the guest presses [E] on the door).</summary>
        void OnRoomOpenChanged(bool oldValue, bool newValue) { if (IsServer && !newValue) DoorAjar.Value = false; }

        /// <summary>Each guest gets the lowest free hotel room (0-3 in the east wing).</summary>
        void AssignRoom()
        {
            var used = new bool[8];
            foreach (var o in FindObjectsByType<PlayerLedger>(FindObjectsSortMode.None))
            {
                if (o == this || !o.IsSpawned) continue;
                int r = o.Room.Value;
                if (r >= 0 && r < used.Length) used[r] = true;
            }
            int pick = 0;
            while (pick < used.Length - 1 && used[pick]) pick++;
            Room.Value = pick;
        }

        /// <summary>The guest's own hotel room (GDD 3.24).</summary>
        public NetworkVariable<int> Room = new NetworkVariable<int>(0);
        /// <summary>The door is locked in the evening until the rent is settled at the front desk; open in the morning.</summary>
        public NetworkVariable<bool> RoomOpen = new NetworkVariable<bool>(true);
        /// <summary>The room door is physically open. Only changes when someone presses [E] on the door (needs RoomOpen); resets when the room locks.</summary>
        public NetworkVariable<bool> DoorAjar = new NetworkVariable<bool>(false);
        /// <summary>The bed is missing from the room after a night the rent was not paid.</summary>
        public NetworkVariable<bool> HasBed = new NetworkVariable<bool>(true);

        public NetworkVariable<int> Money = new NetworkVariable<int>();

        // Last settlement, shown on the count screen.
        public NetworkVariable<int> LastRent = new NetworkVariable<int>();
        /// <summary>Could not pay last night's rent (GDD 3.24): the next morning starts with less energy; no debt.</summary>
        public NetworkVariable<bool> Unpaid = new NetworkVariable<bool>();
        public NetworkVariable<bool> LeftBehind = new NetworkVariable<bool>();   // missed the elevator (stand-in for the Quiet Wing, GDD 3.21)
        public NetworkVariable<int> LostSamples = new NetworkVariable<int>();
        public NetworkVariable<bool> CreditClaimed = new NetworkVariable<bool>(); // reception's one-time complimentary resort credit
        public NetworkVariable<bool> Ready = new NetworkVariable<bool>(); // boarding lobby: ready to sail (SessionFlow)
        public NetworkVariable<bool> Asleep = new NetworkVariable<bool>(); // in bed in the hotel; everyone asleep starts the next morning
        /// <summary>Lost items put in the basket by the cave elevator (GDD 3.28): worth fixed at deposit, paid out at reception; stays until collected.</summary>
        public NetworkVariable<int> LostEarnings = new NetworkVariable<int>();
        public NetworkVariable<int> LostItemsCount = new NetworkVariable<int>();
    }
}
