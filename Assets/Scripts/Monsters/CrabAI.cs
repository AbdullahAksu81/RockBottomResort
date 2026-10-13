using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Welcome Crab (GDD 6, floor 3). Host-only AI. It lives only in knee-deep water and never leaves it: a step that would take it onto
    /// dry ground or into deep water is refused. It ignores noise but runs from light (Glow Stick). It scuttles after anyone wading
    /// nearby and pinches their feet. It is slower than a walking player, so walking away is enough; stepping out of the water ends the chase.
    /// A pickaxe hit stuns it; enough hits kill it and it comes back after a while (like the spider).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CrabAI : NetworkBehaviour
    {
        enum State { Lurk, Chase, Stunned }

        float speed => Balance.P.crabSpeed;
        float detectRange => Balance.P.crabDetectRange;
        float attackRange => Balance.P.crabAttackRange;
        float attackInterval => Balance.P.crabAttackInterval;
        int pinchDamage => Balance.P.crabPinchDamage;
        int maxHealth => Balance.P.crabHealth;

        CharacterController cc;
        State state = State.Lurk;
        int health;
        float stateTimer, attackTimer, idleTimer, verticalVel, knockTimer;
        Vector3 goal, knock;
        System.Random rng;

        void Awake() { cc = GetComponent<CharacterController>(); }

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
            {
                cc.enabled = false; // clients only display the synced transform
                enabled = false;
                return;
            }
            rng = new System.Random(GetInstanceID());
            health = maxHealth;
            goal = transform.position;
            idleTimer = 1f + (float)rng.NextDouble() * 2f;
        }

        /// <summary>Host only: pickaxe hit.</summary>
        public void ServerStun(float seconds, Vector3 knockDirection, int damage = 1)
        {
            if (!IsServer || !IsSpawned) return;
            health -= damage;
            if (health <= 0)
            {
                if (SampleSpawner.Instance != null) SampleSpawner.Instance.ScheduleCrabRespawn(Balance.P.crabRespawnSeconds);
                NetworkObject.Despawn(true);
                return;
            }
            state = State.Stunned;
            stateTimer = seconds;
            knock = new Vector3(knockDirection.x, 0f, knockDirection.z).normalized * 4f;
            knockTimer = 0.25f;
        }

        void Update()
        {
            if (!IsServer) return;
            float dt = Time.deltaTime;
            attackTimer -= dt;

            if (DayClock.Instance != null && DayClock.Instance.DayOver.Value) { Settle(dt); return; }

            if (state == State.Stunned)
            {
                stateTimer -= dt;
                if (knockTimer > 0f) { Step(knock.normalized, knock.magnitude, dt); knockTimer -= dt; }
                else Settle(dt);
                if (stateTimer <= 0f) state = State.Lurk;
                return;
            }

            // Light drives it off: scuttle away from the Glow Stick (inside the water only).
            var glow = Throwable.LitBy(transform.position, 0.5f);
            if (glow != null)
            {
                Vector3 away = Flat(transform.position - glow.transform.position);
                away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
                Step(away, speed * 1.4f, dt);
                state = State.Lurk;
                idleTimer = 1.5f;
                return;
            }

            PlayerHealth target = FindTarget(out float dist);
            if (target != null)
            {
                state = State.Chase;
                stateTimer = 2f;
            }
            else if (state == State.Chase)
            {
                stateTimer -= dt;           // lost them (out of the water or out of range)
                if (stateTimer <= 0f) { state = State.Lurk; idleTimer = 1f; }
            }

            if (state == State.Chase && target != null)
            {
                Vector3 toTarget = Flat(target.transform.position - transform.position);
                if (toTarget.magnitude > attackRange * 0.8f) Step(toTarget.normalized, speed, dt); else Settle(dt);
                if (dist <= attackRange && attackTimer <= 0f)
                {
                    attackTimer = attackInterval;
                    target.ServerDamage(pinchDamage);
                }
                return;
            }

            // Lurk: sit for a while, then shuffle a few metres inside the water.
            if (idleTimer > 0f) { idleTimer -= dt; Settle(dt); return; }
            if (Flat(goal - transform.position).magnitude < 0.6f)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f, len = 2f + (float)rng.NextDouble() * 3f;
                goal = transform.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * len;
                idleTimer = 1.5f + (float)rng.NextDouble() * 3f;
            }
            else if (!Step(Flat(goal - transform.position).normalized, speed * 0.5f, dt)) goal = transform.position;
        }

        /// <summary>The nearest living player who stands in the water within reach.</summary>
        PlayerHealth FindTarget(out float distance)
        {
            PlayerHealth best = null;
            distance = float.MaxValue;
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var h = client.PlayerObject.GetComponent<PlayerHealth>();
                if (h == null || h.IsDown) continue;
                if (Mathf.Abs(h.transform.position.y - transform.position.y) > 1.6f) continue;
                if (WaterZone.DepthAt(h.transform.position) <= WaterZone.WadeDepth) continue; // on dry ground: out of its reach
                float d = Flat(h.transform.position - transform.position).magnitude;
                if (d < detectRange && d < distance) { distance = d; best = h; }
            }
            return best;
        }

        /// <summary>Move one step in the water; refuses steps onto dry ground or into deep water. Returns false if blocked.</summary>
        bool Step(Vector3 dir, float spd, float dt)
        {
            dir = Flat(dir);
            if (dir.sqrMagnitude < 1e-4f || spd <= 0f) { Settle(dt); return true; }
            dir.Normalize();
            Vector3 move = dir * spd * dt;
            bool ok = InWater(transform.position + dir * Mathf.Max(0.5f, spd * dt * 2f));
            if (!ok)
            {
                // try sliding along one axis
                Vector3 ax = new Vector3(dir.x, 0f, 0f), az = new Vector3(0f, 0f, dir.z);
                if (Mathf.Abs(ax.x) > 0.2f && InWater(transform.position + ax.normalized * 0.5f)) { dir = ax.normalized; move = dir * spd * dt; ok = true; }
                else if (Mathf.Abs(az.z) > 0.2f && InWater(transform.position + az.normalized * 0.5f)) { dir = az.normalized; move = dir * spd * dt; ok = true; }
            }
            verticalVel = cc.isGrounded ? -1f : verticalVel - 20f * dt;
            cc.Move((ok ? move : Vector3.zero) + Vector3.up * verticalVel * dt);
            if (ok) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * dt);
            return ok;
        }

        void Settle(float dt)
        {
            verticalVel = cc.isGrounded ? -1f : verticalVel - 20f * dt;
            cc.Move(Vector3.up * verticalVel * dt);
        }

        /// <summary>Knee-deep water at (or just below) this spot, whatever the exact height of the floor there.</summary>
        static bool InWater(Vector3 p)
        {
            // The probe point may sit on a slope; test at a few heights around the crab's own level.
            for (float dy = 0.6f; dy >= -0.6f; dy -= 0.3f)
                if (WaterZone.IsWadeAt(new Vector3(p.x, p.y + dy, p.z))) return true;
            return false;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
