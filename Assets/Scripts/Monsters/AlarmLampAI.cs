using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Alarm Lambası (Monsters.md #7). Host-only AI, no damage of its own.
    /// Hovers over the loudest player nearby and blasts a siren at intervals; every blast is a big anonymous noise event
    /// that pulls other monsters to that spot. Fragile: 1-2 pickaxe hits or one thrown rock bring it down.
    /// Goes quiet and drifts off if nobody is loud for a while; a rock landing nearby pulls it to the rock for a few seconds.
    /// All peers spin the rotors, flash the lamp and play the siren from synced state.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class AlarmLampAI : NetworkBehaviour, IPickaxeTarget, IRockTarget
    {
        enum State { Drift, Follow, Distracted, Falling }

        readonly NetworkVariable<bool> sirenOn = new NetworkVariable<bool>(false);

        const string Id = "alarmlamp";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Alarm Lamp",
                () => Object.FindObjectsByType<AlarmLampAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/AlarmLampNet", p + Vector3.up * 1.5f));
        }

        // ---- host state ----
        State state = State.Drift;
        Vector3 goal, velocity;
        ulong targetId = NoiseEvents.NoSource;
        float scanTimer, quietTimer, sirenTimer, sirenLeft, stateTimer, fallSpeed;
        int health;
        bool emitting;
        Rigidbody rb;

        // ---- visuals (all peers) ----
        Transform rotor, tailRotor;
        Light lamp;
        AudioSource sirenSrc;
        float flashPhase;

        public bool CanBePickaxed => IsSpawned && state != State.Falling;
        public float HitFeedbackPower => 0.4f;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true; rb.useGravity = false;
            rotor = FindDeep(transform, "AlarmLamp_Rotor");
            tailRotor = FindDeep(transform, "AlarmLamp_TailRotor");
            var lg = new GameObject("SirenLight");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            lamp = lg.AddComponent<Light>();
            lamp.type = LightType.Point; lamp.range = 7f; lamp.intensity = 0f; lamp.color = Color.red;
            sirenSrc = gameObject.AddComponent<AudioSource>();
            sirenSrc.clip = SirenClip(); sirenSrc.loop = true; sirenSrc.playOnAwake = false;
            sirenSrc.spatialBlend = 1f; sirenSrc.minDistance = 4f; sirenSrc.maxDistance = 55f; sirenSrc.volume = 0.8f;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            health = Balance.P.alarmHealth;
            goal = transform.position;
            sirenTimer = Balance.P.alarmSirenInterval * 0.5f;
            NoiseEvents.Emitted += OnNoise;
        }

        public override void OnNetworkDespawn()
        {
            NoiseEvents.Emitted -= OnNoise;
            if (sirenSrc != null) sirenSrc.Stop();
        }

        // ================= host AI =================

        void OnNoise(Vector3 pos, float radius)
        {
            if (!IsServer || emitting || state == State.Falling) return;
            if (Vector3.Distance(pos, transform.position) > radius) return;
            // Anonymous noise (a rock landing) pulls it. Player noise is handled by the loudness scan.
            if (state == State.Follow) return;      // busy with a loud player
            state = State.Distracted; stateTimer = Balance.P.alarmDistractSeconds; goal = pos;
        }

        void Update()
        {
            AnimateVisuals();
            if (!IsServer) return;
            float dt = Time.deltaTime;

            if (state == State.Falling)
            {
                fallSpeed += 14f * dt;
                transform.position += Vector3.down * fallSpeed * dt;
                transform.Rotate(0f, 200f * dt, 90f * dt);
                if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 0.5f, ~0, QueryTriggerInteraction.Ignore))
                    Crash();
                return;
            }

            ScanForTarget(dt);
            Siren(dt);
            Fly(dt);
        }

        void ScanForTarget(float dt)
        {
            scanTimer -= dt;
            if (scanTimer > 0f) return;
            scanTimer = 0.4f;
            var P = Balance.P;
            if (NoiseTracker.TryLoudest(transform.position, P.alarmDetectRange, P.alarmMinLoudness, out var id, out _))
            {
                targetId = id; quietTimer = 0f;
                if (state != State.Falling) state = State.Follow;
            }
            else
            {
                quietTimer += 0.4f;
                if (state == State.Follow && quietTimer >= P.alarmLoseSeconds) { state = State.Drift; targetId = NoiseEvents.NoSource; goal = transform.position; }
            }
        }

        bool TargetPosition(out Vector3 pos)
        {
            pos = default;
            var nm = NetworkManager.Singleton;
            if (targetId == NoiseEvents.NoSource || nm == null) return false;
            if (nm.ConnectedClients.TryGetValue(targetId, out var c) && c.PlayerObject != null)
            {
                var h = c.PlayerObject.GetComponent<RockBottom.Player.PlayerHealth>();
                if (h != null && h.IsDown) return false;
                pos = c.PlayerObject.transform.position; return true;
            }
            return false;
        }

        void Siren(float dt)
        {
            var P = Balance.P;
            if (sirenLeft > 0f)
            {
                sirenLeft -= dt;
                if (sirenLeft <= 0f) sirenOn.Value = false;
                return;
            }
            if (state != State.Follow) return;
            sirenTimer -= dt;
            if (sirenTimer > 0f) return;
            sirenTimer = P.alarmSirenInterval;
            sirenLeft = P.alarmSirenDuration;
            sirenOn.Value = true;
            emitting = true;
            NoiseEvents.Emit(transform.position, P.alarmSirenNoiseRadius);   // anonymous: pulls monsters, does not make the player louder
            emitting = false;
        }

        void Fly(float dt)
        {
            var P = Balance.P;
            Vector3 want = transform.position;
            switch (state)
            {
                case State.Follow:
                    if (TargetPosition(out var tp)) want = tp + Vector3.up * P.alarmHoverHeight;
                    else { state = State.Drift; }
                    break;
                case State.Distracted:
                    stateTimer -= dt;
                    want = goal + Vector3.up * P.alarmHoverHeight;
                    if (stateTimer <= 0f) state = State.Drift;
                    break;
                case State.Drift:
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        stateTimer = Random.Range(3f, 6f);
                        var r = Random.insideUnitCircle * 6f;
                        goal = transform.position + new Vector3(r.x, 0f, r.y);
                    }
                    want = goal; break;
            }
            // uneven helicopter flight: wobble, slow acceleration
            float t = Time.time;
            want += new Vector3(Mathf.Sin(t * 1.9f), Mathf.Sin(t * 2.7f) * 0.3f, Mathf.Cos(t * 1.3f)) * 0.5f;
            Vector3 to = want - transform.position;
            float speed = state == State.Drift ? P.alarmSpeed * 0.4f : P.alarmSpeed;
            Vector3 desired = to.magnitude > 0.2f ? to.normalized * Mathf.Min(speed, to.magnitude * 2f) : Vector3.zero;
            velocity = Vector3.Lerp(velocity, desired, 1f - Mathf.Exp(-2.5f * dt));
            Vector3 step = velocity * dt;
            // do not fly through walls: slide along them
            float len = step.magnitude;
            if (len > 0.0001f && Physics.SphereCast(transform.position, 0.3f, step / len, out var hit, len + 0.1f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<AlarmLampAI>() != this && hit.collider.GetComponentInParent<NetworkObject>() == null)
            {
                step = Vector3.ProjectOnPlane(step, hit.normal);
                velocity = Vector3.ProjectOnPlane(velocity, hit.normal);
            }
            transform.position += step;
            if (velocity.sqrMagnitude > 0.2f)
            {
                var flat = new Vector3(velocity.x, 0f, velocity.z);
                if (flat.sqrMagnitude > 0.05f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 3f * dt);
            }
        }

        // ================= damage =================

        public void ServerPickaxeHit(ulong attackerClientId, Vector3 fromPosition) => TakeHit(1, fromPosition);
        public void ServerRockHit(Vector3 fromPosition) => TakeHit(Balance.P.alarmHealth, fromPosition);

        void TakeHit(int dmg, Vector3 from)
        {
            if (!IsServer || !IsSpawned || state == State.Falling) return;
            health -= dmg;
            velocity += (transform.position - from).normalized * 4f;
            HitRpc();
            if (health <= 0)
            {
                state = State.Falling; fallSpeed = 0f; sirenOn.Value = false; sirenLeft = 0f;
                Invoke(nameof(Crash), 3f);   // safety net if it never lands
            }
        }

        void Crash()
        {
            if (!IsServer || !IsSpawned) return;
            CancelInvoke();
            emitting = true;
            NoiseEvents.Emit(transform.position, 14f);
            emitting = false;
            NetworkObject.Despawn(true);
        }

        [Rpc(SendTo.Everyone)]
        void HitRpc()
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, CaveAmbience.Profile.pickaxeHitVolume, Random.Range(1.2f, 1.4f), 4f, 40f);
        }

        // ================= visuals =================

        void AnimateVisuals()
        {
            bool dead = IsSpawned && state == State.Falling && IsServer;
            float spin = dead ? 400f : 1500f;
            if (rotor != null) rotor.Rotate(0f, 0f, spin * Time.deltaTime, Space.Self);
            if (tailRotor != null) tailRotor.Rotate(spin * Time.deltaTime, 0f, 0f, Space.Self);
            bool on = sirenOn.Value;
            if (lamp != null)
            {
                flashPhase += Time.deltaTime * (on ? 9f : 2f);
                bool red = Mathf.Sin(flashPhase) > 0f;
                lamp.color = red ? new Color(1f, 0.1f, 0.05f) : Color.white;
                lamp.intensity = on ? (red ? 6f : 4f) : (red ? 1.2f : 0.2f);
            }
            if (sirenSrc != null)
            {
                if (on && !sirenSrc.isPlaying) sirenSrc.Play();
                else if (!on && sirenSrc.isPlaying) sirenSrc.Stop();
            }
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindDeep(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        static AudioClip sirenClip;
        static AudioClip SirenClip()
        {
            if (sirenClip != null) return sirenClip;
            const int rate = 22050; float len = 1.6f;
            var data = new float[(int)(rate * len)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float f = 700f + 450f * Mathf.Sin(t / len * Mathf.PI * 2f);   // wail up and down, loops cleanly
                phase += f / rate;
                data[i] = Mathf.Sign(Mathf.Sin(phase * Mathf.PI * 2f)) * 0.35f + Mathf.Sin(phase * Mathf.PI * 2f) * 0.25f;
            }
            sirenClip = AudioClip.Create("AlarmSiren", data.Length, 1, rate, false);
            sirenClip.SetData(data, 0);
            return sirenClip;
        }
    }
}
