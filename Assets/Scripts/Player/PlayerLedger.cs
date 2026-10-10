using Unity.Netcode;

namespace RockBottom.Player
{
    /// <summary>Personal money, debt and the last end-of-day settlement (GDD 3.5: rent is personal).</summary>
    public class PlayerLedger : NetworkBehaviour
    {
        public NetworkVariable<int> Money = new NetworkVariable<int>();
        public NetworkVariable<int> Debt = new NetworkVariable<int>();

        // Last settlement, shown on the count screen.
        public NetworkVariable<bool> LastComplete = new NetworkVariable<bool>();
        public NetworkVariable<int> LastRent = new NetworkVariable<int>();
        public NetworkVariable<int> LastSold = new NetworkVariable<int>();
        public NetworkVariable<int> LastDebtAdded = new NetworkVariable<int>();
        public NetworkVariable<int> LastDebtPaid = new NetworkVariable<int>();
    }
}
