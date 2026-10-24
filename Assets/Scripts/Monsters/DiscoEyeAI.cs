using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Disco Eye (Monsters.md #4). A mirror ball hanging from the ceiling. Any player looking at it (inside a view cone, with a clear line) is walked toward it.
    /// Only walking is taken; the camera stays free. Counterplay: look down or away, or put a teammate/wall in the line of sight.
    /// Hangs out of pickaxe reach; a thrown rock shatters it. Host does the checks, every peer spins it and swaps the eye texture while someone is hypnotised.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DiscoEyeAI : NetworkBehaviour, IMeleeTarget, IRockTarget
    {
        const string Id = "discoeye";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Disco Eye",
                () => Object.FindObjectsByType<DiscoEyeAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/DiscoEyeNet", p));
        }

        readonly NetworkVariable<bool> hypno = new NetworkVariable<bool>(false);

        public bool CanBeHit => IsSpawned && !dead;
        public float HitFeedbackPower => 0.4f;

        float scanTimer, lastHypnoTime;
        bool dead;

        Transform model;
        Renderer[] rends;
        Light[] beams;
        float spin;
        Quaternion modelBaseRot = Quaternion.identity;

        void Awake()
        {
            model = transform.Find("Model");
            if (model != null) modelBaseRot = model.localRotation;   // the imported model carries a -90 degree tilt: keep it and spin around the vertical axis
            rends = GetComponentsInChildren<Renderer>(true);
            var rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            beams = new Light[3];
            var cols = new[] { new Color(1f, 0.2f, 0.6f), new Color(0.2f, 0.9f, 1f), new Color(1f, 0.9f, 0.2f) };
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("DiscoBeam" + i); g.transform.SetParent(transform, false);
                g.transform.localPosition = Vector3.down * BallDrop;
                var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = 9f; l.intensity = 2.2f; l.color = cols[i];
                beams[i] = l;
            }
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            // The model's origin is where the chain is fixed (ceiling); the ball hangs BallDrop below it.
            Vector3 floor = transform.position;
            float ceilY = floor.y + Balance.P.discoHangHeight + BallDrop;
            if (Physics.Raycast(floor + Vector3.up * 0.2f, Vector3.up, out var hit, 9f, ~0, QueryTriggerInteraction.Ignore))
                ceilY = Mathf.Max(hit.point.y - 0.02f, floor.y + 2.2f);
            transform.position = new Vector3(floor.x, ceilY, floor.z);
        }

        const float BallDrop = 1.4f;
        Vector3 BallCenter => transform.position + Vector3.down * BallDrop;

        void Update()
        {
            spin += Time.deltaTime * Balance.P.discoSpinSpeed;
            if (model != null) model.localRotation = Quaternion.Euler(0f, spin, 0f) * modelBaseRot;
            float t = Time.time;
            for (int i = 0; i < beams.Length; i++)
            {
                float a = t * 1.4f + i * 2.094f;
                beams[i].transform.localPosition = new Vector3(Mathf.Cos(a) * 1.3f, -BallDrop - Mathf.Sin(t * 2f + i) * 0.15f, Mathf.Sin(a) * 1.3f);
                beams[i].intensity = hypno.Value ? 4f : 2.2f;
            }
            foreach (var r in rends)
                if (r != null && r.name.Contains("Eyeball") && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseMap"))   // only the eye swaps to the spiral; the ball and mount share the atlas
                    r.material.SetTextureOffset("_BaseMap", new Vector2(0f, hypno.Value ? 0.5f : 0f));

            if (!IsServer || dead) return;
            scanTimer -= Time.deltaTime;
            if (scanTimer > 0f) return;
            scanTimer = 0.15f;
            Scan();
        }

        PlayerHealth victim;   // the one hypnotised player (the eye takes one at a time)

        void Scan()
        {
            var P = Balance.P;
            var nm = NetworkManager.Singleton; if (nm == null) return;
            Vector3 eye = BallCenter;

            if (victim != null && (!victim.IsSpawned || victim.IsDown)) Release();

            if (victim == null)
            {   // the first player who looks at the eye (and is not already in another eye's trance) is caught
                foreach (var c in Roster.All())
                {
                    var po = c.PlayerObject; if (po == null) continue;
                    var h = po.GetComponent<PlayerHealth>();
                    if (h == null || h.IsDown || h.Frozen.Value || h.Hypnotized.Value) continue;
                    if (new Vector3(po.transform.position.x - Elevator.PadCenter.x, 0f, po.transform.position.z - Elevator.PadCenter.z).magnitude < 7f) continue;
                    if (!PlayerSight.IsLookingAt(po, eye, P.discoRange, P.discoViewAngle)) continue;
                    victim = h; h.ServerSetHypnotized(true);
                    break;
                }
            }

            if (victim != null)
            {   // once caught, looking away does not help: the walk and the dance go on until the eye breaks
                var po = victim.NetworkObject;
                InputRelay.ServerPull(Roster.IdOf(victim), new Vector3(eye.x, po.transform.position.y, eye.z));
                lastHypnoTime = Time.time;
            }
            bool on = victim != null;
            if (hypno.Value != on) hypno.Value = on;
        }

        void Release()
        {
            if (victim != null && victim.IsSpawned) victim.ServerSetHypnotized(false);
            victim = null;
        }

        public override void OnNetworkDespawn() { if (IsServer) Release(); }

        public void ServerMeleeHit(in MeleeHit hit) => Shatter();
        public void ServerRockHit(Vector3 fromPosition) => Shatter();

        void Shatter()
        {
            if (!IsServer || dead) return;
            dead = true;
            Release();
            hypno.Value = false;
            NoiseEvents.Emit(transform.position, 14f);
            ShatterRpc(BallCenter);
            Invoke(nameof(Despawn), 0.1f);
        }

        void Despawn() { if (IsSpawned) NetworkObject.Despawn(true); }

        [Rpc(SendTo.Everyone)]
        void ShatterRpc(Vector3 at)
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 1f, 2.2f, 5f, 45f);
            var go = new GameObject("MirrorShards");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = new Color(0.9f, 0.95f, 1f); main.startSize = 0.1f; main.startSpeed = 3.5f; main.startLifetime = 1.2f; main.gravityModifier = 1.4f; main.duration = 0.3f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
            go.GetComponent<ParticleSystemRenderer>().material = RockBottom.Core.ParticleFx.Soft();
            ps.Play();
            Object.Destroy(go, 3f);
        }
    }
}
