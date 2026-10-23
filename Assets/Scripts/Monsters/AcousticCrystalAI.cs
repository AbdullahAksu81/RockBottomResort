using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Acoustic Crystal (Monsters.md #6). Stationary sphere that eats noise: every noise event in earshot makes it grow, silence shrinks it.
    /// It can plug a narrow passage, but never completely: its radius is capped so at least crystalMinGap metres stay free between it and the walls.
    /// 3 pickaxe hits shatter it. Host-only logic; the radius is a synced value every peer eases toward.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class AcousticCrystalAI : NetworkBehaviour, IPickaxeTarget
    {
        const string Id = "crystal";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Acoustic Crystal",
                () => Object.FindObjectsByType<AcousticCrystalAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/AcousticCrystalNet", p));
        }

        readonly NetworkVariable<float> radius = new NetworkVariable<float>(0.45f);

        public bool CanBePickaxed => IsSpawned && !broken;
        public float HitFeedbackPower => 0.5f;

        // host
        float cap, silence, capTimer;
        int hits;
        bool broken;

        // visuals
        Transform model;
        SphereCollider col;
        float shown, pulse, baseModelRadius = 0.5f;
        Vector3 baseModelScale = Vector3.one;

        void Awake()
        {
            model = transform.Find("Model");
            col = GetComponent<SphereCollider>();
            var rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            if (model != null)
            {
                baseModelScale = model.localScale;   // the imported model has its own scale (100): resize relative to it
                var b = new Bounds(); bool first = true;
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                if (!first) baseModelRadius = Mathf.Max(0.1f, Mathf.Max(b.extents.x, b.extents.z));
            }
            shown = Balance.P.crystalMinRadius;
            Apply();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            radius.Value = Balance.P.crystalMinRadius;
            hits = Balance.P.crystalPickaxeHits;
            RecomputeCap();
            NoiseEvents.Emitted += OnNoise;
        }

        public override void OnNetworkDespawn() { NoiseEvents.Emitted -= OnNoise; }

        void OnNoise(Vector3 pos, float noiseRadius)
        {
            if (!IsServer || broken) return;
            var P = Balance.P;
            float d = Vector3.Distance(pos, transform.position);
            if (d > noiseRadius + P.crystalHearBonus) return;
            float gain = noiseRadius * P.crystalGrowPerNoiseMeter;
            radius.Value = Mathf.Min(Mathf.Min(P.crystalMaxRadius, cap), radius.Value + gain);
            silence = 0f;
            PulseRpc();
        }

        /// <summary>Largest radius that still leaves crystalMinGap of free width to the nearest walls in each horizontal direction.</summary>
        void RecomputeCap()
        {
            var P = Balance.P;
            Vector3 c = transform.position + Vector3.up * 0.5f;
            float best = P.crystalMaxRadius;
            for (int i = 0; i < 8; i++)
            {
                var a = Quaternion.Euler(0f, i * 45f, 0f);
                var dirA = a * Vector3.forward; var dirB = -dirA;
                float dA = Dist(c, dirA, P.crystalMaxRadius + P.crystalMinGap + 2f);
                float dB = Dist(c, dirB, P.crystalMaxRadius + P.crystalMinGap + 2f);
                // the crystal sits in the middle of a corridor of width dA + dB (each side measured from its centre)
                float gap = (dA + dB);
                if (dA + dB < (P.crystalMaxRadius + P.crystalMinGap + 2f) * 2f - 0.01f)
                    best = Mathf.Min(best, (gap - P.crystalMinGap) * 0.5f);
            }
            cap = Mathf.Max(P.crystalMinRadius, best);
        }

        float Dist(Vector3 from, Vector3 dir, float max)
        {
            if (Physics.Raycast(from, dir, out var h, max, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<NetworkObject>() == null) return h.distance;
            return max;
        }

        void Update()
        {
            // all peers: ease the visual toward the synced radius
            shown = Mathf.MoveTowards(shown, radius.Value, 1.2f * Time.deltaTime);
            pulse = Mathf.MoveTowards(pulse, 0f, 2.5f * Time.deltaTime);
            Apply();

            if (!IsServer || broken) return;
            var P = Balance.P;
            silence += Time.deltaTime;
            if (silence > P.crystalSilenceSeconds && radius.Value > P.crystalMinRadius)
                radius.Value = Mathf.Max(P.crystalMinRadius, radius.Value - P.crystalShrinkPerSecond * Time.deltaTime);
            capTimer -= Time.deltaTime;
            if (capTimer <= 0f)
            {
                capTimer = 2f; RecomputeCap();
                if (radius.Value > cap) radius.Value = cap;   // the passage got narrower (door, other crystal): shrink to stay passable
            }
        }

        void Apply()
        {
            float r = shown;
            if (model != null)
            {
                float s = r / baseModelRadius * (1f + pulse * 0.08f);
                model.localScale = baseModelScale * s;
                model.localPosition = new Vector3(0f, r, 0f);   // model is centred on its origin: lift it so it rests on the floor
            }
            if (col != null) { col.radius = r; col.center = new Vector3(0f, r, 0f); }
        }

        public void ServerPickaxeHit(ulong attackerClientId, Vector3 fromPosition)
        {
            if (!IsServer || broken) return;
            hits--;
            radius.Value = Mathf.Max(Balance.P.crystalMinRadius, radius.Value * 0.75f);
            HitRpc();
            if (hits <= 0)
            {
                broken = true;
                ShatterRpc(transform.position + Vector3.up * shown * 0.8f);
                NoiseEvents.Emit(transform.position, 12f);
                Invoke(nameof(Despawn), 0.1f);
            }
        }

        void Despawn() { if (IsSpawned) NetworkObject.Despawn(true); }

        [Rpc(SendTo.Everyone)]
        void PulseRpc() { pulse = 1f; }

        [Rpc(SendTo.Everyone)]
        void HitRpc() { Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, 0.8f, 1.6f, 4f, 40f); }

        [Rpc(SendTo.Everyone)]
        void ShatterRpc(Vector3 at)
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 1f, 2.0f, 5f, 45f);
            var go = new GameObject("CrystalShatter");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = new Color(0.55f, 0.9f, 1f); main.startSize = 0.12f; main.startSpeed = 4f; main.startLifetime = 0.9f; main.gravityModifier = 1f; main.duration = 0.3f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
            go.GetComponent<ParticleSystemRenderer>().material = RockBottom.Core.ParticleFx.Soft();
            ps.Play();
            Object.Destroy(go, 2.5f);
        }
    }
}
