using System.Collections.Generic;
using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Stone Shark (Monsters.md #1). Host-only AI; visuals follow a synced mode byte.
    /// Lives under the floor. Surfaces as a slow fin near players, cruises for a while, then dives again. It is mostly scary, not always hostile:
    /// a player who is loud while it is up gets hunted. Hunting = glide under the target, floor rumbles for ~1.5 s (warning), then it bites from below:
    /// instant death with no revive, bag dropped. Moving away during the warning makes it miss. Players who keep making noise after it surfaced
    /// are bitten with no warning. The corpse is spat out 20-30 s later where the shark dove.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class StoneSharkAI : NetworkBehaviour
    {
        enum State { Under, Rise, Cruise, Hunt, Warn, Bite, Sink }

        // 0 hidden, 1 cruising (fin only), 2 warning (rumble, raised a bit), 3 bite (fully out)
        readonly NetworkVariable<byte> mode = new NetworkVariable<byte>(0);

        const string Id = "stoneshark";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterMonster()
        {
            MonsterRegistry.Register(Id, "Stone Shark",
                () => Object.FindObjectsByType<StoneSharkAI>(FindObjectsSortMode.None).Length,
                p => MonsterSpawn.Spawn("Monsters/StoneSharkNet", p));
        }

        // ---- host ----
        State state = State.Under;
        float timer, noisyTime, scanTimer, rumbleTimer;
        Vector3 goal, warnSpot;
        ulong targetId = NoiseEvents.NoSource;
        PlayerHealth victim;
        float spitAt = -1f; PlayerHealth spitVictim; Vector3 spitPos;
        float dragAt = -1f, killAt = -1f; PlayerHealth dragVictim, killVictim;
        Vector3 home;

        // ---- visuals ----
        // The imported model is a leaping shark (head up, mouth open). It is only used for the bite: just the head and open mouth break through the floor.
        // While cruising only a dorsal fin (built here) cuts through the floor.
        const float SizeMul = 2.5f;      // the model is scaled up so the bite reads as a big shark
        const float BiteTilt = 60f;      // the model leaps forward at an angle; it is tipped back so the open mouth looks up out of the floor
        const float HeadUp = 2.0f;       // how much of the head (nose + mouth) rises above the floor
        const float FinScale = 0.5f;     // fin mesh is authored 1.2 m tall; shown at half size
        const float FinH = 1.2f * FinScale;
        const float RiseT = 0.3f, HoldT = 0.5f, FallT = 0.3f;   // bite timeline: erupt under the victim, jaws closed around them, sink back
        const float BiteTotal = RiseT + HoldT + FallT;
        const float MouthShift = 1.1f;
        Transform model, fin;
        Renderer[] rends;                // model renderers (not the fin)
        Renderer finRend;
        float height = 1.5f;
        float shownY, finY, shake;
        Quaternion biteRot = Quaternion.identity;
        Vector3 bitePos;                 // model local position during the bite (head centred under the root, HeadUp above the floor)
        float hiddenY = -4f;             // model local height at which it is completely under the floor
        AudioSource rumble;

        void Awake()
        {
            model = transform.Find("Model");
            if (model != null) model.localScale *= SizeMul;
            rends = GetComponentsInChildren<Renderer>(true);
            var b = new Bounds(); bool first = true;
            foreach (var r in rends) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            if (!first) height = Mathf.Max(0.5f, b.size.y);
            rumble = gameObject.AddComponent<AudioSource>();
            rumble.clip = RumbleClip(); rumble.loop = true; rumble.spatialBlend = 1f; rumble.minDistance = 3f; rumble.maxDistance = 40f; rumble.volume = 0f; rumble.playOnAwake = false;
            ComputeBitePose();
            shownY = hiddenY; finY = -FinH - 0.1f;
            BuildFin();
            BuildBlood();
            foreach (var r in rends) if (r != null) foreach (var mt in r.materials) { if (mt.HasProperty("_Cull")) mt.SetFloat("_Cull", 0f); bodyMats.Add(mt); }   // the victim sees the inside of the mouth
            ApplyVisual(0f);
        }

        float biteStart = -1f;
        void OnModeChanged(byte o, byte n) { if (n == 3) biteStart = Time.time; }

        public override void OnNetworkSpawn()
        {
            mode.OnValueChanged += OnModeChanged;
            if (!IsServer) return;
            home = transform.position;
            state = State.Under; timer = Random.Range(3f, 8f);   // first appearance is soon after spawning
            mode.Value = 0;
            NoiseEvents.Emitted += OnNoise;
        }

        public override void OnNetworkDespawn() { mode.OnValueChanged -= OnModeChanged; NoiseEvents.Emitted -= OnNoise; }

        void OnNoise(Vector3 p, float r) { /* loudness is read from NoiseTracker */ }

        // ================= host AI =================

        void Update()
        {
            AnimateVisual();
            if (!IsServer) return;
            float dt = Time.deltaTime;
            var P = Balance.P;

            if (killAt > 0f && Time.time >= killAt) { killAt = -1f; DoKill(); }
            if (dragAt > 0f && Time.time >= dragAt) { dragAt = -1f; if (dragVictim != null) Roster.Teleport(dragVictim, spitPos + Vector3.down * 30f); dragVictim = null; }
            if (spitAt > 0f && Time.time >= spitAt) Spit();

            switch (state)
            {
                case State.Under:
                    timer -= dt;
                    if (timer <= 0f && AnyPlayerNear(home, P.sharkWakeRange)) Surface();
                    else if (timer <= 0f) timer = 4f;
                    break;
                case State.Rise:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Cruise; timer = P.sharkCruiseSeconds; noisyTime = 0f; PickGoal(); }
                    break;
                case State.Cruise:
                    timer -= dt;
                    Move(goal, P.sharkCruiseSpeed, dt);
                    if ((Flat(goal - transform.position)).magnitude < 0.8f) PickGoal();
                    Scan(dt);
                    if (timer <= 0f) Dive();
                    break;
                case State.Bite:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Sink; timer = 0.2f; mode.Value = 0; }
                    break;
                case State.Sink:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Under; timer = Random.Range(P.sharkDiveMin, P.sharkDiveMax); home = transform.position; }
                    break;
            }
        }

        void Surface()
        {
            var spot = FindSurfacePoint();
            transform.position = spot;
            state = State.Rise; timer = 1.4f; mode.Value = 1;
            RiseRpc(spot);
        }

        void Dive()
        {
            state = State.Sink; timer = 1.2f; mode.Value = 0; targetId = NoiseEvents.NoSource; victim = null;
        }

        void Scan(float dt)
        {
            scanTimer -= dt; if (scanTimer > 0f) return;
            scanTimer = 0.3f;
            var P = Balance.P;
            if (!NoiseTracker.TryLoudest(transform.position, P.sharkAttackRange, 1f, out var id, out var loud)) { noisyTime = 0f; return; }
            var ph = PlayerOf(id);
            if (ph == null || ph.IsDown || SafeSpot(ph)) return;
            if (loud >= P.sharkAttackLoudness)
            {
                Strike(ph);
                return;
            }
            if (loud >= P.sharkPersistLoudness)
            {
                noisyTime += 0.3f;
                if (noisyTime >= P.sharkPersistSeconds && Flat(ph.transform.position - transform.position).magnitude < P.sharkAttackRange * 0.7f)
                {   // keeps making noise after it surfaced: no warning
                    Strike(ph); noisyTime = 0f;
                }
            }
            else noisyTime = Mathf.Max(0f, noisyTime - 0.3f);
        }

        /// <summary>No chase and no warning: the shark erupts straight up under the victim and swallows them. Rise 0.3 s, jaws closed 0.5 s, sink 0.3 s.</summary>
        void Strike(PlayerHealth v)
        {
            if (v == null) return;
            killVictim = v; targetId = NoiseEvents.NoSource;
            Vector3 at = v.transform.position;
            transform.position = at;
            Snap();
            state = State.Bite; timer = BiteTotal; mode.Value = 3;
            killAt = Time.time + RiseT;
            spitPos = transform.position + Vector3.up * 0.3f;
            BiteRpc(transform.position);
        }

        void DoKill()
        {
            var v = killVictim; killVictim = null;
            if (v == null || v.IsDown || v.Invulnerable.Value || v.GodMode) return;
            v.ServerKillNoRevive();
            spitVictim = v;
            spitAt = Time.time + Random.Range(Balance.P.sharkSpitMin, Balance.P.sharkSpitMax);
            dragVictim = v; dragAt = Time.time + (RiseT + HoldT) - RiseT;   // pulled under as the shark sinks
        }

        void Spit()
        {
            spitAt = -1f;
            if (spitVictim == null) return;
            Roster.Teleport(spitVictim, spitPos);
            SpitRpc(spitPos);
            spitVictim = null;
        }

        // ================= movement helpers =================

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 FlatPos(Vector3 v) => v;

        void Move(Vector3 target, float speed, float dt)
        {
            Vector3 to = Flat(target - transform.position);
            float d = to.magnitude;
            if (d < 0.05f) return;
            Vector3 dir = to / d;
            float step = Mathf.Min(speed * dt, d);
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, dir, out var hit, step + 0.8f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<NetworkObject>() == null)
            {
                if (state == State.Cruise) PickGoal();
                else dir = Vector3.ProjectOnPlane(dir, hit.normal).normalized;
                step *= 0.3f;
            }
            transform.position += dir * step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 4f * dt);
            Snap();
        }

        /// <summary>Highest-ground hit below a point that is NOT a player, dummy or monster (their capsules must not lift the shark or its fin).</summary>
        static bool GroundBelow(Vector3 from, float dist, out RaycastHit best)
        {
            best = default; bool found = false; float bd = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<NetworkObject>() != null) continue;
                if (h.distance < bd) { bd = h.distance; best = h; found = true; }
            }
            return found;
        }

        void Snap()
        {
            if (GroundBelow(transform.position + Vector3.up * 2f, 6f, out var h))
                transform.position = new Vector3(transform.position.x, h.point.y, transform.position.z);
        }

        // ---- test panel hooks (host only) ----
        public string DebugState => state + " / mode " + mode.Value;

        public void DebugSurface()
        {
            if (!IsServer) return;
            if (state == State.Under || state == State.Sink || state == State.Rise) Surface();
        }

        public void DebugAttack(PlayerHealth target)
        {
            if (!IsServer || target == null || target.IsDown) return;
            if (state == State.Bite) return;
            Strike(target);
        }

        public void DebugDive() { if (IsServer) Dive(); }

        void PickGoal()
        {
            // drift toward the nearest player most of the time, sometimes wander
            Vector3 c = transform.position;
            var nm = NetworkManager.Singleton;
            if (nm != null && Random.value < 0.6f)
            {
                float best = 1e9f;
                foreach (var cl in Roster.All())
                    if (cl.PlayerObject != null) { float d = Flat(cl.PlayerObject.transform.position - c).magnitude; if (d < best) { best = d; goal = cl.PlayerObject.transform.position + Random.insideUnitSphere * 5f; } }
            }
            else { var r = Random.insideUnitCircle * 9f; goal = c + new Vector3(r.x, 0f, r.y); }
            goal.y = c.y;
        }

        Vector3 FindSurfacePoint()
        {
            var nm = NetworkManager.Singleton;
            var list = new List<Vector3>();
            if (nm != null) foreach (var cl in Roster.All()) if (cl.PlayerObject != null && !SafeSpot(cl.PlayerObject.GetComponent<PlayerHealth>())) list.Add(cl.PlayerObject.transform.position);
            if (list.Count == 0) return home;
            var around = list[Random.Range(0, list.Count)];
            for (int i = 0; i < 12; i++)
            {
                var r = Random.insideUnitCircle.normalized * Random.Range(9f, 16f);
                var p = around + new Vector3(r.x, 2f, r.y);
                if (Physics.Raycast(p, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<NetworkObject>() == null && h.normal.y > 0.8f)
                    return h.point;
            }
            return home;
        }

        bool AnyPlayerNear(Vector3 p, float range)
        {
            var nm = NetworkManager.Singleton; if (nm == null) return false;
            foreach (var cl in Roster.All())
                if (cl.PlayerObject != null && (cl.PlayerObject.transform.position - p).magnitude < range) return true;
            return false;
        }

        static bool SafeSpot(PlayerHealth h) => h == null || Flat(h.transform.position - Elevator.PadCenter).magnitude < 7f;

        PlayerHealth PlayerOf(ulong id)
        {
            return Roster.Find(id);
        }

        bool TargetAlive() => victim != null && !victim.IsDown && victim.IsSpawned;

        // ================= visuals / effects =================

        void AnimateVisual()
        {
            byte m = mode.Value;
            bool bite = m == 3;
            float dt = Time.deltaTime;
            if (bite && biteStart > 0f)
            {
                float t = Time.time - biteStart;
                if (t < RiseT) shownY = Mathf.Lerp(hiddenY, bitePos.y, Mathf.SmoothStep(0f, 1f, t / RiseT));
                else if (t < RiseT + HoldT) shownY = bitePos.y;
                else shownY = Mathf.Lerp(bitePos.y, hiddenY, Mathf.SmoothStep(0f, 1f, (t - RiseT - HoldT) / FallT));
            }
            else shownY = hiddenY;
            if (bloodPs != null)
            {
                var em = bloodPs.emission;
                if (bite != em.enabled) { em.enabled = bite; if (bite) bloodPs.Play(); }
            }
            if (mouthLight != null) mouthLight.enabled = bite;
            if (bite != glowOn)
            {   // the inside of the mouth is back-faces (unlit by normal): a dim red emission makes it readable from inside
                glowOn = bite;
                foreach (var mt in bodyMats)
                {
                    if (mt == null || !mt.HasProperty("_EmissionColor")) continue;
                    if (bite) mt.EnableKeyword("_EMISSION"); 
                    mt.SetColor("_EmissionColor", bite ? new Color(0.45f, 0.1f, 0.1f) : Color.black);
                }
            }
            float finTarget = (m == 1 || m == 2) ? 0f : -FinH - 0.1f;
            finY = Mathf.MoveTowards(finY, finTarget, (finTarget < finY ? (bite ? 8f : 2f) : 1.2f) * dt);
            shake = m == 2 ? 0.06f : 0f;
            ApplyVisual(shake);
            float want = m == 2 ? 0.9f : 0f;
            rumble.volume = Mathf.MoveTowards(rumble.volume, want, 2f * dt);
            if (rumble.volume > 0.01f && !rumble.isPlaying) rumble.Play();
            else if (rumble.volume <= 0.01f && rumble.isPlaying) rumble.Stop();
        }

        void ApplyVisual(float shakeAmt)
        {
            Vector3 jitter = new Vector3(Random.Range(-shakeAmt, shakeAmt), 0f, Random.Range(-shakeAmt, shakeAmt));
            if (model != null) model.localPosition = new Vector3(bitePos.x, shownY, bitePos.z) + jitter;
            bool showModel = shownY > hiddenY + 0.15f;
            foreach (var r in rends) if (r != null && r.enabled != showModel) r.enabled = showModel;
            if (fin != null)
            {
                fin.localPosition = new Vector3(0f, finY, 0f) + jitter;
                bool showFin = finY > -FinH - 0.05f;
                if (finRend != null && finRend.enabled != showFin) finRend.enabled = showFin;
            }
        }

        /// <summary>Works out, from the mesh itself, where the (tilted) model must sit so that only its head comes out of the floor.</summary>
        void ComputeBitePose()
        {
            if (model == null) return;
            var mf = model.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) { bitePos = new Vector3(0f, -1.7f, -2.5f); hiddenY = -height - 0.3f; return; }
            biteRot = Quaternion.Euler(-BiteTilt, 0f, 0f) * model.localRotation;
            model.localRotation = biteRot; model.localPosition = Vector3.zero;
            var verts = mf.sharedMesh.vertices;
            var pts = new Vector3[verts.Length];
            float ymax = float.MinValue;
            for (int i = 0; i < verts.Length; i++) { pts[i] = transform.InverseTransformPoint(mf.transform.TransformPoint(verts[i])); ymax = Mathf.Max(ymax, pts[i].y); }
            float cx = 0f, cz = 0f; int n = 0;
            foreach (var p in pts) if (p.y > ymax - 0.9f) { cx += p.x; cz += p.z; n++; }
            if (n > 0) { cx /= n; cz /= n; }
            bitePos = new Vector3(-cx, -(ymax - HeadUp), -cz - MouthShift);   // MouthShift: the mouth gap is ahead of the nose-top centre; move the head back so the victim stands inside the gap
            hiddenY = -ymax - 0.3f;
        }

        /// <summary>A curved dorsal fin, thin and swept back, in the shark's stone colour. Its tip points to the shark's tail.</summary>
        void BuildFin()
        {
            var go = new GameObject("Fin"); go.transform.SetParent(transform, false);
            fin = go.transform;
            var lead = new[] { new Vector2(0.7f, 0f), new Vector2(0.55f, 0.3f), new Vector2(0.3f, 0.65f), new Vector2(0f, 0.98f), new Vector2(-0.25f, 1.2f) };
            var back = new[] { new Vector2(-0.85f, 0f), new Vector2(-0.62f, 0.3f), new Vector2(-0.42f, 0.6f), new Vector2(-0.28f, 0.9f), new Vector2(-0.25f, 1.2f) };
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            for (int side = 0; side < 2; side++)
            {
                float sx = side == 0 ? -1f : 1f;
                foreach (var chain in new[] { lead, back })
                    foreach (var p in chain) verts.Add(new Vector3(sx * (0.09f * (1f - p.y / 1.2f) + 0.015f) * FinScale, p.y * FinScale, p.x * FinScale));
            }
            // index of (side, chain, i) = side * 10 + chain * 5 + i
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 4; i++)
                {
                    int a = side * 10 + i, a2 = a + 1, b = side * 10 + 5 + i, b2 = b + 1;
                    tris.AddRange(new[] { a, a2, b2, a, b2, b });
                }
            for (int chain = 0; chain < 2; chain++)   // close the leading and trailing edges between the two faces
                for (int i = 0; i < 4; i++)
                {
                    int l = chain * 5 + i, l2 = l + 1, r = 10 + chain * 5 + i, r2 = r + 1;
                    tris.AddRange(new[] { l, l2, r2, l, r2, r });
                }
            var mesh = new Mesh { name = "SharkFin" };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, new System.Collections.Generic.List<Vector2>(new Vector2[verts.Count]));
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            finRend = go.AddComponent<MeshRenderer>();
            Material src = null;
            foreach (var r in rends) if (r != null && r.sharedMaterial != null) { src = r.sharedMaterial; break; }
            var mat = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var col = new Color(0.2f, 0.23f, 0.27f);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            finRend.sharedMaterial = mat;
            finRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        ParticleSystem bloodPs; Light mouthLight; readonly List<Material> bodyMats = new List<Material>(); bool glowOn;
        void BuildBlood()
        {
            var lg = new GameObject("MouthLight"); lg.transform.SetParent(transform, false); lg.transform.localPosition = Vector3.up * 1.1f;
            mouthLight = lg.AddComponent<Light>(); mouthLight.type = LightType.Point; mouthLight.color = new Color(1f, 0.4f, 0.3f); mouthLight.range = 5f; mouthLight.intensity = 6f; mouthLight.shadows = LightShadows.None; mouthLight.enabled = false;
            var go = new GameObject("BiteBlood"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.2f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.startColor = new Color(0.55f, 0.02f, 0.02f); main.startSize = 0.18f; main.startSpeed = 4f; main.startLifetime = 0.9f; main.gravityModifier = 1.2f; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = 160f; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.5f; sh.rotation = new Vector3(-90f, 0f, 0f);
            go.GetComponent<ParticleSystemRenderer>().material = RockBottom.Core.ParticleFx.Soft();
            bloodPs = ps;
        }

        [Rpc(SendTo.Everyone)]
        void RiseRpc(Vector3 where) { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), where, 0.4f, 0.6f, 4f, 30f); }

        [Rpc(SendTo.Everyone)]
        void WarnRpc(bool on) { }

        [Rpc(SendTo.Everyone)]
        void MissRpc() { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), transform.position, 0.5f, 0.5f, 4f, 30f); }

        [Rpc(SendTo.Everyone)]
        void BiteRpc(Vector3 at)
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 1f, 0.5f, 5f, 45f);
        }

        [Rpc(SendTo.Everyone)]
        void SpitRpc(Vector3 at) { Sfx.PlayAt(Sfx.Load("Combat/rock_land"), at, 0.7f, 0.7f, 4f, 35f); Blood(at); }

        static void Blood(Vector3 at)
        {
            var go = new GameObject("SharkBlood");
            go.transform.position = at + Vector3.up * 0.2f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = new Color(0.55f, 0.02f, 0.02f); main.startSize = 0.18f; main.startSpeed = 5f; main.startLifetime = 1.1f;
            main.gravityModifier = 1.2f; main.duration = 0.4f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 28f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var rd = go.GetComponent<ParticleSystemRenderer>(); rd.material = RockBottom.Core.ParticleFx.Soft();
            ps.Play();
            Object.Destroy(go, 3f);
        }

        static AudioClip rumbleClip;
        static AudioClip RumbleClip()
        {
            if (rumbleClip != null) return rumbleClip;
            const int rate = 16000; var d = new float[rate * 2]; float lp = 0f; var rng = new System.Random(5);
            for (int i = 0; i < d.Length; i++)
            {
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * 0.04f;
                d[i] = lp * 3f * (0.7f + 0.3f * Mathf.Sin(i / (float)rate * Mathf.PI * 2f * 7f));
            }
            rumbleClip = AudioClip.Create("SharkRumble", d.Length, 1, rate, false); rumbleClip.SetData(d, 0);
            return rumbleClip;
        }
    }
}
