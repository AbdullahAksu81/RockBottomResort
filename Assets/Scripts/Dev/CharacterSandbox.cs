using RockBottom.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Dev
{
    /// <summary>
    /// Dev-only character viewer (scene Assets/Scenes/CharacterTest.unity): change skin, outfit, face, hat and glasses live and
    /// inspect the model up close without starting the game. RMB orbit, MMB pan, wheel zoom, keys 1-4 camera presets,
    /// Space turntable, R reload the model (after re-exporting the FBX / rebuilding the prefab).
    /// </summary>
    public class CharacterSandbox : MonoBehaviour
    {
        public AvatarLook look = new AvatarLook { name = "Tester", skin = 0, outfit = 0, face = 2 };
        public Light sun;

        Camera cam;
        Material mat;
        GameObject[] avatars = new GameObject[0];
        bool compare, turntable;
        float yaw = 180f, pitch = 8f, dist = 3.2f, spin;
        Vector3 target = new Vector3(0f, 0.95f, 0f);
        float sunYaw = 150f;
        int bg = 2;
        Rect panel = new Rect(10, 10, 300, 10);
        Vector2 scroll;
        bool showParts = true, mirrorEyes = true, mirrorBrows = true;
        string savedMsg = "";
        static readonly Color[] Backs = { new Color(0.06f, 0.06f, 0.08f), new Color(0.92f, 0.92f, 0.92f), new Color(0.34f, 0.36f, 0.42f) };
        static readonly string[] BackNames = { "Dark", "Light", "Grey" };

        void Start()
        {
            cam = Camera.main;
            mat = PlayerAppearance.SharedMat;
            if (mat == null) mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Rebuild();
        }

        void Rebuild()
        {
            foreach (var a in avatars) if (a != null) Destroy(a);
            if (compare)
            {
                int[] skins = { 0, 2, 5 };
                avatars = new GameObject[3];
                for (int i = 0; i < 3; i++)
                {
                    var l = look.Copy(); l.skin = skins[i];
                    avatars[i] = RockBottom.Player.AvatarBuilder.Build(l, mat, transform);
                    avatars[i].transform.localPosition = new Vector3((i - 1) * 1.25f, 0f, 0f);
                }
            }
            else
            {
                avatars = new[] { RockBottom.Player.AvatarBuilder.Build(look.Copy(), mat, transform) };
            }
        }

        void Update()
        {
            if (cam == null) return;
            var mouse = Mouse.current; var kb = Keyboard.current;
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue(); mp.y = Screen.height - mp.y;
                bool overUi = panel.Contains(mp);
                Vector2 d = mouse.delta.ReadValue();
                if (!overUi)
                {
                    if (mouse.rightButton.isPressed) { yaw += d.x * 0.25f; pitch = Mathf.Clamp(pitch - d.y * 0.25f, -80f, 80f); }
                    if (mouse.middleButton.isPressed) target += (-cam.transform.right * d.x - cam.transform.up * d.y) * 0.0025f * dist;
                    float w = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(w) > 0.01f) dist = Mathf.Clamp(dist * (1f - Mathf.Sign(w) * 0.1f), 0.25f, 10f);
                }
            }
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) Preset(180f, 8f, 3.2f, 0.95f);
                if (kb.digit2Key.wasPressedThisFrame) Preset(180f, 0f, 0.9f, 1.55f);
                if (kb.digit3Key.wasPressedThisFrame) Preset(90f, 0f, 0.9f, 1.55f);
                if (kb.digit4Key.wasPressedThisFrame) Preset(0f, 8f, 3.2f, 0.95f);
                if (kb.spaceKey.wasPressedThisFrame) turntable = !turntable;
                if (kb.rKey.wasPressedThisFrame) Rebuild();
            }
            if (turntable) spin += 30f * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0f, spin, 0f);
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.position = target - rot * Vector3.forward * dist;
            cam.transform.rotation = rot;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backs[bg];
            cam.nearClipPlane = 0.02f;
            if (sun != null) sun.transform.rotation = Quaternion.Euler(35f, sunYaw, 0f);
        }

        void Preset(float y, float p, float d, float ty) { yaw = y; pitch = p; dist = d; target = new Vector3(0f, ty, 0f); }


        static float Slider(string label, float v, float min, float max, ref bool changed)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(44));
            float nv = GUILayout.HorizontalSlider(v, min, max);
            GUILayout.Label(nv.ToString("0.000"), GUILayout.Width(46));
            GUILayout.EndHorizontal();
            if (!Mathf.Approximately(nv, v)) changed = true;
            return nv;
        }

        void PartsGUI()
        {
            GUILayout.Space(8);
            showParts = GUILayout.Toggle(showParts, showParts ? "▼ Face parts: position / size" : "▶ Face parts: position / size", "Button");
            if (!showParts) return;
            var L = FaceLayout.Instance;
            GUILayout.BeginHorizontal();
            mirrorEyes = GUILayout.Toggle(mirrorEyes, "Mirror eyes");
            mirrorBrows = GUILayout.Toggle(mirrorBrows, "Mirror brows");
            GUILayout.EndHorizontal();
            GUILayout.Label("Offset in face-cell units (1 = whole face width, 0.31 m). Scale / rotation (deg) around each part's centre.");
            bool any = false; int edited = -1;
            for (int i = 0; i < FaceLayout.PartCount; i++)
            {
                var x = L.parts[i]; bool ch = false;
                GUILayout.Label(FaceLayout.PartNames[i]);
                x.offset.x = Slider("X", x.offset.x, -0.35f, 0.35f, ref ch);
                x.offset.y = Slider("Y", x.offset.y, -0.45f, 0.35f, ref ch);
                x.scale = Slider("Size", x.scale, 0.4f, 2f, ref ch);
                x.rotation = Slider("Rot", x.rotation, -45f, 45f, ref ch);
                if (GUILayout.Button("Reset " + FaceLayout.PartNames[i])) { L.ResetPart(i); x = L.parts[i]; ch = true; }
                L.parts[i] = x;
                if (ch) { any = true; edited = i; }
            }
            if (any)
            {
                if (mirrorEyes && (edited == 0 || edited == 1)) Mirror(L, edited, edited == 0 ? 1 : 0);
                if (mirrorBrows && (edited == 2 || edited == 3)) Mirror(L, edited, edited == 2 ? 3 : 2);
                L.Touch();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset all parts")) { L.ResetAll(); savedMsg = ""; }
            if (GUILayout.Button("Copy values")) { GUIUtility.systemCopyBuffer = Dump(L); savedMsg = "Copied to clipboard"; }
            GUILayout.EndHorizontal();
#if UNITY_EDITOR
            if (GUILayout.Button("SAVE layout to project (FaceLayout.asset)"))
            {
                UnityEditor.EditorUtility.SetDirty(L);
                UnityEditor.AssetDatabase.SaveAssets();
                savedMsg = "Saved to Assets/Resources/Avatar/FaceLayout.asset";
            }
#endif
            if (savedMsg.Length > 0) GUILayout.Label(savedMsg);
        }

        static void Mirror(FaceLayout L, int from, int to)
        {
            var f = L.parts[from];
            L.parts[to] = new FaceLayout.Xform { offset = new Vector2(-f.offset.x, f.offset.y), scale = f.scale, rotation = -f.rotation };
        }

        static string Dump(FaceLayout L)
        {
            var sb = new System.Text.StringBuilder("FaceLayout\n");
            for (int i = 0; i < FaceLayout.PartCount; i++)
            {
                var x = L.parts[i];
                sb.AppendFormat("{0}: offset=({1:0.000}, {2:0.000}) scale={3:0.000} rot={4:0.0}\n", FaceLayout.PartNames[i], x.offset.x, x.offset.y, x.scale, x.rotation);
            }
            return sb.ToString();
        }

        void OnGUI()
        {
            float s = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            panel = new Rect(10, 10, 300, Screen.height / s - 20);
            var scaledPanel = panel;
            GUILayout.BeginArea(panel, GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            bool dirty = false;

            GUILayout.Label("CHARACTER SANDBOX");
            GUILayout.Label("RMB orbit | MMB pan | wheel zoom\n1 body  2 face  3 profile  4 back | Space turntable | R reload");

            GUILayout.Space(6); GUILayout.Label("Skin");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < AvatarLook.Skins.Length; i++)
            {
                var old = GUI.backgroundColor; GUI.backgroundColor = AvatarLook.Skins[i];
                if (GUILayout.Button(look.skin == i ? "●" : " ", GUILayout.Height(28))) { look.skin = i; dirty = true; }
                GUI.backgroundColor = old;
            }
            GUILayout.EndHorizontal();
            bool c = GUILayout.Toggle(compare, "Compare 3 skins side by side");
            if (c != compare) { compare = c; dirty = true; }

            GUILayout.Space(6); GUILayout.Label("Outfit");
            for (int i = 0; i < AvatarLook.Outfits.Length; i++)
                if (GUILayout.Toggle(look.outfit == i, AvatarLook.Outfits[i], "Button") && look.outfit != i) { look.outfit = i; dirty = true; }

            GUILayout.Space(6); GUILayout.Label("Face  (" + GuestAvatarParts.FaceNames[look.face] + ")");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◀ prev")) { look.face = (look.face + GuestAvatarParts.FaceNames.Length - 1) % GuestAvatarParts.FaceNames.Length; dirty = true; }
            if (GUILayout.Button("next ▶")) { look.face = (look.face + 1) % GuestAvatarParts.FaceNames.Length; dirty = true; }
            GUILayout.EndHorizontal();
            int n = GuestAvatarParts.FaceNames.Length;
            for (int i = 0; i < n; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 2, n); j++)
                    if (GUILayout.Toggle(look.face == j, j + " " + GuestAvatarParts.FaceNames[j], "Button") && look.face != j) { look.face = j; dirty = true; }
                GUILayout.EndHorizontal();
            }

            PartsGUI();

            GUILayout.Space(6); GUILayout.Label("Hat");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < AvatarLook.Hats.Length; i++)
                if (GUILayout.Toggle(look.hat == i, AvatarLook.Hats[i], "Button") && look.hat != i) { look.hat = i; dirty = true; }
            GUILayout.EndHorizontal();
            GUILayout.Label("Glasses");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < AvatarLook.Glasses.Length; i++)
                if (GUILayout.Toggle(look.glasses == i, AvatarLook.Glasses[i], "Button") && look.glasses != i) { look.glasses = i; dirty = true; }
            GUILayout.EndHorizontal();

            GUILayout.Space(6); GUILayout.Label("Background");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Backs.Length; i++)
                if (GUILayout.Toggle(bg == i, BackNames[i], "Button")) bg = i;
            GUILayout.EndHorizontal();
            GUILayout.Label("Light direction");
            sunYaw = GUILayout.HorizontalSlider(sunYaw, 0f, 360f);

            GUILayout.Space(6);
            if (GUILayout.Button("Random look")) { look.skin = Random.Range(0, AvatarLook.Skins.Length); look.outfit = Random.Range(0, AvatarLook.Outfits.Length); look.face = Random.Range(0, GuestAvatarParts.FaceNames.Length); look.hat = Random.Range(0, AvatarLook.Hats.Length); look.glasses = Random.Range(0, AvatarLook.Glasses.Length); dirty = true; }
            if (GUILayout.Button("Reload model (R)")) dirty = true;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (dirty) Rebuild();
        }
    }
}
