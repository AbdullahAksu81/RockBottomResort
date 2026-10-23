using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.UI
{
    /// <summary>Title screen over the boat backdrop: Play Solo, Host Co-op (direct IP), Join, Quit.</summary>
    public class MainMenu : MonoBehaviour
    {
        enum Page { Main, Host, Join, Slots, Connecting }
        bool lanHost;
        int confirmDelete = -1;
        Page page = Page.Main;
        string message, ip = "127.0.0.1", port = "7777";
        float connectStart;
        GUIStyle title, subtitle, text, button, field, small;

        void Start()
        {
            message = GameBootstrap.PendingMessage;
            GameBootstrap.PendingMessage = null;
            ip = PlayerPrefs.GetString("lastJoinIp", "127.0.0.1");
            port = PlayerPrefs.GetString("lastPort", "7777");
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 58, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(1f, 0.85f, 0.4f);
            subtitle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Italic };
            subtitle.normal.textColor = Color.white;
            text = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            text.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            small.normal.textColor = new Color(0.92f, 0.94f, 0.97f);
            button = new GUIStyle(GUI.skin.button) { fontSize = 26 };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 22 };
        }

        static void Shadow(Rect r, string s, GUIStyle st)
        {
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.Label(new Rect(r.x + 2.5f, r.y + 2.5f, r.width, r.height), s, st);
            GUI.color = prev;
            GUI.Label(r, s, st);
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            // Connected: the menu has done its job (the boarding lobby takes over).
            if (nm != null && nm.IsListening && (nm.IsServer || nm.IsConnectedClient)) { Destroy(this); return; }
            if (page == Page.Connecting && Time.time - connectStart > 12f)
            {
                if (nm != null && nm.IsListening) nm.Shutdown();
                message = L.T("Could not connect. Check the address and that the host is running.");
                page = Page.Join;
            }
        }

        void OnGUI()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return;
            Styles();
            float x = 90f, y = 70f, w = 460f;
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(0, 0, w + 2f * x - 40f, Screen.height), Texture2D.whiteTexture);
            GUI.color = prev;
            Shadow(new Rect(x, y, 1000f, 80f), "ROCK BOTTOM", title);
            Shadow(new Rect(x, y + 68f, 1000f, 80f), "RESORT", title);
            Shadow(new Rect(x, y + 150f, w, 40f), L.T("Paradise, Below"), subtitle);

            float by = y + 230f;
            switch (page)
            {
                case Page.Main:
                    if (GUI.Button(new Rect(x, by, w, 56f), L.T("Play Solo"), button)) { lanHost = false; confirmDelete = -1; page = Page.Slots; message = null; }
                    if (GUI.Button(new Rect(x, by + 68f, w, 56f), L.T("Host Co-op"), button)) { page = Page.Host; message = null; }
                    if (GUI.Button(new Rect(x, by + 136f, w, 56f), L.T("Join Co-op"), button)) { page = Page.Join; message = null; }
                    if (GUI.Button(new Rect(x, by + 204f, w, 56f), L.T("Quit"), button)) Quit();
                    if (GUI.Button(new Rect(x, by + 272f, w, 40f), L.T("Language") + ": " + L.CurrentName, button)) L.Cycle();
                    break;
                case Page.Host:
                    Shadow(new Rect(x, by, w, 30f), L.T("Port (UDP):"), text);
                    port = GUI.TextField(new Rect(x, by + 32f, 160f, 36f), port, 5, field);
                    var addrs = GameBootstrap.LocalAddresses();
                    Shadow(new Rect(x, by + 80f, w, 120f),
                        L.T("Friends join with one of:\n") + (addrs.Length > 0 ? string.Join("\n", addrs) : L.T("(no network address found)")) +
                        L.T("\nOver the internet: forward the UDP port on your router, or use a VPN (Radmin, ZeroTier, Hamachi)."), small);
                    if (GUI.Button(new Rect(x, by + 215f, w, 56f), L.T("Choose Save"), button)) { lanHost = true; confirmDelete = -1; PlayerPrefs.SetString("lastPort", port); page = Page.Slots; message = null; }
                    if (GUI.Button(new Rect(x, by + 283f, w, 46f), L.T("Back"), button)) page = Page.Main;
                    break;
                case Page.Join:
                    Shadow(new Rect(x, by, w, 30f), L.T("Host address:"), text);
                    ip = GUI.TextField(new Rect(x, by + 32f, 300f, 36f), ip, 40, field);
                    port = GUI.TextField(new Rect(x + 310f, by + 32f, 150f, 36f), port, 5, field);
                    if (GUI.Button(new Rect(x, by + 90f, w, 56f), L.T("Connect"), button))
                    {
                        PlayerPrefs.SetString("lastJoinIp", ip); PlayerPrefs.SetString("lastPort", port);
                        Begin(Page.Connecting, () => GameBootstrap.StartClient(ip.Trim(), Port()));
                    }
                    if (GUI.Button(new Rect(x, by + 158f, w, 46f), L.T("Back"), button)) page = Page.Main;
                    break;
                case Page.Slots:
                    Shadow(new Rect(x, by - 6f, w, 30f), lanHost ? L.T("Co-op save slot:") : L.T("Save slot:"), text);
                    for (int s = 0; s < SaveSystem.Slots; s++)
                    {
                        var d = SaveSystem.Read(s);
                        float sy = by + 30f + s * 96f;
                        Shadow(new Rect(x, sy, w, 28f), L.F("Slot {0}:  {1}", s + 1, SaveSystem.Summary(d)), small);
                        if (GUI.Button(new Rect(x, sy + 30f, d != null ? w - 130f : w, 46f), d != null ? L.T("Continue") : L.T("New Game"), button))
                        {
                            int slot = s; bool isNew = d == null;
                            Begin(Page.Connecting, () => { if (isNew) SaveSystem.NewGame(slot); else SaveSystem.Load(slot); return GameBootstrap.StartHost(Port(), lanHost); });
                        }
                        if (d != null)
                        {
                            bool sure = confirmDelete == s;
                            if (GUI.Button(new Rect(x + w - 120f, sy + 30f, 120f, 46f), sure ? L.T("Sure?") : L.T("Delete"), button)) { if (sure) { SaveSystem.Delete(s); confirmDelete = -1; } else confirmDelete = s; }
                        }
                    }
                    if (GUI.Button(new Rect(x, by + 30f + SaveSystem.Slots * 96f, w, 46f), L.T("Back"), button)) page = lanHost ? Page.Host : Page.Main;
                    break;
                case Page.Connecting:
                    Shadow(new Rect(x, by, w, 40f), L.T("Connecting..."), text);
                    if (GUI.Button(new Rect(x, by + 60f, w, 46f), L.T("Cancel"), button))
                    {
                        if (nm.IsListening) nm.Shutdown();
                        page = Page.Main;
                    }
                    break;
            }
            if (!string.IsNullOrEmpty(message)) Shadow(new Rect(x, Screen.height - 120f, w, 80f), message, new GUIStyle(small) { fontSize = 18, normal = { textColor = new Color(1f, 0.6f, 0.5f) } });
            Shadow(new Rect(x, Screen.height - 36f, w, 24f), L.T("Prototype build"), small);
        }

        ushort Port() { ushort p; return ushort.TryParse(port, out p) && p > 0 ? p : GameBootstrap.DefaultPort; }

        void Begin(Page next, System.Func<bool> start)
        {
            message = null;
            confirmDelete = -1;
            page = next;
            connectStart = Time.time;
            PlayerPrefs.SetString("lastPort", port);
            if (!start()) { message = L.T("Could not start (is the port already in use?)."); SaveSystem.None(); page = Page.Main; }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
