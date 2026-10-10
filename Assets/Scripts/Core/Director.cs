using System.Collections.Generic;
using RockBottom.Monsters;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Director Tier 1 (GDD 3.15): a hidden threat budget that follows the clock (grows after 16:00),
    /// tops the cave up with extra spiders under fairness rules, and fires the 16:00/16:30/17:00/17:30 alarms.
    /// Host-only logic; alarms are announced to everyone.
    /// </summary>
    public class Director : NetworkBehaviour
    {
        public static Director Instance { get; private set; }

        [SerializeField] DirectorProfile profile;

        public static string LastAnnouncement { get; private set; }
        public static float LastAnnouncementTime { get; private set; } = -99f;

        static readonly string[] Lines =
        {
            "Dinner approaches, dear guests. Late arrivals may find the buffet closed, and the staff... hungry. Enjoy your stay. Indefinitely.",
            "Half past four! The buffet is filling up. So is the cave. Enjoy your stay. Indefinitely.",
            "Five o'clock. Management reminds you that punctuality is a form of loyalty. Enjoy your stay. Indefinitely.",
            "A friendly reminder: the elevator departs at six sharp. Guests who prefer to stay on the premises should know we love having them. Enjoy your stay. Indefinitely.",
        };

        readonly Dictionary<ulong, float> nextSpawnFor = new Dictionary<ulong, float>();
        System.Random rng;
        float checkTimer, surgeUntil, lastMinutes;
        int alarmsFired;
        public string DebugText { get; private set; } = "";

        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            if (profile == null) profile = ScriptableObject.CreateInstance<DirectorProfile>();
            if (IsServer) { rng = new System.Random(4242); lastMinutes = DayClock.StartMinutes; }
        }

        /// <summary>Threat budget multiplier from the clock: 1 until 16:00, then ramps up to the profile's end value.</summary>
        public float TimeMultiplier(float minutes)
        {
            float t = Mathf.InverseLerp(profile.alarmStartMinutes, DayClock.EndMinutes, minutes);
            return Mathf.Lerp(1f, profile.lateMultiplierAtEnd, t);
        }

        public int Cap(float minutes, int players)
        {
            float basic = Mathf.Max(1f, profile.baseCapPerTwoPlayers * players / 2f + 1f);
            float cap = basic * TimeMultiplier(minutes);
            if (Time.time < surgeUntil) cap += 1f;
            return Mathf.Min(profile.hardCap, Mathf.CeilToInt(cap));
        }

        void Update()
        {
            if (!IsServer) return;
            var clock = DayClock.Instance;
            if (clock == null) return;
            float minutes = clock.Minutes.Value;

            if (minutes < lastMinutes - 1f) { alarmsFired = 0; surgeUntil = 0f; nextSpawnFor.Clear(); } // new day
            lastMinutes = minutes;
            if (clock.DayOver.Value) return;

            // Alarms
            float nextAlarm = profile.alarmStartMinutes + alarmsFired * profile.alarmIntervalMinutes;
            if (alarmsFired < Lines.Length && minutes >= nextAlarm)
            {
                AnnounceRpc(alarmsFired);
                alarmsFired++;
                surgeUntil = Time.time + profile.surgeSeconds;
            }

            // Budget top-up
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = profile.checkInterval;

            var alive = new List<PlayerHealth>();
            foreach (var c in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (h != null && !h.IsDown) alive.Add(h);
            }
            int players = NetworkManager.Singleton.ConnectedClientsList.Count;
            int cap = Cap(minutes, players);
            int current = FindObjectsByType<SpiderAI>(FindObjectsSortMode.None).Length;
            DebugText = $"Director  x{TimeMultiplier(minutes):0.00}  cap {cap}  spiders {current}  alarms {alarmsFired}" + (Time.time < surgeUntil ? "  SURGE" : "");
            if (current >= cap || alive.Count == 0) return;
            TrySpawn(alive);
        }

        void TrySpawn(List<PlayerHealth> alive)
        {
            var cave = CaveGenerator.Instance;
            var spawner = SampleSpawner.Instance;
            if (cave == null || !cave.IsGenerated || spawner == null) return;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector3 p = cave.RandomSamplePoint(rng, 14f);
                PlayerHealth nearest = null; float best = float.MaxValue; bool seen = false;
                foreach (var h in alive)
                {
                    float d = (h.transform.position - p).magnitude;
                    if (d < best) { best = d; nearest = h; }
                    if (profile.requireNoLineOfSight &&
                        !Physics.Linecast(p + Vector3.up * 0.5f, h.transform.position + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore))
                        seen = true;
                }
                if (nearest == null || best < profile.minSpawnDistance || seen) continue;
                ulong id = nearest.OwnerClientId;
                if (nextSpawnFor.TryGetValue(id, out float t) && Time.time < t) return; // fairness cooldown
                nextSpawnFor[id] = Time.time + profile.perPlayerCooldown;
                spawner.SpawnSpiderAt(p);
                return;
            }
        }

        [Rpc(SendTo.Everyone)]
        void AnnounceRpc(int index)
        {
            LastAnnouncement = Lines[Mathf.Clamp(index, 0, Lines.Length - 1)];
            LastAnnouncementTime = Time.time;
            var cam = Camera.main;
            CueAudio.PlayAlarm(cam != null ? cam.transform.position : Vector3.zero);
        }
    }
}
