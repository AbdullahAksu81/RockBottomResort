using System;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// A player's look (GDD 7). One shared character, the hazmat guest; players only choose the suit colour and the hard-hat colour
    /// from fixed palettes. Saved on this computer, brought to every co-op session.
    /// </summary>
    [Serializable]
    public class AvatarLook
    {
        public const int NameMax = 16;
        public string name = "Guest";
        public int suit = 1, hat = 9;

        // One shared palette of 10 colours (including black and white) for both the suit and the hard hat.
        public static readonly string[] SuitNames = { "Blue", "Orange", "Red", "Green", "Purple", "Yellow", "Teal", "Pink", "Black", "White" };
        public static readonly Color[] Suits =
        {
            new Color(0.16f, 0.32f, 0.80f), new Color(1.00f, 0.52f, 0.12f), new Color(0.86f, 0.13f, 0.13f), new Color(0.16f, 0.66f, 0.28f), new Color(0.52f, 0.28f, 0.78f),
            new Color(0.96f, 0.82f, 0.16f), new Color(0.10f, 0.70f, 0.72f), new Color(0.95f, 0.45f, 0.70f), new Color(0.16f, 0.16f, 0.18f), new Color(0.97f, 0.97f, 0.95f)
        };
        public static readonly string[] HatNames = SuitNames;
        public static readonly Color[] Hats = Suits;

        public void Clamp()
        {
            suit = Mathf.Clamp(suit, 0, Suits.Length - 1);
            hat = Mathf.Clamp(hat, 0, Hats.Length - 1);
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
                look = new AvatarLook { name = "Guest" + UnityEngine.Random.Range(100, 1000), suit = UnityEngine.Random.Range(0, Suits.Length), hat = UnityEngine.Random.Range(0, Hats.Length) };
            look.Clamp();
            // A second copy on the same computer (local tests) would be a twin: tell it apart.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-client") >= 0 && !look.name.EndsWith(" 2")) look.name = SanitizeName(look.name.Substring(0, Mathf.Min(look.name.Length, NameMax - 2))) + " 2";
            return look;
        }

        public void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
    }

    /// <summary>
    /// Builds the hazmat guest (feet at y = 0, facing +Z) from Resources/Avatar/HazmatAvatar (made by Tools > Characters > Build Hazmat avatar prefab)
    /// and tints the suit and the hard hat from the look's palette entries.
    /// </summary>
    public static class AvatarBuilder
    {
        /// <summary>The material argument is kept for the old call sites and is not used any more.</summary>
        public static GameObject Build(AvatarLook look, Material unused, Transform parent)
        {
            look.Clamp();
            var root = new GameObject("Avatar").transform;
            root.SetParent(parent, false);
            var prefab = Resources.Load<GameObject>("Avatar/HazmatAvatar");
            if (prefab == null) { Debug.LogWarning("[AvatarBuilder] Resources/Avatar/HazmatAvatar is missing: run Tools > Characters > Build Hazmat avatar prefab."); return root.gameObject; }
            var model = UnityEngine.Object.Instantiate(prefab, root);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            Tint(model, look);
            root.gameObject.AddComponent<HazmatAnimDriver>();
            root.gameObject.AddComponent<BackNumber>();
            return root.gameObject;
        }

        /// <summary>Gives every renderer its own material copy and sets the suit / hat tint on it.</summary>
        public static void Tint(GameObject model, AvatarLook look)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var c = r.name.Contains("Hat") ? AvatarLook.Hats[look.hat] : AvatarLook.Suits[look.suit];
                var m = r.material;   // instance
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            }
        }
    }
}
