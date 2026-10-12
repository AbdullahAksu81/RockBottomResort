using RockBottom.Player;
using RockBottom.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Core
{
    /// <summary>
    /// Cave wrap-up (GDD 3.22 / 8.x): after the last floor of a cave is done and the team has gone to bed, the evening
    /// does not roll straight into the next cave. Phase 1: Employee Evaluation (personal, help + loyalty).
    /// Phase 2: Buck interlude (a small silhouette scene, subtitles). Then the next cave starts.
    /// The host advances with [Enter]; the interlude also ends by itself. Visuals are built locally on each client.
    /// </summary>
    public class CaveWrapUp : NetworkBehaviour
    {
        public const byte None = 0, Evaluation = 1, Interlude = 2, Boat = 3;
        public static CaveWrapUp Instance { get; private set; }
        public static bool Active => Instance != null && Instance.Phase.Value != None;

        [SerializeField] Material baseMat;
        [SerializeField] Material glowMat;

        public NetworkVariable<byte> Phase = new NetworkVariable<byte>(None);
        public NetworkVariable<int> CaveNo = new NetworkVariable<int>(1);

        float phaseStart;          // local time the current phase began
        float serverPhaseStart;
        GameObject studio;
        Camera studioCam;
        Light machineLight;
        Transform machine;
        GUIStyle titleStyle, textStyle, smallStyle, subStyle;

        const float TypeSpeed = 32f, LineHold = 1.8f, EvalAutoSeconds = 90f;

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; Cleanup(); base.OnDestroy(); }

        public override void OnNetworkSpawn() { Phase.OnValueChanged += OnPhase; }
        public override void OnNetworkDespawn() { Phase.OnValueChanged -= OnPhase; }

        void OnPhase(byte prev, byte cur)
        {
            phaseStart = Time.time;
            if (cur == Interlude) BuildStudio();
            else if (cur == Boat) BuildBoat();
            else Cleanup();
        }

        // ---------------- server ----------------

        public void ServerBegin()
        {
            if (!IsServer || Phase.Value != None) return;
            CaveNo.Value = CaveProgress.Instance != null ? CaveProgress.Instance.Cave.Value : 1;
            serverPhaseStart = Time.time;
            Phase.Value = Evaluation;
        }

        void Advance()
        {
            serverPhaseStart = Time.time;
            if (Phase.Value == Evaluation) Phase.Value = Interlude;
            else if (Phase.Value == Interlude) Phase.Value = Boat;
            else if (Phase.Value == Boat)
            {
                Phase.Value = None;
                if (DayManager.Instance != null) DayManager.Instance.ServerWrapUpDone();
            }
        }

        void Update()
        {
            if (Phase.Value == Interlude && studio != null) AnimateStudio();
            else if (Phase.Value == Boat && studio != null) AnimateBoat();
            if (!IsServer || Phase.Value == None) return;
            if (DevPanel.Open) return;
            float t = Time.time - serverPhaseStart;
            bool enter = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
            if (Phase.Value == Evaluation && (enter || t > EvalAutoSeconds)) Advance();
            else if (Phase.Value == Interlude && (enter || t > SceneSeconds() + 3f)) Advance();
            else if (Phase.Value == Boat && (enter || t > BoatSeconds + 2f)) Advance();
        }

        // ---------------- evaluation ----------------

        public static int HelpScore(PlayerStats s) => s.CaveRevives.Value * 3 + s.CaveParts.Value + s.CaveGifts.Value;

        public static int LoyaltyPercent(PlayerStats s) => s.CaveDays.Value > 0 ? Mathf.RoundToInt(100f * s.CaveCompleteDays.Value / s.CaveDays.Value) : 0;

        /// <summary>Personal title from this cave's numbers; "best help" and "best earner" are relative to the team.</summary>
        public static string Title(PlayerStats me, PlayerLedger led, out string buckLine)
        {
            int help = HelpScore(me), myCollected = me.CaveCollected.Value;
            bool topHelp = help >= 6, topEarn = myCollected > 0;
            foreach (var o in Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None))
            {
                if (o == me) continue;
                if (HelpScore(o) >= help) topHelp = false;
                if (o.CaveCollected.Value >= myCollected) topEarn = false;
            }
            int debt = led != null ? led.Debt.Value : 0;
            int loyal = LoyaltyPercent(me);
            if (topHelp) { buckLine = "Selflessness is a wonderful quality. I have noted it. For reasons."; return "Team Player"; }
            if (loyal >= 80 && debt == 0) { buckLine = "Always on time, always in good standing. You are the reason we have a loyalty program."; return "Loyal Guest"; }
            if (debt > 0 && loyal < 50) { buckLine = "Your balance is... flexible. Please do not leave the property."; return "Valued Debtor"; }
            if (topEarn) { buckLine = "Top earner of the cave. Your reward: a bigger list."; return "Employee of the Cave"; }
            buckLine = "A guest. Truly, one of the guests we have had.";
            return "Guest";
        }

        // ---------------- interlude text ----------------

        static string[] Lines(int cave)
        {
            switch (Mathf.Min(cave, 4))
            {
                case 1: return new[]
                {
                    "Ah, the guests are back from the caves. Splendid.",
                    "Please ignore the noise. That is just the renovation.",
                    "Everything you carried down is being put to good use. Very good use.",
                    "Your next stay is being prepared. Enjoy your stay. Indefinitely."
                };
                case 2: return new[]
                {
                    "Welcome back, valued guests. The numbers look wonderful.",
                    "The renovation is coming along. It is a rather... ambitious renovation.",
                    "No, you may not see it. It is a surprise.",
                    "Rest well. Enjoy your stay. Indefinitely."
                };
                case 3: return new[]
                {
                    "I will be honest with you. I do not often say that.",
                    "The project is larger than the brochure suggested. Do not worry about it.",
                    "You are doing wonderfully. Your contribution has been... decisive.",
                    "Enjoy your stay. Indefinitely."
                };
                default: return new[]
                {
                    "Look at that. We are almost there, you and I.",
                    "The resort is nearly finished. Nearly.",
                    "Please keep up the good work. It really is not optional anymore.",
                    "Enjoy your stay. Indefinitely."
                };
            }
        }

        float SceneSeconds()
        {
            float t = 2f;
            foreach (var l in Lines(CaveNo.Value)) t += l.Length / TypeSpeed + LineHold;
            return t;
        }

        // ---------------- local visuals: the studio ----------------

        static readonly Vector3 StudioPos = new Vector3(3000f, 0f, 0f);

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

        void BuildStudio()
        {
            Cleanup();
            studio = new GameObject("BuckStudio");
            studio.transform.position = StudioPos;
            var t = studio.transform;
            int stage = Mathf.Clamp(CaveNo.Value, 1, 5);

            Prim(PrimitiveType.Cube, "Floor", new Vector3(0, -0.1f, 0), new Vector3(16, 0.2f, 16), new Color(0.12f, 0.12f, 0.14f), baseMat, t);
            Prim(PrimitiveType.Cube, "BackWall", new Vector3(0, 3f, 7f), new Vector3(16, 6.2f, 0.3f), new Color(0.16f, 0.17f, 0.2f), baseMat, t);
            Prim(PrimitiveType.Cube, "SideWallL", new Vector3(-8f, 3f, 0), new Vector3(0.3f, 6.2f, 16), new Color(0.14f, 0.15f, 0.18f), baseMat, t);
            Prim(PrimitiveType.Cube, "SideWallR", new Vector3(8f, 3f, 0), new Vector3(0.3f, 6.2f, 16), new Color(0.14f, 0.15f, 0.18f), baseMat, t);

            // The machine: a hull that gets more complete (more rings and fins) every cave.
            var mr = new GameObject("Machine").transform;
            mr.SetParent(t, false);
            mr.localPosition = new Vector3(0f, 0f, 3.5f);
            machine = mr;
            Prim(PrimitiveType.Cube, "Base", new Vector3(0, 0.2f, 0), new Vector3(5.5f, 0.4f, 3.5f), new Color(0.2f, 0.2f, 0.24f), baseMat, mr);
            Prim(PrimitiveType.Sphere, "Hull", new Vector3(0, 1.6f, 0), new Vector3(3.2f, 2.2f, 2.2f), new Color(0.28f, 0.3f, 0.34f), baseMat, mr);
            for (int i = 0; i < stage; i++)
            {
                float x = -2.2f + i * (4.4f / Mathf.Max(1, 4));
                Prim(PrimitiveType.Cylinder, "Ring" + i, new Vector3(x, 1.6f, 0), new Vector3(0.12f, 1.2f + 0.1f * i, 1.2f + 0.1f * i), new Color(0.3f, 1f, 0.7f), glowMat != null ? glowMat : baseMat, mr).transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            if (stage >= 3) Prim(PrimitiveType.Cube, "FinL", new Vector3(-2.1f, 1.2f, 0), new Vector3(0.25f, 1.4f, 1.6f), new Color(0.25f, 0.27f, 0.3f), baseMat, mr).transform.localRotation = Quaternion.Euler(0, 0, 18);
            if (stage >= 3) Prim(PrimitiveType.Cube, "FinR", new Vector3(2.1f, 1.2f, 0), new Vector3(0.25f, 1.4f, 1.6f), new Color(0.25f, 0.27f, 0.3f), baseMat, mr).transform.localRotation = Quaternion.Euler(0, 0, -18);
            if (stage >= 4) Prim(PrimitiveType.Sphere, "Dome", new Vector3(0, 2.9f, 0), new Vector3(1.4f, 0.8f, 1.2f), new Color(0.3f, 1f, 0.7f), glowMat != null ? glowMat : baseMat, mr);

            var lightGo = new GameObject("MachineLight");
            lightGo.transform.SetParent(mr, false);
            lightGo.transform.localPosition = new Vector3(0, 2.2f, -1.5f);
            machineLight = lightGo.AddComponent<Light>();
            machineLight.type = LightType.Point; machineLight.range = 9f; machineLight.intensity = 3f; machineLight.color = new Color(0.4f, 1f, 0.75f);

            // Buck: a silhouette seen from behind, one arm raised toward the machine. No face until the reveal.
            var buck = new GameObject("Buck").transform;
            buck.SetParent(t, false);
            buck.localPosition = new Vector3(-1.2f, 0f, 1.2f);
            Color dark = new Color(0.03f, 0.03f, 0.04f);
            Prim(PrimitiveType.Capsule, "Body", new Vector3(0, 1f, 0), new Vector3(0.7f, 1f, 0.5f), dark, baseMat, buck);
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0, 2.2f, 0), new Vector3(0.45f, 0.5f, 0.45f), dark, baseMat, buck);
            Prim(PrimitiveType.Capsule, "Arm", new Vector3(0.55f, 1.6f, 0.35f), new Vector3(0.18f, 0.55f, 0.18f), dark, baseMat, buck).transform.localRotation = Quaternion.Euler(70, 0, -20);

            var key = new GameObject("KeyLight").AddComponent<Light>();
            key.transform.SetParent(t, false);
            key.transform.localPosition = new Vector3(2f, 4f, -3f);
            key.type = LightType.Point; key.range = 16f; key.intensity = 1.2f; key.color = new Color(1f, 0.85f, 0.6f);

            var camGo = new GameObject("StudioCamera");
            camGo.transform.SetParent(t, false);
            studioCam = camGo.AddComponent<Camera>();
            studioCam.clearFlags = CameraClearFlags.SolidColor;
            studioCam.backgroundColor = Color.black;
            studioCam.fieldOfView = 55f;
            studioCam.depth = 100f;
            studioCam.nearClipPlane = 0.1f;
        }

        void AnimateStudio()
        {
            float t = Time.time - phaseStart;
            float k = Mathf.Clamp01(t / Mathf.Max(1f, SceneSeconds()));
            if (studioCam != null)
            {
                studioCam.transform.position = StudioPos + Vector3.Lerp(new Vector3(-2.2f, 1.9f, -5.5f), new Vector3(-0.4f, 1.8f, -2.4f), k);
                studioCam.transform.LookAt(StudioPos + new Vector3(0f, 1.7f, 3.5f));
            }
            if (machineLight != null) machineLight.intensity = 2.6f + Mathf.Sin(Time.time * 2.2f) * 0.8f;
            if (machine != null) machine.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 1.1f) * 0.03f, 3.5f);
        }


        // ---------------- boat crossing (cinematic): leave the island, come back ----------------

        const float LegSeconds = 12f, FadeSeconds = 1.2f, CardSeconds = 2.2f;
        const float BoatSeconds = LegSeconds * 2f + FadeSeconds * 2f + CardSeconds;
        static readonly Vector3 BoatPos = new Vector3(3000f, 0f, 400f);
        const float DockZ = -18f, FarZ = 72f;
        Transform boatT;
        bool fogSaved, fogWas;

        void BuildBoat()
        {
            Cleanup();
            fogWas = RenderSettings.fog; fogSaved = true;
            RenderSettings.fog = false; // the cave fog must not wash out the island
            studio = new GameObject("BoatStudio");
            studio.transform.position = BoatPos;
            var t = studio.transform;

            Prim(PrimitiveType.Cube, "Sea", new Vector3(0, -0.15f, 0), new Vector3(1200, 0.2f, 1200), new Color(0.1f, 0.27f, 0.36f), baseMat, t);
            // Island, beach, hotel on the hill, dock, palms.
            Prim(PrimitiveType.Cylinder, "Beach", new Vector3(0, -0.05f, -100f), new Vector3(100f, 0.1f, 100f), new Color(0.86f, 0.78f, 0.58f), baseMat, t);
            Prim(PrimitiveType.Sphere, "Island", new Vector3(0, -4f, -100f), new Vector3(90f, 26f, 90f), new Color(0.22f, 0.42f, 0.24f), baseMat, t);
            Prim(PrimitiveType.Cube, "Hotel", new Vector3(0, 11f, -100f), new Vector3(16f, 8f, 8f), new Color(0.96f, 0.9f, 0.78f), baseMat, t);
            Prim(PrimitiveType.Cube, "HotelRoof", new Vector3(0, 15.4f, -100f), new Vector3(17f, 0.8f, 9f), new Color(0.75f, 0.28f, 0.25f), baseMat, t);
            Prim(PrimitiveType.Cube, "HotelSign", new Vector3(0, 14.2f, -95.8f), new Vector3(9f, 1.6f, 0.3f), new Color(0.95f, 0.8f, 0.25f), glowMat != null ? glowMat : baseMat, t);
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Cube, "Window" + i, new Vector3(-6f + i * 3f, 11f, -95.9f), new Vector3(1.2f, 1.6f, 0.2f), new Color(1f, 0.85f, 0.45f), glowMat != null ? glowMat : baseMat, t);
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
            studioCam = camGo.AddComponent<Camera>();
            studioCam.clearFlags = CameraClearFlags.SolidColor;
            studioCam.backgroundColor = new Color(0.95f, 0.72f, 0.55f);
            studioCam.fieldOfView = 60f;
            studioCam.depth = 100f;
            studioCam.nearClipPlane = 0.1f;
            studioCam.farClipPlane = 1500f;
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void AnimateBoat()
        {
            if (boatT == null || studioCam == null) return;
            float t = Time.time - phaseStart;
            bool leaving = t < LegSeconds + FadeSeconds;
            float leg = leaving ? Mathf.Clamp01(t / LegSeconds) : Mathf.Clamp01((t - (LegSeconds + FadeSeconds * 2f + CardSeconds)) / LegSeconds);
            float bob = Mathf.Sin(Time.time * 1.3f) * 0.12f;
            float roll = Mathf.Sin(Time.time * 0.9f) * 1.6f, pitch = Mathf.Sin(Time.time * 1.1f) * 0.8f;
            float z = leaving ? Mathf.Lerp(DockZ, FarZ, Ease(leg)) : Mathf.Lerp(FarZ + 20f, DockZ, 1f - Mathf.Pow(1f - leg, 2f));
            boatT.localPosition = new Vector3(3.5f, bob, z);
            boatT.localRotation = Quaternion.Euler(pitch, leaving ? 0f : 180f, roll);
            // Leaving: stand at the stern and watch the resort shrink. Returning: stand at the bow and watch it grow.
            Vector3 camLocal = leaving ? new Vector3(0f, 2.3f, -3.4f) : new Vector3(0f, 2.4f, 3.0f);
            studioCam.transform.position = boatT.TransformPoint(camLocal);
            Vector3 look = BoatPos + new Vector3(0f, 7.5f, -100f);
            studioCam.transform.rotation = Quaternion.LookRotation(look - studioCam.transform.position, Vector3.up);
        }

        static readonly string[] BoatLines =
        {
            "Attention, guests: complimentary transportation is now leaving the resort. Please remain seated. Do not look back.",
            "The resort wishes you a pleasant journey.",
            "Welcome back! We missed you. Your room has been kept exactly as you left it. Mostly.",
            "Enjoy your stay. Indefinitely."
        };

        void DrawBoat(bool host)
        {
            float t = Time.time - phaseStart;
            float tCard = LegSeconds + FadeSeconds;           // fade-out starts
            float tBack = LegSeconds + FadeSeconds * 2f + CardSeconds; // second leg starts
            string line = null; float lineT = 0f;
            if (t > 1.5f && t < 6.8f) { line = BoatLines[0]; lineT = t - 1.5f; }
            else if (t >= 7.2f && t < tCard) { line = BoatLines[1]; lineT = t - 7.2f; }
            else if (t > tBack + 1.5f && t < tBack + 6.8f) { line = BoatLines[2]; lineT = t - tBack - 1.5f; }
            else if (t >= tBack + 7.2f) { line = BoatLines[3]; lineT = t - tBack - 7.2f; }

            float w = Mathf.Min(1100f, Screen.width - 80f);
            var prev = GUI.color;
            if (line != null)
            {
                string shown = line.Substring(0, Mathf.Clamp(Mathf.FloorToInt(lineT * 45f), 0, line.Length));
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect((Screen.width - w) * 0.5f - 10f, Screen.height - 190f, w + 20f, 130f), Texture2D.whiteTexture);
                GUI.color = prev;
                GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 185f, w, 30f), "BOAT PA", new GUIStyle(smallStyle) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter });
                GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 155f, w, 90f), shown, subStyle);
            }
            // Fade to black between the two crossings, with a title card.
            float a = 0f;
            if (t >= tCard && t < tCard + FadeSeconds) a = (t - tCard) / FadeSeconds;
            else if (t >= tCard + FadeSeconds && t < tBack - FadeSeconds) a = 1f;
            else if (t >= tBack - FadeSeconds && t < tBack) a = 1f - (t - (tBack - FadeSeconds)) / FadeSeconds;
            if (t < 0.8f) a = Mathf.Max(a, 1f - t / 0.8f);
            if (a > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, a);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;
                if (t >= tCard + FadeSeconds * 0.5f && t < tBack - FadeSeconds * 0.5f)
                    GUI.Label(new Rect(0, Screen.height * 0.42f, Screen.width, 60f), "Returning to Rock Bottom Resort...", titleStyle);
            }
            GUI.Label(new Rect(0, Screen.height - 40f, Screen.width, 30f), host ? "Host: [Enter] skips." : "", new GUIStyle(smallStyle) { alignment = TextAnchor.UpperCenter });
        }

        void Cleanup()
        {
            if (fogSaved) { RenderSettings.fog = fogWas; fogSaved = false; }
            if (studio != null) Destroy(studio);
            studio = null; studioCam = null; machine = null; machineLight = null; boatT = null;
        }

        // ---------------- GUI ----------------

        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
            titleStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            textStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            smallStyle.normal.textColor = new Color(0.8f, 0.85f, 0.9f);
            subStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.UpperCenter };
            subStyle.normal.textColor = Color.white;
        }

        void OnGUI()
        {
            if (Phase.Value == None) return;
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return;
            EnsureStyles();
            bool host = nm.IsServer;
            if (Phase.Value == Evaluation) DrawEvaluation(nm, host);
            else if (Phase.Value == Interlude) DrawInterlude(host);
            else DrawBoat(host);
        }

        void DrawEvaluation(NetworkManager nm, bool host)
        {
            var prev = GUI.color;
            GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.96f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Label(new Rect(0, 30, Screen.width, 50), $"EMPLOYEE EVALUATION  -  CAVE {CaveNo.Value}", titleStyle);
            GUI.Label(new Rect(0, 80, Screen.width, 30), "Mr. Vale has reviewed your stay.", new GUIStyle(smallStyle) { alignment = TextAnchor.UpperCenter });

            float w = Mathf.Min(900f, Screen.width - 60f), x = (Screen.width - w) * 0.5f, y = 130f;
            ulong me = nm.LocalClientId;
            var all = Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.InstanceID);
            // The local player first.
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var s in all)
                {
                    bool mine = s.OwnerClientId == me;
                    if ((pass == 0) != mine) continue;
                    var led = s.GetComponent<PlayerLedger>();
                    string line;
                    string title = Title(s, led, out line);
                    string who = mine ? "YOU" : "PLAYER " + s.OwnerClientId;
                    string body =
                        $"{who}:  \"{title}\"\n" +
                        $"Earnings ${s.CaveCollected.Value}   |   Help {HelpScore(s)} (revives {s.CaveRevives.Value}, part units {s.CaveParts.Value}, gifts {s.CaveGifts.Value})\n" +
                        $"Loyalty {LoyaltyPercent(s)}% ({s.CaveCompleteDays.Value}/{s.CaveDays.Value} lists completed)   |   Debt ${(led != null ? led.Debt.Value : 0)}\n" +
                        $"\"{line}\"  - Mr. Vale";
                    float h = mine ? 130f : 112f;
                    GUI.color = new Color(1f, 1f, 1f, mine ? 0.14f : 0.07f);
                    GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
                    GUI.color = prev;
                    var st = mine ? textStyle : smallStyle;
                    GUI.Label(new Rect(x + 14f, y + 6f, w - 28f, h - 8f), body, st);
                    y += h + 10f;
                    if (y > Screen.height - 90f) break;
                }
            }
            string hint = host ? "Host: [Enter] to continue." : "Waiting for the host to continue...";
            GUI.Label(new Rect(0, Screen.height - 50f, Screen.width, 30), hint, new GUIStyle(smallStyle) { alignment = TextAnchor.UpperCenter });
        }

        void DrawInterlude(bool host)
        {
            float t = Time.time - phaseStart - 1.2f;
            var lines = Lines(CaveNo.Value);
            string shown = "";
            for (int i = 0; i < lines.Length; i++)
            {
                float typeTime = lines[i].Length / TypeSpeed;
                if (t < 0f) break;
                if (t <= typeTime) { shown = lines[i].Substring(0, Mathf.Clamp(Mathf.FloorToInt(t * TypeSpeed), 0, lines[i].Length)); break; }
                if (t <= typeTime + LineHold) { shown = lines[i]; break; }
                t -= typeTime + LineHold;
            }
            float w = Mathf.Min(1100f, Screen.width - 80f);
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect((Screen.width - w) * 0.5f - 10f, Screen.height - 190f, w + 20f, 130f), Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 185f, w, 30f), "MR. VALE", new GUIStyle(smallStyle) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter });
            GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 155f, w, 90f), shown, subStyle);
            GUI.Label(new Rect(0, Screen.height - 40f, Screen.width, 30f), host ? "Host: [Enter] skips." : "", new GUIStyle(smallStyle) { alignment = TextAnchor.UpperCenter });
        }
    }
}
