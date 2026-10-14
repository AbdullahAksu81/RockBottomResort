using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// A climbing rope (GDD floor 2): a vertical line between a bottom and a top point. Players near it climb with W/S;
    /// the rope needs both hands, so anyone carrying a medium or large part cannot use it. Visual and logic are local (every peer builds the same rope).
    /// </summary>
    public class RopeZone : MonoBehaviour
    {
        public static readonly List<RopeZone> All = new List<RopeZone>();
        public const float Reach = 1.1f;
        public Vector3 bottom, top;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>The rope within reach of this position, or null.</summary>
        public static RopeZone Near(Vector3 pos)
        {
            foreach (var r in All)
            {
                float dx = pos.x - r.bottom.x, dz = pos.z - r.bottom.z;
                if (dx * dx + dz * dz > Reach * Reach) continue;
                if (pos.y < r.bottom.y - 0.7f || pos.y > r.top.y + 0.3f) continue;
                return r;
            }
            return null;
        }

        public static RopeZone Build(Transform parent, Vector3 bottom, Vector3 top, Material baseMat = null)
        {
            var go = new GameObject("Rope");
            go.transform.SetParent(parent, false);
            var rz = go.AddComponent<RopeZone>();
            rz.bottom = bottom; rz.top = top;
            float h = top.y - bottom.y;
            var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rope.name = "RopeVisual";
            Object.Destroy(rope.GetComponent<Collider>());
            rope.transform.SetParent(go.transform, false);
            rope.transform.position = new Vector3(bottom.x, bottom.y + h * 0.5f, bottom.z);
            rope.transform.localScale = new Vector3(0.09f, h * 0.5f, 0.09f);
            var rend = rope.GetComponent<Renderer>();
            // primitives come with the built-in (pink under URP) material: build one from the scene's URP shader instead
            var m = baseMat != null ? new Material(baseMat.shader) { color = new Color(0.62f, 0.45f, 0.25f) } : new Material(rend.sharedMaterial) { color = new Color(0.62f, 0.45f, 0.25f) };
            rend.sharedMaterial = m;
            // knots every 1.5 m so the rope reads as a climbing rope
            for (float y = bottom.y + 1f; y < top.y; y += 1.5f)
            {
                var knot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(knot.GetComponent<Collider>());
                knot.transform.SetParent(go.transform, false);
                knot.transform.position = new Vector3(bottom.x, y, bottom.z);
                knot.transform.localScale = Vector3.one * 0.2f;
                knot.GetComponent<Renderer>().sharedMaterial = m;
            }
            return rz;
        }
    }
}
