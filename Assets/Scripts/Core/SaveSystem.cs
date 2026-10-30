using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    [Serializable] public class PlayerSave { public string id; public int money; public int debt; public bool creditClaimed; public int moss, crystal; public bool unpaid; public int lostEarnings, lostItems; }

    /// <summary>One campaign slot (host side). Saved every morning in the hotel (GDD 3.22): nothing from inside a cave day.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public long savedUtcTicks;
        public int campaignSeed, cave = 1, floor = 1, openFloors = 1, selectedFloor = 1, day = 1, completedMask;
        /// <summary>Delivered mechanical parts of the deepest open floor (GDD 3.24; shaft in half-units).</summary>
        public int pCircuit, pCrystal, pShaft, pCable; // old saves only; read when 'parts' is empty
        /// <summary>Delivered parts per PartKind id (large parts in half-units).</summary>
        public int[] parts;
        /// <summary>The guests' loan book (who owes whom).</summary>
        public List<DebtEntry> debts = new List<DebtEntry>();
        public List<PlayerSave> players = new List<PlayerSave>();
    }

    /// <summary>
    /// Campaign saves: 3 JSON slots on the host's machine. Co-op guests are told apart by a per-install id sent when they connect
    /// (Steam ids replace it later), so a guest who comes back to the same campaign gets his own money and debt again.
    /// With no slot selected (command-line test runs) nothing is loaded or written.
    /// </summary>
    public static class SaveSystem
    {
        public const int Slots = 3;
        public static SaveData Current;
        public static int CurrentSlot = -1;

        static string Dir => Path.Combine(Application.persistentDataPath, "saves");
        static string PathFor(int slot) => Path.Combine(Dir, "slot" + (slot + 1) + ".json");

        // ---------------- slots ----------------

        public static SaveData Read(int slot)
        {
            try
            {
                string p = PathFor(slot);
                if (!File.Exists(p)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(p));
            }
            catch (Exception e) { Debug.LogWarning("Save slot " + slot + " unreadable: " + e.Message); return null; }
        }

        public static void Delete(int slot) { try { if (File.Exists(PathFor(slot))) File.Delete(PathFor(slot)); } catch (Exception e) { Debug.LogWarning(e.Message); } }

        public static void NewGame(int slot)
        {
            Current = new SaveData { campaignSeed = UnityEngine.Random.Range(1, int.MaxValue) };
            CurrentSlot = slot;
            Write();
        }

        public static void Load(int slot)
        {
            Current = Read(slot);
            CurrentSlot = Current != null ? slot : -1;
        }

        public static void None() { Current = null; CurrentSlot = -1; }

        static void Write()
        {
            if (Current == null || CurrentSlot < 0) return;
            try
            {
                Directory.CreateDirectory(Dir);
                Current.savedUtcTicks = DateTime.UtcNow.Ticks;
                string tmp = PathFor(CurrentSlot) + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Current, true));
                if (File.Exists(PathFor(CurrentSlot))) File.Delete(PathFor(CurrentSlot));
                File.Move(tmp, PathFor(CurrentSlot));
            }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }

        public static string Summary(SaveData d)
        {
            if (d == null) return "Empty";
            string when = new DateTime(d.savedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            return $"Cave {d.cave}, floor {d.openFloors}/{CaveProgress.FloorsPerCave}, day {d.day}   |   {Mathf.Max(1, d.players.Count)} guest(s)   |   {when}";
        }

        // ---------------- player identity ----------------

        static readonly Dictionary<ulong, string> guidOf = new Dictionary<ulong, string>();

        public static string LocalGuid()
        {
            string g = PlayerPrefs.GetString("playerGuid", "");
            if (string.IsNullOrEmpty(g)) { g = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("playerGuid", g); PlayerPrefs.Save(); }
            return g;
        }

        /// <summary>Connection approval (host): accept everyone and remember who is who (a second copy on the same PC gets a "#2" suffix).</summary>
        public static void Approve(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
        {
            string guid = req.Payload != null && req.Payload.Length > 0 ? Encoding.UTF8.GetString(req.Payload) : "anon" + req.ClientNetworkId;
            var nm = NetworkManager.Singleton;
            string unique = guid; int n = 2;
            while (InUse(nm, unique, req.ClientNetworkId)) unique = guid + "#" + n++;
            guidOf[req.ClientNetworkId] = unique;
            res.Approved = true;
            res.CreatePlayerObject = true;
            res.Pending = false;
        }

        static bool InUse(NetworkManager nm, string guid, ulong self)
        {
            if (nm == null) return false;
            foreach (var kv in guidOf)
            {
                if (kv.Key == self || kv.Value != guid) continue;
                foreach (ulong id in nm.ConnectedClientsIds) if (id == kv.Key) return true;
            }
            return false;
        }

        public static string GuidOf(ulong clientId) { string g; return guidOf.TryGetValue(clientId, out g) ? g : null; }

        // ---------------- apply and capture (host) ----------------

        /// <summary>Host session start: put the saved campaign into the networked state.</summary>
        public static void ApplyCampaign(CaveProgress prog)
        {
            if (Current == null || prog == null) return;
            prog.ServerApplySave(Current);
            if (DayClock.Instance != null) DayClock.Instance.Day.Value = Current.day;
            if (DayManager.Instance != null) DayManager.Instance.ServerRefreshLists(); // the lists depend on the restored cave and floor
        }

        public static void RestorePlayer(PlayerLedger led)
        {
            if (Current == null || led == null) return;
            string g = GuidOf(led.OwnerClientId);
            if (g == null) return;
            foreach (var p in Current.players)
                if (p.id == g) { led.Money.Value = p.money; led.CreditClaimed.Value = p.creditClaimed; led.Unpaid.Value = p.unpaid; led.LostEarnings.Value = p.lostEarnings; led.LostItemsCount.Value = p.lostItems;
                    var inv = led.GetComponent<PlayerInventory>();
                    if (inv != null) { inv.Moss.Value = p.moss; inv.Crystal.Value = p.crystal; }
                    return; }
        }

        /// <summary>Host, every morning in the hotel: write the campaign and every guest's money and debt.</summary>
        public static void ServerSave()
        {
            var nm = NetworkManager.Singleton;
            var prog = CaveProgress.Instance;
            var clock = DayClock.Instance;
            if (Current == null || nm == null || !nm.IsServer || prog == null || clock == null) return;
            Current.cave = prog.Cave.Value; Current.floor = prog.Floor.Value; Current.openFloors = prog.OpenFloors.Value;
            Current.selectedFloor = prog.SelectedFloor.Value; Current.completedMask = prog.CompletedMask.Value;
            var ph = prog.PartsHave.Value; Current.parts = new int[FloorParts.MaxKinds]; for (int i = 0; i < FloorParts.MaxKinds; i++) Current.parts[i] = ph.Get((PartKind)i);
            Current.campaignSeed = prog.CampaignSeed; Current.day = clock.Day.Value;
            Current.debts = new List<DebtEntry>(DebtBook.Entries);
            foreach (var client in nm.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var led = client.PlayerObject.GetComponent<PlayerLedger>();
                string g = GuidOf(client.ClientId);
                if (led == null || g == null) continue;
                PlayerSave ps = null;
                foreach (var p in Current.players) if (p.id == g) { ps = p; break; }
                if (ps == null) { ps = new PlayerSave { id = g }; Current.players.Add(ps); }
                ps.money = led.Money.Value; ps.debt = 0; ps.creditClaimed = led.CreditClaimed.Value; ps.unpaid = led.Unpaid.Value; ps.lostEarnings = led.LostEarnings.Value; ps.lostItems = led.LostItemsCount.Value;
                var inv = client.PlayerObject.GetComponent<PlayerInventory>();
                if (inv != null) { ps.moss = inv.Moss.Value; ps.crystal = inv.Crystal.Value; }
                var inter = client.PlayerObject.GetComponent<PlayerInteractor>();
                if (inter != null) inter.NoticeRpc("Game saved.");
            }
            Write();
        }
    }
}
