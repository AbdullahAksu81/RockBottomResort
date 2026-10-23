using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Anti-Gravity Foam (Monsters.md #5): one drifting soap bubble per instance.
    /// Touching a player attaches the bubble above their head and flips their gravity for ~15 s (they float to the ceiling).
    /// Popping it (pickaxe, thrown rock) or the timer running out ends the effect and the player falls (fall damage never kills).
    /// The ceiling hit is handled in FirstPersonPlayer.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class AntiGravityFoamAI : NetworkBehaviour, IPickaxeTarget, IRockTarget
    {
        const string Id = "foam";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Anti-Gravity Foam",
                () => Object.FindObjectsByType<AntiGravityFoamAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/AntiGravityFoamNet", p + Vector3.up * Balance.P.foamHeight));
        }

        public bool CanBePickaxed => IsSpawned;
        public float HitFeedbackPower => 0.2f;

        // host
        PlayerHealth carried;
        float effectLeft;
        Vector3 drift, velocity;
        float driftTimer, checkTimer;
        bool popped;

        // visuals
        Transform model;
        float wobblePhase;
        Vector3 baseScale = Vector3.one;

        void Awake()
        {
            model = transform.Find("Model");
            if (model != null) baseScale = model.localScale;
            wobblePhase = Random.value * 10f;
            var rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            drift = Random.onUnitSphere; drift.y *= 0.2f;
        }

        public override void OnNetworkDespawn() { Release(); }

        void Update()
        {
            // squash and stretch on every peer
            wobblePhase += Time.deltaTime * 3.2f;
            if (model != null)
            {
                float w = Mathf.Sin(wobblePhase) * 0.07f;
                model.localScale = Vector3.Scale(baseScale, new Vector3(1f + w, 1f - w * 1.4f, 1f + w * 0.6f));
            }
            if (!IsServer || popped) return;
            float dt = Time.deltaTime;
            var P = Balance.P;

            if (carried != null)
            {
                if (carried.IsDown || !carried.IsSpawned) { Pop(false); return; }
                effectLeft -= dt;
                var want = carried.transform.position + Vector3.up * 2.1f;
                transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-8f * dt));
                if (effectLeft <= 0f) Pop(true);
                return;
            }

            // free drift
            driftTimer -= dt;
            if (driftTimer <= 0f)
            {
                driftTimer = Random.Range(2f, 5f);
                drift = Random.onUnitSphere; drift.y *= 0.25f; drift.Normalize();
            }
            velocity = Vector3.Lerp(velocity, drift * P.foamDriftSpeed, 1f - Mathf.Exp(-1.2f * dt));
            var step = velocity * dt;
            float len = step.magnitude;
            if (len > 0.0001f && Physics.SphereCast(transform.position, 0.35f, step / len, out var hit, len + 0.15f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<NetworkObject>() == null)
            { drift = Vector3.Reflect(drift, hit.normal); velocity = Vector3.Reflect(velocity, hit.normal) * 0.5f; step = Vector3.zero; }
            transform.position += step + Vector3.up * Mathf.Sin(Time.time * 1.3f + wobblePhase) * 0.15f * dt;
            // keep around chest height over the floor
            if (Physics.Raycast(transform.position, Vector3.down, out var fl, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                float h = fl.distance;
                if (h < P.foamHeight - 0.4f) transform.position += Vector3.up * dt * 0.8f;
                else if (h > P.foamHeight + 0.6f) transform.position += Vector3.down * dt * 0.6f;
            }

            checkTimer -= dt;
            if (checkTimer <= 0f) { checkTimer = 0.08f; CheckTouch(P); CheckRocks(); }
        }

        void CheckTouch(GameBalanceProfile P)
        {
            var nm = NetworkManager.Singleton; if (nm == null) return;
            foreach (var c in Roster.All())
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (h == null || h.IsDown || h.GravityMult.Value < 0f) continue;
                var pc = c.PlayerObject.transform.position + Vector3.up * 0.9f;
                if ((pc - transform.position).magnitude <= P.foamTouchRadius) { Attach(h, P); return; }
            }
        }

        void CheckRocks()
        {
            var cols = Physics.OverlapSphere(transform.position, 0.5f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var c in cols)
            {
                var t = c.GetComponentInParent<Throwable>();
                if (t != null && t.kind == ThrowKind.Rock) { Pop(false); return; }
            }
        }

        void Attach(PlayerHealth h, GameBalanceProfile P)
        {
            carried = h; effectLeft = P.foamEffectSeconds;
            h.ServerSetGravityMult(P.foamGravityMult);
            AttachRpc();
        }

        void Release()
        {
            if (carried != null && carried.IsSpawned) carried.ServerSetGravityMult(1f);
            carried = null;
        }

        void Pop(bool natural)
        {
            if (popped) return;
            popped = true;
            Release();
            PopRpc(transform.position);
            if (IsSpawned) NetworkObject.Despawn(true);
        }

        public void ServerPickaxeHit(ulong attackerClientId, Vector3 fromPosition) => Pop(false);
        public void ServerRockHit(Vector3 fromPosition) => Pop(false);

        [Rpc(SendTo.Everyone)]
        void AttachRpc() { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), transform.position, 0.25f, 2.2f, 3f, 25f); }

        [Rpc(SendTo.Everyone)]
        void PopRpc(Vector3 at)
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 0.35f, 2.4f, 3f, 25f);
            var go = new GameObject("BubblePop");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = new Color(0.8f, 0.95f, 1f, 0.7f); main.startSize = 0.07f; main.startSpeed = 2.2f; main.startLifetime = 0.5f; main.duration = 0.2f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
            go.GetComponent<ParticleSystemRenderer>().material = RockBottom.Core.ParticleFx.Soft();
            ps.Play();
            Object.Destroy(go, 2f);
        }
    }
}
