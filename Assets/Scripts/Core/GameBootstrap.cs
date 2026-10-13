using System;
using System.Collections;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using RockBottom.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RockBottom.Core
{
    /// <summary>
    /// Starts networking (GDD: host-authoritative from day one). Without a command line flag the main menu is shown.
    /// Flags: "-host" starts a host at once, "-client" joins a host on 127.0.0.1 (local two-copy tests).
    /// Single player = a lone host that listens on localhost only; co-op host listens on all addresses (direct IP for now).
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public const ushort DefaultPort = 7777;
        [SerializeField] Material boatBaseMat, boatGlowMat;
        /// <summary>Set by ReturnToMenu and shown once by the next main menu (e.g. "Disconnected from host").</summary>
        public static string PendingMessage;
        /// <summary>Host only: where friends can join (shown in the boarding lobby).</summary>
        public static string JoinHint = "";

        bool leaving;
        static GameBootstrap instance;

        void Awake()
        {
            instance = this;
            // Two local copies: the unfocused one must keep running or it will time out.
            Application.runInBackground = true;
            Time.timeScale = 1f;
            BoatScene.Ensure(boatBaseMat, boatGlowMat);
            gameObject.AddComponent<PauseMenu>();
            gameObject.AddComponent<AppearanceEditor>();
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void Start()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                Debug.LogError("GameBootstrap: no NetworkManager in the scene.");
                return;
            }
            nm.OnClientDisconnectCallback += OnDisconnected;
            nm.NetworkConfig.ConnectionApproval = true;          // lets the host tell guests apart (save slots)
            nm.ConnectionApprovalCallback = SaveSystem.Approve;

            var args = Environment.GetCommandLineArgs();
            if (args.Contains("-client")) { StartClient("127.0.0.1", DefaultPort); return; }
            if (args.Contains("-host")) { StartHost(DefaultPort, false); return; }
            BoatScene.Instance.Show();
            gameObject.AddComponent<MainMenu>();
        }

        // ---------------- start / stop ----------------

        public static bool StartHost(ushort port, bool lan)
        {
            var nm = NetworkManager.Singleton;
            var utp = nm.GetComponent<UnityTransport>();
            nm.NetworkConfig.ConnectionData = System.Text.Encoding.UTF8.GetBytes(SaveSystem.LocalGuid());
            utp.SetConnectionData("127.0.0.1", port, lan ? "0.0.0.0" : "127.0.0.1");
            JoinHint = lan ? "Friends join with:\n" + string.Join("\n", LocalAddresses().Select(a => a + ":" + port)) : "";
            return nm.StartHost();
        }

        public static bool StartClient(string ip, ushort port)
        {
            var nm = NetworkManager.Singleton;
            var utp = nm.GetComponent<UnityTransport>();
            nm.NetworkConfig.ConnectionData = System.Text.Encoding.UTF8.GetBytes(SaveSystem.LocalGuid());
            utp.ConnectTimeoutMS = 1000;
            utp.MaxConnectAttempts = 5;
            utp.SetConnectionData(ip, port);
            return nm.StartClient();
        }

        public static string[] LocalAddresses()
        {
            try
            {
                return Dns.GetHostEntry(Dns.GetHostName()).AddressList
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork).Select(a => a.ToString()).ToArray();
            }
            catch (Exception) { return new string[0]; }
        }

        void OnDisconnected(ulong id)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.IsServer || leaving) return; // a host only cares about the menu button
            string reason = string.IsNullOrEmpty(nm.DisconnectReason) ? "Could not connect, or the host left." : nm.DisconnectReason;
            ReturnToMenu(reason);
        }

        /// <summary>Shut networking down and reload the scene, which shows the main menu again.</summary>
        public static void ReturnToMenu(string message)
        {
            if (instance == null || instance.leaving) return;
            PendingMessage = message;
            instance.leaving = true;
            // The NetworkManager survives scene loads, so the old one is destroyed before the scene reloads (the new scene brings its own).
            var go = new GameObject("MenuReloader");
            DontDestroyOnLoad(go);
            go.AddComponent<Reloader>().StartCoroutine(Reloader.Run(go));
        }

        class Reloader : MonoBehaviour
        {
            public static IEnumerator Run(GameObject self)
            {
                var nm = NetworkManager.Singleton;
                if (nm != null && (nm.IsListening || nm.ShutdownInProgress)) nm.Shutdown();
                while (nm != null && nm.ShutdownInProgress) yield return null;
                if (nm != null) Destroy(nm.gameObject);
                yield return null;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                yield return null;
                Destroy(self);
            }
        }

        void OnGUI()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return;
            string role = nm.IsHost ? "Host" : nm.IsClient ? "Client" : "Offline";
            GUI.Label(new Rect(10, 10, 400, 24), $"{role} | players: {nm.ConnectedClientsIds.Count}");
        }
    }
}
