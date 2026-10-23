using RockBottom.Core;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// The Sahte Misafir's "head gone" look (Monsters.md 8): the head and the hard hat vanish, a black smoke cloud and two glowing eyes sit where the head was.
    /// The head mesh is part of one skinned body, so the Head bone is scaled to nothing; the smoke and eyes hang on the Neck bone so they follow the animation.
    /// Put on the avatar root (or the animated model object). SetHeadless(false) restores the guest.
    /// </summary>
    public class FakeGuestVisual : MonoBehaviour
    {
        public bool Headless { get; private set; }
        Transform head, neck, hat;
        GameObject fx;

        void Find()
        {
            if (head != null) return;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "mixamorig:Head") head = t;
                else if (t.name == "mixamorig:Neck") neck = t;
                else if (t.name == "Hat") hat = t;
            }
        }

        public void SetHeadless(bool on)
        {
            Find();
            if (head == null || neck == null || on == Headless) return;
            Headless = on;
            if (hat != null) hat.gameObject.SetActive(!on);
            head.localScale = on ? Vector3.one * 0.0001f : Vector3.one;
            if (fx != null) { Destroy(fx); fx = null; }
            if (on) fx = MakeFx();
        }

        GameObject MakeFx()
        {
            var root = new GameObject("FakeGuestHeadFx").transform;
            root.SetParent(neck, true);
            root.position = head.position + Vector3.up * 0.08f * transform.lossyScale.y;   // the Head bone sits at the skull base: lift to where the face used to be
            root.rotation = transform.rotation;                    // eyes face where the guest faces

            // smoke: black, soft, slowly rising, stays behind when the body moves
            var smokeGo = new GameObject("Smoke"); smokeGo.transform.SetParent(root, false);
            var ps = smokeGo.AddComponent<ParticleSystem>();
            var main = ps.main; main.loop = true; main.startLifetime = 1.0f; main.startSpeed = 0.12f; main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.45f);
            main.startColor = new Color(0.12f, 0.12f, 0.14f, 1f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 90; main.gravityModifier = -0.02f;
            var em = ps.emission; em.rateOverTime = 55f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.09f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.black, 0f), new GradientColorKey(Color.black, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));   // grows, then shrinks away
            var pr = smokeGo.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = Resources.Load<Material>("Avatar/FakeGuestSmokeU") ?? ParticleFx.Soft();   // made by Tools > Characters > Build Fake Guest assets

            // two glowing eyes (unlit, so they glow in the dark cave)
            var eyeMat = Resources.Load<Material>("Avatar/FakeGuestEye");
            if (eyeMat == null) { eyeMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); eyeMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.25f)); }
            eyeMat = new Material(eyeMat); eyeMat.renderQueue = 3100; // draw after the smoke so it never covers the eyes
            for (int i = -1; i <= 1; i += 2)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(e.GetComponent<Collider>());
                e.name = i < 0 ? "EyeL" : "EyeR";
                e.transform.SetParent(root, false);
                e.transform.localPosition = new Vector3(0.055f * i, 0.04f, 0.09f);
                e.transform.localScale = new Vector3(0.05f, 0.032f, 0.03f);
                var er = e.GetComponent<MeshRenderer>(); er.sharedMaterial = eyeMat; er.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var light = new GameObject("EyeGlow"); light.transform.SetParent(root, false); light.transform.localPosition = new Vector3(0f, 0.04f, 0.2f);
            var l = light.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.3f); l.range = 2.2f; l.intensity = 0.8f;
            return root.gameObject;
        }

        void OnDestroy() { if (fx != null) Destroy(fx); }
    }
}
