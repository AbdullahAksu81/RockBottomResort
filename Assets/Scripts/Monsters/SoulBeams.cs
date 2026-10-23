using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Visual only (every peer): while two players are swapped, a light orb leaves each player's chest and flies to the other, every few seconds.
    /// Colours are fixed for now; they switch to the players' palette colours once the palette exists.
    /// </summary>
    public class SoulBeams : MonoBehaviour
    {
        Transform a, b; float life, pulseTimer;
        Color ca = new Color(0.3f, 0.9f, 1f), cb = new Color(1f, 0.4f, 0.9f);
        const float Flight = 0.9f, Interval = 3f;

        public static void Spawn(Transform playerA, Transform playerB, float duration)
        {
            var go = new GameObject("SoulBeams");
            var sb = go.AddComponent<SoulBeams>();
            sb.a = playerA; sb.b = playerB; sb.life = duration;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f || a == null || b == null) { Destroy(gameObject); return; }
            pulseTimer -= Time.deltaTime;
            if (pulseTimer <= 0f)
            {
                pulseTimer = Interval;
                Orb(a, b, ca);
                Orb(b, a, cb);
            }
        }

        static Vector3 Chest(Transform t) => t.position + Vector3.up * 1.2f;

        static void Orb(Transform from, Transform to, Color c)
        {
            var go = new GameObject("SoulOrb");
            go.transform.position = Chest(from);
            var light = go.AddComponent<Light>(); light.type = LightType.Point; light.color = c; light.range = 4f; light.intensity = 2.5f;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.5f; tr.startWidth = 0.22f; tr.endWidth = 0f;
            tr.material = new Material(Shader.Find("Sprites/Default"));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            go.AddComponent<Fly>().Init(from, to);
        }

        class Fly : MonoBehaviour
        {
            Transform from, to; float t;
            public void Init(Transform f, Transform tt) { from = f; to = tt; }
            void Update()
            {
                t += Time.deltaTime / Flight;
                if (from == null || to == null || t >= 1f) { Destroy(gameObject, 0.6f); enabled = false; return; }
                var p = Vector3.Lerp(Chest(from), Chest(to), Mathf.SmoothStep(0f, 1f, t));
                p.y += Mathf.Sin(t * Mathf.PI) * 0.5f;
                transform.position = p;
            }
        }
    }
}
