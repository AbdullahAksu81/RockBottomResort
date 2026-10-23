using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.UI
{
    /// <summary>
    /// Cosmetic character customization: name, suit colour and hard-hat colour (fixed palettes), with a rotating 3D preview.
    /// DrawPanel is embedded in the boarding lobby and shown modally from the Esc menu. Every change is applied and saved at once.
    /// </summary>
    public class AppearanceEditor : MonoBehaviour
    {
        public const float PanelW = 640f, PanelH = 470f;
        static readonly Vector3 PreviewPos = new Vector3(3000f, 0f, 900f);

        public static AppearanceEditor Instance { get; private set; }
        public static bool Modal { get; set; }
        /// <summary>True while the name field has keyboard focus (so hotkeys like [R] must be ignored).</summary>
        public static bool Typing { get; private set; }

        AvatarLook working;
        string nameText = "";
        Camera cam;
        RenderTexture rt;
        GameObject avatar, rig;
        string builtKey;
        int drawnFrame = -10;
        GUIStyle label, small;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; DestroyPreview(); }

        static PlayerAppearance Mine()
        {
            var nm = NetworkManager.Singleton;
            var po = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            return po != null ? po.GetComponent<PlayerAppearance>() : null;
        }

        void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            label.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            small.normal.textColor = new Color(0.85f, 0.88f, 0.92f);
        }

        void EnsurePreview()
        {
            if (rig == null)
            {
                rig = new GameObject("AvatarPreviewRig");
                rig.transform.position = PreviewPos;
                var cgo = new GameObject("PreviewCam");
                cgo.transform.SetParent(rig.transform, false);
                cgo.transform.localPosition = new Vector3(0f, 0.95f, 4.2f);
                cgo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                cam = cgo.AddComponent<Camera>();
                cam.enabled = false;
                cam.fieldOfView = 32f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.1f, 0.22f, 0.26f);
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
                rt = new RenderTexture(300, 400, 24) { name = "AvatarPreviewRT" };
                cam.targetTexture = rt;
                MakeLight(rig.transform, new Vector3(1.6f, 2.4f, 2.8f), new Color(1f, 0.96f, 0.9f), 9f, 7f);
                MakeLight(rig.transform, new Vector3(-2f, 1.2f, 2.2f), new Color(0.6f, 0.8f, 1f), 4f, 7f);
                MakeLight(rig.transform, new Vector3(0f, 2f, -2.5f), new Color(1f, 0.8f, 0.6f), 4f, 7f);
            }
        }

        static void MakeLight(Transform parent, Vector3 lp, Color c, float intensity, float range)
        {
            var go = new GameObject("PreviewLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        }

        void DestroyPreview()
        {
            if (rig != null) Destroy(rig);
            if (rt != null) { rt.Release(); Destroy(rt); }
            rig = null; rt = null; avatar = null; cam = null; builtKey = null;
        }

        void LateUpdate()
        {
            bool shown = Time.frameCount - drawnFrame <= 2;
            if (!shown) { if (rig != null) DestroyPreview(); return; }
            if (working == null || rig == null) return;
            string key = working.suit + "," + working.hat;
            if (key != builtKey)
            {
                builtKey = key;
                if (avatar != null) Destroy(avatar);
                avatar = RockBottom.Player.AvatarBuilder.Build(working.Copy(), PlayerAppearance.SharedMat, rig.transform);
            }
            if (avatar != null) avatar.transform.localRotation = Quaternion.Euler(0f, 160f + Time.unscaledTime * 38f, 0f);
            cam.Render();
        }

        void Apply()
        {
            var me = Mine();
            var l = working.Copy();
            l.name = AvatarLook.SanitizeName(nameText).Trim();
            if (me != null) me.OwnerSetLook(l, true); else { l.Clamp(); l.Save(); }
        }

        bool Swatches(string title, Color[] colors, ref int value, float x, ref float y, bool uniqueSuit = false)
        {
            GUI.Label(new Rect(x, y, 200f, 24f), title, label);
            y += 26f;
            bool changed = false;
            float sx = x;
            var me = Mine();
            ulong myId = me != null ? me.OwnerClientId : ulong.MaxValue;
            for (int i = 0; i < colors.Length; i++)
            {
                var r = new Rect(sx, y, 28f, 28f);
                bool taken = uniqueSuit && PlayerAppearance.SuitTaken(i, myId, false);   // another player already wears it
                var prev = GUI.color;
                GUI.color = i == value ? Color.white : new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, 34f, 34f), Texture2D.whiteTexture);
                GUI.color = taken ? new Color(colors[i].r, colors[i].g, colors[i].b, 0.25f) : colors[i];
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                if (taken) { GUI.color = new Color(1f, 1f, 1f, 0.9f); GUI.Label(new Rect(r.x, r.y, 28f, 28f), "X", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 18 }); }
                GUI.color = prev;
                if (!taken && GUI.Button(r, GUIContent.none, GUIStyle.none) && value != i) { value = i; changed = true; }
                sx += 34f;
            }
            y += 42f;
            return changed;
        }

        bool Choice(string title, string[] options, ref int value, float x, ref float y)
        {
            GUI.Label(new Rect(x, y, 120f, 30f), title, label);
            bool changed = false;
            if (GUI.Button(new Rect(x + 120f, y, 34f, 30f), "<")) { value = (value + options.Length - 1) % options.Length; changed = true; }
            var centered = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
            GUI.Label(new Rect(x + 156f, y, 140f, 30f), options[value], centered);
            if (GUI.Button(new Rect(x + 298f, y, 34f, 30f), ">")) { value = (value + 1) % options.Length; changed = true; }
            y += 40f;
            return changed;
        }

        /// <summary>Draws the editor inside the given rect (use PanelW x PanelH). Call from OnGUI.</summary>
        public static void DrawPanel(Rect area)
        {
            if (Instance != null) Instance.Draw(area);
        }

        void Draw(Rect area)
        {
            EnsureStyles();
            drawnFrame = Time.frameCount;
            if (working == null)
            {
                var me = Mine();
                working = AvatarLook.Load();
                if (me != null && me.Name.Value.Length > 0) working = me.CurrentLook();
                nameText = working.name;
            }
            EnsurePreview();

            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = prev;
            float x = area.x + 16f, y = area.y + 12f;
            GUI.Label(new Rect(x, y, 400f, 30f), "GUEST REGISTRATION", new GUIStyle(label) { fontSize = 22 });
            y += 40f;

            // preview on the left
            var pr = new Rect(x, y, 250f, 334f);
            if (rt != null) GUI.DrawTexture(pr, rt, ScaleMode.ScaleToFit, false);
            GUI.Label(new Rect(x, y + 338f, 250f, 40f), "Cosmetic only. Mr. Vale says everyone looks great.", small);

            // controls on the right
            float cx = x + 270f, cy = y;
            GUI.Label(new Rect(cx, cy, 200f, 24f), "Name", label);
            cy += 26f;
            GUI.SetNextControlName("nameField");
            string t = GUI.TextField(new Rect(cx, cy, 300f, 32f), nameText, AvatarLook.NameMax, new GUIStyle(GUI.skin.textField) { fontSize = 20 });
            Typing = GUI.GetNameOfFocusedControl() == "nameField";
            bool changed = false;
            if (t != nameText) { nameText = AvatarLook.SanitizeName(t); changed = true; }
            cy += 44f;
            changed |= Swatches("Suit  (" + AvatarLook.SuitNames[working.suit] + ")", AvatarLook.Suits, ref working.suit, cx, ref cy, true);
            changed |= Swatches("Hard hat  (" + AvatarLook.HatNames[working.hat] + ")", AvatarLook.Hats, ref working.hat, cx, ref cy);
            if (changed) Apply();
        }

        /// <summary>Called when the editor is left, so it reloads the saved look next time.</summary>
        public static void Reset() { if (Instance != null) Instance.working = null; Typing = false; }
    }
}
