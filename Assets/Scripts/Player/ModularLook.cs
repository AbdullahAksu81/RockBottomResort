using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Modular resort-uniform look: one body (3 male / 3 female) + hair + glasses parts, tinted at runtime (skin, suit, hair).
    /// Prefabs live in Resources/Modular (built by Rock Bottom > Build Modular Cast). The back number is the room number.
    /// </summary>
    public static class ModularLook
    {
        public static readonly string[] Bodies = { "M1", "M2", "M3", "F1", "F2", "F3" };
        public static readonly string[] Hairs = { "none", "afro01", "bob01", "bob02", "braid01", "long01", "ponytail01", "short01", "short02", "short03", "short04" };
        public static readonly string[] Glasses = { "none", "round", "optic", "library" };

        public static readonly Color[] Skins = { H("F1C9A5"), H("E3B596"), H("D2A07C"), H("B67F5E"), H("8A5A3C"), H("5C3A26") };
        public static readonly Color[] Suits = { H("E2725B"), H("2E8B8B"), H("D9A82E"), H("7A8B3A"), H("8B6FA8"), H("5FA8D3"), H("A8452F"), H("CBB98C") };
        public static readonly Color[] HairCols = { H("1B1612"), H("3A2618"), H("5A3A22"), H("7A3A1E"), H("C8A24A"), H("D8CFA8"), H("8A8A8A"), H("3C5FA0") };

        static Color H(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        [System.Serializable]
        public struct Look
        {
            public int body, hair, glasses, skin, suit, hairColor, number;
            public void Clamp()
            {
                body = Mathf.Clamp(body, 0, Bodies.Length - 1); hair = Mathf.Clamp(hair, 0, Hairs.Length - 1); glasses = Mathf.Clamp(glasses, 0, Glasses.Length - 1);
                skin = Mathf.Clamp(skin, 0, Skins.Length - 1); suit = Mathf.Clamp(suit, 0, Suits.Length - 1); hairColor = Mathf.Clamp(hairColor, 0, HairCols.Length - 1);
                number = Mathf.Clamp(number, 0, 99);
            }
        }

        public static GameObject Build(Look l, Transform parent)
        {
            l.Clamp();
            string b = Bodies[l.body];
            var bodyPrefab = Resources.Load<GameObject>("Modular/Body_" + b);
            if (bodyPrefab == null) return null;
            var root = new GameObject("ModularAvatar"); root.transform.SetParent(parent, false);
            var body = Object.Instantiate(bodyPrefab, root.transform); body.name = "Body";
            Tint(body, "Mod_Skin", Skins[l.skin]); Tint(body, "Mod_Suit", Suits[l.suit]);
            if (l.hair > 0) Part(root.transform, "Hair_" + Hairs[l.hair] + "_" + b, "Mod_Hair", HairCols[l.hairColor]);
            if (l.glasses > 0) Part(root.transform, "Glasses_" + Glasses[l.glasses] + "_" + b, null, Color.white);
            var anchor = body.transform.Find("BackAnchor");
            if (anchor != null)
            {
                var go = new GameObject("BackNumber"); go.transform.SetParent(anchor, false);
                var tm = go.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null)
                {
                    tm.font = font;
                    // font shader ignores depth (number would show through the body): use an alpha-tested sprite shader instead
                    var sh = Shader.Find("Sprites/Default");
                    var m = new Material(sh != null ? sh : font.material.shader) { mainTexture = font.material.mainTexture };
                    go.GetComponent<MeshRenderer>().sharedMaterial = m;
                }
                tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.characterSize = 0.035f; tm.fontSize = 64; tm.fontStyle = FontStyle.Bold;
                tm.text = l.number.ToString("00"); tm.color = new Color(0.8f, 0.77f, 0.66f, 0.9f);
            }
            return root;
        }

        static void Part(Transform root, string prefab, string tintMat, Color tint)
        {
            var p = Resources.Load<GameObject>("Modular/" + prefab);
            if (p == null) return;
            var go = Object.Instantiate(p, root); go.name = prefab;
            if (tintMat != null) Tint(go, tintMat, tint);
        }

        /// <summary>Gives every renderer slot using the named shared material its own instance tinted with the colour.</summary>
        static void Tint(GameObject go, string matName, Color c)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < ms.Length; i++)
                    if (ms[i] != null && ms[i].name == matName) { var inst = new Material(ms[i]); inst.SetColor("_BaseColor", c); ms[i] = inst; changed = true; }
                if (changed) r.sharedMaterials = ms;
            }
        }
    }
}
