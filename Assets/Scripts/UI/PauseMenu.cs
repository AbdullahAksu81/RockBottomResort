using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.UI
{
    /// <summary>Esc menu: Resume or Leave to Main Menu. The game does NOT pause (co-op); input is just blocked while it is open.</summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool Open { get; private set; }
        GUIStyle title, text, button;

        void Update()
        {
            var nm = NetworkManager.Singleton;
            bool inGame = nm != null && nm.IsListening && nm.LocalClient != null && nm.LocalClient.PlayerObject != null;
            if (!inGame) { Open = false; return; }
            if (DevPanel.Open) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (AppearanceEditor.Modal) { AppearanceEditor.Modal = false; AppearanceEditor.Reset(); }
                else if (Open) Resume(); else OpenMenu();
            }
        }

        void OpenMenu() { Open = true; AppearanceEditor.Modal = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        void Resume()
        {
            Open = false;
            bool free = !SessionFlow.PlayerBlocked && !CaveWrapUp.Active;
            if (free) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            else if (SessionFlow.PlayerBlocked && SessionFlow.Instance != null && SessionFlow.Instance.Phase.Value == SessionFlow.Lobby) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        void OnGUI()
        {
            if (!Open) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                title.normal.textColor = new Color(1f, 0.85f, 0.4f);
                text = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                text.normal.textColor = new Color(0.9f, 0.92f, 0.95f);
                button = new GUIStyle(GUI.skin.button) { fontSize = 24 };
            }
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;
            float cx = Screen.width * 0.5f, y = Screen.height * 0.28f;
            if (AppearanceEditor.Modal)
            {
                var pr = new Rect(cx - AppearanceEditor.PanelW * 0.5f, Mathf.Max(10f, (Screen.height - AppearanceEditor.PanelH - 70f) * 0.5f), AppearanceEditor.PanelW, AppearanceEditor.PanelH);
                AppearanceEditor.DrawPanel(pr);
                if (GUI.Button(new Rect(cx - 120f, pr.yMax + 10f, 240f, 48f), L.T("Done"), button)) { AppearanceEditor.Modal = false; AppearanceEditor.Reset(); }
                return;
            }
            GUI.Label(new Rect(cx - 300f, y, 600f, 60f), L.T("MENU"), title);
            GUI.Label(new Rect(cx - 300f, y + 60f, 600f, 40f), L.T("The resort does not pause. Mr. Vale never sleeps."), text);
            if (GUI.Button(new Rect(cx - 160f, y + 120f, 320f, 56f), L.T("Resume"), button)) Resume();
            var nm = NetworkManager.Singleton;
            bool caveDay = DayClock.Instance != null && DayClock.Instance.Running;
            GUI.enabled = !caveDay;
            if (GUI.Button(new Rect(cx - 160f, y + 190f, 320f, 56f), caveDay ? L.T("Customize (not in a cave)") : L.T("Customize"), button)) AppearanceEditor.Modal = true;
            GUI.enabled = true;
            string leave = nm != null && nm.IsServer && nm.ConnectedClientsIds.Count > 1 ? L.T("Leave (ends the session for everyone)") : L.T("Leave to Main Menu");
            if (GUI.Button(new Rect(cx - 220f, y + 260f, 440f, 56f), leave, button)) { Open = false; GameBootstrap.ReturnToMenu(null); }
            if (GUI.Button(new Rect(cx - 160f, y + 330f, 320f, 44f), L.T("Language") + ": " + L.CurrentName, button)) L.Cycle();
        }
    }
}
