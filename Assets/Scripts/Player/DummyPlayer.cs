using RockBottom.Core;
using RockBottom.Monsters;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// A stand-in player for the monster test scene. Lives on the host (server-owned), registers in <see cref="Roster"/> so monsters treat it as a player,
    /// and walks around by simple brain modes. It also obeys the same outside controls as a real player:
    /// Pull (Disco Eye, Neural Tick), steering frames (Ruh Değiştirici), Frozen and GravityMult (Amber Scorpion, Anti-Gravity Foam).
    /// Needs a CharacterController and a PlayerHealth on the same object.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class DummyPlayer : NetworkBehaviour
    {
        public enum Mode { Stand, FollowHost, Wander, WatchMonster }

        static ulong nextId = 1000;
        public ulong Id { get; private set; }
        public Mode mode = Mode.Stand;

        CharacterController cc;
        PlayerHealth health;
        float vy, yaw, stepTimer, brainTimer, watchTimer;
        Vector3 wanderGoal, watchPoint;
        bool haveWatch;

        // outside control
        float pullUntil, pullSpeed = 1f; Vector3 pullTarget;
        bool steered; PlayerControls.Frame steerFrame; float steerStamp;

        TextMesh label;
        public const float WalkSpeed = 4f;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            health = GetComponent<PlayerHealth>();
            var an = GetComponentInChildren<Animator>(true);
            if (an != null && an.GetComponent<HazmatAnimDriver>() == null) an.gameObject.AddComponent<HazmatAnimDriver>();   // dummies animate like players
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) { cc.enabled = false; MakeLabel(); return; }
            Id = nextId++;
            Roster.Dummies.Add(this);
            yaw = transform.eulerAngles.y;
            wanderGoal = transform.position;
            MakeLabel();
        }

        public override void OnNetworkDespawn() { Roster.Dummies.Remove(this); }

        void MakeLabel()
        {
            var go = new GameObject("Label");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 2.2f;
            label = go.AddComponent<TextMesh>();
            label.text = "DUMMY"; label.characterSize = 0.03f; label.fontSize = 48; label.anchor = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.85f, 0.2f);
        }

        void LateUpdate()
        {
            if (label == null) return;
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null) label.transform.rotation = cam.transform.rotation;
            if (IsServer) label.text = "DUMMY " + (Id - 999) + (health != null && health.IsDown ? " (down)" : "");
        }

        // ================= outside control (host) =================

        public void SetPull(Vector3 target, float speed = 1f) { pullTarget = target; pullSpeed = speed; pullUntil = Time.time + 0.5f; }
        public void SetSteered(bool on) { steered = on; if (!on) steerFrame = default; }
        public void PushFrame(in PlayerControls.Frame f) { steerFrame = f; steerStamp = Time.time; }

        public void ServerTeleport(Vector3 pos)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true; vy = 0f;
        }

        /// <summary>Make a noise as this dummy (the test panel's "shout" button).</summary>
        public void ServerShout(float radius) => NoiseEvents.Emit(transform.position, radius, Id);

        // ================= simulation (host) =================

        void Update()
        {
            if (!IsServer || !IsSpawned) return;
            float dt = Time.deltaTime;

            Vector2 move = Vector2.zero; float turn = 0f; bool jump = false;
            bool down = health != null && health.IsDown;
            bool frozen = health != null && health.Frozen.Value;

            if (!down && !frozen)
            {
                if (steered && Time.time - steerStamp < 0.5f) { move = steerFrame.move; turn = steerFrame.look.x * 0.12f; jump = steerFrame.jumpPressed; steerFrame.jumpPressed = false; steerFrame.look = Vector2.zero; }
                else if (steered) { /* partner stopped sending: stand still */ }
                else if (Time.time < pullUntil) move = MoveToward(pullTarget, 1.2f) * Mathf.Clamp01(pullSpeed);
                else move = Brain(dt);
            }

            // dummy-controlled route (it steers a real player's body in a swap): send its own brain input as its "keyboard"
            if (!down) StreamOwnInput(move, dt);

            yaw += turn;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // gravity (Anti-Gravity Foam flips it, Float-style multipliers apply)
            float gm = health != null ? health.GravityMult.Value : 1f;
            if (cc.isGrounded && vy < 0f && gm > 0f) vy = -2f;
            if (jump && cc.isGrounded && gm > 0f) vy = 7f;
            vy += -20f * RunModifiers.Gravity * gm * dt;
            Vector3 dir = transform.right * move.x + transform.forward * move.y;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            cc.Move((dir * WalkSpeed + Vector3.up * vy) * dt);
            if (gm < 0f && vy > 0f && (cc.collisionFlags & CollisionFlags.Above) != 0) vy = 0.5f;

            if (dir.sqrMagnitude > 0.05f)
            {
                stepTimer += dt;
                if (stepTimer >= 0.55f) { stepTimer = 0f; NoiseEvents.Emit(transform.position, 6f, Id); }
            }
            else stepTimer = 0f;
        }

        float streamTimer;
        void StreamOwnInput(Vector2 move, float dt)
        {
            streamTimer -= dt; if (streamTimer > 0f) return;
            streamTimer = 1f / InputRelay.SendRate;
            if (!InputRelay.ServerIsController(Id)) return;
            var f = default(PlayerControls.Frame); f.move = move;
            InputRelay.ServerInjectFrame(Id, f);
        }

        Vector2 MoveToward(Vector3 p, float stopDistance)
        {
            var d = p - transform.position; d.y = 0f;
            if (d.magnitude < stopDistance) return Vector2.zero;
            d.Normalize();
            yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 360f * Time.deltaTime);
            return new Vector2(0f, 1f);
        }

        Vector2 Brain(float dt)
        {
            switch (mode)
            {
                case Mode.FollowHost:
                {
                    var nm = NetworkManager.Singleton;
                    var po = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
                    if (po != null) return MoveToward(po.transform.position, 2.5f);
                    return Vector2.zero;
                }
                case Mode.Wander:
                    brainTimer -= dt;
                    if (brainTimer <= 0f || (wanderGoal - transform.position).magnitude < 1f)
                    { brainTimer = Random.Range(3f, 7f); var r = Random.insideUnitCircle * 10f; wanderGoal = transform.position + new Vector3(r.x, 0f, r.y); }
                    return MoveToward(wanderGoal, 0.8f);
                case Mode.WatchMonster:
                    watchTimer -= dt;
                    if (watchTimer <= 0f) { watchTimer = 0.7f; FindWatchPoint(); }
                    if (haveWatch)
                    {
                        var d = watchPoint - transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 240f * dt);
                    }
                    return Vector2.zero;
            }
            return Vector2.zero;
        }

        void FindWatchPoint()
        {
            haveWatch = false; float best = float.MaxValue;
            foreach (var b in Object.FindObjectsByType<NetworkBehaviour>(FindObjectsSortMode.None))
            {
                if (b is IMeleeTarget == false || b == this) continue;
                float d = (b.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; watchPoint = b.transform.position; haveWatch = true; }
            }
        }
    }
}
