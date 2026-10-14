using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// A weak plank bridge over a chasm (GDD floor 4). The deck is a runtime box between two rim points, built on every client.
    /// Slow walking with light hands is safe; running or carrying a medium/large part breaks it (the owner asks, the host tells everyone),
    /// the deck falls away, and it is rebuilt after a while (never under someone standing in it).
    /// </summary>
    public class CollapseZone : MonoBehaviour
    {
        public static readonly List<CollapseZone> All = new List<CollapseZone>();
        public Vector3 a, b;       // deck end points, centre line of the top surface
        public float halfWidth;
        GameObject deck;
        bool collapsed;
        float rebuildAt;

        public bool Collapsed => collapsed;
        public Vector3 Center => (a + b) * 0.5f;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static Material BaseMat; // URP material source (primitives' default material is pink under URP)
        static Material deckMat;

        public static CollapseZone Build(Transform parent, CaveLayout.CollapseInfo info, Material baseMat = null)
        {
            if (baseMat != null) BaseMat = baseMat;
            var go = new GameObject("CollapseZone");
            go.transform.SetParent(parent, false);
            var z = go.AddComponent<CollapseZone>();
            z.a = info.a; z.b = info.b; z.halfWidth = info.halfWidth;
            z.deck = z.MakeDeck(go.transform, true);
            return z;
        }

        GameObject MakeDeck(Transform parent, bool withCollider)
        {
            Vector3 dir = b - a; float len = dir.magnitude;
            var rot = Quaternion.LookRotation(dir / Mathf.Max(0.01f, len), Vector3.up);
            var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
            d.name = withCollider ? "Deck" : "FallingDeck";
            if (!withCollider) Destroy(d.GetComponent<Collider>());
            if (parent != null) d.transform.SetParent(parent, false);
            d.transform.rotation = rot;
            d.transform.position = Center - rot * Vector3.up * 0.15f;   // top surface runs along a-b
            d.transform.localScale = new Vector3(halfWidth * 2f, 0.3f, len + 0.6f);
            if (deckMat == null && BaseMat != null) deckMat = new Material(BaseMat.shader) { color = new Color(0.42f, 0.28f, 0.15f) };
            if (deckMat != null) d.GetComponent<Renderer>().sharedMaterial = deckMat; else d.GetComponent<Renderer>().material.color = new Color(0.42f, 0.28f, 0.15f);
            return d;
        }

        /// <summary>True if the feet stand on (or just over) the deck.</summary>
        public bool OnDeck(Vector3 feet)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(feet - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
            Vector3 d = feet - (a + ab * t);
            return new Vector2(d.x, d.z).magnitude <= halfWidth + 0.1f && Mathf.Abs(d.y) <= 0.9f;
        }

        /// <summary>The intact deck under the given feet, or null.</summary>
        public static CollapseZone At(Vector3 feet, out int index)
        {
            for (int i = 0; i < All.Count; i++)
                if (!All[i].collapsed && All[i].OnDeck(feet)) { index = i; return All[i]; }
            index = -1; return null;
        }

        public void Collapse(float rebuildSeconds)
        {
            if (collapsed || deck == null) return;
            collapsed = true;
            rebuildAt = Time.time + rebuildSeconds;
            var debris = MakeDeck(null, false);
            debris.AddComponent<Rigidbody>().angularVelocity = new Vector3(0.6f, 0f, 0.3f);
            Destroy(debris, 3f);
            deck.SetActive(false);
        }

        void Update()
        {
            if (!collapsed || Time.time < rebuildAt) return;
            // Do not rebuild under someone standing in it.
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null && nm.LocalClient != null && nm.LocalClient.PlayerObject != null && OnDeck(nm.LocalClient.PlayerObject.transform.position))
            { rebuildAt = Time.time + 1f; return; }
            deck.SetActive(true);
            collapsed = false;
        }
    }

    /// <summary>A pitch-dark box (floor 4): the head lamp reaches half as far and its battery drains twice as fast; the ambient light is gone.</summary>
    public class DarkZone : MonoBehaviour
    {
        public static readonly List<DarkZone> All = new List<DarkZone>();
        public Vector3 center, size;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static bool At(Vector3 p)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var z = All[i];
                if (Mathf.Abs(p.x - z.center.x) <= z.size.x * 0.5f && Mathf.Abs(p.z - z.center.z) <= z.size.z * 0.5f && Mathf.Abs(p.y - z.center.y) <= z.size.y * 0.5f) return true;
            }
            return false;
        }

        public static DarkZone Build(Transform parent, CaveLayout.DarkInfo info)
        {
            var go = new GameObject("DarkZone");
            go.transform.SetParent(parent, false);
            var z = go.AddComponent<DarkZone>();
            z.center = info.center; z.size = info.size;
            return z;
        }
    }
}
