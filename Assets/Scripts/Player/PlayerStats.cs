using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>What the guest earned on the Subject Report (end-of-day awards, GDD 3.22).</summary>
    public enum Award : byte { None, TopCollector, LoudestGuest, MostHelpful, MushroomFan, Marathon, MostBruised }

    /// <summary>
    /// Per-player stats for today's cave run, written on the host and readable by everyone. Reset when the cabin goes down.
    /// DayManager picks the awards when the day ends.
    /// </summary>
    public class PlayerStats : NetworkBehaviour
    {
        public NetworkVariable<int> Collected = new NetworkVariable<int>();   // $ value of samples picked up
        public NetworkVariable<int> Noise = new NetworkVariable<int>();       // summed noise radius of loud actions
        public NetworkVariable<int> RunSeconds = new NetworkVariable<int>();
        public NetworkVariable<int> Mushrooms = new NetworkVariable<int>();
        public NetworkVariable<int> Damage = new NetworkVariable<int>();
        public NetworkVariable<int> Revives = new NetworkVariable<int>();
        public NetworkVariable<byte> AwardWon = new NetworkVariable<byte>();

        // Whole-cave totals (banked at the end of each day), used by the Employee Evaluation.
        public NetworkVariable<int> CaveCollected = new NetworkVariable<int>();
        public NetworkVariable<int> CaveRevives = new NetworkVariable<int>();
        public NetworkVariable<int> CaveParts = new NetworkVariable<int>();
        public NetworkVariable<int> CaveGifts = new NetworkVariable<int>();
        public NetworkVariable<int> CaveDays = new NetworkVariable<int>();
        public NetworkVariable<int> CaveCompleteDays = new NetworkVariable<int>();

        float runAcc;

        public void ServerAddGift() { if (IsServer) CaveGifts.Value++; }

        /// <summary>End of a cave day: add today's numbers to the cave totals.</summary>
        /// <summary>The guest paid tonight's rent (counts toward loyalty).</summary>
        public void ServerRentPaid() { if (IsServer) CaveCompleteDays.Value++; }

        public void ServerBankDay(int partUnits, bool listComplete)
        {
            if (!IsServer) return;
            CaveCollected.Value += Collected.Value;
            CaveRevives.Value += Revives.Value;
            CaveParts.Value += partUnits;
            CaveDays.Value++;
            if (listComplete) CaveCompleteDays.Value++;
        }

        public void ServerResetCave()
        {
            if (!IsServer) return;
            CaveCollected.Value = 0; CaveRevives.Value = 0; CaveParts.Value = 0;
            CaveGifts.Value = 0; CaveDays.Value = 0; CaveCompleteDays.Value = 0;
        }

        public void ServerAddCollected(int v) { if (IsServer) Collected.Value += v; }
        public void ServerAddNoise(float radius) { if (IsServer) Noise.Value += Mathf.RoundToInt(radius); }
        public void ServerAddRun(float seconds)
        {
            if (!IsServer) return;
            runAcc += seconds;
            int whole = Mathf.FloorToInt(runAcc);
            if (whole > 0) { runAcc -= whole; RunSeconds.Value += whole; }
        }
        public void ServerAddMushroom() { if (IsServer) Mushrooms.Value++; }
        public void ServerAddDamage(int d) { if (IsServer && d > 0) Damage.Value += d; }
        public void ServerAddRevive() { if (IsServer) Revives.Value++; }

        public void ServerReset()
        {
            if (!IsServer) return;
            Collected.Value = 0; Noise.Value = 0; RunSeconds.Value = 0; Mushrooms.Value = 0;
            Damage.Value = 0; Revives.Value = 0; AwardWon.Value = 0; runAcc = 0f;
        }

        /// <summary>Help score: revives count a lot, delivered part units count too (passed in by the caller).</summary>
        public int HelpScore(int partUnits) => Revives.Value * 3 + partUnits;

        public static string Title(Award a)
        {
            switch (a)
            {
                case Award.TopCollector: return "Employee of the Day";
                case Award.LoudestGuest: return "Loudest Guest";
                case Award.MostHelpful: return "Most Helpful Guest";
                case Award.MushroomFan: return "Mushroom Enthusiast";
                case Award.Marathon: return "Marathon Guest";
                case Award.MostBruised: return "Most Adventurous Guest";
                default: return "";
            }
        }

        public static string BuckLine(Award a)
        {
            switch (a)
            {
                case Award.TopCollector: return "Collected the most. A model guest. Your reward: more work.";
                case Award.LoudestGuest: return "The caves were never this lively. The residents have complained.";
                case Award.MostHelpful: return "Looked after the other guests. Selflessness is great for morale. Mine.";
                case Award.MushroomFan: return "Enjoyed the local cuisine. The resort accepts no liability for what you saw.";
                case Award.Marathon: return "Never walked when running was possible. The spa is proud of your cardio.";
                case Award.MostBruised: return "Embraced the full adventure package. Bruises are complimentary.";
                default: return "";
            }
        }
    }
}
