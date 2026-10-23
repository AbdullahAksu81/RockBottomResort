using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// The number on a guest's back (GDD 7: Sahte Misafir). Real players wear their join order (1, 2, 3...), the Sahte Misafir wears a wrong one.
    /// Put on the avatar root; it finds the "BackMount" bone child made by Tools > Characters > Build Hazmat avatar prefab.
    /// </summary>
    public class BackNumber : MonoBehaviour
    {
        TextMesh tm;
        string shown;
        Camera cam; float camAt;

        // The font material ignores depth, so the number would show through the body when seen from the front: only draw it when looked at from behind.
        void LateUpdate()
        {
            if (tm == null) return;
            if (cam == null || !cam.isActiveAndEnabled) { if (Time.unscaledTime < camAt) return; camAt = Time.unscaledTime + 0.5f; cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>(); if (cam == null) return; }
            var t = tm.transform;
            bool fromBehind = Vector3.Dot(t.forward, cam.transform.position - t.position) < -0.1f;
            tm.GetComponent<MeshRenderer>().enabled = fromBehind;
        }

        public void Set(string text, Color suit)
        {
            if (tm == null)
            {
                Transform mount = null;
                foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "BackMount") { mount = t; break; }
                if (mount == null) return;
                var go = new GameObject("BackNumberText");
                go.transform.SetParent(mount, false);
                tm = go.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null) { tm.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.fontSize = 64; tm.characterSize = 0.06f; tm.fontStyle = FontStyle.Bold;
                go.transform.localScale = Vector3.one * 1.0f;
            }
            float lum = 0.2126f * suit.r + 0.7152f * suit.g + 0.0722f * suit.b;
            tm.color = lum > 0.5f ? new Color(0.05f, 0.05f, 0.06f) : new Color(0.97f, 0.97f, 0.95f);   // readable on any suit colour
            if (shown != text) { shown = text; tm.text = text; }
        }

        public void Set(int number, Color suit) { Set(number.ToString(), suit); }
    }
}
