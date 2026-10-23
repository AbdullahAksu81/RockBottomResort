using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>
    /// Mushroom hallucination (GDD 3.18). Purely local to the owner: nothing here is networked or hurts anyone.
    /// Effects: slow colour shift with a flickering screen edge (the fair hint), a breathing field of view,
    /// dark spider silhouettes at the edge of vision that vanish when looked at or approached, and phantom
    /// samples that disappear when you try to pick them up. The host starts it with <see cref="TriggerRpc"/>.
    /// </summary>
    public class PlayerHallucination : NetworkBehaviour
    {
        public const float MinSeconds = 30f, MaxSeconds = 60f;

        class Fake
        {
            public GameObject go;
            public float life;
            public Vector3 vel;
            public bool phantom;
        }

        // Same materials as the real things (set by the scene builder) so fakes look identical.
        [SerializeField] Material spiderBodyMat, spiderEyeMat, mossMat, crystalMat;
        public const float SpiderSpeed = 4f;

        Camera cam;
        PlayerHealth health;
        float timeLeft, elapsed, baseFov, nextSpider, nextPhantom;
        readonly List<Fake> fakes = new List<Fake>();

        public bool Active => timeLeft > 0f;
        /// <summary>Host-side bookkeeping so the Director knows who is hallucinating (the effect itself is owner-only).</summary>
        public float ServerHallucinatingUntil;

        void Awake()
        {
            cam = GetComponentInChildren<Camera>(true);
            health = GetComponent<PlayerHealth>();
        }

        public override void OnNetworkSpawn() { if (!IsOwner) enabled = false; }
        public override void OnNetworkDespawn() { End(); }

        [Rpc(SendTo.Owner)]
        public void TriggerRpc(float seconds) { Begin(seconds); }

        void Begin(float seconds)
        {
            if (cam == null) return;
            if (!Active) { baseFov = cam.fieldOfView; elapsed = 0f; nextSpider = 4f; nextPhantom = 6f; }
            timeLeft = Mathf.Max(timeLeft, seconds);
        }

        void End()
        {
            timeLeft = 0f;
            if (cam != null && baseFov > 1f) cam.fieldOfView = baseFov;
            foreach (var f in fakes) if (f.go != null) Destroy(f.go);
            fakes.Clear();
        }

        float Envelope => Mathf.Clamp01(Mathf.Min(elapsed / 3f, timeLeft / 4f));

        void Update()
        {
            if (!Active) return;
            if (health != null && health.IsDown) { End(); return; }

            elapsed += Time.deltaTime;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) { End(); return; }

            cam.fieldOfView = baseFov + Mathf.Sin(Time.time * 1.3f) * 3.5f * Envelope;

            nextSpider -= Time.deltaTime;
            if (nextSpider <= 0f) { nextSpider = Random.Range(4f, 8f); if (CountSpiders() < 2 && !SpawnSpider()) nextSpider = 0.5f; }
            nextPhantom -= Time.deltaTime;
            if (nextPhantom <= 0f && CountPhantoms() < 3) { nextPhantom = Random.Range(5f, 9f); SpawnPhantom(); }

            Vector3 eye = cam.transform.position, fwd = cam.transform.forward;
            for (int i = fakes.Count - 1; i >= 0; i--)
            {
                var f = fakes[i];
                f.life -= Time.deltaTime;
                if (f.go == null || f.life <= 0f) { Pop(i); continue; }
                float dist = Vector3.Distance(transform.position, f.go.transform.position);
                float look = Vector3.Dot(fwd, (f.go.transform.position - eye).normalized);
                if (!f.phantom)
                {
                    // Charges at the player like the real thing; harmless. Melts away when it arrives or hits a wall.
                    Vector3 toPlayer = transform.position - f.go.transform.position; toPlayer.y = 0f;
                    if (toPlayer.magnitude < 1.1f) { Pop(i); continue; }
                    Vector3 dir = toPlayer.normalized;
                    if (Physics.Raycast(f.go.transform.position + Vector3.up * 0.4f, dir, 0.7f, ~0, QueryTriggerInteraction.Ignore)) { Pop(i); continue; }
                    f.go.transform.position += dir * SpiderSpeed * Time.deltaTime;
                    f.go.transform.rotation = Quaternion.LookRotation(dir);
                }
            }
        }

        int CountSpiders() { int n = 0; foreach (var f in fakes) if (!f.phantom) n++; return n; }

        /// <summary>Owner: a pickaxe swing that lands on a hallucinated spider dispels it. Returns true if one was hit.</summary>
        public bool TryHitFakeSpider()
        {
            if (!Active || cam == null) return false;
            Vector3 eye = cam.transform.position, fwd = cam.transform.forward;
            for (int i = 0; i < fakes.Count; i++)
            {
                if (fakes[i].phantom || fakes[i].go == null) continue;
                Vector3 to = fakes[i].go.transform.position + Vector3.up * 0.4f - eye;
                if (to.magnitude > 3.2f || Vector3.Dot(fwd, to.normalized) < 0.8f) continue;
                Pop(i);
                return true;
            }
            return false;
        }

        int CountPhantoms() { int n = 0; foreach (var f in fakes) if (f.phantom) n++; return n; }

        void Pop(int i)
        {
            if (fakes[i].go != null) Destroy(fakes[i].go);
            fakes.RemoveAt(i);
        }

        float FloorY(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) return hit.point.y;
            return transform.position.y;
        }

        static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        }

        static void Tint(GameObject go, Color c)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.material.color = c;
        }

        bool SpawnSpider()
        {
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 dir = Quaternion.Euler(0f, side * Random.Range(60f, 130f), 0f) * fwd;
            float dist = Random.Range(9f, 13f);
            // Never behind walls: shorten to the free distance, and give up when there is no room for a charge.
            if (Physics.Raycast(transform.position + Vector3.up, dir, out var wall, dist, ~0, QueryTriggerInteraction.Ignore)) dist = wall.distance - 1f;
            if (dist < 4f) return false;
            Vector3 pos = transform.position + dir * dist;
            pos.y = FloorY(pos);

            // Same shape and materials as the real spider (see Prototype0SceneBuilder.BuildSpiderPrefab).
            var root = new GameObject("HallucinatedSpider");
            root.transform.position = pos;
            root.transform.rotation = Quaternion.LookRotation(-dir);
            var prefab = Resources.Load<GameObject>("HeldModels/SpiderModel");
            if (prefab != null)
            {
                // The real Blockbench spider (same model as SpiderAI), purely visual, walk clip looping.
                var model = Instantiate(prefab, root.transform);
                model.transform.localPosition = Vector3.zero;
                foreach (var col in model.GetComponentsInChildren<Collider>()) Destroy(col);
                var sv = model.GetComponent<RockBottom.Monsters.SpiderVisual>(); if (sv != null) Destroy(sv);
                var an = model.GetComponent<Animation>();
                if (an != null && an["yurume"] != null) { an["yurume"].wrapMode = WrapMode.Loop; an.Play("yurume"); }
            }
            else
            {
                Part(root, PrimitiveType.Sphere, new Vector3(0f, 0.45f, 0f), Quaternion.identity, new Vector3(0.9f, 0.5f, 1.1f), spiderBodyMat, new Color(0.35f, 0.2f, 0.45f));
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Part(root, PrimitiveType.Sphere, new Vector3(0.17f * sd, 0.58f, 0.48f), Quaternion.identity, Vector3.one * 0.14f, spiderEyeMat, new Color(1f, 0.15f, 0.15f));
                    for (int i = 0; i < 4; i++)
                        Part(root, PrimitiveType.Cube, new Vector3(0.55f * sd, 0.3f, -0.4f + i * 0.28f), Quaternion.Euler(0f, 0f, -28f * sd), new Vector3(0.7f, 0.06f, 0.06f), spiderBodyMat, new Color(0.35f, 0.2f, 0.45f));
                }
            }
            fakes.Add(new Fake { go = root, life = 12f, phantom = false });
            return true;
        }

        static void Part(GameObject root, PrimitiveType type, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat, Color fallback)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat; else r.material.color = fallback;
        }

        void SpawnPhantom()
        {
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 dir = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f) * fwd;
            float dist = Random.Range(4f, 8f);
            if (Physics.Raycast(transform.position + Vector3.up, dir, dist, ~0, QueryTriggerInteraction.Ignore)) return;
            Vector3 pos = transform.position + dir * dist;
            bool moss = Random.value < 0.6f;
            var go = GameObject.CreatePrimitive(moss ? PrimitiveType.Sphere : PrimitiveType.Cube);
            go.name = "PhantomSample";
            go.transform.localScale = moss ? Vector3.one * 0.4f : new Vector3(0.4f, 0.6f, 0.4f);
            go.transform.position = new Vector3(pos.x, FloorY(pos) + (moss ? 0.2f : 0.3f), pos.z);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0, 90), 0f);
            StripColliders(go);
            var mat = moss ? mossMat : crystalMat;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            else Tint(go, moss ? new Color(0.35f, 0.85f, 0.3f) : new Color(0.4f, 0.9f, 1f));
            go.name = moss ? "PhantomMoss" : "PhantomCrystal";
            fakes.Add(new Fake { go = go, life = 14f, phantom = true });
        }

        int LookedPhantomIndex()
        {
            if (cam == null) return -1;
            Vector3 eye = cam.transform.position, fwd = cam.transform.forward;
            int best = -1; float bestDot = 0.96f;
            for (int i = 0; i < fakes.Count; i++)
            {
                if (!fakes[i].phantom || fakes[i].go == null) continue;
                Vector3 to = fakes[i].go.transform.position - eye;
                if (to.magnitude > 3.2f) continue;
                float d = Vector3.Dot(fwd, to.normalized);
                if (d > bestDot) { bestDot = d; best = i; }
            }
            return best;
        }

        /// <summary>Owner: the phantom sample being looked at (shows a normal-looking pickup prompt).</summary>
        public bool TryPhantom(out string prompt)
        {
            prompt = null;
            if (!Active) return false;
            int i = LookedPhantomIndex();
            if (i < 0) return false;
            prompt = fakes[i].go.name == "PhantomMoss" ? "[E] Pick up Moss sample" : "[E] Pick up Crystal";
            return true;
        }

        public void PopPhantom()
        {
            int i = LookedPhantomIndex();
            if (i >= 0) Pop(i);
        }

        void OnGUI()
        {
            if (!Active || Event.current.type != EventType.Repaint) return;
            float env = Envelope;
            float hue = Mathf.Repeat(Time.time * 0.1f, 1f);
            Color c = Color.HSVToRGB(hue, 0.75f, 1f); c.a = 0.28f * env;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            // Fair-play hint: the screen edge flickers.
            float f = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f) * Mathf.Sin(Time.time * 2.3f);
            Color e = Color.HSVToRGB(Mathf.Repeat(hue + 0.5f, 1f), 0.9f, 1f); e.a = 0.5f * f * env;
            GUI.color = e;
            const float t = 40f;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - t, Screen.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, t, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Screen.width - t, 0, t, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
