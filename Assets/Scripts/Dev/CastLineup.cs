using RockBottom.Player;
using UnityEngine;

namespace RockBottom.Dev
{
    /// <summary>Dev helper: lines up the six modular bodies (varied hair, glasses, colours) in front of a viewer, facing them.</summary>
    public static class CastLineup
    {
        static GameObject root;
        public static bool Active => root != null;

        public static string Toggle(Transform viewer)
        {
            if (root != null) { Object.Destroy(root); root = null; return "Cast lineup removed"; }
            root = new GameObject("CastLineup");
            Vector3 fwd = viewer.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 centre = viewer.position + fwd * 4.5f;
            int n = ModularLook.Bodies.Length;
            for (int i = 0; i < n; i++)
            {
                var look = new ModularLook.Look
                {
                    body = i, hair = 1 + (i * 2) % (ModularLook.Hairs.Length - 1), glasses = i % ModularLook.Glasses.Length,
                    skin = (i * 2 + 1) % ModularLook.Skins.Length, suit = (i * 3) % ModularLook.Suits.Length, hairColor = (i * 3 + 1) % ModularLook.HairCols.Length,
                    number = 11 + i * 13,
                };
                var go = ModularLook.Build(look, root.transform);
                if (go == null) continue;
                var pos = centre + right * ((i - (n - 1) * 0.5f) * 1.0f);
                if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;
                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation(-fwd, Vector3.up);
            }
            return "Cast lineup: " + n + " bodies, 4.5 m ahead";
        }
    }
}
