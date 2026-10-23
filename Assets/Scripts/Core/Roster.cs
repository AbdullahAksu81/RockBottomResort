using System.Collections.Generic;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Everyone a monster can target: the connected players plus any test dummies (see <see cref="DummyPlayer"/>).
    /// Monsters ask here instead of NetworkManager.ConnectedClientsList so a dummy counts as a player.
    /// Host-side use. Dummies get ids from 1000 up so they never collide with real client ids.
    /// </summary>
    public static class Roster
    {
        public struct Entry
        {
            public ulong ClientId;
            public NetworkObject PlayerObject;
        }

        public static readonly List<DummyPlayer> Dummies = new List<DummyPlayer>();

        public static List<Entry> All()
        {
            var list = new List<Entry>();
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
                foreach (var c in nm.ConnectedClientsList)
                    if (c.PlayerObject != null) list.Add(new Entry { ClientId = c.ClientId, PlayerObject = c.PlayerObject });
            foreach (var d in Dummies)
                if (d != null && d.IsSpawned) list.Add(new Entry { ClientId = d.Id, PlayerObject = d.NetworkObject });
            return list;
        }

        /// <summary>The id monsters and the noise tracker use for this player (client id, or the dummy's own id).</summary>
        public static ulong IdOf(PlayerHealth h)
        {
            if (h == null) return NoiseEvents.NoSource;
            var d = h.GetComponent<DummyPlayer>();
            return d != null ? d.Id : h.OwnerClientId;
        }

        public static bool IsDummy(ulong id) => DummyOf(id) != null;

        public static DummyPlayer DummyOf(ulong id)
        {
            foreach (var d in Dummies) if (d != null && d.Id == id) return d;
            return null;
        }

        public static PlayerHealth Find(ulong id)
        {
            var d = DummyOf(id);
            if (d != null) return d.GetComponent<PlayerHealth>();
            var nm = NetworkManager.Singleton;
            return nm != null && nm.ConnectedClients.TryGetValue(id, out var c) && c.PlayerObject != null ? c.PlayerObject.GetComponent<PlayerHealth>() : null;
        }

        /// <summary>Host: move a player (real or dummy) to a world position.</summary>
        public static void Teleport(PlayerHealth h, Vector3 pos)
        {
            if (h == null) return;
            var d = h.GetComponent<DummyPlayer>();
            if (d != null) { d.ServerTeleport(pos); return; }
            var fp = h.GetComponent<FirstPersonPlayer>();
            if (fp != null) fp.TeleportToSpawnRpc(pos);
        }
    }
}
