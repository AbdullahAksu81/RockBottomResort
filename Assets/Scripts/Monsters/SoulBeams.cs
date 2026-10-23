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
        LineRenderer link;   // faint permanent line between the two swapped players
        Color ca = new Color(0.3f, 0.9f, 1f), cb = new Color(1f, 0.4f, 0.9f);
        const float Flight = 0.9f, Interval = 3f;

        public static void Spawn(Transform playerA, Transform playerB, float duration)
        {
            var go = new GameObject("SoulBeams");
            var sb = go.AddComponent<SoulBeams>();
            sb.a = playerA; sb.b = playerB; sb.life = duration;
            sb.BuildLink();
        }

        void BuildLink()
        {
            link = gameObject.AddComponent<LineRenderer>();
            link.positionCount = 12; link.widthMultiplier = 0.05f; link.numCapVertices = 2;
            link.material = RockBottom.Core.ParticleFx.Soft();
            link.textureMode = LineTextureMode.Stretch;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(ca, 0f), new GradientColorKey(cb, 1f) },
                      new[] { new GradientAlphaKey(0.16f, 0f), new GradientAlphaKey(0.16f, 1f) });   // silik: readable but never in the way
            link.colorGradient = g;
            link.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f || a == null || b == null) { Destroy(gameObject); return; }
            if (link != null)
            {
                Vector3 p0 = Chest(a), p1 = Chest(b);
                for (int i = 0; i < link.positionCount; i++)
                {
                    float k = i / (float)(link.positionCount - 1);
                    var p = Vector3.Lerp(p0, p1, k);
                    p.y += Mathf.Sin(k * Mathf.PI) * 0.25f + Mathf.Sin(Time.time * 2f + k * 6f) * 0.03f;   // a slow drift so it reads as a soul thread, not a laser
                    link.SetPosition(i, p);
                }
            }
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
