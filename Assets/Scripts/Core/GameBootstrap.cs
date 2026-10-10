using System;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Starts networking. Single player = a lone host (GDD: host-authoritative from day one).
    /// Command line: "-client" joins a host on 127.0.0.1 (use for local two-copy tests).
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] bool autoStart = true;

        void Awake()
        {
            // Two local copies: the unfocused one must keep running or it will time out.
            Application.runInBackground = true;
        }

        void Start()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null)
            {
                Debug.LogError("GameBootstrap: no NetworkManager in the scene.");
                return;
            }
            if (!autoStart) return;

            bool asClient = Environment.GetCommandLineArgs().Contains("-client");
            if (asClient) nm.StartClient(); else nm.StartHost();
        }

        void OnGUI()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return;
            string role = nm.IsHost ? "Host" : nm.IsClient ? "Client" : "Offline";
            GUI.Label(new Rect(10, 10, 400, 24), $"{role} | players: {nm.ConnectedClientsIds.Count}");
        }
    }
}
