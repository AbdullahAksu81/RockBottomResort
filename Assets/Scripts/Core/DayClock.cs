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

        [SerializeField] float realMinutesPerDay = 16f;
        [Tooltip("Debug: multiply clock speed (1 = normal).")]
        [SerializeField] float speedMultiplier = 1f;

        public NetworkVariable<float> Minutes = new NetworkVariable<float>(StartMinutes);
        public NetworkVariable<bool> DayOver = new NetworkVariable<bool>(false);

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
            }
        }

        void Update()
        {
            if (!IsServer || DayOver.Value) return;

            float inGamePerRealSecond = (EndMinutes - StartMinutes) / (realMinutesPerDay * 60f);
            serverMinutes = Mathf.Min(EndMinutes, serverMinutes + Time.deltaTime * inGamePerRealSecond * speedMultiplier);

            syncTimer += Time.deltaTime;
            if (syncTimer >= 0.25f || serverMinutes >= EndMinutes)
            {
                syncTimer = 0f;
                Minutes.Value = serverMinutes;
            }
            if (serverMinutes >= EndMinutes) DayOver.Value = true;
        }

        public static string Format(float minutes)
        {
            int m = Mathf.FloorToInt(minutes);
            return $"{m / 60:00}:{m % 60:00}";
        }
    }
}
