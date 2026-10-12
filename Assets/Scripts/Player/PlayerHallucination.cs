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

        Camera cam;
        PlayerHealth health;
        float timeLeft, elapsed, baseFov, nextSpider, nextPhantom;
        readonly List<Fake> fakes = new List<Fake>();

        public bool Active => timeLeft > 0f;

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
            // Test key: F5 starts a hallucination on the focused window.
            if (Application.isFocused && Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame) Begin(35f);
            if (!Active) return;
            if (health != null && health.IsDown) { End(); return; }

            elapsed += Time.deltaTime;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) { End(); return; }

            cam.fieldOfView = baseFov + Mathf.Sin(Time.time * 1.3f) * 3.5f * Envelope;

            nextSpider -= Time.deltaTime;
            if (nextSpider <= 0f) { nextSpider = Random.Range(3f, 6f); SpawnSpider(); }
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
                    Vector3 toPlayer = (transform.position - f.go.transform.position); toPlayer.y = 0f;
                    Vector3 move = f.vel + toPlayer.normalized * 0.3f;
                    f.go.transform.position += move * Time.deltaTime;
                    f.go.transform.rotation = Quaternion.LookRotation(move.sqrMagnitude > 0.01f ? move : Vector3.forward);
                    if (dist < 3.5f || look > 0.93f) Pop(i); // looked at or approached: gone
                }
            }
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

        void SpawnSpider()
        {
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 dir = Quaternion.Euler(0f, side * Random.Range(55f, 100f), 0f) * fwd;
            float dist = Random.Range(5f, 9f);
            if (Physics.Raycast(transform.position + Vector3.up, dir, dist, ~0, QueryTriggerInteraction.Ignore)) return; // no spawning behind walls
            Vector3 pos = transform.position + dir * dist;
            pos.y = FloorY(pos) + 0.25f;

            var root = new GameObject("HallucinatedSpider");
            root.transform.position = pos;
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.55f, 0.35f, 0.7f);
            for (int i = 0; i < 8; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                leg.transform.SetParent(root.transform, false);
                float a = (i % 4 - 1.5f) * 0.55f;
                float s = i < 4 ? -1f : 1f;
                leg.transform.localPosition = new Vector3(s * 0.4f, -0.05f, a * 0.4f);
                leg.transform.localRotation = Quaternion.Euler(0f, 0f, s * 65f);
                leg.transform.localScale = new Vector3(0.06f, 0.4f, 0.06f);
            }
            StripColliders(root);
            Tint(root, new Color(0.04f, 0.03f, 0.05f));
            Vector3 side2 = Vector3.Cross(Vector3.up, dir) * side * 0.8f;
            fakes.Add(new Fake { go = root, life = 7f, vel = side2, phantom = false });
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
            StripColliders(go);
            Tint(go, moss ? new Color(0.35f, 0.85f, 0.3f) : new Color(0.4f, 0.9f, 1f));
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
            float hue = Mathf.Repeat(Time.time * 0.07f, 1f);
            Color c = Color.HSVToRGB(hue, 0.75f, 1f); c.a = 0.16f * env;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            // Fair-play hint: the screen edge flickers.
            float f = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f) * Mathf.Sin(Time.time * 2.3f);
            Color e = Color.HSVToRGB(Mathf.Repeat(hue + 0.5f, 1f), 0.9f, 1f); e.a = 0.30f * f * env;
            GUI.color = e;
            const float t = 26f;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - t, Screen.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, t, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Screen.width - t, 0, t, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
