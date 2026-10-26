using System.Collections.Generic;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Runs the elevator cabins and the morning/evening flow around them (GDD 3.6, 8.1). Host-authoritative.
    /// Morning (hotel): pull the lever to pick the floor, press the button with everyone inside; the doors close,
    /// the cabin "travels" (everyone is teleported while the doors are shut) and opens in the cave.
    /// Evening: the cave elevator departs at 18:00 (see Elevator), the cabin carries everyone to the hotel,
    /// the count is shown, and everyone going to bed starts the next morning.
    /// </summary>
    public class CabinController : NetworkBehaviour
    {
        public static CabinController Instance { get; private set; }
        public enum DayPhase { Morning, Day, Evening }

        const float CloseSeconds = 1.6f, RideSeconds = 3.5f, UseReach = 4.5f;

        public NetworkVariable<bool> HotelClosed = new NetworkVariable<bool>(false);
        public NetworkVariable<bool> CaveClosed = new NetworkVariable<bool>(true);
        public NetworkVariable<bool> Riding = new NetworkVariable<bool>(false);
        public NetworkVariable<bool> RideDown = new NetworkVariable<bool>(true);
        public NetworkVariable<bool> Busy = new NetworkVariable<bool>(false);      // doors closing or cabin travelling
        public NetworkVariable<int> Sleepers = new NetworkVariable<int>(0);
        public NetworkVariable<int> PlayerCount = new NetworkVariable<int>(0);

        enum Stage { None, Closing, Riding }
        Stage stage;
        float timer, tick;
        bool descending, forced;
        readonly HashSet<ulong> placed = new HashSet<ulong>();
        readonly List<ulong> outsiders = new List<ulong>();
        bool shaking;
        Vector3 shakeBase;

        void Awake() { Instance = this; }

        public bool DoorsClosed(bool hotel) => hotel ? HotelClosed.Value : CaveClosed.Value;

        public static DayPhase Current
        {
            get
            {
                var c = DayClock.Instance;
                if (c == null) return DayPhase.Morning;
                if (c.DayOver.Value) return DayPhase.Evening;
                return c.Started.Value ? DayPhase.Day : DayPhase.Morning;
            }
        }

        /// <summary>Where a player appears when joining: the hotel lobby, or inside the cave cabin if the day is already running.</summary>
        public static Vector3 SpawnFor(ulong clientId)
        {
            if (Current == DayPhase.Day && Cabin.Cave != null) return Cabin.Cave.Interior((int)clientId);
            return Hotel.LobbySpawn(clientId);
        }

        public override void OnNetworkSpawn()
        {
            Riding.OnValueChanged += OnRidingChanged;
            if (IsServer)
            {
                HotelClosed.Value = false; CaveClosed.Value = true;
                Riding.Value = false; Busy.Value = false;
            }
        }

        public override void OnNetworkDespawn() { Riding.OnValueChanged -= OnRidingChanged; }

        // ---------------- prompts (client side, from synced state) ----------------

        /// <summary>Bed prompt for the local guest: own room only, locked until the rent is settled, floor when the bed is gone (GDD 3.24).</summary>
        public static string BedPrompt(PlayerLedger led, int room)
        {
            var ctl = Instance;
            if (led == null || ctl == null) return "";
            if (Current != DayPhase.Evening) return "You are not tired yet. Work first, sleep after 18:00.";
            if (led.Room.Value % 4 != room) return "This is not your room.";
            if (!led.RoomOpen.Value) return "Your room is locked. Settle tonight's rent at the front desk.";
            if (ctl.Busy.Value) return "";
            return (led.HasBed.Value ? "[E] Go to bed" : "[E] Sleep on the floor (the bed was removed)") + $" ({ctl.Sleepers.Value}/{ctl.PlayerCount.Value} asleep)";
        }

        /// <summary>Guest room door prompt: locked until the rent is settled; once unlocked anyone opens or closes it with [E].</summary>
        public static string DoorPrompt(int room)
        {
            if (room >= 4) return "This door is locked. Nobody has the key.";   // rooms 5 and 6 are never rented (GDD 3.26 item 7)
            PlayerLedger owner = null;
            foreach (var l in FindObjectsByType<PlayerLedger>(FindObjectsSortMode.None))
                if (l.IsSpawned && l.Room.Value % 4 == room) { owner = l; break; }
            if (owner == null) return $"Room {room + 1} is vacant. The door is locked.";
            if (!owner.RoomOpen.Value) return $"Room {room + 1} is locked. Rent is settled at the front desk.";
            return owner.DoorAjar.Value ? "[E] Close the door" : "[E] Open the door";
        }

        public static string PromptFor(CabinPart part, bool inHotel, int floor = 0)
        {
            var ctl = Instance; var prog = CaveProgress.Instance;
            if (ctl == null || prog == null) return "";
            var phase = Current;
            switch (part)
            {
                case CabinPart.Lever:
                    if (!inHotel) return "The lever is locked: this elevator only goes up.";
                    if (phase != DayPhase.Morning) return "The lever is stuck for now.";
                    return ctl.Busy.Value ? "" : $"[E] Pull the lever: choose the floor (now Floor {prog.SelectedFloor.Value}, open 1-{prog.OpenFloors.Value})";
                case CabinPart.Button:
                    if (inHotel)
                    {
                        if (phase != DayPhase.Morning) return "The elevator is away.";
                        return ctl.Busy.Value ? "" : $"[E] Press to descend to Cave {prog.Cave.Value}, Floor {prog.SelectedFloor.Value} (everyone must be inside)";
                    }
                    var clock = DayClock.Instance;
                    return clock != null && clock.ElevatorOpen.Value && !clock.DayOver.Value ? "[E] Hold / release the elevator (majority holds it until the timer ends)" : "The elevator is called at 18:00.";
                case CabinPart.FloorButton:
                    if (!inHotel) return "";
                    if (phase != DayPhase.Morning) return "The elevator is away.";
                    if (ctl.Busy.Value) return "";
                    if (floor > prog.OpenFloors.Value) return $"Floor {floor} is not open yet. Extend the elevator first.";
                    if (floor == prog.SelectedFloor.Value) return $"[E] Press again to descend to Cave {prog.Cave.Value}, Floor {floor} (everyone must be inside)";
                    return $"[E] Select Floor {floor}";
                case CabinPart.LobbyButton:
                    return "You are already in the lobby.";
                case CabinPart.AlarmButton:
                    return "The alarm button is out of order. Typical.";
                case CabinPart.Bed:
                    if (phase != DayPhase.Evening) return "You are not tired yet. Work first, sleep after 18:00.";
                    return ctl.Busy.Value ? "" : $"[E] Go to bed ({ctl.Sleepers.Value}/{ctl.PlayerCount.Value} asleep)";
            }
            return "";
        }

        // ---------------- use (any player, validated on the host) ----------------

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void UseRpc(int part, bool inHotel, int room = 0, RpcParams rpcParams = default)
        {
            ulong id = rpcParams.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(id, out var cc) || cc.PlayerObject == null) return;
            var obj = cc.PlayerObject;
            var health = obj.GetComponent<PlayerHealth>();
            var ledger = obj.GetComponent<PlayerLedger>();
            Vector3 pos = obj.transform.position;
            var phase = Current;

            switch ((CabinPart)part)
            {
                case CabinPart.Lever:
                    if (!inHotel || phase != DayPhase.Morning || stage != Stage.None || Cabin.Hotel == null) return;
                    if (health != null && health.IsDown) return;
                    if (Vector3.Distance(pos, Cabin.Hotel.Center) > UseReach) return;
                    var prog = CaveProgress.Instance;
                    if (prog == null) return;
                    prog.ServerSelectFloor(prog.SelectedFloor.Value >= prog.OpenFloors.Value ? 1 : prog.SelectedFloor.Value + 1);
                    if (DayManager.Instance != null) DayManager.Instance.ServerRefreshLists();
                    break;

                case CabinPart.FloorButton:
                {
                    if (!inHotel || phase != DayPhase.Morning || stage != Stage.None || Cabin.Hotel == null) return;
                    if (health != null && health.IsDown) return;
                    if (Vector3.Distance(pos, Cabin.Hotel.Center) > UseReach) return;
                    var fprog = CaveProgress.Instance;
                    if (fprog == null || room < 1 || room > fprog.OpenFloors.Value) return;   // 'room' carries the floor number for floor buttons
                    if (fprog.SelectedFloor.Value != room)
                    {
                        fprog.ServerSelectFloor(room);
                        if (DayManager.Instance != null) DayManager.Instance.ServerRefreshLists();
                    }
                    else ServerRequestDescend(false, id);                                       // second press on the selected floor: go
                    break;
                }

                case CabinPart.Button:
                    if (health != null && health.IsDown) return;
                    if (inHotel)
                    {
                        if (Cabin.Hotel == null || Vector3.Distance(pos, Cabin.Hotel.Center) > UseReach) return;
                        ServerRequestDescend(false, id);
                    }
                    else
                    {
                        if (Cabin.Cave == null || Vector3.Distance(pos, Cabin.Cave.Center) > UseReach) return;
                        if (Elevator.Instance != null) Elevator.Instance.ServerToggleHold(id);
                    }
                    break;

                case CabinPart.Door:
                    if (health != null && health.IsDown) return;
                    var dc = Hotel.DoorCenterFor(room);
                    if (Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(dc.x, 0f, dc.z)) > UseReach + 1.5f) return;
                    foreach (var l in FindObjectsByType<PlayerLedger>(FindObjectsSortMode.None))
                    {
                        if (!l.IsSpawned || l.Room.Value % 4 != room) continue;
                        if (l.RoomOpen.Value) l.DoorAjar.Value = !l.DoorAjar.Value;
                        break;
                    }
                    break;

                case CabinPart.Bed:
                    if (ledger == null || stage != Stage.None) return;
                    if (ledger.Asleep.Value) { ledger.Asleep.Value = false; return; } // get up
                    if (phase != DayPhase.Evening || (health != null && health.IsDown)) return;
                    if (ledger.Room.Value % 4 != room || !ledger.RoomOpen.Value) return;   // only your own, unlocked room
                    if (Vector3.Distance(pos, Hotel.BedCenterFor(room)) > UseReach + 1.5f) return;
                    ledger.Asleep.Value = true;
                    break;
            }
        }

        // ---------------- descend (morning -> cave) ----------------

        /// <summary>Host: start the descent. Normal: everyone must be well inside the hotel cabin. Forced (host Enter): everyone is taken along.</summary>
        public void ServerRequestDescend(bool force, ulong requester)
        {
            if (!IsServer || stage != Stage.None || Current != DayPhase.Morning || Cabin.Hotel == null || Cabin.Cave == null) return;
            if (!force)
            {
                foreach (var c in NetworkManager.ConnectedClientsList)
                {
                    if (c.PlayerObject == null) continue;
                    if (!Cabin.Hotel.Contains(c.PlayerObject.transform.position, 0.45f))
                    {
                        Notice(requester, $"Everyone must be inside the elevator first ({PlayerAppearance.NameOf(c.ClientId)} is not).");
                        return;
                    }
                }
            }
            descending = true; forced = force;
            stage = Stage.Closing; timer = CloseSeconds;
            Busy.Value = true; RideDown.Value = true;
            HotelClosed.Value = true;
        }

        // ---------------- ascend (18:00 -> hotel); called by Elevator.Depart ----------------

        public void ServerBeginAscend()
        {
            if (!IsServer || stage != Stage.None) return;
            descending = false; forced = false;
            stage = Stage.Closing; timer = CloseSeconds;
            Busy.Value = true; RideDown.Value = false;
            CaveClosed.Value = true;
        }

        void Notice(ulong id, string text)
        {
            if (NetworkManager.ConnectedClients.TryGetValue(id, out var cc) && cc.PlayerObject != null)
            {
                var it = cc.PlayerObject.GetComponent<PlayerInteractor>();
                if (it != null) it.NoticeRpc(text);
            }
        }

        static Vector3 Shift(Vector3 p, Cabin from, Cabin to) => p - from.Center + to.Center;

        void Teleport(NetworkObject player, Vector3 pos)
        {
            var fp = player.GetComponent<FirstPersonPlayer>();
            if (fp != null) fp.TeleportToSpawnRpc(pos);
        }

        void Update()
        {
            if (!IsServer) return;
            tick -= Time.deltaTime;
            if (tick <= 0f) { tick = 0.4f; ServerPeriodic(); }
            if (stage == Stage.None) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;

            if (stage == Stage.Closing)
            {
                stage = Stage.Riding; timer = RideSeconds; Riding.Value = true;
                if (descending) BeginDescentRide(); else BeginAscentRide();
            }
            else EndRide();
        }

        void BeginDescentRide()
        {
            if (DayManager.Instance != null) DayManager.Instance.ServerPrepareDay();
            int slot = 0;
            foreach (var c in NetworkManager.ConnectedClientsList)
            {
                if (c.PlayerObject == null) continue;
                Vector3 p = c.PlayerObject.transform.position;
                bool inside = Cabin.Hotel.Contains(p, 0f);
                Teleport(c.PlayerObject, inside ? Shift(p, Cabin.Hotel, Cabin.Cave) : Cabin.Cave.Interior(slot));
                slot++;
            }
        }

        void BeginAscentRide()
        {
            outsiders.Clear();
            int slot = 0;
            foreach (var c in NetworkManager.ConnectedClientsList)
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                Vector3 p = c.PlayerObject.transform.position;
                bool down = h != null && h.IsDown;
                if (!down && Cabin.Cave.Contains(p, 0f))
                    Teleport(c.PlayerObject, Shift(p, Cabin.Cave, Cabin.Hotel));
                else outsiders.Add(c.ClientId);
                slot++;
            }
        }

        void EndRide()
        {
            Riding.Value = false; stage = Stage.None; Busy.Value = false;
            if (descending)
            {
                CaveClosed.Value = false;
                var clock = DayClock.Instance;
                if (clock != null) clock.ServerBeginDay();
                if (DayManager.Instance != null) DayManager.Instance.ServerBeginDay();
            }
            else
            {
                HotelClosed.Value = false;
                foreach (var id in outsiders)
                {
                    if (!NetworkManager.ConnectedClients.TryGetValue(id, out var cc) || cc.PlayerObject == null) continue;
                    var h = cc.PlayerObject.GetComponent<PlayerHealth>();
                    if (h != null && h.IsDown) h.ServerReset(); // they wake up in the lobby (GDD 3.8)
                    Teleport(cc.PlayerObject, Hotel.LobbySpawn(id));
                }
                outsiders.Clear();
            }
        }

        void ServerPeriodic()
        {
            var phase = Current;
            int count = 0, asleep = 0;
            foreach (var c in NetworkManager.ConnectedClientsList)
            {
                if (c.PlayerObject == null) continue;
                count++;
                // Late joiners during the day appear inside the cave cabin.
                if (placed.Add(c.ClientId) && phase == DayPhase.Day && stage == Stage.None && Cabin.Cave != null)
                    Teleport(c.PlayerObject, Cabin.Cave.Interior((int)c.ClientId));
                var led = c.PlayerObject.GetComponent<PlayerLedger>();
                if (led == null) continue;
                if (phase != DayPhase.Evening && led.Asleep.Value) led.Asleep.Value = false;
                if (led.Asleep.Value) asleep++;
            }
            if (PlayerCount.Value != count) PlayerCount.Value = count;
            if (Sleepers.Value != asleep) Sleepers.Value = asleep;
            if (phase == DayPhase.Evening && stage == Stage.None && count > 0 && asleep == count && DayManager.Instance != null)
                DayManager.Instance.RequestNextDay();
        }

        // ---------------- client feel: rumble and shake while the cabin travels ----------------

        bool LocalInsideAnyCabin()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return false;
            Vector3 p = nm.LocalClient.PlayerObject.transform.position;
            return (Cabin.Hotel != null && Cabin.Hotel.Contains(p, 0f)) || (Cabin.Cave != null && Cabin.Cave.Contains(p, 0f));
        }

        void OnRidingChanged(bool previous, bool current)
        {
            if (!LocalInsideAnyCabin()) return;
            var cam = Camera.main;
            Vector3 at = cam != null ? cam.transform.position : Vector3.zero;
            if (current) CueAudio.PlayRumble(at); else CueAudio.PlayDing(at);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            bool want = Riding.Value && LocalInsideAnyCabin();
            var t = cam.transform;
            if (want)
            {
                if (!shaking) { shakeBase = t.localPosition; shaking = true; }
                t.localPosition = shakeBase + Random.insideUnitSphere * 0.012f;
            }
            else if (shaking) { t.localPosition = shakeBase; shaking = false; }
        }
    }
}
