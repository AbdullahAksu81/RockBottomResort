using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.UI
{
    /// <summary>Test scene: F4 opens a panel that plays any Hazmat animation on any player or dummy, one by one.</summary>
    public class AnimTestPanel : MonoBehaviour
    {
        public static readonly string[] States = { "Walk", "Run", "Crouch", "Fall", "Jump", "Die", "Dance1", "Dance2", "Dance3", "RifleIdle", "RifleWalk", "RifleRun", "RifleCrouchWalk" };
        int fakeNumber;
        public static readonly string[] Triggers = { "Swing", "Hit" };

        public static bool Open;
        int target;
        Vector2 scroll;
        GUIStyle btn, hdr;

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame)
            {
                Open = !Open;
                if (Open) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                else if (!DevPanel.Open && (!MonsterTestPanel.Open || FindAnyObjectByType<MonsterTestPanel>() == null)) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            }
            if (Open && (Cursor.lockState != CursorLockMode.None || !Cursor.visible)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        void OnGUI()
        {
            if (!Open) { GUI.Label(new Rect(Screen.width - 150, 10, 140, 24), "F4: animations"); return; }
            if (btn == null) { btn = new GUIStyle(GUI.skin.button) { fontSize = 14 }; hdr = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold }; }
            var drivers = FindObjectsByType<RockBottom.Player.HazmatAnimDriver>(FindObjectsSortMode.None);
            var area = new Rect(Screen.width - 250, 10, 240, Screen.height - 20);
            var prev = GUI.color; GUI.color = new Color(0.07f, 0.07f, 0.09f, 0.94f); GUI.DrawTexture(area, Texture2D.whiteTexture); GUI.color = prev;
            GUILayout.BeginArea(new Rect(area.x + 8, area.y + 6, area.width - 16, area.height - 12));
            GUILayout.Label("ANIMATIONS (F4 hides)", hdr);
            if (drivers.Length == 0) { GUILayout.Label("No character with a body yet.\nAdd one: F2 panel > Add dummy.", GUI.skin.label); GUILayout.EndArea(); return; }
            target = Mathf.Clamp(target, 0, drivers.Length - 1);
            GUILayout.Label("Target", hdr);
            for (int i = 0; i < drivers.Length; i++)
            {
                var root = drivers[i].GetComponentInParent<CharacterController>();
                string n = root != null ? root.name.Replace("(Clone)", "") : drivers[i].name;
                if (GUILayout.Toggle(target == i, i + ": " + n, btn)) target = i;
            }
            var d = drivers[target];
            GUILayout.Label(d.DebugLine(), GUI.skin.label);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("States (loop)", hdr);
            foreach (var s in States) if (GUILayout.Button(s, btn)) d.Force(s);
            GUILayout.Label("One-shot (upper body)", hdr);
            foreach (var t in Triggers) if (GUILayout.Button(t, btn)) d.Trigger(t);
            GUILayout.Label("Sahte Misafir look", hdr);
            var fg = d.GetComponent<RockBottom.Player.FakeGuestVisual>();
            if (GUILayout.Button(fg != null && fg.Headless ? "Head back on" : "Head gone (smoke + eyes)", btn))
            {
                if (fg == null) fg = d.gameObject.AddComponent<RockBottom.Player.FakeGuestVisual>();
                fg.SetHeadless(!fg.Headless);
            }
            if (GUILayout.Button("Back number: next", btn))
            {
                var bn = d.GetComponent<RockBottom.Player.BackNumber>(); if (bn == null) bn = d.gameObject.AddComponent<RockBottom.Player.BackNumber>();
                fakeNumber = fakeNumber % 9 + 1; bn.Set(fakeNumber, Color.white);
            }
            GUILayout.Space(6);
            if (GUILayout.Button("Back to normal", btn)) d.Force("Locomotion");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
