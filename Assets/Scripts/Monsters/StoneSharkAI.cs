using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Stone Shark (Monsters.md #1). Host-only AI; visuals follow a synced mode byte.
    /// Lives under the floor. Surfaces as a slow fin near players, cruises for a while, then dives again. It is mostly scary, not always hostile:
    /// a player who is loud while it is up gets hunted. Hunting = glide under the target, floor rumbles for ~1.5 s (warning), then it bites from below:
    /// instant death with no revive, bag dropped. Moving away during the warning makes it miss. Players who keep making noise after it surfaced
    /// are bitten with no warning. The corpse is spat out 20-30 s later where the shark dove.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class StoneSharkAI : NetworkBehaviour
    {
        enum State { Under, Rise, Cruise, Hunt, Warn, Bite, Sink }

        // 0 hidden, 1 cruising (fin only), 2 warning (rumble, raised a bit), 3 bite (fully out)
        readonly NetworkVariable<byte> mode = new NetworkVariable<byte>(0);

        const string Id = "stoneshark";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Stone Shark",
                () => Object.FindObjectsByType<StoneSharkAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/StoneSharkNet", p));
        }

        // ---- host ----
        State state = State.Under;
        float timer, noisyTime, scanTimer, rumbleTimer;
        Vector3 goal, warnSpot;
        ulong targetId = NoiseEvents.NoSource;
        PlayerHealth victim;
        float spitAt = -1f; PlayerHealth spitVictim; Vector3 spitPos;
        Vector3 home;

        // ---- visuals ----
        Transform model;
        Renderer[] rends;
        float height = 1.5f;
        float shownY, shake;
        AudioSource rumble;

        void Awake()
        {
            model = transform.Find("Model");
            rends = GetComponentsInChildren<Renderer>(true);
            var b = new Bounds(); bool first = true;
            foreach (var r in rends) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            if (!first) height = Mathf.Max(0.5f, b.size.y);
            rumble = gameObject.AddComponent<AudioSource>();
            rumble.clip = RumbleClip(); rumble.loop = true; rumble.spatialBlend = 1f; rumble.minDistance = 3f; rumble.maxDistance = 40f; rumble.volume = 0f; rumble.playOnAwake = false;
            shownY = -height - 0.2f;
            ApplyVisual(0f);
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            home = transform.position;
            state = State.Under; timer = Random.Range(3f, 8f);   // first appearance is soon after spawning
            mode.Value = 0;
            NoiseEvents.Emitted += OnNoise;
        }

        public override void OnNetworkDespawn() { NoiseEvents.Emitted -= OnNoise; }

        void OnNoise(Vector3 p, float r) { /* loudness is read from NoiseTracker */ }

        // ================= host AI =================

        void Update()
        {
            AnimateVisual();
            if (!IsServer) return;
            float dt = Time.deltaTime;
            var P = Balance.P;

            if (spitAt > 0f && Time.time >= spitAt) Spit();

            switch (state)
            {
                case State.Under:
                    timer -= dt;
                    if (timer <= 0f && AnyPlayerNear(home, P.sharkWakeRange)) Surface();
                    else if (timer <= 0f) timer = 4f;
                    break;
                case State.Rise:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Cruise; timer = P.sharkCruiseSeconds; noisyTime = 0f; PickGoal(); }
                    break;
                case State.Cruise:
                    timer -= dt;
                    Move(goal, P.sharkCruiseSpeed, dt);
                    if ((Flat(goal - transform.position)).magnitude < 0.8f) PickGoal();
                    Scan(dt);
                    if (timer <= 0f) Dive();
                    break;
                case State.Hunt:
                    if (!TargetAlive()) { state = State.Cruise; timer = 6f; mode.Value = 1; break; }
                    Move(FlatPos(victim.transform.position), P.sharkHuntSpeed, dt);
                    if (Flat(victim.transform.position - transform.position).magnitude < 0.6f) BeginWarn();
                    timer -= dt; if (timer <= 0f) { state = State.Cruise; timer = 6f; mode.Value = 1; }
                    break;
                case State.Warn:
                    timer -= dt;
                    if (!TargetAlive()) { Dive(); break; }
                    if (Flat(victim.transform.position - warnSpot).magnitude > P.sharkEscapeDistance) { MissRpc(); Dive(); break; }
                    // follow the target's feet a little so a slow step does not shake it off
                    transform.position = Vector3.MoveTowards(transform.position, FlatPos(victim.transform.position), 2.5f * dt);
                    Snap();
                    if (timer <= 0f) DoBite();
                    break;
                case State.Bite:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Sink; timer = 1.2f; mode.Value = 0; }
                    break;
                case State.Sink:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Under; timer = Random.Range(P.sharkDiveMin, P.sharkDiveMax); home = transform.position; }
                    break;
            }
        }

        void Surface()
        {
            var spot = FindSurfacePoint();
            transform.position = spot;
            state = State.Rise; timer = 1.4f; mode.Value = 1;
            RiseRpc(spot);
        }

        void Dive()
        {
            state = State.Sink; timer = 1.2f; mode.Value = 0; targetId = NoiseEvents.NoSource; victim = null;
        }

        void Scan(float dt)
        {
            scanTimer -= dt; if (scanTimer > 0f) return;
            scanTimer = 0.3f;
            var P = Balance.P;
            if (!NoiseTracker.TryLoudest(transform.position, P.sharkAttackRange, 1f, out var id, out var loud)) { noisyTime = 0f; return; }
            var ph = PlayerOf(id);
            if (ph == null || ph.IsDown || SafeSpot(ph)) return;
            if (loud >= P.sharkAttackLoudness)
            {
                victim = ph; targetId = id; state = State.Hunt; timer = 14f; mode.Value = 1;
                return;
            }
            if (loud >= P.sharkPersistLoudness)
            {
                noisyTime += 0.3f;
                if (noisyTime >= P.sharkPersistSeconds && Flat(ph.transform.position - transform.position).magnitude < P.sharkAttackRange * 0.7f)
                {   // keeps making noise after it surfaced: no warning
                    victim = ph; targetId = id; state = State.Hunt; timer = 14f; mode.Value = 1; noisyTime = 0f;
                }
            }
            else noisyTime = Mathf.Max(0f, noisyTime - 0.3f);
        }

        void BeginWarn()
        {
            warnSpot = victim.transform.position;
            // Persistent-noise punishment: a hunt that began after "noisyTime" skips the rumble; otherwise warn.
            state = State.Warn; timer = Balance.P.sharkWarnSeconds; mode.Value = 2;
            WarnRpc(true);
        }

        void DoBite()
        {
            WarnRpc(false);
            state = State.Bite; timer = 1.6f; mode.Value = 3;
            Vector3 at = victim != null ? victim.transform.position : transform.position;
            BiteRpc(at);
            if (victim != null && !victim.IsDown && !victim.Invulnerable.Value && !victim.GodMode)
            {
                victim.ServerKillNoRevive();
                spitVictim = victim; spitPos = transform.position + Vector3.up * 0.3f;
                spitAt = Time.time + Random.Range(Balance.P.sharkSpitMin, Balance.P.sharkSpitMax);
                var fp = victim.GetComponent<FirstPersonPlayer>();
                if (fp != null) fp.TeleportToSpawnRpc(spitPos + Vector3.down * 30f);   // dragged under the floor until it is spat out
            }
            victim = null;
        }

        void Spit()
        {
            spitAt = -1f;
            if (spitVictim == null) return;
            var fp = spitVictim.GetComponent<FirstPersonPlayer>();
            if (fp != null) fp.TeleportToSpawnRpc(spitPos);
            SpitRpc(spitPos);
            spitVictim = null;
        }

        // ================= movement helpers =================

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 FlatPos(Vector3 v) => v;

        void Move(Vector3 target, float speed, float dt)
        {
            Vector3 to = Flat(target - transform.position);
            float d = to.magnitude;
            if (d < 0.05f) return;
            Vector3 dir = to / d;
            float step = Mathf.Min(speed * dt, d);
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, dir, out var hit, step + 0.8f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<NetworkObject>() == null)
            {
                if (state == State.Cruise) PickGoal();
                else dir = Vector3.ProjectOnPlane(dir, hit.normal).normalized;
                step *= 0.3f;
            }
            transform.position += dir * step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 4f * dt);
            Snap();
        }

        void Snap()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore))
                transform.position = new Vector3(transform.position.x, h.point.y, transform.position.z);
        }

        void PickGoal()
        {
            // drift toward the nearest player most of the time, sometimes wander
            Vector3 c = transform.position;
            var nm = NetworkManager.Singleton;
            if (nm != null && Random.value < 0.6f)
            {
                float best = 1e9f;
                foreach (var cl in nm.ConnectedClientsList)
                    if (cl.PlayerObject != null) { float d = Flat(cl.PlayerObject.transform.position - c).magnitude; if (d < best) { best = d; goal = cl.PlayerObject.transform.position + Random.insideUnitSphere * 5f; } }
            }
            else { var r = Random.insideUnitCircle * 9f; goal = c + new Vector3(r.x, 0f, r.y); }
            goal.y = c.y;
        }

        Vector3 FindSurfacePoint()
        {
            var nm = NetworkManager.Singleton;
            var list = new List<Vector3>();
            if (nm != null) foreach (var cl in nm.ConnectedClientsList) if (cl.PlayerObject != null && !SafeSpot(cl.PlayerObject.GetComponent<PlayerHealth>())) list.Add(cl.PlayerObject.transform.position);
            if (list.Count == 0) return home;
            var around = list[Random.Range(0, list.Count)];
            for (int i = 0; i < 12; i++)
            {
                var r = Random.insideUnitCircle.normalized * Random.Range(9f, 16f);
                var p = around + new Vector3(r.x, 2f, r.y);
                if (Physics.Raycast(p, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<NetworkObject>() == null && h.normal.y > 0.8f)
                    return h.point;
            }
            return home;
        }

        bool AnyPlayerNear(Vector3 p, float range)
        {
            var nm = NetworkManager.Singleton; if (nm == null) return false;
            foreach (var cl in nm.ConnectedClientsList)
                if (cl.PlayerObject != null && (cl.PlayerObject.transform.position - p).magnitude < range) return true;
            return false;
        }

        static bool SafeSpot(PlayerHealth h) => h == null || Flat(h.transform.position - Elevator.PadCenter).magnitude < 7f;

        PlayerHealth PlayerOf(ulong id)
        {
            var nm = NetworkManager.Singleton;
            return nm != null && nm.ConnectedClients.TryGetValue(id, out var c) && c.PlayerObject != null ? c.PlayerObject.GetComponent<PlayerHealth>() : null;
        }

        bool TargetAlive() => victim != null && !victim.IsDown && victim.IsSpawned;

        // ================= visuals / effects =================

        void AnimateVisual()
        {
            byte m = mode.Value;
            float y = m == 0 ? -height - 0.2f : m == 1 ? -height * 0.62f : m == 2 ? -height * 0.5f : 0f;
            shownY = Mathf.MoveTowards(shownY, y, (m == 3 ? 7f : 1.6f) * Time.deltaTime);
            shake = m == 2 ? 0.05f : 0f;
            ApplyVisual(shake);
            float want = m == 2 ? 0.9f : 0f;
            rumble.volume = Mathf.MoveTowards(rumble.volume, want, 2f * Time.deltaTime);
            if (rumble.volume > 0.01f && !rumble.isPlaying) rumble.Play();
            else if (rumble.volume <= 0.01f && rumble.isPlaying) rumble.Stop();
        }

        void ApplyVisual(float shakeAmt)
        {
            if (model == null) return;
            model.localPosition = new Vector3(Random.Range(-shakeAmt, shakeAmt), shownY, Random.Range(-shakeAmt, shakeAmt));
            bool visible = shownY > -height - 0.1f;
            foreach (var r in rends) if (r != null && r.enabled != visible) r.enabled = visible;
        }

        [Rpc(SendTo.Everyone)]
        void RiseRpc(Vector3 where) { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), where, 0.4f, 0.6f, 4f, 30f); }

        [Rpc(SendTo.Everyone)]
        void WarnRpc(bool on) { }

        [Rpc(SendTo.Everyone)]
        void MissRpc() { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), transform.position, 0.5f, 0.5f, 4f, 30f); }

        [Rpc(SendTo.Everyone)]
        void BiteRpc(Vector3 at)
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 1f, 0.5f, 5f, 45f);
            Blood(at);
        }

        [Rpc(SendTo.Everyone)]
        void SpitRpc(Vector3 at) { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), at, 0.7f, 0.7f, 4f, 35f); Blood(at); }

        static void Blood(Vector3 at)
        {
            var go = new GameObject("SharkBlood");
            go.transform.position = at + Vector3.up * 0.2f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startColor = new Color(0.55f, 0.02f, 0.02f); main.startSize = 0.18f; main.startSpeed = 5f; main.startLifetime = 1.1f;
            main.gravityModifier = 1.2f; main.duration = 0.4f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 28f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var rd = go.GetComponent<ParticleSystemRenderer>(); rd.material = new Material(Shader.Find("Sprites/Default"));
            Object.Destroy(go, 3f);
        }

        static AudioClip rumbleClip;
        static AudioClip RumbleClip()
        {
            if (rumbleClip != null) return rumbleClip;
            const int rate = 16000; var d = new float[rate * 2]; float lp = 0f; var rng = new System.Random(5);
            for (int i = 0; i < d.Length; i++)
            {
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.04f;
                d[i] = lp * 3f * (0.7f + 0.3f * Mathf.Sin(i / (float)rate * Mathf.PI * 2f * 7f));
            }
            rumbleClip = AudioClip.Create("SharkRumble", d.Length, 1, rate, false); rumbleClip.SetData(d, 0);
            return rumbleClip;
        }
    }
}
