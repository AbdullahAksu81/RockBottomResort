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
            var clock = DayClock.Instance;
            var prog = CaveProgress.Instance;
            bool running = clock != null && clock.Running;
            if (!running)
            {
                // Hotel (morning / evening): the list previews the floor the lever points at.
                AssignLists(clock != null && clock.DayOver.Value ? inv : null);
                return;
            }

            // Joined while the team is already in the cave: a list for today's level, and supply to match.
            int day = clock.Day.Value;
            int moss = GameRules.OrderMoss(Level, day), crystal = GameRules.OrderCrystal(Level);
            inv.ServerNewDay(moss, crystal);
            int joined = Mathf.Max(1, NetworkManager.Singleton.ConnectedClientsList.Count);
            int newGoal = GameRules.TeamPartGoal(Level, joined);
            int oldGoal = prog != null ? prog.PartsGoal.Value : 0;
            if (prog != null) prog.ServerSetPartsGoal(newGoal);
            spawner.AddSupply(moss, crystal, Mathf.Max(0, newGoal - oldGoal)); // a joiner raises the team goal
        }

        int PlayerCountNow()
        {
            int n = 0;
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList) if (client.PlayerObject != null) n++;
            return Mathf.Max(1, n);
        }

        /// <summary>Hotel: give everyone the list of the selected floor (level preview) and set the team parts goal to match.</summary>
        void AssignLists(PlayerInventory onlyFor = null)
        {
            var prog = CaveProgress.Instance;
            var clock = DayClock.Instance;
            if (prog == null || clock == null) return;
            int level = prog.LevelFor(prog.SelectedFloor.Value);
            int moss = GameRules.OrderMoss(level, clock.Day.Value), crystal = GameRules.OrderCrystal(level);
            if (onlyFor != null) { onlyFor.ServerNewDay(moss, crystal); return; } // evening joiner: do not disturb the count screen
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var inv = client.PlayerObject.GetComponent<PlayerInventory>();
                if (inv != null) inv.ServerNewDay(moss, crystal);
            }
            prog.ServerResetParts(GameRules.TeamPartGoal(level, PlayerCountNow()));
        }

        /// <summary>Lever pulled in the hotel cabin: the lists change with the floor.</summary>
        public void ServerRefreshLists() { if (IsServer) AssignLists(); }

        /// <summary>Cabin starts travelling down: commit the floor, build its cave, place the day's supplies.</summary>
        public void ServerPrepareDay()
        {
            if (!IsServer) return;
            var progress = CaveProgress.Instance;
            if (progress != null) progress.ServerCommitFloor();
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var st = client.PlayerObject.GetComponent<PlayerStats>();
                if (st != null) st.ServerReset();
            }
            spawner.ClearAll();
            if (progress != null && CaveGenerator.Instance != null) CaveGenerator.Instance.ServerSetSeed(progress.CurrentFloorSeed(), progress.Level, progress.Cave.Value, progress.Floor.Value);
            AssignLists();
            int day = DayClock.Instance.Day.Value;
            int moss = GameRules.OrderMoss(Level, day), crystal = GameRules.OrderCrystal(Level);
            int players = PlayerCountNow();
            int partGoal = progress != null ? progress.PartsGoal.Value : GameRules.TeamPartGoal(Level, players);
            spawner.SpawnDay(day, moss * players, crystal * players, Salt, partGoal);
        }

        /// <summary>Cabin arrived and opened below: the monsters come out with the clock.</summary>
        public void ServerBeginDay()
        {
            if (!IsServer) return;
            spawner.SpawnSpiders(GameRules.SpiderCount(Level, PlayerCountNow()));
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
            PickAwards();
            // The team's delivered share of all lists fills the elevator bar (GDD 3.16).
            if (CaveProgress.Instance != null) CaveProgress.Instance.ServerApplyDay(deliveredSum, listSum);
        }

        /// <summary>Subject Report: each category goes to its strict leader (above a small minimum); one award per guest.</summary>
        void PickAwards()
        {
            var list = new System.Collections.Generic.List<PlayerStats>();
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var s = client.PlayerObject.GetComponent<PlayerStats>();
                if (s != null)
                {
                    s.AwardWon.Value = 0; list.Add(s);
                    var pi = client.PlayerObject.GetComponent<PlayerInventory>();
                    var pl = client.PlayerObject.GetComponent<PlayerLedger>();
                    s.ServerBankDay(pi != null ? pi.Parts.Value : 0, pl != null && pl.LastComplete.Value);
                }
            }
            Award[] order = { Award.MostHelpful, Award.MushroomFan, Award.LoudestGuest, Award.Marathon, Award.MostBruised, Award.TopCollector };
            foreach (var a in order)
            {
                PlayerStats best = null; int bestV = 0; bool tie = false;
                foreach (var s in list)
                {
                    if (s.AwardWon.Value != 0) continue;
                    int v = Score(s, a);
                    if (v < Min(a)) continue;
                    if (v > bestV) { best = s; bestV = v; tie = false; }
                    else if (v == bestV) tie = true;
                }
                if (best != null && !tie) best.AwardWon.Value = (byte)a;
            }
        }

        static int Score(PlayerStats s, Award a)
        {
            switch (a)
            {
                case Award.TopCollector: return s.Collected.Value;
                case Award.LoudestGuest: return s.Noise.Value;
                case Award.MostHelpful:
                    var inv = s.GetComponent<PlayerInventory>();
                    return s.HelpScore(inv != null ? inv.Parts.Value : 0);
                case Award.MushroomFan: return s.Mushrooms.Value;
                case Award.Marathon: return s.RunSeconds.Value;
                case Award.MostBruised: return s.Damage.Value;
                default: return 0;
            }
        }

        static int Min(Award a)
        {
            switch (a)
            {
                case Award.TopCollector: return 1;
                case Award.LoudestGuest: return 40;
                case Award.MostHelpful: return 3;
                case Award.MushroomFan: return 2;
                case Award.Marathon: return 20;
                case Award.MostBruised: return 20;
                default: return int.MaxValue;
            }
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

        /// <summary>
        /// Host: the evening is over (everyone went to bed, or the host forced it): a new morning in the hotel.
        /// Health, energy and tools reset; players stay where they slept. The cave is only built when the cabin goes down.
        /// </summary>
        bool wrapDone;

        /// <summary>The cave wrap-up finished: now the next cave's first morning can start.</summary>
        public void ServerWrapUpDone()
        {
            if (!IsServer) return;
            wrapDone = true;
            RequestNextDay();
        }

        public void RequestNextDay()
        {
            if (!IsServer || !DayClock.Instance.DayOver.Value) return;
            if (CabinController.Instance != null && CabinController.Instance.Busy.Value) return;

            var progress = CaveProgress.Instance;
            // A finished cave first goes through the wrap-up (evaluation + Buck interlude); it calls ServerWrapUpDone().
            if (progress != null && progress.CaveComplete.Value && !wrapDone)
            {
                if (CaveWrapUp.Instance != null) { CaveWrapUp.Instance.ServerBegin(); return; }
            }
            wrapDone = false;
            if (progress != null && progress.CaveComplete.Value)
            {
                int next = CaveWrapUp.Instance != null ? CaveWrapUp.Instance.ChosenCave : progress.Cave.Value + 1;
                progress.ServerStartCave(next); // the team chose the next cave on the selection screen
                foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
                {
                    if (client.PlayerObject == null) continue;
                    var cs = client.PlayerObject.GetComponent<PlayerStats>();
                    if (cs != null) cs.ServerResetCave();
                }
            }
            spawner.ClearAll();
            DayClock.Instance.ServerStartNewDay();

            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                client.PlayerObject.GetComponent<PlayerHealth>().ServerReset();
                var thrower = client.PlayerObject.GetComponent<PlayerThrower>();
                if (thrower != null) thrower.ServerReset();
                var energy = client.PlayerObject.GetComponent<PlayerEnergy>();
                if (energy != null) energy.ServerReset();
                var ledger = client.PlayerObject.GetComponent<PlayerLedger>();
                if (ledger != null) ledger.Asleep.Value = false;
                var sup = client.PlayerObject.GetComponent<PlayerSupplement>();
                if (sup != null) sup.ServerClear();   // a supplement lasts until the next morning
            }
            AssignLists();
            SaveSystem.ServerSave(); // the morning in the hotel is the save point
        }
    }
}
