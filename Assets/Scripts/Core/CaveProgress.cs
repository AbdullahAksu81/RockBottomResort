using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Campaign progress inside one cave (GDD 3.16 / 3.22): 5 floors, a cumulative elevator-extension bar,
    /// the floor the team works on today and the end of the cave. Host writes, everyone reads.
    /// Each floor has a fixed mechanical-part list (GDD 3.24); delivered parts persist until the list is complete.
    /// A complete list on the deepest open floor opens the next floor tomorrow; on floor 5 it completes the cave.
    /// </summary>
    public class CaveProgress : NetworkBehaviour
    {
        public const int FloorsPerCave = 5;
        public static CaveProgress Instance { get; private set; }

        /// <summary>Launch content: three caves (GDD 3.22); the others are listed as "coming later".</summary>
        public const int PlayableCaves = 3, TotalCaves = 5;
        public static readonly string[] CaveNames = { "Lagoon Caves", "Crystal Grotto", "Flooded Galleries", "Research Annex", "The Below" };

        public bool IsCompleted(int cave) => cave >= 1 && cave <= TotalCaves && (CompletedMask.Value & (1 << (cave - 1))) != 0;
        public int CompletedCount { get { int n = 0; for (int c = 1; c <= TotalCaves; c++) if (IsCompleted(c)) n++; return n; } }
        /// <summary>A cave can be chosen when it is playable and either the first, completed already, or right after a completed one.</summary>
        public bool IsUnlocked(int cave) => cave >= 1 && cave <= PlayableCaves && (cave == 1 || IsCompleted(cave) || IsCompleted(cave - 1));

        public NetworkVariable<int> Cave = new NetworkVariable<int>(1);
        public NetworkVariable<int> Floor = new NetworkVariable<int>(1);          // floor worked today
        public NetworkVariable<int> OpenFloors = new NetworkVariable<int>(1);     // deepest unlocked floor
        public NetworkVariable<int> SelectedFloor = new NetworkVariable<int>(1);  // host's pick for tomorrow
        public NetworkVariable<bool> CaveComplete = new NetworkVariable<bool>(false);
        public NetworkVariable<int> CompletedMask = new NetworkVariable<int>(0);   // bit (cave-1) set = that cave was completed
        // Last settlement, for the end-of-day screen.
        public NetworkVariable<bool> LastUnlocked = new NetworkVariable<bool>(false);
        public NetworkVariable<bool> LastPartsComplete = new NetworkVariable<bool>(false);

        // Buck's Market (GDD 3.24): units sold today per item (shared) and the item in demand (0 moss, 1 crystal).
        public NetworkVariable<int> MossSold = new NetworkVariable<int>(0);
        public NetworkVariable<int> CrystalSold = new NetworkVariable<int>(0);
        public NetworkVariable<byte> Demand = new NetworkVariable<byte>(0);
        int marketDay = -1;

        /// <summary>Notice-board text of the guests' loan book (GDD 3.12); built on the host by DebtBook.</summary>
        public NetworkVariable<Unity.Collections.FixedString512Bytes> DebtText = new NetworkVariable<Unity.Collections.FixedString512Bytes>();

        /// <summary>Host: a new day's market (prices reset, Buck picks the item in demand). Safe to call repeatedly for the same day.</summary>
        public void ServerNewMarketDay(int day)
        {
            if (!IsServer || day == marketDay) return;
            marketDay = day;
            MossSold.Value = 0; CrystalSold.Value = 0;
            Demand.Value = (byte)(new System.Random(CampaignSeed * 31 + day * 7919).Next(2));
        }

        // Mechanical parts of the deepest open floor (GDD 3.24): the list is fixed per floor, delivered parts persist until it is complete.
        public NetworkVariable<PartTally> PartsHave = new NetworkVariable<PartTally>();
        /// <summary>Today's list was set for a solo player: the shaft comes as two shaft segments instead of one heavy part.</summary>
        public NetworkVariable<bool> PartsSolo = new NetworkVariable<bool>(false);

        public PartTally PartsNeed => FloorParts.Need(Cave.Value, OpenFloors.Value);
        public bool PartsComplete => PartsHave.Value.Covers(PartsNeed);

        public void ServerSetSolo(bool solo) { if (IsServer) PartsSolo.Value = solo; }

        /// <summary>Host: a part was delivered to the elevator pad. Returns false when the list did not need it (already full).</summary>
        public bool ServerDeliverPart(PartKind kind, bool half = false)
        {
            if (!IsServer) return false;
            var have = PartsHave.Value.Clone(); var need = PartsNeed;
            int cur = have.Get(kind), n = need.Get(kind);
            if (cur >= n) return false;
            have.Set(kind, Mathf.Min(n, cur + (half ? 1 : FloorParts.UnitsOf(kind))));
            PartsHave.Value = have;
            return true;
        }


        /// <summary>Per-campaign seed (host only is meaningful); each floor derives its own cave from it.</summary>
        public int CampaignSeed { get; private set; }

        /// <summary>Difficulty / list-size step: one per floor and one per cave (GDD 3.5).</summary>
        public int Level => (Floor.Value - 1) + (Cave.Value - 1);

        /// <summary>Level of a floor of the current cave (used to preview tomorrow's list while the lever is being pulled).</summary>
        public int LevelFor(int floor) => (floor - 1) + (Cave.Value - 1);

        void Awake()
        {
            Instance = this;
            CampaignSeed = Random.Range(1, int.MaxValue);
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) { DebtBook.Load(null); SaveSystem.ApplyCampaign(this); }
        }

        /// <summary>Host: load a saved campaign (saves are only taken in the hotel in the morning).</summary>
        public void ServerApplySave(SaveData d)
        {
            if (!IsServer) return;
            CampaignSeed = d.campaignSeed != 0 ? d.campaignSeed : CampaignSeed;
            DebtBook.Load(d.debts);
            Cave.Value = Mathf.Max(1, d.cave);
            Floor.Value = Mathf.Clamp(d.floor, 1, FloorsPerCave);
            OpenFloors.Value = Mathf.Clamp(d.openFloors, 1, FloorsPerCave);
            SelectedFloor.Value = Mathf.Clamp(d.selectedFloor, 1, OpenFloors.Value);
            var loaded = new PartTally().Clone();
            if (d.parts != null && d.parts.Length > 0)
                for (int i = 0; i < d.parts.Length && i < FloorParts.MaxKinds; i++) loaded.c[i] = (byte)Mathf.Clamp(d.parts[i], 0, 255);
            else
            {
                loaded.Set(PartKind.Circuit, d.pCircuit); loaded.Set(PartKind.EnergyCrystal, d.pCrystal);
                loaded.Set(PartKind.Shaft, d.pShaft); loaded.Set(PartKind.Cable, d.pCable);
            }
            PartsHave.Value = loaded;
            CompletedMask.Value = d.completedMask;
            CaveComplete.Value = false;
        }

        public int CurrentFloorSeed() => FloorSeed(Cave.Value, Floor.Value);

        public int FloorSeed(int cave, int floor)
        {
            unchecked
            {
                int h = CampaignSeed;
                h = h * 31 + cave * 1009;
                h = h * 31 + floor * 9176;
                h ^= h >> 13;
                h *= 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) | 1; // positive and never 0 (0 means "no seed yet")
            }
        }

        /// <summary>Host: end of day. A complete list on the deepest open floor opens the next floor (or completes the cave).</summary>
        public void ServerSettleDay()
        {
            if (!IsServer) return;
            LastUnlocked.Value = false;
            LastPartsComplete.Value = false;
            if (Floor.Value != OpenFloors.Value || !PartsComplete) return; // only the deepest open floor takes parts
            LastPartsComplete.Value = true;
            if (OpenFloors.Value < FloorsPerCave)
            {
                OpenFloors.Value += 1;
                SelectedFloor.Value = OpenFloors.Value; // default: go down
                PartsHave.Value = default;
                LastUnlocked.Value = true;
            }
            else
            {
                CaveComplete.Value = true;
                CompletedMask.Value |= 1 << (Cave.Value - 1);
            }
        }

        /// <summary>Host: change tomorrow's floor (1..OpenFloors).</summary>
        public void ServerSelectFloor(int floor)
        {
            if (!IsServer) return;
            SelectedFloor.Value = Mathf.Clamp(floor, 1, OpenFloors.Value);
        }

        /// <summary>Host: tomorrow's floor becomes today's.</summary>
        public void ServerCommitFloor()
        {
            if (!IsServer) return;
            Floor.Value = Mathf.Clamp(SelectedFloor.Value, 1, OpenFloors.Value);
        }

        /// <summary>Host: the next cave starts (Prototype 0 loops straight back to floor 1 instead of the boat and menu).</summary>
        public void ServerStartCave(int cave)
        {
            if (!IsServer) return;
            Cave.Value = Mathf.Clamp(cave, 1, TotalCaves);
            Floor.Value = 1;
            OpenFloors.Value = 1;
            SelectedFloor.Value = 1;
            PartsHave.Value = default;
            CaveComplete.Value = false;
            LastUnlocked.Value = false;
        }

        /// <summary>Debug (F1 panel): mark the cave as completed so the wrap-up can be tested.</summary>
        public void ServerDebugComplete()
        {
            if (!IsServer) return;
            OpenFloors.Value = FloorsPerCave; Floor.Value = FloorsPerCave; SelectedFloor.Value = FloorsPerCave;
            PartsHave.Value = PartsNeed; CaveComplete.Value = true;
            CompletedMask.Value |= 1 << (Cave.Value - 1);
        }

        /// <summary>Debug (F1 panel): everything on the list except one part (or half part) is already delivered.</summary>
        public void ServerDebugPartsAlmost()
        {
            if (!IsServer) return;
            var n = PartsNeed.Clone();
            for (int i = FloorParts.MaxKinds - 1; i >= 0; i--)
                if (n.Get((PartKind)i) > 0) { n.Set((PartKind)i, n.Get((PartKind)i) - 1); break; }
            PartsHave.Value = n;
        }

        /// <summary>Debug (F1 panel): the whole list is delivered.</summary>
        public void ServerDebugPartsAll() { if (IsServer) PartsHave.Value = PartsNeed; }
    }
}
