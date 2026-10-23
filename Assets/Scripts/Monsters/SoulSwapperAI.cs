using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Ruh Değiştirici (Monsters.md #9): a translucent jellyfish that drifts through the cave. When two players stand within ~5 m of each other
    /// and it is close, it swaps their controls with no warning for 20-30 s: A's keyboard and mouse move B's body and vice versa (cameras stay).
    /// It hovers over the pair during the swap; killing it, a player going down, or the timer ends the swap, then it vanishes.
    /// A burning glow stick's light blocks the swap. Menus and the hotbar stay local (see PlayerControls / InputRelay).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SoulSwapperAI : NetworkBehaviour, IPickaxeTarget, IRockTarget
    {
        enum State { Drift, Seek, Swapping, Vanish }

        const string Id = "soulswap";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Soul Swapper",
                () => Object.FindObjectsByType<SoulSwapperAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/SoulSwapperNet", p + Vector3.up * Balance.P.soulHoverHeight));
        }

        public bool CanBePickaxed => IsSpawned && state != State.Vanish;
        public float HitFeedbackPower => 0.3f;

        // synced: 0 normal, 1 swapping (brighter glow)
        readonly NetworkVariable<bool> swapping = new NetworkVariable<bool>(false);

        State state = State.Drift;
        Vector3 velocity, goal;
        float scanTimer, driftTimer, swapLeft, vanishTimer;
        int health;
        PlayerHealth pa, pb;

        // visuals
        Renderer[] rends;
        Light glow;
        float flash;

        static readonly Color Purple = new Color(0.62f, 0.3f, 1f), Blue = new Color(0.25f, 0.55f, 1f), White = new Color(0.95f, 0.95f, 1f);

        void Awake()
        {
            rends = GetComponentsInChildren<Renderer>(true);
            var rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var g = new GameObject("SoulGlow"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.down * 0.15f;
            glow = g.AddComponent<Light>(); glow.type = LightType.Point; glow.range = 5f; glow.intensity = 1.3f; glow.color = Purple;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            health = Balance.P.soulHealth;
            goal = transform.position;
        }

        public override void OnNetworkDespawn() { if (IsServer) EndSwap(); }

        // ================= host =================

        void Update()
        {
            AnimateVisual();
            if (!IsServer) return;
            float dt = Time.deltaTime; var P = Balance.P;

            switch (state)
            {
                case State.Drift:
                    driftTimer -= dt;
                    if (driftTimer <= 0f) { driftTimer = Random.Range(3f, 6f); var r = Random.insideUnitCircle * 8f; goal = transform.position + new Vector3(r.x, 0f, r.y); }
                    Fly(goal, P.soulSpeed * 0.5f, dt);
                    Scan(dt, P);
                    break;
                case State.Seek:
                    if (!StillPair(P)) { state = State.Drift; pa = pb = null; break; }
                    var mid = (pa.transform.position + pb.transform.position) * 0.5f + Vector3.up * P.soulHoverHeight;
                    Fly(mid, P.soulSpeed * 1.4f, dt);
                    if ((mid - transform.position).magnitude < 3f && Allowed(pa) && Allowed(pb)) BeginSwap(P);
                    break;
                case State.Swapping:
                    swapLeft -= dt;
                    if (pa == null || pb == null || !pa.IsSpawned || !pb.IsSpawned || pa.IsDown || pb.IsDown || swapLeft <= 0f) { Finish(); break; }
                    var m = (pa.transform.position + pb.transform.position) * 0.5f + Vector3.up * (P.soulHoverHeight + 0.4f);
                    Fly(m, P.soulSpeed * 2f, dt);
                    break;
                case State.Vanish:
                    vanishTimer -= dt;
                    if (vanishTimer <= 0f && IsSpawned) NetworkObject.Despawn(true);
                    break;
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        bool Allowed(PlayerHealth h)
        {
            if (h == null || !h.IsSpawned || h.IsDown || h.Frozen.Value) return false;
            if (Flat(h.transform.position - Elevator.PadCenter).magnitude < 7f) return false;
            if (InputRelay.ServerIsSteered(Roster.IdOf(h))) return false;               // already swapped / driven by another monster
            if (Throwable.LitBy(h.transform.position, 0.5f) != null) return false;      // a glow stick's light stops it
            return true;
        }

        void Scan(float dt, GameBalanceProfile P)
        {
            scanTimer -= dt; if (scanTimer > 0f) return;
            scanTimer = 0.6f;
            var nm = NetworkManager.Singleton; if (nm == null) return;
            var list = new List<PlayerHealth>();
            foreach (var c in Roster.All())
            {
                if (c.PlayerObject == null) continue;
                var h = c.PlayerObject.GetComponent<PlayerHealth>();
                if (Allowed(h)) list.Add(h);
            }
            float best = float.MaxValue; PlayerHealth ba = null, bb = null;
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    if ((list[i].transform.position - list[j].transform.position).magnitude > P.soulPairDistance) continue;
                    var mid = (list[i].transform.position + list[j].transform.position) * 0.5f;
                    float d = (mid - transform.position).magnitude;
                    if (d < P.soulDetectRange && d < best) { best = d; ba = list[i]; bb = list[j]; }
                }
            if (ba != null) { pa = ba; pb = bb; state = State.Seek; }
        }

        bool StillPair(GameBalanceProfile P)
        {
            if (pa == null || pb == null || !pa.IsSpawned || !pb.IsSpawned || pa.IsDown || pb.IsDown) return false;
            return (pa.transform.position - pb.transform.position).magnitude <= P.soulPairDistance * 1.6f;
        }

        void BeginSwap(GameBalanceProfile P)
        {
            swapLeft = Random.Range(P.soulSwapMinSeconds, P.soulSwapMaxSeconds);
            state = State.Swapping;
            swapping.Value = true;
            InputRelay.ServerSteer(Roster.IdOf(pa), Roster.IdOf(pb));
            InputRelay.ServerSteer(Roster.IdOf(pb), Roster.IdOf(pa));
            NoticeTo(pa, "Your soul has been swapped!");
            NoticeTo(pb, "Your soul has been swapped!");
            SwapRpc(pa.NetworkObject, pb.NetworkObject, swapLeft);
        }

        static void NoticeTo(PlayerHealth h, string text)
        {
            var it = h != null ? h.GetComponent<PlayerInteractor>() : null;
            if (it != null) it.NoticeRpc(text);
        }

        void EndSwap()
        {
            if (pa != null && pa.IsSpawned) InputRelay.ServerRelease(Roster.IdOf(pa));
            if (pb != null && pb.IsSpawned) InputRelay.ServerRelease(Roster.IdOf(pb));
            if (IsSpawned && swapping.Value) swapping.Value = false;
        }

        void Finish()
        {
            bool wasSwapping = state == State.Swapping;
            EndSwap();
            if (wasSwapping) { NoticeTo(pa, "Back in your own body."); NoticeTo(pb, "Back in your own body."); }
            pa = pb = null;
            state = State.Vanish; vanishTimer = 1.2f;
            VanishRpc();
        }

        // ================= movement =================

        void Fly(Vector3 target, float speed, float dt)
        {
            Vector3 to = target - transform.position;
            Vector3 desired = to.magnitude > 0.2f ? to.normalized * Mathf.Min(speed, to.magnitude * 1.5f) : Vector3.zero;
            velocity = Vector3.Lerp(velocity, desired, 1f - Mathf.Exp(-2f * dt));
            Vector3 step = velocity * dt; float len = step.magnitude;
            if (len > 0.0001f && Physics.SphereCast(transform.position, 0.35f, step / len, out var hit, len + 0.1f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<NetworkObject>() == null)
            { step = Vector3.ProjectOnPlane(step, hit.normal); velocity = Vector3.ProjectOnPlane(velocity, hit.normal); }
            transform.position += step + Vector3.up * Mathf.Sin(Time.time * 1.6f) * 0.12f * dt;
        }

        // ================= damage =================

        public void ServerPickaxeHit(ulong attackerClientId, Vector3 fromPosition) => Hit(1);
        public void ServerRockHit(Vector3 fromPosition) => Hit(1);

        void Hit(int dmg)
        {
            if (!IsServer || state == State.Vanish) return;
            health -= dmg;
            HitRpc();
            if (health <= 0) { Finish(); }
            else if (state != State.Swapping) { velocity += Vector3.up * 2f + Random.insideUnitSphere; state = State.Drift; pa = pb = null; }
        }

        // ================= visuals / effects =================

        void AnimateVisual()
        {
            // purple -> blue -> white, rolling slowly (a uniform colour for now; the per-height wave comes with the shader)
            float t = Time.time * 0.45f;
            float k = (Mathf.Sin(t) + 1f) * 0.5f, k2 = (Mathf.Sin(t * 0.63f + 1.7f) + 1f) * 0.5f;
            Color c = Color.Lerp(Color.Lerp(Purple, Blue, k), White, k2 * 0.55f);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.4f);
            c = Color.Lerp(c, Color.white, flash);
            c.a = 0.55f + flash * 0.3f;
            foreach (var r in rends)
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", c);
            if (glow != null) { glow.color = c; glow.intensity = (swapping.Value ? 2.6f : 1.3f) + flash * 3f; }
        }

        [Rpc(SendTo.Everyone)]
        void SwapRpc(NetworkObjectReference a, NetworkObjectReference b, float duration)
        {
            flash = 1f;
            Sfx.PlayAt(Sfx.Load("Combat/rock_land"), transform.position, 0.6f, 2.2f, 4f, 35f);
            if (a.TryGet(out var na) && b.TryGet(out var nb)) SoulBeams.Spawn(na.transform, nb.transform, duration);
        }

        [Rpc(SendTo.Everyone)]
        void VanishRpc()
        {
            flash = 1f;
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, 0.5f, 2.4f, 4f, 30f);
            var go = new GameObject("SoulPuff"); go.transform.position = transform.position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = new Color(0.7f, 0.6f, 1f, 0.7f); main.startSize = 0.2f; main.startSpeed = 1.5f; main.startLifetime = 1f; main.duration = 0.3f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
            go.GetComponent<ParticleSystemRenderer>().material = new Material(Shader.Find("Sprites/Default"));
            ps.Play();
            Object.Destroy(go, 2.5f);
        }

        [Rpc(SendTo.Everyone)]
        void HitRpc() { flash = 0.6f; Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, 0.6f, 1.9f, 3f, 30f); }
    }
}
