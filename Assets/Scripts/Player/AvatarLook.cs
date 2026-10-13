using System;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>A guest's cosmetic look (GDD 7): purely visual, saved on this computer, brought to every co-op session.</summary>
    [Serializable]
    public class AvatarLook
    {
        public const int NameMax = 16;
        public string name = "Guest";
        public int skin = 1, shirt = 0, hat = 0, glasses = 0, shoes = 0;

        public static readonly Color[] Skins =
        {
            new Color(0.97f, 0.82f, 0.71f), new Color(0.89f, 0.70f, 0.55f), new Color(0.78f, 0.58f, 0.41f),
            new Color(0.62f, 0.43f, 0.30f), new Color(0.46f, 0.31f, 0.21f), new Color(0.31f, 0.21f, 0.15f)
        };
        public static readonly Color[] Shirts =
        {
            new Color(0.90f, 0.25f, 0.25f), new Color(0.95f, 0.55f, 0.15f), new Color(0.97f, 0.85f, 0.25f), new Color(0.25f, 0.72f, 0.45f),
            new Color(0.15f, 0.72f, 0.80f), new Color(0.25f, 0.45f, 0.90f), new Color(0.60f, 0.35f, 0.85f), new Color(0.95f, 0.45f, 0.70f),
            new Color(0.95f, 0.95f, 0.92f), new Color(0.20f, 0.20f, 0.24f)
        };
        public static readonly Color[] ShoeColors =
        {
            new Color(0.95f, 0.95f, 0.95f), new Color(0.12f, 0.12f, 0.14f), new Color(0.85f, 0.2f, 0.2f),
            new Color(0.2f, 0.4f, 0.85f), new Color(0.45f, 0.3f, 0.18f), new Color(0.95f, 0.8f, 0.2f)
        };
        public static readonly string[] Hats = { "None", "Cap", "Straw hat", "Sun hat" };
        public static readonly string[] Glasses = { "None", "Sunglasses", "Round" };

        public void Clamp()
        {
            skin = Mathf.Clamp(skin, 0, Skins.Length - 1);
            shirt = Mathf.Clamp(shirt, 0, Shirts.Length - 1);
            shoes = Mathf.Clamp(shoes, 0, ShoeColors.Length - 1);
            hat = Mathf.Clamp(hat, 0, Hats.Length - 1);
            glasses = Mathf.Clamp(glasses, 0, Glasses.Length - 1);
            name = SanitizeName(name);
            if (name.Length == 0) name = "Guest";
        }

        /// <summary>English letters, digits, space, '-' and '_' only (game text is English-only), trimmed to 16.</summary>
        public static string SanitizeName(string s)
        {
            if (s == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in s)
            {
                if (sb.Length >= NameMax) break;
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ' || c == '-' || c == '_') sb.Append(c);
            }
            return sb.ToString();
        }

        public AvatarLook Copy() { return (AvatarLook)MemberwiseClone(); }

        const string Key = "avatarLook";

        public static AvatarLook Load()
        {
            AvatarLook look = null;
            try
            {
                string json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json)) look = JsonUtility.FromJson<AvatarLook>(json);
            }
            catch (Exception) { look = null; }
            if (look == null)
            {
                look = new AvatarLook
                {
                    name = "Guest" + UnityEngine.Random.Range(100, 1000),
                    skin = UnityEngine.Random.Range(0, Skins.Length), shirt = UnityEngine.Random.Range(0, Shirts.Length),
                    shoes = UnityEngine.Random.Range(0, ShoeColors.Length)
                };
            }
            look.Clamp();
            // A second copy on the same computer (local tests) would be a twin: tell it apart.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-client") >= 0 && !look.name.EndsWith(" 2")) look.name = SanitizeName(look.name.Substring(0, Mathf.Min(look.name.Length, NameMax - 2))) + " 2";
            return look;
        }

        public void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
    }

    /// <summary>Builds the simple placeholder guest from primitives (feet at y = 0, facing +Z). The art pass replaces this with real models.</summary>
    public static class AvatarBuilder
    {
        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.material = new Material(mat) { color = color }; else r.material.color = color;
            return go;
        }

        public static GameObject Build(AvatarLook look, Material mat, Transform parent)
        {
            look.Clamp();
            var root = new GameObject("Avatar").transform;
            root.SetParent(parent, false);
            Color skin = AvatarLook.Skins[look.skin], shirt = AvatarLook.Shirts[look.shirt], shoe = AvatarLook.ShoeColors[look.shoes];

            for (int s = -1; s <= 1; s += 2)
            {
                Part(PrimitiveType.Cube, "Shoe", root, new Vector3(0.13f * s, 0.06f, 0.05f), new Vector3(0.2f, 0.12f, 0.34f), shoe, mat);
                Part(PrimitiveType.Cylinder, "Leg", root, new Vector3(0.13f * s, 0.38f, 0f), new Vector3(0.15f, 0.26f, 0.15f), skin, mat);
                Part(PrimitiveType.Capsule, "Arm", root, new Vector3(0.36f * s, 1.12f, 0f), new Vector3(0.14f, 0.3f, 0.14f), skin, mat);
            }
            Part(PrimitiveType.Cube, "Shorts", root, new Vector3(0f, 0.8f, 0f), new Vector3(0.46f, 0.26f, 0.28f), new Color(0.86f, 0.78f, 0.6f), mat);
            Part(PrimitiveType.Capsule, "Shirt", root, new Vector3(0f, 1.15f, 0f), new Vector3(0.5f, 0.36f, 0.34f), shirt, mat);
            Part(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.62f, 0f), new Vector3(0.4f, 0.4f, 0.4f), skin, mat);

            switch (look.hat)
            {
                case 1: // cap
                    Part(PrimitiveType.Sphere, "Cap", root, new Vector3(0f, 1.71f, 0f), new Vector3(0.43f, 0.3f, 0.43f), new Color(0.85f, 0.2f, 0.2f), mat);
                    Part(PrimitiveType.Cube, "Brim", root, new Vector3(0f, 1.69f, 0.22f), new Vector3(0.3f, 0.02f, 0.24f), new Color(0.7f, 0.15f, 0.15f), mat);
                    break;
                case 2: // straw hat
                    Part(PrimitiveType.Cylinder, "StrawBrim", root, new Vector3(0f, 1.72f, 0f), new Vector3(0.85f, 0.012f, 0.85f), new Color(0.9f, 0.78f, 0.4f), mat);
                    Part(PrimitiveType.Cylinder, "StrawCrown", root, new Vector3(0f, 1.78f, 0f), new Vector3(0.42f, 0.07f, 0.42f), new Color(0.9f, 0.78f, 0.4f), mat);
                    Part(PrimitiveType.Cylinder, "StrawBand", root, new Vector3(0f, 1.745f, 0f), new Vector3(0.43f, 0.015f, 0.43f), new Color(0.85f, 0.25f, 0.25f), mat);
                    break;
                case 3: // sun hat
                    Part(PrimitiveType.Cylinder, "SunBrim", root, new Vector3(0f, 1.71f, 0f), new Vector3(0.7f, 0.012f, 0.7f), new Color(0.97f, 0.7f, 0.8f), mat);
                    Part(PrimitiveType.Sphere, "SunCrown", root, new Vector3(0f, 1.74f, 0f), new Vector3(0.42f, 0.3f, 0.42f), new Color(0.97f, 0.7f, 0.8f), mat);
                    break;
            }
            switch (look.glasses)
            {
                case 1: // sunglasses
                    Part(PrimitiveType.Cube, "Sunglasses", root, new Vector3(0f, 1.64f, 0.185f), new Vector3(0.34f, 0.07f, 0.04f), new Color(0.05f, 0.05f, 0.07f), mat);
                    break;
                case 2: // round glasses
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var g = Part(PrimitiveType.Cylinder, "Lens", root, new Vector3(0.09f * s, 1.64f, 0.19f), new Vector3(0.12f, 0.008f, 0.12f), new Color(0.08f, 0.08f, 0.1f), mat);
                        g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    }
                    Part(PrimitiveType.Cube, "Bridge", root, new Vector3(0f, 1.645f, 0.19f), new Vector3(0.06f, 0.012f, 0.012f), new Color(0.08f, 0.08f, 0.1f), mat);
                    break;
            }
            return root.gameObject;
        }
    }
}
