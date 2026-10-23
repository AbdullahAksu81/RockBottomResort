using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Neural Tick (Monsters.md #3). Host-only AI. Crawls to a player (part carriers first), clamps onto their back and takes over WASD:
    /// the host walks the victim toward the nearest hazard (deep water, a drop, a monster) with InputRelay.ServerPull.
    /// The victim keeps the mouse, jumping and voice. Teammates free them by hitting the tick (2 hits). It lets go after tickHoldSeconds.
    /// Does no damage itself; the environment is the danger.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class NeuralTickAI : NetworkBehaviour, IMeleeTarget, IRockTarget
    {
        enum State { Wander, Hunt, Attached, Flee }

        const string Id = "neuraltick";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            cooldowns.Clear();
            MonsterRegistry.Register(Id, "Neural Tick",
                () => Object.FindObjectsByType<NeuralTickAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/NeuralTickNet", p));
        }

        static readonly Dictionary<ulong, float> cooldowns = new Dictionary<ulong, float>();   // client id -> time it may be grabbed again

        public bool CanBeHit => IsSpawned && !dead;
        public float HitFeedbackPower => 0.5f;

        State state = State.Wander;
        Vector3 goal;
        float stateTimer, scanTimer, pullTimer, hazardTimer, holdLeft, attackTimer;
        int health;
        bool dead;
        PlayerHealth victim;
        Vector3 hazard; bool haveHazard; Vector3 wanderDir;
        Vector3 lastPos;
        Transform model;
        float legPhase;

        void Awake()
        {
            model = transform.Find("Model");
            var rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            lastPos = transform.position;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            health = Balance.P.tickHealth;
            PickWander();
        }

        public override void OnNetworkDespawn() { if (IsServer && victim != null) Release(); }

        void Update()
        {
            float sp = (transform.position - lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            lastPos = transform.position;
            legPhase += Mathf.Max(sp, 1f) * Time.deltaTime * 8f;
            if (model != null) model.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(legPhase)) * 0.03f, 0f);

            if (!IsServer || dead) return;
            float dt = Time.deltaTime; var P = Balance.P;

            switch (state)
            {
                case State.Wander:
                    stateTimer -= dt;
                    Crawl(transform.position + wanderDir * 3f, P.tickCrawlSpeed * 0.5f, dt);
                    if (stateTimer <= 0f) PickWander();
                    Scan(dt, P);
                    break;
                case State.Hunt:
                    if (!Eligible(victim, P)) { victim = null; state = State.Wander; PickWander(); break; }
                    Crawl(victim.transform.position, P.tickCrawlSpeed, dt);
                    if (Flat(victim.transform.position - transform.position).magnitude < 1.1f) Attach(P);
                    break;
                case State.Attached:
                    if (victim == null || !victim.IsSpawned || victim.IsDown) { Release(); Flee(); break; }
                    holdLeft -= dt;
                    var v = victim.transform;
                    transform.position = v.position + Vector3.up * 1.45f - v.forward * 0.28f;
                    transform.rotation = v.rotation;
                    DrivePull(dt, P);
                    if (holdLeft <= 0f) { Release(); Flee(); }
                    break;
                case State.Flee:
                    stateTimer -= dt;
                    Crawl(goal, P.tickCrawlSpeed * 1.3f, dt);
                    if (stateTimer <= 0f) { state = State.Wander; PickWander(); }
                    break;
            }
        }

        // ================= hunting =================

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        bool Eligible(PlayerHealth h, GameBalanceProfile P)
        {
            if (h == null || !h.IsSpawned || h.IsDown || h.Frozen.Value) return false;
            if (Flat(h.transform.position - Elevator.PadCenter).magnitude < 7f) return false;
            if (cooldowns.TryGetValue(Roster.IdOf(h), out var t) && Time.time < t) return false;
            return true;
        }

        int AliveCount()
        {
            int n = 0; var nm = NetworkManager.Singleton; if (nm == null) return 0;
            foreach (var c in Roster.All())
                if (c.PlayerObject != null) { var h = c.PlayerObject.GetComponent<PlayerHealth>(); if (h != null && !h.IsDown) n++; }
            return n;
        }

        void Scan(float dt, GameBalanceProfile P)
        {
            scanTimer -= dt; if (scanTimer > 0f) return;
            scanTimer = 0.6f;
            if (P.tickNeedsTeam && AliveCount() < 2) return;
            var nm = NetworkManager.Singleton; if (nm == null) return;
            PlayerHealth best = null; float bestScore = 0f;
            foreach (var c in Roster.All())
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (!Eligible(h, P)) continue;
                float d = Flat(h.transform.position - transform.position).magnitude;
                if (d > P.tickDetectRange) continue;
                float score = (P.tickDetectRange - d) * (PartItem.HeldPartOf(c.ClientId) != null ? P.tickCarrierBias : 1f);
                if (score > bestScore) { bestScore = score; best = h; }
            }
            if (best != null) { victim = best; state = State.Hunt; }
        }

        void Attach(GameBalanceProfile P)
        {
            state = State.Attached; holdLeft = P.tickHoldSeconds; hazardTimer = 0f; pullTimer = 0f; haveHazard = false; attackTimer = 0.8f;
            IgnoreVictimBody(true);
            AttachRpc(transform.position);
        }

        /// <summary>The tick sits on the victim's back inside their capsule's reach: without this the character controller keeps shoving the victim away from the tick's collider (that was the "too fast" drift).</summary>
        void IgnoreVictimBody(bool ignore)
        {
            if (victim == null) return;
            var cc = victim.GetComponent<CharacterController>();
            if (cc == null) return;
            foreach (var col in GetComponentsInChildren<Collider>(true)) if (col != null) Physics.IgnoreCollision(col, cc, ignore);
        }

        void Release()
        {
            IgnoreVictimBody(false);
            if (victim != null) cooldowns[Roster.IdOf(victim)] = Time.time + Balance.P.tickRegrabSeconds;
            victim = null; haveHazard = false;
        }

        void Flee()
        {
            state = State.Flee; stateTimer = 6f;
            var r = Random.insideUnitCircle.normalized * 12f;
            goal = transform.position + new Vector3(r.x, 0f, r.y);
        }

        // ================= steering the victim =================

        void DrivePull(float dt, GameBalanceProfile P)
        {
            attackTimer -= dt;
            var mate = NearestMate(P);
            if (mate != null)
            {
                // A teammate is around: the victim is walked up to them (around obstacles when a NavMesh exists) and swings at them.
                Vector3 mp = mate.transform.position, vp = victim.transform.position;
                if (Flat(mp - vp).magnitude <= P.tickAttackRange && Mathf.Abs(mp.y - vp.y) < 1.6f && attackTimer <= 0f) Strike(mate, P);
                pullTimer -= dt;
                if (pullTimer > 0f) return;
                pullTimer = 0.2f;
                var cave = RockBottom.World.CaveGenerator.Instance;
                Vector3 step = cave != null ? cave.NextWaypoint(vp, mp) : mp;
                InputRelay.ServerPull(Roster.IdOf(victim), step, P.tickChasePullSpeed);
                return;
            }
            hazardTimer -= dt;
            if (hazardTimer <= 0f) { hazardTimer = 1f; FindHazard(); }
            pullTimer -= dt;
            if (pullTimer > 0f) return;
            pullTimer = 0.2f;
            Vector3 target;
            if (haveHazard) target = hazard;
            else
            {
                wanderDir = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.7f) * 60f, 0f) * Flat(victim.transform.forward).normalized;
                target = victim.transform.position + wanderDir * 6f;
            }
            InputRelay.ServerPull(Roster.IdOf(victim), target, P.tickPullSpeed);
        }

        /// <summary>Closest living teammate of the victim (not frozen, not on the elevator pad) within the seek range.</summary>
        PlayerHealth NearestMate(GameBalanceProfile P)
        {
            PlayerHealth best = null; float bd = P.tickSeekRange;
            foreach (var c in Roster.All())
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (h == null || h == victim || !h.IsSpawned || h.IsDown || h.Frozen.Value) continue;
                if (Flat(h.transform.position - Elevator.PadCenter).magnitude < 7f) continue;
                float d = Flat(h.transform.position - victim.transform.position).magnitude;
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }

        void Strike(PlayerHealth mate, GameBalanceProfile P)
        {
            attackTimer = P.tickAttackCooldown;
            mate.ServerDamage(P.tickAttackDamage);
            NoiseEvents.Emit(mate.transform.position, P.tickAttackNoise, Roster.IdOf(victim));
            StrikeRpc(mate.transform.position + Vector3.up);
            var swing = victim.GetComponent<PlayerPickaxe>();
            if (swing != null && !Roster.IsDummy(Roster.IdOf(victim))) swing.ForceSwingRpc();   // the victim's own screen shows the swing
        }

        /// <summary>Nearest of: deep water, a drop-off, a monster.</summary>
        void FindHazard()
        {
            haveHazard = false;
            Vector3 me = victim.transform.position;
            float best = float.MaxValue;

            foreach (var z in WaterZone.All)
            {
                if (z == null) continue;
                var probe = new Vector3(z.center.x, z.center.y - 2f, z.center.z);
                if (WaterZone.DepthAt(probe) <= WaterZone.DeepDepth) continue;
                float d = Flat(z.center - me).magnitude;
                if (d < 40f && d < best) { best = d; hazard = new Vector3(z.center.x, me.y, z.center.z); haveHazard = true; }
            }

            for (int i = 0; i < 16; i++)
            {
                var dir = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                for (float r = 2f; r <= 9f; r += 1.5f)
                {
                    var pt = me + dir * r;
                    bool ground = Physics.Raycast(pt + Vector3.up * 1f, Vector3.down, out var h, 14f, ~0, QueryTriggerInteraction.Ignore);
                    if (!ground || h.point.y < me.y - 4f)
                    {
                        if (r < best) { best = r; hazard = me + dir * (r + 3f); hazard.y = me.y; haveHazard = true; }
                        break;
                    }
                }
            }

            foreach (var m in Object.FindObjectsByType<SpiderAI>(FindObjectsSortMode.None)) Consider(m.transform.position, me, ref best);
            foreach (var m in Object.FindObjectsByType<BellboyAI>(FindObjectsSortMode.None)) Consider(m.transform.position, me, ref best);
        }

        void Consider(Vector3 p, Vector3 me, ref float best)
        {
            float d = Flat(p - me).magnitude;
            if (d < 30f && d < best) { best = d; hazard = new Vector3(p.x, me.y, p.z); haveHazard = true; }
        }

        // ================= movement =================

        void PickWander()
        {
            var r = Random.insideUnitCircle.normalized;
            wanderDir = new Vector3(r.x, 0f, r.y);
            stateTimer = Random.Range(2.5f, 5f);
        }

        /// <summary>Nearest floor under a point, ignoring the tick's own collider (it used to find its own back and climb into the sky).</summary>
        bool GroundY(Vector3 from, float dist, out float y)
        {
            y = 0f; float best = float.MaxValue; bool found = false;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform) || h.collider.GetComponentInParent<NetworkObject>() != null) continue;
                if (h.distance < best) { best = h.distance; y = h.point.y; found = true; }
            }
            return found;
        }

        void Crawl(Vector3 target, float speed, float dt)
        {
            Vector3 to = Flat(target - transform.position);
            float dist = to.magnitude; if (dist < 0.05f) return;
            Vector3 dir = to / dist;
            float step = Mathf.Min(speed * dt, dist);
            if (Physics.Raycast(transform.position + Vector3.up * 0.25f, dir, out var hit, step + 0.5f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<NetworkObject>() == null)
            {
                if (state == State.Wander || state == State.Flee) PickWander();
                else dir = Vector3.ProjectOnPlane(dir, hit.normal).normalized;
                step *= 0.3f;
            }
            Vector3 next = transform.position + dir * step;
            if (GroundY(next + Vector3.up * 0.9f, 2.1f, out float gy)) { next.y = gy; transform.position = next; }
            else if (state == State.Wander || state == State.Flee) PickWander();
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * dt);
        }

        // ================= damage =================

        public void ServerMeleeHit(in MeleeHit hit) => Hit(hit.Damage);
        public void ServerRockHit(Vector3 fromPosition) => Hit(1);

        void Hit(int dmg)
        {
            if (!IsServer || dead) return;
            health -= dmg;
            HitRpc();
            if (health <= 0)
            {
                dead = true;
                Release();
                NoiseEvents.Emit(transform.position, 8f);
                DeathRpc(transform.position);
                Invoke(nameof(Despawn), 0.1f);
            }
            else if (state == State.Attached) { Release(); Flee(); }   // a hit knocks it off
        }

        void Despawn() { if (IsSpawned) NetworkObject.Despawn(true); }

        [Rpc(SendTo.Everyone)]
        void AttachRpc(Vector3 at) { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), at, 0.5f, 2.0f, 3f, 25f); }

        [Rpc(SendTo.Everyone)]
        void StrikeRpc(Vector3 at) { Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 0.8f, 1.1f, 3f, 30f); }

        [Rpc(SendTo.Everyone)]
        void HitRpc() { Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, 0.7f, 1.7f, 3f, 30f); }

        [Rpc(SendTo.Everyone)]
        void DeathRpc(Vector3 at)
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 0.9f, 1.3f, 4f, 35f);
            var go = new GameObject("TickSplat");
            go.transform.position = at + Vector3.up * 0.3f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = new Color(0.45f, 0.9f, 0.5f, 0.9f); main.startSize = 0.1f; main.startSpeed = 3f; main.startLifetime = 0.7f; main.gravityModifier = 1f; main.duration = 0.3f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 25) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.2f;
            go.GetComponent<ParticleSystemRenderer>().material = RockBottom.Core.ParticleFx.Soft();
            ps.Play();
            Object.Destroy(go, 2f);
        }
    }
}
