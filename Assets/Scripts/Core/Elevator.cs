using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// 18:00 elevator (GDD 3.6). The window opens at 18:00 and lasts WindowSeconds. Players must be on the lobby pad.
    /// It leaves early when every living player is aboard and no majority votes to hold (tie = leave);
    /// otherwise it leaves when the timer runs out. Anyone still outside is left behind and loses their samples
    /// (stand-in for the Quiet Wing, GDD 3.21). Host decides; everyone sees the synced numbers.
    /// </summary>
    public class Elevator : NetworkBehaviour
    {
        public static Elevator Instance { get; private set; }
        public const float PadRadius = 5f;
        float windowSeconds => Balance.P.elevatorWindowSeconds;

        public NetworkVariable<float> SecondsLeft = new NetworkVariable<float>();
        public NetworkVariable<int> Aboard = new NetworkVariable<int>();
        public NetworkVariable<int> Alive = new NetworkVariable<int>();
        public NetworkVariable<int> HoldVotes = new NetworkVariable<int>();

        readonly System.Collections.Generic.HashSet<ulong> holders = new System.Collections.Generic.HashSet<ulong>();
        bool wasOpen;

        void Awake() { Instance = this; }

        public static Vector3 PadCenter =>
            CaveGenerator.Instance != null && CaveGenerator.Instance.IsGenerated ? CaveGenerator.Instance.RoomCenterByIndex(0) : Vector3.zero;

        /// <summary>Inside the cave's elevator cabin (it replaced the old yellow pad).</summary>
        public static bool IsOnPad(Vector3 position)
        {
            if (Cabin.Cave != null) return Cabin.Cave.Contains(position, 0f);
            var d = position - PadCenter; d.y = 0f;
            return d.magnitude <= PadRadius;
        }

        public void ServerToggleHold(ulong id)
        {
            if (!IsServer) return;
            if (!holders.Remove(id)) holders.Add(id);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ToggleHoldRpc(RpcParams rpcParams = default)
        {
            ServerToggleHold(rpcParams.Receive.SenderClientId);
        }

        void Update()
        {
            if (!IsServer) return;
            var clock = DayClock.Instance;
            if (clock == null) return;
            bool open = clock.ElevatorOpen.Value && !clock.DayOver.Value;
            if (open && !wasOpen) { SecondsLeft.Value = windowSeconds; holders.Clear(); }
            if (!open && wasOpen) { holders.Clear(); HoldVotes.Value = 0; }
            wasOpen = open;
            if (!open) return;

            SecondsLeft.Value = Mathf.Max(0f, SecondsLeft.Value - Time.deltaTime);

            int alive = 0, aboard = 0, hold = 0;
            foreach (var c in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (h != null && h.IsDown) continue;
                alive++;
                if (IsOnPad(c.PlayerObject.transform.position))
                {
                    aboard++;
                    if (holders.Contains(c.ClientId)) hold++;
                }
            }
            Alive.Value = alive; Aboard.Value = aboard; HoldVotes.Value = hold;

            bool allAboard = alive == 0 || aboard == alive;
            bool holdMajority = hold * 2 > aboard;           // a tie leaves
            if (SecondsLeft.Value <= 0f || (allAboard && !holdMajority)) Depart();
        }

        void Depart()
        {
            foreach (var c in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                var led = c.PlayerObject.GetComponent<PlayerLedger>();
                bool down = h != null && h.IsDown;
                bool left = !down && !IsOnPad(c.PlayerObject.transform.position);
                led.LeftBehind.Value = left;
                led.LostSamples.Value = left ? c.PlayerObject.GetComponent<PlayerInventory>().ServerConfiscate() : 0;
            }
            DayClock.Instance.ServerFinishDay();
            if (CabinController.Instance != null) CabinController.Instance.ServerBeginAscend(); // doors close, the cabin carries everyone to the hotel
        }
    }
}
