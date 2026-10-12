using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Host-authoritative day clock. In-game day runs 08:00 -> 18:00 (elevator) in
    /// "realMinutesPerDay" real minutes (GDD: 15-20 min).
    /// </summary>
    public class DayClock : NetworkBehaviour
    {
        public const float StartMinutes = 8f * 60f;
        public const float EndMinutes = 18f * 60f;

        public static DayClock Instance { get; private set; }

        float realMinutesPerDay => Balance.P.realMinutesPerDay;
        [Tooltip("Debug: multiply clock speed (1 = normal).")]
        float speedMultiplier => Balance.P.timeSpeedMultiplier;

        public NetworkVariable<float> Minutes = new NetworkVariable<float>(StartMinutes);
        public NetworkVariable<bool> DayOver = new NetworkVariable<bool>(false);
        public NetworkVariable<int> Day = new NetworkVariable<int>(1);
        /// <summary>18:00 reached: the elevator window is open (see Elevator). DayOver comes when it departs.</summary>
        public NetworkVariable<bool> ElevatorOpen = new NetworkVariable<bool>(false);
        /// <summary>The clock only runs in the cave: false in the hotel (morning, evening), true after the cabin has arrived below.</summary>
        public NetworkVariable<bool> Started = new NetworkVariable<bool>(false);
        public bool Running => Started.Value && !DayOver.Value;

        float serverMinutes = StartMinutes;
        float syncTimer;

        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                serverMinutes = StartMinutes;
                Minutes.Value = StartMinutes;
                DayOver.Value = false;
                Started.Value = false;
                Day.Value = 1;
            }
        }

        void Update()
        {
            if (!IsServer || !Started.Value || DayOver.Value || ElevatorOpen.Value) return;

            float inGamePerRealSecond = (EndMinutes - StartMinutes) / (realMinutesPerDay * 60f);
            serverMinutes = Mathf.Min(EndMinutes, serverMinutes + Time.deltaTime * inGamePerRealSecond * speedMultiplier);

            syncTimer += Time.deltaTime;
            if (syncTimer >= 0.25f || serverMinutes >= EndMinutes)
            {
                syncTimer = 0f;
                Minutes.Value = serverMinutes;
            }
            if (serverMinutes >= EndMinutes) ElevatorOpen.Value = true;
        }

        /// <summary>Host only: jump the clock to the end of the day (debug / tests).</summary>
        public void ServerForceDayEnd()
        {
            if (!IsServer || !Running) return;
            serverMinutes = EndMinutes;
            Minutes.Value = EndMinutes;
            ElevatorOpen.Value = true;
        }

        /// <summary>Host only: the elevator left; the day is over and the count begins.</summary>
        public void ServerFinishDay()
        {
            if (!IsServer) return;
            DayOver.Value = true;
        }

        public void ServerStartNewDay()
        {
            if (!IsServer) return;
            serverMinutes = StartMinutes;
            Minutes.Value = StartMinutes;
            Day.Value += 1;
            DayOver.Value = false;
            ElevatorOpen.Value = false;
            Started.Value = false; // morning in the hotel: the clock waits at 08:00
        }

        /// <summary>Host: the cabin arrived in the cave; the day's clock starts.</summary>
        public void ServerBeginDay()
        {
            if (!IsServer) return;
            Started.Value = true;
        }

        public static string Format(float minutes)
        {
            int m = Mathf.FloorToInt(minutes);
            return $"{m / 60:00}:{m % 60:00}";
        }
    }
}
