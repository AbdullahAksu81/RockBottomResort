using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Muzzle flash for the guns: a flame tongue along the barrel (two crossed quads), a camera-facing starburst, a short point light, a few sparks and a puff of
    /// smoke. Everything is procedural (Tools/make_muzzle_flash.py textures in Resources/Fx/MuzzleFlash, shader RockBottom/MuzzleFx) and lives on one child of the
    /// "Muzzle" transform of the held gun, created on the first shot and reused. Call <see cref="Play"/> with that muzzle (or any transform at the barrel tip,
    /// +Z = firing direction) and a size (1 = revolver, ~1.8 = sawn-off).
    /// </summary>
    public class MuzzleFlash : MonoBehaviour
    {
        const string Dir = "Fx/MuzzleFlash/";
        const float FlashSeconds = 0.075f, LightSeconds = 0.11f;

        static Material addMat, atlasMat, puffMat;
        static Texture2D atlasTex;

        Mesh mesh; Color32[] colors = new Color32[12];
        Light glow; ParticleSystem sparks, smoke;
        Transform star;
        float t = 99f, size = 1f, spin; bool useStarA;
        Vector3[] verts = new Vector3[12];

        /// <summary>Fire the effect at <paramref name="muzzle"/> (+Z = along the barrel). Safe to call every shot.</summary>
        public static void Play(Transform muzzle, float size = 1f)
        {
            if (muzzle == null) return;
            var fx = muzzle.GetComponentInChildren<MuzzleFlash>(true);
            if (fx == null)
            {
                var go = new GameObject("MuzzleFx"); go.transform.SetParent(muzzle, false);
                fx = go.AddComponent<MuzzleFlash>(); fx.Build();
            }
            fx.Fire(size);
        }

        static void EnsureMaterials()
        {
            if (addMat != null) return;
            var sh = Shader.Find("RockBottom/MuzzleFx");
            if (sh == null) { Debug.LogWarning("[MuzzleFlash] shader RockBottom/MuzzleFx not found"); sh = Shader.Find("Sprites/Default"); }
            atlasTex = Resources.Load<Texture2D>(Dir + "flash_atlas");
            addMat = new Material(sh) { name = "MuzzleSparks", mainTexture = Resources.Load<Texture2D>(Dir + "spark") }; addMat.SetFloat("_DstBlend", 1f);
            atlasMat = new Material(sh) { name = "MuzzleFlash", mainTexture = atlasTex }; atlasMat.SetFloat("_DstBlend", 1f);
            puffMat = new Material(sh) { name = "MuzzleSmoke", mainTexture = Resources.Load<Texture2D>(Dir + "puff") }; puffMat.SetFloat("_DstBlend", 10f);
        }

        void Build()
        {
            EnsureMaterials();
            // flame tongue: two crossed quads along +Z (verts 0-7) ; starburst: one quad (8-11, rebuilt facing the camera each frame)
            mesh = new Mesh { name = "MuzzleFlashMesh" }; mesh.MarkDynamic();
            var uv = new Vector2[12];
            for (int q = 0; q < 2; q++)                                  // tongue cell B: x 0.5..1 (base -> tip), y 0.5..1
            {
                int i = q * 4;
                uv[i] = new Vector2(0.5f, 0.5f); uv[i + 1] = new Vector2(0.5f, 1f); uv[i + 2] = new Vector2(1f, 1f); uv[i + 3] = new Vector2(1f, 0.5f);
            }
            var tris = new int[18];
            for (int q = 0; q < 3; q++) { int i = q * 4, k = q * 6; tris[k] = i; tris[k + 1] = i + 1; tris[k + 2] = i + 2; tris[k + 3] = i; tris[k + 4] = i + 2; tris[k + 5] = i + 3; }
            mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris; mesh.colors32 = colors;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            var mf = gameObject.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
            var mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = atlasMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;

            var lg = new GameObject("Glow"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0, 0, 0.06f);
            glow = lg.AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1f, 0.66f, 0.28f); glow.shadows = LightShadows.None; glow.enabled = false;

            sparks = MakeParticles("Sparks", addMat, 12, true);
            smoke = MakeParticles("Smoke", puffMat, 4, false);
            gameObject.SetActive(false);
        }

        ParticleSystem MakeParticles(string name, Material mat, int max, bool spark)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = spark ? 16f : 9f; sh.radius = 0.006f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            if (spark) g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            else g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.18f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, spark ? AnimationCurve.Linear(0f, 1f, 1f, 0.2f) : AnimationCurve.Linear(0f, 0.55f, 1f, 1.6f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat;
            if (spark) { r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2.2f; r.velocityScale = 0.06f; }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        void Fire(float s)
        {
            size = Mathf.Max(0.2f, s); t = 0f; useStarA = Random.value < 0.5f; spin = Random.Range(0f, 360f);
            gameObject.SetActive(true);
            var sc = sparks.main; sc.startLifetime = new ParticleSystem.MinMaxCurve(0.10f, 0.22f); sc.startSpeed = new ParticleSystem.MinMaxCurve(1.6f * size, 3.6f * size);
            sc.startSize = new ParticleSystem.MinMaxCurve(0.012f * size, 0.022f * size); sc.gravityModifier = 0.35f;
            sparks.Emit(Mathf.RoundToInt(Random.Range(5, 9) * (0.7f + 0.5f * size)));
            var mc = smoke.main; mc.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.9f); mc.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            mc.startSize = new ParticleSystem.MinMaxCurve(0.05f * size, 0.10f * size); mc.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); mc.gravityModifier = -0.04f;
            smoke.Emit(Random.Range(2, 4));
            glow.range = 3.5f + 2.2f * size; glow.intensity = 2.6f * (0.8f + 0.5f * size); glow.enabled = true;
            UpdateMesh(0f);
        }

        void LateUpdate()
        {
            if (t > 5f) return;
            t += Time.deltaTime;
            if (t < FlashSeconds) UpdateMesh(t / FlashSeconds); else if (mesh != null) { GetComponent<MeshRenderer>().enabled = false; }
            if (t < LightSeconds) { glow.intensity = Mathf.Lerp(glow.intensity, 0f, Time.deltaTime / (LightSeconds - t + 1e-4f) * 1.5f); } else glow.enabled = false;
            if (t > 1.4f) { t = 99f; gameObject.SetActive(false); }                // smoke has faded
        }

        void UpdateMesh(float k)
        {
            GetComponent<MeshRenderer>().enabled = true;
            float L = (0.26f + 0.06f * Random.value) * size * Mathf.Lerp(0.55f, 1.05f, Mathf.Sqrt(k));      // flame tongue length, grows fast
            float W = 0.075f * size;
            // tongue quads: (0,0,0)->(0,0,L), half-width W in X (quad 0) and Y (quad 1)
            verts[0] = new Vector3(0, -W, 0); verts[1] = new Vector3(0, W, 0); verts[2] = new Vector3(0, W, L); verts[3] = new Vector3(0, -W, L);
            verts[4] = new Vector3(-W, 0, 0); verts[5] = new Vector3(W, 0, 0); verts[6] = new Vector3(W, 0, L); verts[7] = new Vector3(-W, 0, L);
            // starburst: faces the camera, rotated randomly around the view axis, sits a bit in front of the muzzle
            var cam = Camera.main; Vector3 right = cam != null ? transform.InverseTransformDirection(cam.transform.right) : Vector3.right, up = cam != null ? transform.InverseTransformDirection(cam.transform.up) : Vector3.up;
            var rot = Quaternion.AngleAxis(spin, cam != null ? transform.InverseTransformDirection(cam.transform.forward) : Vector3.forward);
            right = rot * right; up = rot * up;
            float S = 0.17f * size * Mathf.Lerp(0.8f, 1.15f, k), z = 0.03f * size; var c = new Vector3(0, 0, z);
            verts[8] = c - right * S - up * S; verts[9] = c - right * S + up * S; verts[10] = c + right * S + up * S; verts[11] = c + right * S - up * S;
            var uv = mesh.uv;
            float x0 = 0f, y0 = useStarA ? 0.5f : 0f;                                                       // A: cell (0,0) top-left -> y 0.5..1 ; C: cell (0,1) -> y 0..0.5
            uv[8] = new Vector2(x0, y0); uv[9] = new Vector2(x0, y0 + 0.5f); uv[10] = new Vector2(x0 + 0.5f, y0 + 0.5f); uv[11] = new Vector2(x0 + 0.5f, y0);
            mesh.uv = uv;
            float a = Mathf.Clamp01(1.15f - k * 1.05f);                                                      // fades over the flash time
            byte b = (byte)(255 * a); for (int i = 0; i < 12; i++) colors[i] = new Color32(255, 255, 255, b);
            mesh.vertices = verts; mesh.colors32 = colors;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
