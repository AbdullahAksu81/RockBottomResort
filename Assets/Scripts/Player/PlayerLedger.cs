using RockBottom.Core;
using Unity.Netcode;

namespace RockBottom.Player
{
    /// <summary>Personal money, debt and the last end-of-day settlement (GDD 3.5: rent is personal).</summary>
    public class PlayerLedger : NetworkBehaviour
    {
        public override void OnNetworkSpawn() { if (IsServer) SaveSystem.RestorePlayer(this); }

        public NetworkVariable<int> Money = new NetworkVariable<int>();
        public NetworkVariable<int> Debt = new NetworkVariable<int>();

        // Last settlement, shown on the count screen.
        public NetworkVariable<bool> LastComplete = new NetworkVariable<bool>();
        public NetworkVariable<int> LastRent = new NetworkVariable<int>();
        public NetworkVariable<int> LastSold = new NetworkVariable<int>();
        public NetworkVariable<int> LastDebtAdded = new NetworkVariable<int>();
        public NetworkVariable<int> LastDebtPaid = new NetworkVariable<int>();
        public NetworkVariable<bool> LeftBehind = new NetworkVariable<bool>();   // missed the elevator (stand-in for the Quiet Wing, GDD 3.21)
        public NetworkVariable<int> LostSamples = new NetworkVariable<int>();
        public NetworkVariable<bool> CreditClaimed = new NetworkVariable<bool>(); // reception's one-time complimentary resort credit
        public NetworkVariable<bool> Ready = new NetworkVariable<bool>(); // boarding lobby: ready to sail (SessionFlow)
        public NetworkVariable<bool> Asleep = new NetworkVariable<bool>(); // in bed in the hotel; everyone asleep starts the next morning
    }
}
