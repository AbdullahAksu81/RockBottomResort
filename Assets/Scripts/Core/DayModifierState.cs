using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Today's activity (GDD 3.19). The host picks one each morning (seed + day number; none on the first days, never the same
    /// twice in a row, an easy day follows a hard one) and syncs its id; every peer applies the matching multipliers to
    /// <see cref="RunModifiers"/>. The numbers live in ModifierProfile.
    /// </summary>
    public class DayModifierState : NetworkBehaviour
    {
        public static DayModifierState Instance { get; private set; }

        [SerializeField] ModifierProfile profile;

        public NetworkVariable<byte> Active = new NetworkVariable<byte>(0);

        int lastDay = -1;

        public DayModifier Current => (DayModifier)Active.Value;
        public ModifierProfile Profile => profile;

        static readonly DayModifier[] Pool =
            { DayModifier.Candlelight, DayModifier.Acoustic, DayModifier.Cardio, DayModifier.MushroomFestival, DayModifier.FloatTherapy };

        public static string Name(DayModifier m)
        {
            switch (m)
            {
                case DayModifier.Candlelight: return "Candlelight Experience";
                case DayModifier.Acoustic: return "Acoustic Wellness";
                case DayModifier.Cardio: return "Cardio Challenge";
                case DayModifier.MushroomFestival: return "Mushroom Festival";
                case DayModifier.FloatTherapy: return "Float Therapy";
                default: return "None";
            }
        }

        public static string Description(DayModifier m)
        {
            switch (m)
            {
                case DayModifier.Candlelight: return "Lamp batteries drain twice as fast.";
                case DayModifier.Acoustic: return "Everything you do is twice as loud.";
                case DayModifier.Cardio: return "You tire faster. Food restores more.";
                case DayModifier.MushroomFestival: return "Mushrooms everywhere. Digest at your own risk.";
                case DayModifier.FloatTherapy: return "Low gravity. Please do not float away.";
                default: return "";
            }
        }

        static string BuckLine(DayModifier m)
        {
            switch (m)
            {
                case DayModifier.Candlelight: return "Today's activity is Candlelight Experience. We dimmed your batteries for ambience.";
                case DayModifier.Acoustic: return "Today's activity is Acoustic Wellness. Please let the cave hear how much you love it here.";
                case DayModifier.Cardio: return "Today's activity is Cardio Challenge. Sweat is the resort's favorite currency.";
                case DayModifier.MushroomFestival: return "Today's activity is Mushroom Festival. Our chefs recommend moderation. Our chefs are not here.";
                case DayModifier.FloatTherapy: return "Today's activity is Float Therapy. Gravity has been paused for your comfort.";
                default: return "";
            }
        }

        /// <summary>-2 (easy) to +3 (hard), GDD 3.19.</summary>
        public static int Difficulty(DayModifier m)
        {
            switch (m)
            {
                case DayModifier.Candlelight: return 2;
                case DayModifier.Acoustic: return 2;
                case DayModifier.Cardio: return 1;
                case DayModifier.FloatTherapy: return -1;
                default: return 0;
            }
        }

        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Active.OnValueChanged += OnChanged;
            Apply(Current);
        }

        public override void OnNetworkDespawn()
        {
            Active.OnValueChanged -= OnChanged;
            RunModifiers.Reset();
            if (Instance == this) Instance = null;
        }

        void OnChanged(byte previous, byte current)
        {
            Apply((DayModifier)current);
            if (current != 0) Director.Announce(BuckLine((DayModifier)current));
        }

        void Apply(DayModifier m)
        {
            RunModifiers.Reset();
            if (profile == null) return;
            switch (m)
            {
                case DayModifier.Candlelight: RunModifiers.LampDrain = profile.candlelightLampDrain; break;
                case DayModifier.Acoustic: RunModifiers.NoiseRadius = profile.acousticNoiseRadius; break;
                case DayModifier.Cardio: RunModifiers.EnergyDrain = profile.cardioEnergyDrain; RunModifiers.FoodEnergy = profile.cardioFoodEnergy; break;
                case DayModifier.MushroomFestival: RunModifiers.MushroomCount = profile.festivalMushroomCount; RunModifiers.Hallucination = profile.festivalHallucinationChance; break;
                case DayModifier.FloatTherapy: RunModifiers.Gravity = profile.floatGravity; break;
            }
        }

        void Update()
        {
            if (!IsServer || profile == null) return;
            var clock = DayClock.Instance;
            if (clock == null || clock.Day.Value == lastDay) return;
            lastDay = clock.Day.Value;
            Active.Value = (byte)Choose(lastDay);
        }

        DayModifier Choose(int day)
        {
            if (day < profile.firstModifierDay) return DayModifier.None;
            var prev = Current;
            bool prevHard = Difficulty(prev) >= 2;
            var options = new System.Collections.Generic.List<DayModifier>();
            foreach (var m in Pool)
            {
                if (m == prev) continue;                       // never the same twice in a row
                if (prevHard && Difficulty(m) > 0) continue;   // an easy day follows a hard one
                options.Add(m);
            }
            if (options.Count == 0) return DayModifier.None;
            int cave = CaveProgress.Instance != null ? CaveProgress.Instance.Cave.Value : 1;
            var rng = new System.Random(day * 7919 + cave * 101 + 17);
            return options[rng.Next(options.Count)];
        }

        /// <summary>Host only (developer panel): force today's activity.</summary>
        public void ServerForce(DayModifier m)
        {
            if (!IsServer) return;
            Active.Value = (byte)m;
        }
    }
}
