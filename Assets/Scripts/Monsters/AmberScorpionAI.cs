using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Amber Scorpion (Monsters.md #2). Host-only AI. Wanders, notices a player in view, closes to spitting range and spits a resin blob.
    /// The blob is dodgeable (it lands where the target was heading). A hit freezes the player in an amber shell (AmberStatue) for ~45 s;
    /// the scorpion then backs off for a while. It does no damage itself; frozen players are food for other monsters.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class AmberScorpionAI : NetworkBehaviour, IMeleeTarget
    {
        enum State { Wander, Approach, Spit, Flee }

        const string Id = "scorpion";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Amber Scorpion",
                () => Object.FindObjectsByType<AmberScorpionAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/AmberScorpionNet", p));
        }

        public bool CanBeHit => IsSpawned && !dead;
        public float HitFeedbackPower => 0.5f;

        State state = State.Wander;
        Vector3 goal;
        float stateTimer, scanTimer, cooldown, spitHold;
        int health;
        bool dead;
        PlayerHealth target;
        Vector3 lastTargetPos, targetVel;

        // pending blob (host): lands at 'aim' at time 'lands'
        PlayerHealth blobTarget; Vector3 blobAim; float blobLands;

        Transform model;
        float legPhase;
        Vector3 lastPos;

        void Awake()
        {
            model = transform.Find("Model");
            var rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            lastPos = transform.position;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            health = Balance.P.scorpionHealth;
            PickGoal();
        }

        void Update()
        {
            // all peers: bob the body while it moves
            float sp = (transform.position - lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            lastPos = transform.position;
            legPhase += sp * Time.deltaTime * 6f;
            if (model != null) model.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(legPhase)) * 0.04f * Mathf.Clamp01(sp), 0f);

            if (!IsServer || dead) return;
            float dt = Time.deltaTime;
            var P = Balance.P;
            cooldown -= dt;

            if (blobTarget != null && Time.time >= blobLands) LandBlob(P);

            if (target != null && target.IsSpawned)
            {
                var v = (target.transform.position - lastTargetPos) / Mathf.Max(dt, 0.0001f);
                targetVel = Vector3.Lerp(targetVel, v, 0.2f);
                lastTargetPos = target.transform.position;
            }

            switch (state)
            {
                case State.Wander:
                    stateTimer -= dt;
                    Move(goal, P.scorpionWalkSpeed * 0.6f, dt);
                    if (stateTimer <= 0f || Flat(goal - transform.position).magnitude < 0.8f) PickGoal();
                    Scan(dt, P);
                    break;
                case State.Approach:
                    if (!Valid(target)) { state = State.Wander; PickGoal(); break; }
                    float d = Flat(target.transform.position - transform.position).magnitude;
                    if (d > P.scorpionSpitRange) Move(target.transform.position, P.scorpionWalkSpeed, dt);
                    else FaceTo(target.transform.position, dt);
                    if (d > P.scorpionDetectRange * 1.3f) { state = State.Wander; PickGoal(); }
                    else if (d <= P.scorpionSpitRange && cooldown <= 0f && PlayerSight.Sees(transform.position + Vector3.up * 0.4f, (target.transform.position - transform.position), target.transform.position + Vector3.up * 1f, P.scorpionSpitRange + 2f, 180f, null, transform))
                    { state = State.Spit; spitHold = 0.5f; }
                    break;
                case State.Spit:
                    if (!Valid(target)) { state = State.Wander; PickGoal(); break; }
                    FaceTo(target.transform.position, dt);
                    spitHold -= dt;
                    if (spitHold <= 0f) { Spit(P); cooldown = P.scorpionSpitCooldown; state = State.Approach; }
                    break;
                case State.Flee:
                    stateTimer -= dt;
                    Move(goal, P.scorpionWalkSpeed * 1.2f, dt);
                    if (stateTimer <= 0f) { state = State.Wander; PickGoal(); }
                    break;
            }
        }

        bool Valid(PlayerHealth h) => h != null && h.IsSpawned && !h.IsDown && !h.Frozen.Value;

        void Scan(float dt, GameBalanceProfile P)
        {
            scanTimer -= dt; if (scanTimer > 0f) return;
            scanTimer = 0.5f;
            var nm = NetworkManager.Singleton; if (nm == null) return;
            PlayerHealth best = null; float bd = P.scorpionDetectRange;
            foreach (var c in Roster.All())
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (!Valid(h) || Flat(h.transform.position - Elevator.PadCenter).magnitude < 7f) continue;
                float dd = Flat(h.transform.position - transform.position).magnitude;
                if (dd < bd && PlayerSight.Sees(transform.position + Vector3.up * 0.4f, h.transform.position - transform.position, h.transform.position + Vector3.up, bd + 2f, 180f, null, transform))
                { best = h; bd = dd; }
            }
            if (best != null) { target = best; lastTargetPos = best.transform.position; targetVel = Vector3.zero; state = State.Approach; }
        }

        void Spit(GameBalanceProfile P)
        {
            Vector3 from = transform.position + transform.forward * 0.5f + Vector3.up * 0.5f;
            float dist = Flat(target.transform.position - from).magnitude;
            float flight = Mathf.Max(0.15f, dist / P.scorpionBlobSpeed);
            var v = new Vector3(targetVel.x, 0f, targetVel.z);
            blobAim = target.transform.position + v * flight;
            blobTarget = target; blobLands = Time.time + flight;
            SpitRpc(from, blobAim + Vector3.up * 1f, flight);
        }

        void LandBlob(GameBalanceProfile P)
        {
            var t = blobTarget; blobTarget = null;
            if (!Valid(t)) return;
            if (Flat(t.transform.position - blobAim).magnitude > P.scorpionHitRadius) { SplatRpc(blobAim, false); return; }
            if (t.Invulnerable.Value || t.GodMode) { SplatRpc(blobAim, false); return; }
            SplatRpc(t.transform.position + Vector3.up, true);
            AmberStatue.Create(t);
            // back off
            Vector3 away = Flat(transform.position - t.transform.position).normalized;
            goal = transform.position + away * 14f; state = State.Flee; stateTimer = P.scorpionFleeSeconds; target = null;
        }

        // ---- movement ----
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void PickGoal()
        {
            var r = Random.insideUnitCircle * 10f;
            goal = transform.position + new Vector3(r.x, 0f, r.y);
            stateTimer = Random.Range(4f, 9f);
        }

        void FaceTo(Vector3 p, float dt)
        {
            var d = Flat(p - transform.position);
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 6f * dt);
        }

        void Move(Vector3 target, float speed, float dt)
        {
            Vector3 to = Flat(target - transform.position);
            float dist = to.magnitude; if (dist < 0.05f) return;
            Vector3 dir = to / dist;
            float step = Mathf.Min(speed * dt, dist);
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, dir, out var hit, step + 0.6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<NetworkObject>() == null)
            {
                if (state == State.Wander || state == State.Flee) PickGoal();
                else dir = Vector3.ProjectOnPlane(dir, hit.normal).normalized;
                step *= 0.3f;
            }
            // do not walk off a ledge
            Vector3 next = transform.position + dir * step;
            if (Physics.Raycast(next + Vector3.up * 0.6f, Vector3.down, out var fl, 1.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                next.y = fl.point.y; transform.position = next;
            }
            else if (state == State.Wander || state == State.Flee) PickGoal();
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * dt);
        }

        // ---- damage ----
        public void ServerMeleeHit(in MeleeHit hit)
        {
            if (!IsServer || dead) return;
            Vector3 fromPosition = hit.From;
            health -= hit.Damage;
            HitRpc();
            if (health <= 0)
            {
                dead = true;
                NoiseEvents.Emit(transform.position, 10f);
                DeathRpc(transform.position + Vector3.up * 0.3f);
                Invoke(nameof(Despawn), 0.1f);
            }
            else { goal = transform.position + Flat(transform.position - fromPosition).normalized * 8f; state = State.Flee; stateTimer = 4f; }
        }

        void Despawn() { if (IsSpawned) NetworkObject.Despawn(true); }

        // ---- effects ----
        [Rpc(SendTo.Everyone)]
        void HitRpc() { Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, 0.8f, 1.1f, 4f, 35f); }

        [Rpc(SendTo.Everyone)]
        void DeathRpc(Vector3 at) { Burst(at, new Color(0.8f, 0.4f, 0.1f), 30); Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 1f, 0.8f, 4f, 40f); }

        [Rpc(SendTo.Everyone)]
        void SpitRpc(Vector3 from, Vector3 to, float flight)
        {
            Sfx.PlayAt(Sfx.Load("Combat/rock_land"), from, 0.5f, 1.8f, 3f, 30f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from; go.transform.localScale = Vector3.one * 0.28f;
            var r = go.GetComponent<Renderer>(); r.material = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.5f, 0.05f) };
            go.AddComponent<BlobFly>().Init(from, to, flight);
        }

        [Rpc(SendTo.Everyone)]
        void SplatRpc(Vector3 at, bool hit)
        {
            Sfx.PlayAt(Sfx.Load("Combat/rock_land"), at, hit ? 0.8f : 0.4f, hit ? 0.9f : 1.5f, 3f, 30f);
            Burst(at, new Color(1f, 0.5f, 0.05f, 0.9f), hit ? 35 : 15);
        }

        static void Burst(Vector3 at, Color c, int count)
        {
            var go = new GameObject("ResinBurst");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = c; main.startSize = 0.12f; main.startSpeed = 3f; main.startLifetime = 0.8f; main.gravityModifier = 1f; main.duration = 0.3f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.2f;
            go.GetComponent<ParticleSystemRenderer>().material = RockBottom.Core.ParticleFx.Soft();
            ps.Play();
            Object.Destroy(go, 2f);
        }

        /// <summary>Purely visual blob flying along a short arc.</summary>
        class BlobFly : MonoBehaviour
        {
            Vector3 a, b; float t, dur;
            public void Init(Vector3 from, Vector3 to, float flight) { a = from; b = to; dur = flight; }
            void Update()
            {
                t += Time.deltaTime / Mathf.Max(0.05f, dur);
                var p = Vector3.Lerp(a, b, t); p.y += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.4f;
                transform.position = p;
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
