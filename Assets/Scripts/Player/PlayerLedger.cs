using RockBottom.Core;
using Unity.Netcode;

namespace RockBottom.Player
{
    /// <summary>Personal money and rent status (GDD 3.24: rent is a personal nightly money amount, no debt).</summary>
    public class PlayerLedger : NetworkBehaviour
    {
        public override void OnNetworkSpawn() { if (IsServer) SaveSystem.RestorePlayer(this); }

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
    }
}
