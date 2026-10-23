using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Line-of-sight helper for monsters that react to being looked at (Disco Eye, Sahte Misafir).
    /// Host side: uses each player's replicated position and camera yaw/pitch if available, else the player transform.
    /// </summary>
    public static class PlayerSight
    {
        const float EyeHeight = 1.6f;
        static readonly RaycastHit[] hits = new RaycastHit[8];

        /// <summary>True if the player's view cone (half-angle in degrees) contains the point and nothing solid blocks it.</summary>
        public static bool IsLookingAt(NetworkObject player, Vector3 point, float maxDistance = 40f, float halfAngle = 50f, LayerMask? blockers = null)
        {
            if (player == null) return false;
            var cam = player.GetComponentInChildren<Camera>(true);
            Vector3 eye; Vector3 fwd;
            if (cam != null) { eye = cam.transform.position; fwd = cam.transform.forward; }
            else { eye = player.transform.position + Vector3.up * EyeHeight; fwd = player.transform.forward; }
            return Sees(eye, fwd, point, maxDistance, halfAngle, blockers, player.transform);
        }

        public static bool Sees(Vector3 eye, Vector3 forward, Vector3 point, float maxDistance, float halfAngle, LayerMask? blockers = null, Transform ignore = null)
        {
            Vector3 to = point - eye;
            float d = to.magnitude;
            if (d > maxDistance || d < 0.01f) return d < 0.01f;
            if (Vector3.Angle(forward, to) > halfAngle) return false;
            int mask = blockers ?? Physics.DefaultRaycastLayers;
            int n = Physics.RaycastNonAlloc(eye, to / d, hits, d - 0.3f, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (ignore != null && hits[i].collider.transform.IsChildOf(ignore)) continue;
                return false;
            }
            return true;
        }

        /// <summary>All connected, living-or-not players currently looking at the point.</summary>
        public static void WhoIsLookingAt(Vector3 point, List<NetworkObject> result, float maxDistance = 40f, float halfAngle = 50f)
        {
            result.Clear();
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            foreach (var c in nm.ConnectedClientsList)
                if (c.PlayerObject != null && IsLookingAt(c.PlayerObject, point, maxDistance, halfAngle)) result.Add(c.PlayerObject);
        }

        public static bool AnyoneLookingAt(Vector3 point, float maxDistance = 40f, float halfAngle = 50f)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return false;
            foreach (var c in nm.ConnectedClientsList)
                if (c.PlayerObject != null && IsLookingAt(c.PlayerObject, point, maxDistance, halfAngle)) return true;
            return false;
        }
    }
}
