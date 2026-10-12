using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// The shared boat-and-island backdrop (local only, built once far away from the game): the main menu, the boarding
    /// lobby, the arrival at the start of a game and the cave-end crossing all use it. Callers pose the boat each frame.
    /// </summary>
    public class BoatScene : MonoBehaviour
    {
        public static BoatScene Instance { get; private set; }
        public const float DockZ = -18f, FarZ = 72f;
        static readonly Vector3 BoatPos = new Vector3(3000f, 0f, 400f);

        Material baseMat, glowMat;
        GameObject root;
        Transform boatT;
        Camera cam;
        bool fogSaved, fogWas;
        bool autoIdle;

        public bool Visible => root != null && root.activeSelf;

        public static BoatScene Ensure(Material baseMaterial, Material glowMaterial)
        {
            if (Instance == null)
            {
                var go = new GameObject("BoatScene");
                Instance = go.AddComponent<BoatScene>();
                Instance.baseMat = baseMaterial; Instance.glowMat = glowMaterial;
            }
            return Instance;
        }

        void OnDestroy()
        {
            if (fogSaved) RenderSettings.fog = fogWas;
            if (Instance == this) Instance = null;
        }

        public void Show()
        {
            if (root == null) Build();
            if (!fogSaved) { fogWas = RenderSettings.fog; fogSaved = true; }
            RenderSettings.fog = false; // the cave fog must not wash out the island
            root.SetActive(true);
            autoIdle = true;
        }

        public void Hide()
        {
            if (fogSaved) { RenderSettings.fog = fogWas; fogSaved = false; }
            if (root != null) root.SetActive(false);
        }

        void Update() { if (autoIdle && Visible) PoseIdle(Time.time); }

        // ---------------- poses ----------------

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void Place(float z, bool returning, Vector3 camLocal, float lookSway)
        {
            if (boatT == null || cam == null) return;
            float bob = Mathf.Sin(Time.time * 1.3f) * 0.12f;
            float roll = Mathf.Sin(Time.time * 0.9f) * 1.6f, pitch = Mathf.Sin(Time.time * 1.1f) * 0.8f;
            boatT.localPosition = new Vector3(3.5f, bob, z);
            boatT.localRotation = Quaternion.Euler(pitch, returning ? 180f : 0f, roll);
            cam.transform.position = boatT.TransformPoint(camLocal);
            Vector3 look = BoatPos + new Vector3(lookSway, 7.5f, -100f);
            cam.transform.rotation = Quaternion.LookRotation(look - cam.transform.position, Vector3.up);
        }

        /// <summary>Waiting at sea in front of the island (menu, boarding lobby).</summary>
        public void PoseIdle(float time) { Place(FarZ + 20f, true, new Vector3(0f, 2.4f, 3.0f), Mathf.Sin(time * 0.25f) * 12f); }

        /// <summary>Leaving the resort: leg 0..1, camera at the stern.</summary>
        public void PoseLeave(float leg) { autoIdle = false; Place(Mathf.Lerp(DockZ, FarZ, Smooth(leg)), false, new Vector3(0f, 2.3f, -3.4f), 0f); }

        /// <summary>Approaching the dock: leg 0..1, camera at the bow.</summary>
        public void PoseReturn(float leg)
        {
            autoIdle = false;
            leg = Mathf.Clamp01(leg);
            Place(Mathf.Lerp(FarZ + 20f, DockZ, 1f - Mathf.Pow(1f - leg, 2f)), true, new Vector3(0f, 2.4f, 3.0f), 0f);
        }

        // ---------------- building ----------------

        GameObject Prim(PrimitiveType type, string name, Vector3 local, Vector3 scale, Color color, Material m, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (m != null) r.material = new Material(m) { color = color }; else r.material.color = color;
            return go;
        }

        void Build()
        {
            root = new GameObject("BoatStudio");
            root.transform.SetParent(transform, false);
            root.transform.position = BoatPos;
            var t = root.transform;
            Material glow = glowMat != null ? glowMat : baseMat;

            Prim(PrimitiveType.Cube, "Sea", new Vector3(0, -0.15f, 0), new Vector3(1200, 0.2f, 1200), new Color(0.1f, 0.27f, 0.36f), baseMat, t);
            Prim(PrimitiveType.Cylinder, "Beach", new Vector3(0, -0.05f, -100f), new Vector3(100f, 0.1f, 100f), new Color(0.86f, 0.78f, 0.58f), baseMat, t);
            Prim(PrimitiveType.Sphere, "Island", new Vector3(0, -4f, -100f), new Vector3(90f, 26f, 90f), new Color(0.22f, 0.42f, 0.24f), baseMat, t);
            Prim(PrimitiveType.Cube, "Hotel", new Vector3(0, 11f, -100f), new Vector3(16f, 8f, 8f), new Color(0.96f, 0.9f, 0.78f), baseMat, t);
            Prim(PrimitiveType.Cube, "HotelRoof", new Vector3(0, 15.4f, -100f), new Vector3(17f, 0.8f, 9f), new Color(0.75f, 0.28f, 0.25f), baseMat, t);
            Prim(PrimitiveType.Cube, "HotelSign", new Vector3(0, 14.2f, -95.8f), new Vector3(9f, 1.6f, 0.3f), new Color(0.95f, 0.8f, 0.25f), glow, t);
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Cube, "Window" + i, new Vector3(-6f + i * 3f, 11f, -95.9f), new Vector3(1.2f, 1.6f, 0.2f), new Color(1f, 0.85f, 0.45f), glow, t);
            Prim(PrimitiveType.Cube, "Dock", new Vector3(0f, 0.45f, -39.5f), new Vector3(3f, 0.3f, 35f), new Color(0.45f, 0.32f, 0.2f), baseMat, t);
            for (int i = 0; i < 6; i++)
            {
                Prim(PrimitiveType.Cylinder, "Pole" + i, new Vector3(-1.4f, -0.2f, -23f - i * 6f), new Vector3(0.3f, 1.2f, 0.3f), new Color(0.3f, 0.2f, 0.12f), baseMat, t);
                Prim(PrimitiveType.Cylinder, "PoleR" + i, new Vector3(1.4f, -0.2f, -23f - i * 6f), new Vector3(0.3f, 1.2f, 0.3f), new Color(0.3f, 0.2f, 0.12f), baseMat, t);
            }
            float[] px = { -14f, -22f, 10f, 18f, 26f, -30f };
            float[] pz = { -52f, -60f, -54f, -58f, -66f, -72f };
            for (int i = 0; i < px.Length; i++)
            {
                Prim(PrimitiveType.Cylinder, "Trunk" + i, new Vector3(px[i], 3f, pz[i]), new Vector3(0.5f, 3f, 0.5f), new Color(0.45f, 0.32f, 0.2f), baseMat, t);
                Prim(PrimitiveType.Sphere, "Crown" + i, new Vector3(px[i], 6.4f, pz[i]), new Vector3(4.5f, 1.4f, 4.5f), new Color(0.2f, 0.5f, 0.22f), baseMat, t);
            }

            // The boat (heading +Z): hull, bow wedge, cabin, funnel, rails and a lantern.
            var boat = new GameObject("Boat").transform;
            boat.SetParent(t, false);
            boatT = boat;
            Prim(PrimitiveType.Cube, "Hull", new Vector3(0, 0.1f, 0), new Vector3(3.6f, 1.0f, 9f), new Color(0.9f, 0.9f, 0.88f), baseMat, boat);
            Prim(PrimitiveType.Cube, "Bow", new Vector3(0, 0.1f, 4.5f), new Vector3(2.5f, 1.0f, 2.5f), new Color(0.9f, 0.9f, 0.88f), baseMat, boat).transform.localRotation = Quaternion.Euler(0, 45, 0);
            Prim(PrimitiveType.Cube, "Stripe", new Vector3(0, 0.45f, 0), new Vector3(3.7f, 0.2f, 9.1f), new Color(0.8f, 0.3f, 0.28f), baseMat, boat);
            Prim(PrimitiveType.Cube, "Cabin", new Vector3(0, 1.5f, 0.6f), new Vector3(2.6f, 1.6f, 3f), new Color(0.95f, 0.94f, 0.9f), baseMat, boat);
            Prim(PrimitiveType.Cube, "CabinRoof", new Vector3(0, 2.4f, 0.6f), new Vector3(3f, 0.15f, 3.4f), new Color(0.8f, 0.3f, 0.28f), baseMat, boat);
            Prim(PrimitiveType.Cylinder, "Funnel", new Vector3(0, 3.0f, 0.2f), new Vector3(0.6f, 0.6f, 0.6f), new Color(0.25f, 0.25f, 0.3f), baseMat, boat);
            for (int i = 0; i < 6; i++)
            {
                float z = -4f + i * 1.6f;
                Prim(PrimitiveType.Cylinder, "RailL" + i, new Vector3(-1.7f, 1.0f, z), new Vector3(0.08f, 0.5f, 0.08f), new Color(0.8f, 0.8f, 0.8f), baseMat, boat);
                Prim(PrimitiveType.Cylinder, "RailR" + i, new Vector3(1.7f, 1.0f, z), new Vector3(0.08f, 0.5f, 0.08f), new Color(0.8f, 0.8f, 0.8f), baseMat, boat);
            }
            Prim(PrimitiveType.Cube, "SternRail", new Vector3(0, 1.4f, -4.4f), new Vector3(3.4f, 0.08f, 0.08f), new Color(0.8f, 0.8f, 0.8f), baseMat, boat);
            Prim(PrimitiveType.Cube, "Bench", new Vector3(0, 0.75f, -2.6f), new Vector3(2.4f, 0.2f, 0.7f), new Color(0.5f, 0.35f, 0.22f), baseMat, boat);
            var lamp = new GameObject("Lantern").AddComponent<Light>();
            lamp.transform.SetParent(boat, false);
            lamp.transform.localPosition = new Vector3(0, 2.3f, 3.2f);
            lamp.type = LightType.Point; lamp.range = 14f; lamp.intensity = 2f; lamp.color = new Color(1f, 0.82f, 0.5f);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(t, false);
            sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(1f, 0.82f, 0.62f);
            sun.transform.rotation = Quaternion.Euler(28f, 40f, 0f);

            var camGo = new GameObject("BoatCamera");
            camGo.transform.SetParent(t, false);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.95f, 0.72f, 0.55f);
            cam.fieldOfView = 60f;
            cam.depth = 100f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1500f;
        }
    }
}
