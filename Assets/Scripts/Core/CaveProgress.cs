using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Campaign progress inside one cave (GDD 3.16 / 3.22): 5 floors, a cumulative elevator-extension bar,
    /// the floor the team works on today and the end of the cave. Host writes, everyone reads.
    /// Bar: the team's delivered list value (as a share of all lists) fills it on the deepest open floor;
    /// a full bar opens the next floor tomorrow; a full bar on floor 5 completes the cave.
    /// </summary>
    public class CaveProgress : NetworkBehaviour
    {
        public const int FloorsPerCave = 5;
        /// <summary>Placeholder balance: a perfect day adds this much to the 0-100 bar (tuned in playtests).</summary>
        public const float BarPerPerfectDay = 125f;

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
        public NetworkVariable<float> Bar = new NetworkVariable<float>(0f);       // 0-100
        public NetworkVariable<bool> CaveComplete = new NetworkVariable<bool>(false);
        public NetworkVariable<int> CompletedMask = new NetworkVariable<int>(0);   // bit (cave-1) set = that cave was completed
        // Last settlement, for the end-of-day screen.
        public NetworkVariable<float> LastShare = new NetworkVariable<float>(0f);
        public NetworkVariable<float> LastGain = new NetworkVariable<float>(0f);
        public NetworkVariable<bool> LastUnlocked = new NetworkVariable<bool>(false);
        public NetworkVariable<bool> LastCounted = new NetworkVariable<bool>(true);

        // Team mechanical-part goal of the day (units), GDD 3.16. Shared; counts toward the elevator bar.
        public NetworkVariable<int> PartsGoal = new NetworkVariable<int>(0);
        public NetworkVariable<int> PartsDelivered = new NetworkVariable<int>(0);
        public NetworkVariable<int> LastPartsGoal = new NetworkVariable<int>(0);
        public NetworkVariable<int> LastPartsDelivered = new NetworkVariable<int>(0);

        public void ServerSetPartsGoal(int goal) { if (IsServer) PartsGoal.Value = goal; }
        public void ServerAddPartUnits(int units) { if (IsServer && units > 0) PartsDelivered.Value += units; }
        public void ServerResetParts(int goal) { if (!IsServer) return; PartsDelivered.Value = 0; PartsGoal.Value = goal; }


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
            if (IsServer) SaveSystem.ApplyCampaign(this);
        }

        /// <summary>Host: load a saved campaign (saves are only taken in the hotel in the morning).</summary>
        public void ServerApplySave(SaveData d)
        {
            if (!IsServer) return;
            CampaignSeed = d.campaignSeed != 0 ? d.campaignSeed : CampaignSeed;
            Cave.Value = Mathf.Max(1, d.cave);
            Floor.Value = Mathf.Clamp(d.floor, 1, FloorsPerCave);
            OpenFloors.Value = Mathf.Clamp(d.openFloors, 1, FloorsPerCave);
            SelectedFloor.Value = Mathf.Clamp(d.selectedFloor, 1, OpenFloors.Value);
            Bar.Value = d.bar;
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

        /// <summary>Host: end of day. <paramref name="delivered"/> / <paramref name="listed"/> is the team's list value share.</summary>
        public void ServerApplyDay(float delivered, float listed)
        {
            if (!IsServer) return;
            float share = listed > 0f ? Mathf.Clamp01(delivered / listed) : 0f;
            bool frontier = Floor.Value == OpenFloors.Value; // only the deepest open floor extends the elevator
            float gain = frontier ? share * BarPerPerfectDay : 0f;
            LastShare.Value = share;
            LastGain.Value = gain;
            LastCounted.Value = frontier;
            LastUnlocked.Value = false;
            if (!frontier) return;

            Bar.Value += gain;
            if (Bar.Value >= 100f)
            {
                Bar.Value = Mathf.Min(Bar.Value - 100f, 50f); // carry the overflow, but never start the next floor nearly full
                if (OpenFloors.Value < FloorsPerCave)
                {
                    OpenFloors.Value += 1;
                    SelectedFloor.Value = OpenFloors.Value; // default: go down
                    LastUnlocked.Value = true;
                }
                else
                {
                    Bar.Value = 100f;
                    CaveComplete.Value = true;
                    CompletedMask.Value |= 1 << (Cave.Value - 1);
                }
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
            Bar.Value = 0f;
            CaveComplete.Value = false;
            LastUnlocked.Value = false;
        }

        /// <summary>Debug (F1 panel): mark the cave as completed so the wrap-up can be tested.</summary>
        public void ServerDebugComplete()
        {
            if (!IsServer) return;
            OpenFloors.Value = FloorsPerCave; Floor.Value = FloorsPerCave; SelectedFloor.Value = FloorsPerCave;
            Bar.Value = 100f; CaveComplete.Value = true;
            CompletedMask.Value |= 1 << (Cave.Value - 1);
        }

        /// <summary>Debug (F10): push the bar close to full so the next count opens a floor.</summary>
        public void ServerDebugBar(float value)
        {
            if (IsServer) Bar.Value = value;
        }
    }
}
