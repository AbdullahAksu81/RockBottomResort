using RockBottom.Player;
using RockBottom.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Core
{
    /// <summary>
    /// Start of a session (GDD 8.1 opening scene): everyone gathers on the boat (boarding lobby with Ready), then the boat
    /// docks at the resort and the game starts in the hotel lobby. Players who join later skip straight to the hotel.
    /// While the phase is not Playing, player input and the HUD are off (<see cref="PlayerBlocked"/>).
    /// </summary>
    public class SessionFlow : NetworkBehaviour
    {
        public const byte Lobby = 0, Arriving = 1, Playing = 2;
        public const float ArriveSeconds = 14f, CountdownSeconds = 3f, LegSeconds = 12f;

        public static SessionFlow Instance { get; private set; }
        /// <summary>When the boat phase last ended (Time.time). Keys pressed to skip the arrival must not also act on the hotel (e.g. Enter forcing the elevator down).</summary>
        public static float PlayingSince = -99f;
        public static bool JustStartedPlaying => Time.time - PlayingSince < 1.0f;
        public static bool PlayerBlocked => Instance != null && Instance.IsSpawned && Instance.Phase.Value != Playing;

        public NetworkVariable<byte> Phase = new NetworkVariable<byte>(Lobby);
        public NetworkVariable<float> Countdown = new NetworkVariable<float>(-1f);

        float phaseStart, arriveStartServer;
        GUIStyle title, text, small, sub, button;

        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Phase.OnValueChanged += OnPhase;
            Apply(Phase.Value);
        }

        public override void OnNetworkDespawn() { Phase.OnValueChanged -= OnPhase; }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        void OnPhase(byte prev, byte cur) { Apply(cur); }

        void Apply(byte p)
        {
            phaseStart = Time.time;
            var boat = BoatScene.Instance;
            if (p == Playing)
            {
                PlayingSince = Time.time;
                if (boat != null) boat.Hide();
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
            else
            {
                if (boat != null) boat.Show();
                Cursor.lockState = p == Lobby ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = p == Lobby;
            }
        }

        // ---------------- server ----------------

        [Rpc(SendTo.Server)]
        void SetReadyRpc(bool ready, RpcParams rpcParams = default)
        {
            if (Phase.Value != Lobby) return;
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out var client) || client.PlayerObject == null) return;
            var led = client.PlayerObject.GetComponent<PlayerLedger>();
            if (led != null) led.Ready.Value = ready;
        }

        void ServerBegin()
        {
            Countdown.Value = -1f;
            arriveStartServer = Time.time;
            Phase.Value = Arriving;
        }

        void ServerFinish()
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                var led = client.PlayerObject.GetComponent<PlayerLedger>();
                if (led != null) led.Ready.Value = false;
            }
            Phase.Value = Playing;
        }

        void Update()
        {
            if (IsSpawned && Phase.Value == Arriving && BoatScene.Instance != null)
                BoatScene.Instance.PoseReturn((Time.time - phaseStart) / LegSeconds);

            if (!IsServer || !IsSpawned || Phase.Value == Playing) return;
            bool enter = !DevPanel.Open && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
            if (Phase.Value == Lobby)
            {
                int n = 0, ready = 0;
                foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
                {
                    if (client.PlayerObject == null) continue;
                    n++;
                    var led = client.PlayerObject.GetComponent<PlayerLedger>();
                    if (led != null && led.Ready.Value) ready++;
                }
                bool all = n > 0 && ready == n;
                if (all)
                {
                    if (Countdown.Value < 0f) Countdown.Value = CountdownSeconds;
                    else { Countdown.Value -= Time.deltaTime; if (Countdown.Value <= 0f) { ServerBegin(); return; } }
                }
                else if (Countdown.Value >= 0f) Countdown.Value = -1f;
                if (enter && n > 0) ServerBegin();
            }
            else if (Phase.Value == Arriving)
            {
                if (enter || Time.time - arriveStartServer > ArriveSeconds) ServerFinish();
            }
        }

        // ---------------- GUI ----------------

        void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            title.normal.textColor = new Color(1f, 0.85f, 0.4f);
            text = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true };
            text.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            small.normal.textColor = new Color(0.9f, 0.92f, 0.95f);
            sub = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.UpperCenter };
            sub.normal.textColor = Color.white;
            button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        }

        void OnGUI()
        {
            if (!IsSpawned || Phase.Value == Playing || PauseMenu.Open) return;
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return;
            EnsureStyles();
            if (Phase.Value == Lobby) DrawLobby(nm); else DrawArrival(nm.IsServer);
        }

        static void Shadow(Rect r, string s, GUIStyle st)
        {
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), s, st);
            GUI.color = prev;
            GUI.Label(r, s, st);
        }

        void DrawLobby(NetworkManager nm)
        {
            float w = 520f, x = 60f, y = 50f;
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(new Rect(x - 20f, y - 20f, w + 40f, Screen.height - 60f), Texture2D.whiteTexture);
            GUI.color = prev;
            Shadow(new Rect(x, y, w, 60f), "BOARDING", title);
            Shadow(new Rect(x, y + 56f, w, 50f), "Complimentary transfer to Rock Bottom Resort.", small);

            float yy = y + 110f;
            bool meReady = false;
            ulong me = nm.LocalClientId;
            foreach (var led in Object.FindObjectsByType<PlayerLedger>(FindObjectsSortMode.InstanceID))
            {
                bool mine = led.OwnerClientId == me;
                if (mine) meReady = led.Ready.Value;
                string who = mine ? "You" : PlayerAppearance.NameOf(led.OwnerClientId);
                Shadow(new Rect(x, yy, w, 30f), $"{who}:  {(led.Ready.Value ? "READY" : "not ready")}", text);
                yy += 32f;
            }
            yy += 14f;
            if (GUI.Button(new Rect(x, yy, 240f, 48f), meReady ? "Not ready" : "Ready  [R]", button)
                || (!AppearanceEditor.Typing && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)) SetReadyRpc(!meReady);
            yy += 60f;
            if (Countdown.Value >= 0f) Shadow(new Rect(x, yy, w, 30f), $"Departing in {Mathf.CeilToInt(Countdown.Value)}...", text);
            else Shadow(new Rect(x, yy, w, 30f), nm.IsServer ? "Everyone ready starts the trip, or press [Enter] to leave now." : "Waiting for everyone to be ready...", small);
            yy += 40f;
            if (nm.IsServer && !string.IsNullOrEmpty(GameBootstrap.JoinHint))
                Shadow(new Rect(x, yy, w, 90f), GameBootstrap.JoinHint, small);
            Shadow(new Rect(x, Screen.height - 70f, w, 30f), "[Esc] menu", small);
            AppearanceEditor.DrawPanel(new Rect(x + w + 40f, y - 10f, AppearanceEditor.PanelW, AppearanceEditor.PanelH));
        }

        static readonly string[] ArriveLines =
        {
            "Welcome to paradise! Please accept your complimentary wristband. It's all-inclusive, and it does not come off.",
            "Enjoy your stay. Indefinitely."
        };

        void DrawArrival(bool host)
        {
            float t = Time.time - phaseStart;
            string line = null; float lineT = 0f;
            if (t > 1.5f && t < 8.5f) { line = ArriveLines[0]; lineT = t - 1.5f; }
            else if (t >= 9f) { line = ArriveLines[1]; lineT = t - 9f; }
            float w = Mathf.Min(1100f, Screen.width - 80f);
            var prev = GUI.color;
            if (line != null)
            {
                string shown = line.Substring(0, Mathf.Clamp(Mathf.FloorToInt(lineT * 45f), 0, line.Length));
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(new Rect((Screen.width - w) * 0.5f - 10f, Screen.height - 190f, w + 20f, 130f), Texture2D.whiteTexture);
                GUI.color = prev;
                GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 185f, w, 30f), "BOAT PA", new GUIStyle(small) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter });
                GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 155f, w, 90f), shown, sub);
            }
            GUI.Label(new Rect(0, Screen.height - 40f, Screen.width, 30f), host ? "Host: [Enter] skips." : "", new GUIStyle(small) { alignment = TextAnchor.UpperCenter });
        }
    }
}
