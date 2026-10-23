using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Bellboy (GDD 6.1). Host-only AI; every peer plays the animation from a synced mode.
    /// Wanders the cave. A player who strays from the group (or, with the group's light: outside any Glow Stick light)
    /// becomes its target: it walks up, stopping to ring its bell ("ding") so teammates hear the warning.
    /// If the target is still alone after the warning window, the Bellboy grabs and drags them off; a pickaxe hit or
    /// a Glow Stick's light makes it let go. A dragged player who reaches the destination goes down (revive as usual).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class BellboyAI : NetworkBehaviour
    {
        enum State { Wander, Stalk, Drag, Stunned }

        // synced animation mode: 0 idle, 1 walk, 2 run, 3 drag
        readonly NetworkVariable<byte> mode = new NetworkVariable<byte>(0);

        float walkSpeed => Balance.P.bellboyWalkSpeed;
        float stalkSpeed => Balance.P.bellboyStalkSpeed;
        float grabSpeed => Balance.P.bellboyGrabSpeed;
        float dragSpeed => Balance.P.bellboyDragSpeed;
        float detectRange => Balance.P.bellboyDetectRange;
        float loneDistance => Balance.P.bellboyLoneDistance;
        float warnSeconds => Balance.P.bellboyWarnSeconds;
        float dingInterval => Balance.P.bellboyDingInterval;
        float grabRange => Balance.P.bellboyGrabRange;

        const float DingHold = 1.2f;       // stands still while the arm goes up and the bell rings
        const float DingSoundDelay = 0.45f;
        const float LobbySafeRadius = 7f;  // nobody near the elevator is ever a target

        CharacterController cc;
        State state = State.Wander;
        Vector3 goal, lastPos, sidestepDir, knock;
        float stateTimer, idleTimer, stuckTimer, sidestepTimer, knockTimer, verticalVel;
        float warnLeft, dingTimer, dingHoldTimer, cooldown, scanTimer, dragLeft;
        float ambientTimer, chaseBellTimer, chaseLaughTimer, dragLaughTimer, pressureTimer;
        bool chaseStarted;
        PlayerHealth pressureTarget;
        PlayerHealth target;
        System.Random rng;
        readonly List<PlayerHealth> alive = new List<PlayerHealth>();

        // visuals (every peer)
        Animation anim;
        string playing;
        float dingUntil;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            var model = ModelVisual.AttachBare(transform, "Monsters/BellboyModel", Vector3.zero);
            if (model != null)
            {
                anim = model.GetComponent<Animation>();
                if (anim != null)
                {
                    anim.playAutomatically = false;
                    anim.Stop();
                    foreach (var c in new[] { "idle", "yurume", "kos", "surukle" }) { var s = anim[c]; if (s != null) s.wrapMode = WrapMode.Loop; }
                    var d = anim["ding"]; if (d != null) d.wrapMode = WrapMode.Once;
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
            {
                cc.enabled = false; // clients only display the synced transform
                return;
            }
            rng = new System.Random(GetInstanceID());
            lastPos = transform.position;
            cooldown = 4f;
            ambientTimer = RandomRange(Balance.P.bellboyAmbientLaughMin, Balance.P.bellboyAmbientLaughMax);
            PickWanderGoal();
        }

        // ---------------- host: stun (pickaxe) ----------------

        public bool IsDragging => state == State.Drag;

        /// <summary>Host only: pickaxe hit. Lets go of anyone it was dragging.</summary>
        public void ServerStun(float seconds, Vector3 knockDirection, int damage = 1)
        {
            if (!IsServer || !IsSpawned) return;
            ReleaseTarget();
            state = State.Stunned;
            stateTimer = Mathf.Max(seconds, Balance.P.bellboyStunSeconds);
            knock = new Vector3(knockDirection.x, 0f, knockDirection.z).normalized * 5f;
            knockTimer = 0.25f;
            cooldown = Balance.P.bellboyCooldown;
            mode.Value = 0;
        }

        // ---------------- host AI ----------------

        void Update()
        {
            UpdateVisual();
            UpdateSteps();
            if (!IsServer || !IsSpawned) return;
            float dt = Time.deltaTime;
            cooldown -= dt;
            UpdatePressure(dt);

            if (DayClock.Instance != null && DayClock.Instance.DayOver.Value) { ReleaseTarget(); Settle(dt); mode.Value = 0; return; }

            if (state == State.Stunned)
            {
                stateTimer -= dt;
                if (knockTimer > 0f) { cc.Move(knock * dt); knockTimer -= dt; } else Settle(dt);
                if (stateTimer <= 0f) { state = State.Wander; PickWanderGoal(); idleTimer = 1.5f; }
                return;
            }

            // A burning Glow Stick repels it: it lets go and backs off.
            var glow = Throwable.LitBy(transform.position, 0.5f);
            if (glow != null)
            {
                ReleaseTarget();
                Vector3 away = Flat(transform.position - glow.transform.position);
                away = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
                verticalVel = cc.isGrounded ? -1f : verticalVel - 20f * dt;
                cc.Move((away * stalkSpeed + Vector3.up * verticalVel) * dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-away), 10f * dt);
                state = State.Wander; PickWanderGoal(); idleTimer = 1.5f; cooldown = Mathf.Max(cooldown, 6f);
                mode.Value = 1;
                return;
            }

            switch (state)
            {
                case State.Wander: TickWander(dt); break;
                case State.Stalk: TickStalk(dt); break;
                case State.Drag: TickDrag(dt); break;
            }
        }

        void TickWander(float dt)
        {
            scanTimer -= dt;
            if (scanTimer <= 0f && cooldown <= 0f)
            {
                scanTimer = 0.5f;
                var t = FindLoneTarget();
                if (t != null)
                {
                    target = t; state = State.Stalk; warnLeft = warnSeconds; dingTimer = 0f; dingHoldTimer = 0f;
                    chaseStarted = false; pressureTimer = 0f;
                    return;
                }
            }
            ambientTimer -= dt;
            if (ambientTimer <= 0f)
            {
                ambientTimer = RandomRange(Balance.P.bellboyAmbientLaughMin, Balance.P.bellboyAmbientLaughMax);
                LaughRpc((byte)(1 + rng.Next(3)), AmbientVolume, 6f, AmbientRange); // quiet, far-off, short clips (1..3)
            }
            if (idleTimer > 0f) { idleTimer -= dt; Settle(dt); mode.Value = 0; return; }
            bool moved = Move(goal, walkSpeed, dt);
            mode.Value = (byte)(moved ? 1 : 0);
            if (Flat(goal - transform.position).magnitude < 1.5f) { idleTimer = 2f + (float)rng.NextDouble() * 3f; PickWanderGoal(); }
        }

        void TickStalk(float dt)
        {
            if (target == null || target.IsDown || !IsLone(target))
            {
                // they made it back to the group / the light: it loses interest
                target = null; state = State.Wander; PickWanderGoal(); idleTimer = 2f; cooldown = Balance.P.bellboyCooldown * 0.5f;
                mode.Value = 0; return;
            }

            warnLeft -= dt;
            dingTimer -= dt;
            Vector3 toT = Flat(target.transform.position - transform.position);
            float dist = toT.magnitude;
            bool grabbing = warnLeft <= 0f;

            if (dingHoldTimer > 0f)
            {
                dingHoldTimer -= dt;
                Settle(dt); mode.Value = 0;
                if (toT.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toT), 5f * dt);
                return;
            }

            if (!grabbing && dingTimer <= 0f)
            {
                dingTimer = dingInterval;
                dingHoldTimer = DingHold;
                DingRpc(warnLeft < 3f);
                return;
            }

            if (grabbing && dist <= grabRange) { BeginDrag(); return; }

            if (grabbing)
            {
                if (!chaseStarted)
                {
                    chaseStarted = true;
                    chaseBellTimer = 0.6f;
                    chaseLaughTimer = RandomRange(Balance.P.bellboyChaseLaughMin, Balance.P.bellboyChaseLaughMax);
                    LaughRpc(5, 1f, 8f, 60f); // the long one: the warning is over
                }
                chaseBellTimer -= dt;
                if (chaseBellTimer <= 0f) { chaseBellTimer = Balance.P.bellboyChaseBellInterval; ChaseBellRpc(); }
                chaseLaughTimer -= dt;
                if (chaseLaughTimer <= 0f)
                {
                    chaseLaughTimer = RandomRange(Balance.P.bellboyChaseLaughMin, Balance.P.bellboyChaseLaughMax);
                    LaughRpc((byte)(rng.Next(2) == 0 ? 4 : 6), 0.9f, 8f, 55f);
                }
            }
            float speed = grabbing ? grabSpeed : stalkSpeed;
            bool moved = Move(target.transform.position, speed, dt);
            mode.Value = (byte)(moved ? (grabbing ? 2 : 1) : 0);
        }

        void BeginDrag()
        {
            state = State.Drag;
            dragLeft = 40f;
            dragging = true;
            dragLaughTimer = RandomRange(4f, 7f);
            LaughRpc(7, 1f, 8f, 50f); // short witch cackle as it grabs
            var fpd = target.GetComponent<FirstPersonPlayer>();
            if (fpd != null) fpd.SetDraggedRpc(new NetworkObjectReference(NetworkObject), true);
            goal = PickDragDestination();
            mode.Value = 3;
        }

        void TickDrag(float dt)
        {
            if (target == null || target.IsDown) { ReleaseTarget(); EndAction(); return; }
            dragLeft -= dt;
            Move(goal, dragSpeed, dt, true); // walks backwards, facing the player it holds
            mode.Value = 3;
            dragLaughTimer -= dt;
            if (dragLaughTimer <= 0f) { dragLaughTimer = RandomRange(5f, 9f); LaughRpc((byte)(rng.Next(2) == 0 ? 6 : 4), 0.9f, 8f, 55f); }
            if (Flat(goal - transform.position).magnitude < 2f || dragLeft <= 0f)
            {
                // taken: the player goes down where they were dumped; teammates revive them as usual
                var victim = target;
                ReleaseTarget();
                victim.ServerDamage(PlayerHealth.MaxHealth);
                EndAction();
            }
        }

        bool dragging;

        void ReleaseTarget()
        {
            if (dragging && target != null)
            {
                var fp = target.GetComponent<FirstPersonPlayer>();
                if (fp != null) fp.SetDraggedRpc(new NetworkObjectReference(NetworkObject), false);
            }
            dragging = false;
            target = null;
        }

        public override void OnNetworkDespawn() { if (IsServer) { ReleaseTarget(); if (pressureTarget != null) SendPressure(pressureTarget, 0f); } }

        void EndAction()
        {
            state = State.Wander; PickWanderGoal(); idleTimer = 3f;
            cooldown = Balance.P.bellboyCooldown;
            mode.Value = 0;
        }

        // ---------------- target rules ----------------

        void GatherAlive()
        {
            alive.Clear();
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var h = client.PlayerObject.GetComponent<PlayerHealth>();
                if (h != null && !h.IsDown) alive.Add(h);
            }
        }

        /// <summary>Alone = no living teammate within loneDistance and not standing in a Glow Stick's light. (One player: only the light counts.)</summary>
        bool IsLone(PlayerHealth h)
        {
            if (Flat(h.transform.position - Elevator.PadCenter).magnitude < LobbySafeRadius) return false;
            if (Throwable.LitBy(h.transform.position, 1f) != null) return false;
            GatherAlive();
            if (alive.Count < 2) return true;
            foreach (var o in alive)
                if (o != h && Flat(o.transform.position - h.transform.position).magnitude < loneDistance) return false;
            return true;
        }

        PlayerHealth FindLoneTarget()
        {
            GatherAlive();
            var candidates = new List<PlayerHealth>(alive);
            PlayerHealth best = null; float bestD = detectRange;
            foreach (var h in candidates)
            {
                float d = Flat(h.transform.position - transform.position).magnitude;
                if (d > bestD) continue;
                if (!IsLone(h)) continue;
                best = h; bestD = d;
            }
            return best;
        }

        /// <summary>Where the prisoner is tied up: the room farthest from the elevator (never the lobby), at least 10 m from where it grabbed them.</summary>
        Vector3 PickDragDestination()
        {
            var cave = CaveGenerator.Instance;
            Vector3 from = transform.position;
            if (cave == null || !cave.IsGenerated || cave.RoomTotal < 2) return from - transform.forward * 15f;
            Vector3 pad = Elevator.PadCenter;
            Vector3 best = Vector3.zero; float bestScore = -1f;
            for (int minElev = 20; minElev >= 8 && bestScore < 0f; minElev -= 12)
            {
                for (int r = 1; r < cave.RoomTotal; r++)
                {
                    var c = cave.RoomCenterByIndex(r);
                    float dElev = Flat(c - pad).magnitude, dHere = Flat(c - from).magnitude;
                    if (dElev < minElev || dHere < 10f || dHere > 90f) continue;
                    if (dElev > bestScore) { bestScore = dElev; best = c; }
                }
            }
            return bestScore >= 0f ? best : from - transform.forward * 15f;
        }

        // ---------------- movement (same room-graph pathing as the spider) ----------------

        void Settle(float dt) { Move(transform.position, 0f, dt); }

        void PickWanderGoal()
        {
            var cave = CaveGenerator.Instance;
            if (cave == null || !cave.IsGenerated || cave.RoomTotal < 2) { goal = transform.position; return; }
            int r = 1 + rng.Next(cave.RoomTotal - 1); // never the lobby
            goal = cave.RoomCenterByIndex(r) + new Vector3((float)(rng.NextDouble() * 6 - 3), 0f, (float)(rng.NextDouble() * 6 - 3));
        }

        /// <summary>Returns true if it actually moved.</summary>
        bool Move(Vector3 targetPos, float speed, float dt, bool backwards = false)
        {
            Vector3 dir = Vector3.zero;
            if (speed > 0f)
            {
                Vector3 way = CaveGenerator.Instance != null ? CaveGenerator.Instance.NextWaypoint(transform.position, targetPos) : targetPos;
                dir = Flat(way - transform.position);
                dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.zero;
                if (sidestepTimer > 0f) { sidestepTimer -= dt; dir = (dir + sidestepDir).normalized; }
            }

            verticalVel = cc.isGrounded ? -1f : verticalVel - 20f * dt;
            cc.Move((dir * speed + Vector3.up * verticalVel) * dt);
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(backwards ? -dir : dir), (backwards ? 4f : 8f) * dt);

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
            return dir != Vector3.zero && speed > 0.1f;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ---------------- pressure on the hunted player (vignette + heartbeat, local to their screen) ----------------

        void UpdatePressure(float dt)
        {
            PlayerHealth want = (state == State.Stalk || state == State.Drag) ? target : null;
            if (pressureTarget != null && pressureTarget != want) { SendPressure(pressureTarget, 0f); pressureTarget = null; }
            if (want == null) return;
            pressureTarget = want;
            pressureTimer -= dt;
            if (pressureTimer > 0f) return;
            pressureTimer = 0.4f;
            float level = (state == State.Drag || warnLeft <= 0f) ? 1f : Mathf.Lerp(0.25f, 0.6f, 1f - Mathf.Clamp01(warnLeft / warnSeconds));
            SendPressure(want, level);
        }

        void SendPressure(PlayerHealth p, float level)
        {
            if (p == null || !p.IsSpawned) return;
            PressureRpc(level, RpcTarget.Single(p.OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void PressureRpc(float level, RpcParams rpcParams = default) { BellboyPressure.Set(level); }

        float RandomRange(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        // ---------------- every peer: laughs, chase bell, footsteps ----------------

        const float AmbientVolume = 0.45f, AmbientRange = 40f, StepVolume = 0.5f;
        static readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();

        static AudioClip Clip(string name)
        {
            if (!clipCache.TryGetValue(name, out var c) || c == null) { c = Sfx.Load("Monsters/Bellboy/" + name); clipCache[name] = c; }
            return c;
        }

        [Rpc(SendTo.Everyone)]
        void LaughRpc(byte which, float volume, float minDist, float maxDist)
        {
            string n = which == 7 ? "laugh_witch" : "bellboy_laugh_" + which;
            Sfx.PlayAt(Clip(n), transform.position + Vector3.up * 1.4f, volume, Random.Range(0.96f, 1.04f), minDist, maxDist, transform);
        }

        [Rpc(SendTo.Everyone)]
        void ChaseBellRpc()
        {
            Sfx.PlayAt(Clip("bell_ding"), transform.position + Vector3.up * 1.0f, 0.9f, Random.Range(1.05f, 1.12f), 8f, 70f, transform);
        }

        Vector3 stepLast; float stepDist, stepSpeed; bool stepInit;

        void UpdateSteps()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!stepInit) { stepInit = true; stepLast = transform.position; return; }
            Vector3 d = transform.position - stepLast; d.y = 0f;
            stepLast = transform.position;
            if (d.magnitude > 3f) return; // teleported / spawned
            stepSpeed = Mathf.Lerp(stepSpeed, d.magnitude / dt, 12f * dt);
            if (stepSpeed < 0.35f || Time.time < dingUntil) { stepDist = 0f; return; }
            stepDist += d.magnitude;
            float stride = stepSpeed > 2.5f ? 1.5f : 1.0f;
            if (stepDist < stride) return;
            stepDist = 0f;
            Sfx.PlayAt(Clip("bellboy_step_deep_" + Random.Range(1, 4)), transform.position, StepVolume * Random.Range(0.85f, 1f), Random.Range(0.95f, 1.05f), 4f, 38f);
        }

        // ---------------- every peer: bell + animation ----------------

        [Rpc(SendTo.Everyone)]
        void DingRpc(bool urgent)
        {
            if (anim != null && anim["ding"] != null)
            {
                anim.CrossFade("ding", 0.1f);
                dingUntil = Time.time + DingHold;
                playing = null;
            }
            StartCoroutine(DingSound(urgent));
        }

        System.Collections.IEnumerator DingSound(bool urgent)
        {
            yield return new WaitForSeconds(DingSoundDelay);
            string clip = urgent ? "Monsters/Bellboy/bell_double" : "Monsters/Bellboy/bell_ding";
            Sfx.PlayAt(Sfx.Load(clip), transform.position + Vector3.up * 1.0f, 1f, Random.Range(0.97f, 1.03f), 8f, 70f, transform);
        }

        void UpdateVisual()
        {
            if (anim == null || Time.time < dingUntil) return;
            string want;
            switch (mode.Value) { case 3: want = "surukle"; break; case 2: want = "kos"; break; case 1: want = "yurume"; break; default: want = "idle"; break; }
            if (want == playing) return;
            playing = want;
            if (anim[want] != null) anim.CrossFade(want, 0.15f);
        }
    }
}
