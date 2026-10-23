using System.Collections.Generic;
using RockBottom.Monsters;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    public enum DirectorState { Calm, Build, Peak, Relax }

    /// <summary>
    /// Director (GDD 3.15). Tier 1: a threat budget that follows the clock and the 16:00+ alarms.
    /// Tier 2: a four-state cycle (Calm, Build, Peak, Relax) that scales the budget, plus false alarms and ambushes.
    /// Tier 3: a hidden stress value fed by darkness, noise, low vitals and a scattered team.
    /// Host-only logic; alarms are announced to everyone. All numbers live in DirectorProfile.
    /// </summary>
    public class Director : NetworkBehaviour
    {
        public static Director Instance { get; private set; }

        [SerializeField] DirectorProfile profile;

        public static string LastAnnouncement { get; private set; }
        public static float LastAnnouncementTime { get; private set; } = -99f;

        /// <summary>Show a Buck announcement banner on this peer (used by the day modifier).</summary>
        public static void Announce(string line) { LastAnnouncement = line; LastAnnouncementTime = Time.time; }

        static readonly string[] Lines =
        {
            "Dinner approaches, dear guests. Late arrivals may find the buffet closed, and the staff... hungry. Enjoy your stay. Indefinitely.",
            "Half past four! The buffet is filling up. So is the cave. Enjoy your stay. Indefinitely.",
            "Five o'clock. Management reminds you that punctuality is a form of loyalty. Enjoy your stay. Indefinitely.",
            "A friendly reminder: the elevator departs at six sharp. Guests who prefer to stay on the premises should know we love having them. Enjoy your stay. Indefinitely.",
        };

        readonly Dictionary<ulong, float> nextSpawnFor = new Dictionary<ulong, float>();
        readonly List<PlayerHealth> alive = new List<PlayerHealth>();
        System.Random rng;
        float checkTimer, tickTimer, surgeUntil, lastMinutes;
        int alarmsFired, falseAlarms, ambushes;
        bool ignoreNoise;

        // Tier 2 / 3 state (hidden from players; visible in the F3 debug line)
        public DirectorState State { get; private set; } = DirectorState.Calm;
        public float Stress { get; private set; }
        float stateStart, stateEnd;
        bool calmExtended, anyDown, anyHallucinating, mercy;
        int darkPlayers, lowPlayers;
        float spread;
        float ambushAt = -1f;
        Vector3 ambushPoint;
        PlayerHealth ambushTarget;

        public string DebugText { get; private set; } = "";

        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            if (profile == null) profile = ScriptableObject.CreateInstance<DirectorProfile>();
            EnsureBellboyInPool();
            if (IsServer)
            {
                rng = new System.Random(4242);
                lastMinutes = DayClock.StartMinutes;
                NoiseEvents.Emitted += OnNoise;
                ResetDay();
            }
        }

        public override void OnNetworkDespawn() { NoiseEvents.Emitted -= OnNoise; }

        /// <summary>The serialized profile may predate the Bellboy: add it to a runtime copy of the pool (power 2, max 2) without touching the asset.</summary>
        void EnsureBellboyInPool()
        {
            foreach (var e in profile.pool) if (e.id == "bellboy") return;
            profile = Instantiate(profile);
            var list = new List<MonsterEntry>(profile.pool);
            list.Add(new MonsterEntry { id = "bellboy", power = 2f, maxCount = 2, weight = 0.5f, minPlayers = 1 });
            profile.pool = list.ToArray();
        }

        void ResetDay()
        {
            alarmsFired = 0; falseAlarms = 0; ambushes = 0; surgeUntil = 0f; ambushAt = -1f;
            Stress = 0f;
            nextSpawnFor.Clear();
            Enter(DirectorState.Calm);
        }

        /// <summary>Threat budget multiplier from the clock: 1 until 16:00, then ramps up to the profile's end value.</summary>
        public float TimeMultiplier(float minutes)
        {
            float t = Mathf.InverseLerp(profile.alarmStartMinutes, DayClock.EndMinutes, minutes);
            return Mathf.Lerp(1f, profile.lateMultiplierAtEnd, t);
        }

        float StateMultiplier()
        {
            switch (State)
            {
                case DirectorState.Calm: return profile.capMultiplierCalm;
                case DirectorState.Peak: return profile.capMultiplierPeak;
                case DirectorState.Relax: return profile.capMultiplierRelax;
                default: return profile.capMultiplierBuild;
            }
        }

        public int Cap(float minutes, int players)
        {
            float basic = Mathf.Max(1f, profile.baseCapPerTwoPlayers * players / 2f + 1f);
            float cap = basic * TimeMultiplier(minutes) * StateMultiplier();
            if (Time.time < surgeUntil) cap += 1f;
            return Mathf.Min(profile.hardCap, Mathf.CeilToInt(cap));
        }

        void OnNoise(Vector3 position, float radius)
        {
            if (ignoreNoise) return;
            Stress = Mathf.Min(profile.stressMax, Stress + Mathf.Min(profile.noiseStressCap, radius * profile.noiseStressPerMeter));
        }

        void Update()
        {
            if (!IsServer) return;
            var clock = DayClock.Instance;
            if (clock == null) return;
            float minutes = clock.Minutes.Value;

            if (minutes < lastMinutes - 1f) ResetDay(); // new day
            lastMinutes = minutes;
            if (!clock.Running) return;

            // Alarms (scripted layer). Some are false: same words, same bell, nothing follows.
            float nextAlarm = profile.alarmStartMinutes + alarmsFired * profile.alarmIntervalMinutes;
            if (alarmsFired < Lines.Length && minutes >= nextAlarm)
            {
                float falseChance = anyHallucinating ? profile.falseAlarmChanceWhileHallucinating : profile.falseAlarmChance;
                bool isFalse = rng.NextDouble() < falseChance;
                AnnounceRpc(alarmsFired);
                alarmsFired++;
                if (isFalse) falseAlarms++;
                else
                {
                    surgeUntil = Time.time + profile.surgeSeconds;
                    Stress = Mathf.Min(profile.stressMax, Stress + profile.alarmStress);
                }
            }

            // Pending ambush
            if (ambushAt > 0f && Time.time >= ambushAt) FireAmbush();

            // Stress inputs and the state cycle, twice a second
            tickTimer -= Time.deltaTime;
            if (tickTimer <= 0f)
            {
                float dt = 0.5f - tickTimer;
                tickTimer = 0.5f;
                Gather();
                UpdateStress(dt);
                Advance();
            }

            // Budget top-up
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = profile.checkInterval;

            int players = NetworkManager.Singleton.ConnectedClientsList.Count;
            int cap = Cap(minutes, players);
            int current = CountOf("spider");
            float spent = SpentPower();
            DebugText = $"Director  {State} {Mathf.Max(0f, stateEnd - Time.time):0}s  stress {Stress:0}  x{TimeMultiplier(minutes):0.00}  budget {spent:0.#}/{cap}  spiders {current}  alarms {alarmsFired} (false {falseAlarms})  ambushes {ambushes}" +
                        (Time.time < surgeUntil ? "  SURGE" : "") + (mercy ? "  MERCY" : "");
            if (spent >= cap || alive.Count == 0) return;
            TrySpawn(cap - spent);
        }

        // ---- Tier 3: gather inputs, update hidden stress ----

        void Gather()
        {
            alive.Clear();
            anyDown = false; anyHallucinating = false;
            darkPlayers = 0; lowPlayers = 0; spread = 0f;
            int veryLow = 0;
            Vector3 centre = Vector3.zero;
            foreach (var c in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (h == null) continue;
                if (h.IsDown) { anyDown = true; continue; }
                alive.Add(h);
                centre += h.transform.position;
                var en = c.PlayerObject.GetComponent<PlayerEnergy>();
                bool low = h.Health.Value < profile.lowHealthFraction * PlayerHealth.MaxHealth;
                if (en != null)
                {
                    if (en.Lamp.Value < profile.darkLampBelow) darkPlayers++;
                    if (en.Energy.Value < profile.lowEnergy) low = true;
                }
                if (low) lowPlayers++;
                if (h.Health.Value < profile.mercyLowHealthFraction * PlayerHealth.MaxHealth) veryLow++;
                var hal = c.PlayerObject.GetComponent<PlayerHallucination>();
                if (hal != null && hal.ServerHallucinatingUntil > Time.time) anyHallucinating = true;
            }
            if (alive.Count > 0)
            {
                centre /= alive.Count;
                foreach (var h in alive) spread = Mathf.Max(spread, Vector3.Distance(h.transform.position, centre));
            }
            mercy = anyDown || (alive.Count > 0 && veryLow * 2 > alive.Count);
        }

        void UpdateStress(float dt)
        {
            float rate = darkPlayers * profile.darkPerSecond + lowPlayers * profile.lowVitalsPerSecond;
            if (alive.Count >= 2 && spread > profile.spreadDistance) rate += profile.spreadPerSecond;
            rate -= profile.stressDecayPerSecond;
            Stress = Mathf.Clamp(Stress + rate * dt, 0f, profile.stressMax);
        }

        // ---- Tier 2: Calm -> Build -> Peak -> Relax ----

        void Enter(DirectorState next)
        {
            State = next;
            stateStart = Time.time;
            Vector2 r;
            switch (next)
            {
                case DirectorState.Calm: r = profile.calmSeconds; calmExtended = false; break;
                case DirectorState.Build: r = profile.buildSeconds; break;
                case DirectorState.Peak: r = profile.peakSeconds; break;
                default: r = profile.relaxSeconds; Stress = Mathf.Max(0f, Stress - profile.relaxStressDrop); break;
            }
            stateEnd = stateStart + Mathf.Lerp(r.x, r.y, (float)rng.NextDouble());

            if (next == DirectorState.Peak && rng.NextDouble() < profile.ambushChance) ScheduleAmbush();
        }

        void Advance()
        {
            float t = Time.time;
            switch (State)
            {
                case DirectorState.Calm:
                    if (t >= stateEnd)
                    {
                        if (!calmExtended && Stress < profile.calmExtendBelowStress)
                        {
                            calmExtended = true;
                            stateEnd = stateStart + (stateEnd - stateStart) * profile.calmExtendFactor;
                        }
                        else Enter(DirectorState.Build);
                    }
                    else if (Stress >= profile.peakStress) Enter(DirectorState.Build);
                    break;
                case DirectorState.Build:
                    if (t >= stateEnd || (Stress >= profile.peakStress && t - stateStart >= profile.minBuildSeconds))
                        Enter(mercy ? DirectorState.Relax : DirectorState.Peak); // mercy: skip the Peak
                    break;
                case DirectorState.Peak:
                    if (mercy || t >= stateEnd) { ambushAt = -1f; Enter(DirectorState.Relax); }
                    break;
                default:
                    if (t >= stateEnd) Enter(DirectorState.Calm);
                    break;
            }
        }

        // ---- spawning ----

        bool SeenByAnyone(Vector3 p)
        {
            foreach (var h in alive)
                if (!Physics.Linecast(p + Vector3.up * 0.5f, h.transform.position + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore))
                    return true;
            return false;
        }

        // ---- power-level budget: each monster type costs `power`; the pool says what may appear ----

        int CountOf(string id)
        {
            switch (id)
            {
                case "spider": return FindObjectsByType<SpiderAI>(FindObjectsSortMode.None).Length;
                case "bellboy": return FindObjectsByType<BellboyAI>(FindObjectsSortMode.None).Length;
                default: return 0; // other monsters register here when they exist
            }
        }

        static bool HasSpawner(string id) { return id == "spider" || id == "bellboy"; }

        float SpentPower()
        {
            float sum = 0f;
            foreach (var e in profile.pool) sum += e.power * CountOf(e.id);
            return sum;
        }

        MonsterEntry PickEntry(float remaining, int players)
        {
            float total = 0f;
            foreach (var e in profile.pool)
                if (Fits(e, remaining, players)) total += e.weight;
            if (total <= 0f) return null;
            float r = (float)rng.NextDouble() * total;
            foreach (var e in profile.pool)
            {
                if (!Fits(e, remaining, players)) continue;
                r -= e.weight;
                if (r <= 0f) return e;
            }
            return null;
        }

        bool Fits(MonsterEntry e, float remaining, int players)
        {
            return HasSpawner(e.id) && e.weight > 0f && e.power <= remaining + 0.001f && players >= e.minPlayers && CountOf(e.id) < e.maxCount;
        }

        void SpawnEntry(MonsterEntry e, Vector3 p)
        {
            var spawner = SampleSpawner.Instance;
            if (e.id == "spider") spawner.SpawnSpiderAt(p);
            else if (e.id == "bellboy") spawner.SpawnBellboyAt(p);
        }

        void TrySpawn(float remaining)
        {
            int playerCount = alive.Count;
            var entry = PickEntry(remaining, playerCount);
            if (entry == null) return;
            var cave = CaveGenerator.Instance;
            var spawner = SampleSpawner.Instance;
            if (cave == null || !cave.IsGenerated || spawner == null) return;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector3 p = cave.RandomSamplePoint(rng, 14f);
                PlayerHealth nearest = null; float best = float.MaxValue;
                foreach (var h in alive)
                {
                    float d = (h.transform.position - p).magnitude;
                    if (d < best) { best = d; nearest = h; }
                }
                bool seen = profile.requireNoLineOfSight && SeenByAnyone(p);
                if (nearest == null || best < profile.minSpawnDistance || seen) continue;
                ulong id = nearest.OwnerClientId;
                if (nextSpawnFor.TryGetValue(id, out float t) && Time.time < t) return; // fairness cooldown
                float cooldown = profile.perPlayerCooldown * (State == DirectorState.Peak ? profile.peakCooldownMultiplier : 1f);
                nextSpawnFor[id] = Time.time + cooldown;
                SpawnEntry(entry, p);
                return;
            }
        }

        // ---- ambush: a short scratching warning, then a few spiders out of sight, closer than normal spawns ----

        void ScheduleAmbush()
        {
            var cave = CaveGenerator.Instance;
            if (cave == null || !cave.IsGenerated || alive.Count == 0) return;
            var target = alive[rng.Next(alive.Count)];
            for (int attempt = 0; attempt < 30; attempt++)
            {
                Vector3 p = cave.RandomSamplePoint(rng, 14f);
                float d = (target.transform.position - p).magnitude;
                if (d < profile.ambushMinDistance || d > profile.ambushMaxDistance) continue;
                if (SeenByAnyone(p)) continue;
                bool tooClose = false;
                foreach (var h in alive) if ((h.transform.position - p).magnitude < profile.ambushMinDistance) tooClose = true;
                if (tooClose) continue;
                ambushPoint = p; ambushTarget = target;
                ambushAt = Time.time + Mathf.Max(0.1f, profile.ambushWarnSeconds);
                ScratchRpc(p);
                return;
            }
        }

        void FireAmbush()
        {
            ambushAt = -1f;
            var spawner = SampleSpawner.Instance;
            if (spawner == null || ambushTarget == null) return;
            for (int i = 0; i < profile.ambushSpiders; i++)
                spawner.SpawnSpiderAt(ambushPoint + new Vector3(Mathf.Cos(i * 2.4f), 0f, Mathf.Sin(i * 2.4f)) * 1.2f);
            ambushes++;
            // Lure them toward the target without feeding our own stress.
            ignoreNoise = true;
            NoiseEvents.Emit(ambushTarget.transform.position, (ambushTarget.transform.position - ambushPoint).magnitude + 6f);
            ignoreNoise = false;
        }

        [Rpc(SendTo.Everyone)]
        void ScratchRpc(Vector3 position) { CueAudio.PlayScratch(position); }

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
