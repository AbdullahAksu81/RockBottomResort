using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Cave spider (GDD 6 / 3.15 / 3.20). Host-only AI.
    /// Wander between rooms -> investigate noises -> chase what it sees -> bite. A pickaxe hit stuns it.
    /// Pathing walks the room graph door to door, so no NavMesh is needed.
    /// Readable counterplay: it is slower than a sprinting player, loses interest after a few seconds
    /// out of sight, and is drawn to noise (every pickaxe swing is noise).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class SpiderAI : NetworkBehaviour
    {
        enum State { Wander, Investigate, Chase, Stunned, Sleep }

        float walkSpeed => Balance.P.spiderWalkSpeed;
        float chaseSpeed => Balance.P.spiderChaseSpeed;
        float detectRange => Balance.P.spiderDetectRange;
        float closeSenseRange => Balance.P.spiderCloseSenseRange;
        float loseRange => Balance.P.spiderLoseRange;
        float attackRange => Balance.P.spiderAttackRange;
        float attackInterval => Balance.P.spiderAttackInterval;
        int biteDamage => Balance.P.spiderBiteDamage;
        int maxHealth => Balance.P.spiderHealth;
        float respawnDelay => Balance.P.spiderRespawnSeconds;
        int health;

        CharacterController cc;
        State state = State.Wander;
        Vector3 goal;
        float stateTimer, attackTimer, idleTimer, stuckTimer, sidestepTimer, knockTimer, verticalVel;
        Vector3 lastPos, sidestepDir, knock;
        System.Random rng;
        bool hasHome; Vector3 home;
        static readonly List<SpiderAI> nestSpiders = new List<SpiderAI>();

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            // Blockbench model (Resources/HeldModels/Spider) replaces the sphere/cube placeholder look.
            var model = ModelVisual.AttachBare(transform, "HeldModels/SpiderModel", Vector3.zero);
            if (model != null) visual = model.GetComponent<SpiderVisual>();
        }

        SpiderVisual visual;
        bool dying;
        const float BiteHitDelay = 0.25f; // the bite lands when the jaws close, not when the clip starts
        public bool Dying => dying;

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
            NoiseEvents.Emitted += OnNoise;
            lastPos = transform.position;
            PickWanderGoal();
        }

        public override void OnNetworkDespawn() { NoiseEvents.Emitted -= OnNoise; nestSpiders.Remove(this); }

        /// <summary>Host: this spider belongs to a nest (floor 4): it sleeps at home, wakes with its nest-mates on noise or when someone comes very close, and goes back to sleep afterwards.</summary>
        public void ServerSetNest(Vector3 homePos)
        {
            if (!IsServer) return;
            hasHome = true; home = homePos; state = State.Sleep; goal = homePos;
            if (!nestSpiders.Contains(this)) nestSpiders.Add(this);
        }

        static void WakeNest(Vector3 where, bool chase = false)
        {
            foreach (var s in nestSpiders)
                if (s != null && s.state == State.Sleep) { s.state = chase ? State.Chase : State.Investigate; s.stateTimer = 3f; s.goal = where; }
        }

        void OnNoise(Vector3 position, float radius)
        {
            if (!IsServer || state == State.Chase || state == State.Stunned) return;
            if (state == State.Sleep)
            {
                if ((position - transform.position).magnitude <= radius) WakeNest(position);
                return;
            }
            if ((position - transform.position).magnitude <= radius)
            {
                state = State.Investigate;
                goal = position;
            }
        }

        /// <summary>Host only: pickaxe hit.</summary>
        public void ServerStun(float seconds, Vector3 knockDirection, int damage = 1)
        {
            if (!IsServer || !IsSpawned) return;
            health -= damage;
            if (dying) return;
            HitSoundRpc();
            if (health <= 0)
            {
                if (SampleSpawner.Instance != null) SampleSpawner.Instance.ScheduleSpiderRespawn(respawnDelay);
                dying = true;
                cc.enabled = false;
                foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false; // no more hits, no more blocking
                DieRpc();
                Invoke(nameof(DespawnAfterDeath), visual != null ? visual.DeathLength + 0.4f : 0.2f);
                return;
            }
            state = State.Stunned;
            stateTimer = seconds;
            knock = new Vector3(knockDirection.x, 0f, knockDirection.z).normalized * 6f;
            knockTimer = 0.25f;
        }

        void DespawnAfterDeath() { if (IsSpawned) NetworkObject.Despawn(true); }

        [Rpc(SendTo.Everyone)]
        void DieRpc() { if (visual != null) visual.PlayDeath(); }

        [Rpc(SendTo.Everyone)]
        void HitSoundRpc()
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, CaveAmbience.Profile.pickaxeHitVolume, Random.Range(0.96f, 1.04f), 4f, 40f);
        }

        float chatterCooldown;
        bool wasChasing;

        [Rpc(SendTo.Everyone)]
        void ChatterRpc()
        {
            Sfx.PlayAt(Sfx.Load("Monsters/spider_chatter"), transform.position, CaveAmbience.Profile.spiderChatterVolume, 1f, 5f, 40f, transform);
        }

        [Rpc(SendTo.Everyone)]
        void AttackRpc() { if (visual != null) visual.PlayAttack(); }

        System.Collections.IEnumerator BiteAfter(PlayerHealth target)
        {
            yield return new WaitForSeconds(BiteHitDelay);
            if (dying || !IsSpawned || target == null || state == State.Stunned) yield break;
            if (Flat(target.transform.position - transform.position).magnitude <= attackRange + 0.6f) target.ServerDamage(biteDamage);
        }

        void Update()
        {
            if (!IsServer || dying) return;
            float dt = Time.deltaTime;
            attackTimer -= dt;

            if (DayClock.Instance != null && DayClock.Instance.DayOver.Value) { Settle(dt); return; }

            if (state == State.Stunned)
            {
                stateTimer -= dt;
                if (knockTimer > 0f) { cc.Move(knock * dt); knockTimer -= dt; }
                else Settle(dt);
                if (stateTimer <= 0f) { state = State.Wander; PickWanderGoal(); }
                return;
            }

            if (state == State.Sleep)
            {
                Settle(dt);
                var close = FindNearestAlivePlayer(out float closeDist);
                if (close != null && closeDist < Balance.P.nestWakeClose) WakeNest(close.transform.position, true);
                return;
            }

            // Glow Stick light repels it: back away from the stick until out of the light.
            var glow = Throwable.LitBy(transform.position, 0.5f);
            if (glow != null)
            {
                Vector3 away = Flat(transform.position - glow.transform.position);
                away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
                verticalVel = cc.isGrounded ? -1f : verticalVel - 20f * dt;
                cc.Move((away * chaseSpeed + Vector3.up * verticalVel) * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-away), 10f * dt);
                if (state == State.Chase) { state = State.Wander; PickWanderGoal(); idleTimer = 1.5f; }
                return;
            }

            PlayerHealth nearest = FindNearestAlivePlayer(out float dist);
            var nearSup = nearest != null ? nearest.GetComponent<RockBottom.Player.PlayerSupplement>() : null;
            float detect = detectRange * (nearSup != null ? nearSup.SpiderDetectMult : 1f);
            bool sees = nearest != null && ((dist < detect && HasLineOfSight(nearest)) || dist < closeSenseRange);

            if (state == State.Chase)
            {
                if (sees) stateTimer = 3f; else stateTimer -= dt; // keeps chasing 3 s after losing sight
                if (nearest == null || dist > loseRange || stateTimer <= 0f) { state = State.Wander; PickWanderGoal(); }
            }
            else if (sees)
            {
                state = State.Chase;
                stateTimer = 3f;
            }

            // The skittering "chatter" warns everyone just as it starts to come for someone (not again until the cooldown is over).
            chatterCooldown -= dt;
            if (state == State.Chase && !wasChasing && chatterCooldown <= 0f)
            {
                chatterCooldown = CaveAmbience.Profile.spiderChatterCooldown;
                ChatterRpc();
            }
            wasChasing = state == State.Chase;

            switch (state)
            {
                case State.Chase:
                    if (Throwable.LitBy(nearest.transform.position, 1f) != null) { Settle(dt); break; } // target is standing in the light: hold at the edge
                    Move(nearest.transform.position, chaseSpeed, dt);
                    if (dist <= attackRange && attackTimer <= 0f)
                    {
                        attackTimer = attackInterval;
                        AttackRpc();
                        StartCoroutine(BiteAfter(nearest));
                    }
                    break;

                case State.Investigate:
                    Move(goal, walkSpeed * 1.8f, dt);
                    if (Flat(goal - transform.position).magnitude < 1.5f) { state = State.Wander; PickWanderGoal(); idleTimer = 2f; }
                    break;

                default: // Wander
                    if (idleTimer > 0f) { idleTimer -= dt; Settle(dt); break; }
                    Move(goal, walkSpeed, dt);
                    if (Flat(goal - transform.position).magnitude < 1.5f)
                    {
                        if (hasHome) { state = State.Sleep; break; }
                        idleTimer = 2f + (float)rng.NextDouble() * 3f; PickWanderGoal();
                    }
                    break;
            }
        }

        void Settle(float dt) { Move(transform.position, 0f, dt); }

        void PickWanderGoal()
        {
            if (hasHome) { goal = home; return; }
            var cave = CaveGenerator.Instance;
            if (cave == null || !cave.IsGenerated || cave.RoomTotal < 2) { goal = transform.position; return; }
            int r = 1 + rng.Next(cave.RoomTotal - 1); // never the lobby
            goal = cave.RoomCenterByIndex(r) + new Vector3((float)(rng.NextDouble() * 6 - 3), 0f, (float)(rng.NextDouble() * 6 - 3));
        }

        PlayerHealth FindNearestAlivePlayer(out float distance)
        {
            PlayerHealth best = null;
            distance = float.MaxValue;
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var h = client.PlayerObject.GetComponent<PlayerHealth>();
                if (h == null || h.IsDown) continue;
                float d = Flat(h.transform.position - transform.position).magnitude;
                if (d < distance) { distance = d; best = h; }
            }
            return best;
        }

        bool HasLineOfSight(PlayerHealth p)
        {
            Vector3 from = transform.position + Vector3.up * 0.5f;
            Vector3 to = p.transform.position + Vector3.up * 1.2f;
            if (Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerHealth>() == p;
            return true;
        }

        void Move(Vector3 target, float speed, float dt)
        {
            Vector3 dir = Vector3.zero;
            if (speed > 0f)
            {
                Vector3 way = CaveGenerator.Instance != null ? CaveGenerator.Instance.NextWaypoint(transform.position, target) : target;
                dir = Flat(way - transform.position);
                dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.zero;
                if (sidestepTimer > 0f) { sidestepTimer -= dt; dir = (dir + sidestepDir).normalized; }
                dir = AvoidSafeZone(dir);
            }

            verticalVel = cc.isGrounded ? -1f : verticalVel - 20f * dt;
            cc.Move((dir * speed + Vector3.up * verticalVel) * dt);

            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * dt);

            // Stuck breaker: if it barely moved while trying to, sidestep for a moment.
            stuckTimer += dt;
            if (stuckTimer >= 0.6f)
            {
                float moved = Flat(transform.position - lastPos).magnitude;
                if (speed > 0.1f && dir != Vector3.zero && moved < speed * 0.6f * 0.25f && sidestepTimer <= 0f)
                {
                    sidestepDir = Vector3.Cross(Vector3.up, dir) * (rng.Next(2) == 0 ? 1f : -1f);
                    sidestepTimer = 0.8f;
                }
                lastPos = transform.position;
                stuckTimer = 0f;
            }
        }

        /// <summary>TEST OPTION (TestOptions.SafeLobby, F7): the yellow start pad is a safe zone. Not a design rule.</summary>
        float SafeRadius => Elevator.PadRadius + 0.2f;

        /// <summary>Arc around the pad instead of walking into it.</summary>
        Vector3 AvoidSafeZone(Vector3 dir)
        {
            if (!TestOptions.SafeLobby || dir == Vector3.zero) return dir;
            Vector3 toCenter = Flat(Elevator.PadCenter - transform.position);
            float d = toCenter.magnitude;
            if (d > SafeRadius + 3f || d < 0.01f) return dir;
            Vector3 n = toCenter / d;
            if (Vector3.Dot(dir, n) <= 0.15f) return dir; // not heading at it
            float side = Vector3.Dot(Vector3.Cross(Vector3.up, n), dir) >= 0f ? 1f : -1f;
            Vector3 tangent = Vector3.Cross(Vector3.up, n) * side;
            return (dir * 0.25f + tangent).normalized;
        }

        void LateUpdate()
        {
            if (!IsServer || !IsSpawned || !TestOptions.SafeLobby) return;
            // Hard guarantee: knockback, sidesteps or odd paths can never leave a spider inside the safe zone.
            Vector3 fromCenter = Flat(transform.position - Elevator.PadCenter);
            float d = fromCenter.magnitude;
            if (d < SafeRadius)
            {
                Vector3 outward = d > 0.01f ? fromCenter / d : transform.forward;
                cc.Move(outward * (SafeRadius - d + 0.05f));
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
