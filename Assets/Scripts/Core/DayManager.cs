using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Host-only day flow: assigns personal order lists, spawns the day's samples, runs the end-of-day
    /// count (list -> rent, surplus -> money, shortfall -> debt) and starts the next day.
    /// </summary>
    [RequireComponent(typeof(SampleSpawner))]
    public class DayManager : NetworkBehaviour
    {
        public static DayManager Instance { get; private set; }

        SampleSpawner spawner;
        bool dayStarted;

        static int Level => CaveProgress.Instance != null ? CaveProgress.Instance.Level : 0;
        static int Salt => CaveProgress.Instance != null ? CaveProgress.Instance.CurrentFloorSeed() : 0;

        void Awake()
        {
            Instance = this;
            spawner = GetComponent<SampleSpawner>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            DayClock.Instance.DayOver.OnValueChanged += OnDayOverChanged;

            // The host's own player can spawn before this in-scene object does; catch up with players already here.
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var inv = client.PlayerObject.GetComponent<PlayerInventory>();
                if (inv != null) OnPlayerSpawned(inv);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && DayClock.Instance != null) DayClock.Instance.DayOver.OnValueChanged -= OnDayOverChanged;
        }

        /// <summary>Called by each player's inventory when it spawns on the host.</summary>
        public void OnPlayerSpawned(PlayerInventory inv)
        {
            if (!IsServer) return;
            int day = DayClock.Instance.Day.Value;
            int moss = GameRules.OrderMoss(Level, day), crystal = GameRules.OrderCrystal(Level);
            inv.ServerNewDay(moss, crystal);
            var prog = CaveProgress.Instance;
            int joined = Mathf.Max(1, NetworkManager.Singleton.ConnectedClientsList.Count);
            int newGoal = GameRules.TeamPartGoal(Level, joined);
            int oldGoal = prog != null ? prog.PartsGoal.Value : 0;
            if (prog != null) prog.ServerSetPartsGoal(newGoal);

            if (!dayStarted)
            {
                dayStarted = true;
                spawner.SpawnDay(day, moss, crystal, Salt, newGoal);
                spawner.SpawnSpiders(GameRules.SpiderCount(Level, 1));
            }
            else
            {
                spawner.AddSupply(moss, crystal, Mathf.Max(0, newGoal - oldGoal)); // a joiner raises the team goal
            }
        }

        void OnDayOverChanged(bool previous, bool current)
        {
            if (!current) return;
            int deliveredSum = 0, listSum = 0;
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                Settle(client.PlayerObject.GetComponent<PlayerInventory>(), client.PlayerObject.GetComponent<PlayerLedger>(), ref deliveredSum, ref listSum);
            }
            // Team mechanical parts count toward the shared share (never toward personal rent or debt).
            if (CaveProgress.Instance != null)
            {
                int goal = CaveProgress.Instance.PartsGoal.Value;
                int got = Mathf.Min(CaveProgress.Instance.PartsDelivered.Value, goal);
                CaveProgress.Instance.LastPartsGoal.Value = goal;
                CaveProgress.Instance.LastPartsDelivered.Value = CaveProgress.Instance.PartsDelivered.Value;
                deliveredSum += got * GameRules.PartPrice;
                listSum += goal * GameRules.PartPrice;
            }
            // The team's delivered share of all lists fills the elevator bar (GDD 3.16).
            if (CaveProgress.Instance != null) CaveProgress.Instance.ServerApplyDay(deliveredSum, listSum);
        }

        void Settle(PlayerInventory inv, PlayerLedger led, ref int deliveredSum, ref int listSum)
        {
            int needMoss = inv.OrderMoss.Value, needCrystal = inv.OrderCrystal.Value;
            int deliveredMoss = Mathf.Min(inv.Moss.Value, needMoss);
            int deliveredCrystal = Mathf.Min(inv.Crystal.Value, needCrystal);

            int listValue = needMoss * GameRules.MossPrice + needCrystal * GameRules.CrystalPrice;
            int missingValue = (needMoss - deliveredMoss) * GameRules.MossPrice + (needCrystal - deliveredCrystal) * GameRules.CrystalPrice;
            bool complete = missingValue == 0;
            deliveredSum += listValue - missingValue;
            listSum += listValue;

            int sold = (inv.Moss.Value - deliveredMoss) * GameRules.MossPrice + (inv.Crystal.Value - deliveredCrystal) * GameRules.CrystalPrice;
            // Rent IS the list (GDD 3.5): the day's rent equals the list value, the debt is the missing value.
            int rent = listValue;
            int debtAdded = complete || listValue == 0 ? 0 : missingValue;

            int money = led.Money.Value + sold;
            int debt = led.Debt.Value + debtAdded;
            int paid = Mathf.Min(money, debt);
            money -= paid;
            debt -= paid;

            led.Money.Value = money;
            led.Debt.Value = debt;
            led.LastComplete.Value = complete;
            led.LastRent.Value = rent;
            led.LastSold.Value = sold;
            led.LastDebtAdded.Value = debtAdded;
            led.LastDebtPaid.Value = paid;
        }

        /// <summary>Host only. Later replaced by the elevator vote (GDD 3.6).</summary>
        public void RequestNextDay()
        {
            if (!IsServer || !DayClock.Instance.DayOver.Value) return;

            var progress = CaveProgress.Instance;
            if (progress != null)
            {
                if (progress.CaveComplete.Value) progress.ServerStartNextCave(); // Prototype 0: straight into the next cave
                progress.ServerCommitFloor();
            }
            spawner.ClearAll();
            // A new floor / cave = a new layout; the same floor revisited keeps its layout (same seed).
            if (progress != null && CaveGenerator.Instance != null) CaveGenerator.Instance.ServerSetSeed(progress.CurrentFloorSeed());
            DayClock.Instance.ServerStartNewDay();
            int day = DayClock.Instance.Day.Value;
            int moss = GameRules.OrderMoss(Level, day), crystal = GameRules.OrderCrystal(Level);

            int players = 0;
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                players++;
                client.PlayerObject.GetComponent<PlayerInventory>().ServerNewDay(moss, crystal);
                client.PlayerObject.GetComponent<PlayerHealth>().ServerReset();
                var thrower = client.PlayerObject.GetComponent<PlayerThrower>();
                if (thrower != null) thrower.ServerReset();
                var energy = client.PlayerObject.GetComponent<PlayerEnergy>();
                if (energy != null) energy.ServerReset();
                client.PlayerObject.GetComponent<FirstPersonPlayer>().TeleportToSpawnRpc(GameRules.SpawnPosition(client.ClientId));
            }
            int partGoal = GameRules.TeamPartGoal(Level, players);
            if (progress != null) progress.ServerResetParts(partGoal);
            spawner.SpawnDay(day, moss * Mathf.Max(1, players), crystal * Mathf.Max(1, players), Salt, partGoal);
            spawner.SpawnSpiders(GameRules.SpiderCount(Level, players));
        }
    }
}
