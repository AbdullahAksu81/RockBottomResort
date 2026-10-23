using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Text localisation. The English source text IS the key: <c>L.T("Play Solo")</c> returns the current language's translation
    /// or, when there is none, the English text itself. So untranslated text never shows a raw key and English needs no table.
    /// Voice is English only; only on-screen text is translated.
    ///
    /// Languages are files: Assets/Resources/Lang/&lt;code&gt;.json, a flat {"English text": "translation"} object. A file's
    /// "_name" entry is the language's own name for the picker ("Türkçe"). Drop a new file in and it shows up automatically.
    /// Parameters: <c>L.F("Slot {0}", n)</c>; keep the {0} placeholders in the translation.
    /// </summary>
    public static class L
    {
        const string PrefKey = "language";

        sealed class Lang { public string code, name; public Dictionary<string, string> map; }

        static List<Lang> langs;
        static Lang current;

        public static event System.Action Changed;

        public static string Code { get { Ensure(); return current.code; } }
        public static string CurrentName { get { Ensure(); return current.name; } }
        public static int Count { get { Ensure(); return langs.Count; } }

        /// <summary>The Latin-alphabet fonts built into Unity cover English, Turkish and most European languages. Other scripts need a font fallback (see FontFor).</summary>
        public static bool NeedsExtraFont { get { Ensure(); return current.code == "zh" || current.code == "ja" || current.code == "ko" || current.code == "ru"; } }

        static Font font;

        // Font for the current language. A bundled Resources/Fonts/<code>.ttf wins (ship a subset Noto Sans there);
        // otherwise the operating system's CJK / Cyrillic font is used.
        static void ApplyFont()
        {
            string[] os = null;
            switch (current.code)
            {
                case "zh": os = new[] { "Microsoft YaHei", "Microsoft JhengHei", "PingFang SC", "Noto Sans CJK SC", "Arial Unicode MS" }; break;
                case "ja": os = new[] { "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic", "Hiragino Sans", "Noto Sans CJK JP", "Arial Unicode MS" }; break;
                case "ko": os = new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial Unicode MS" }; break;
                case "ru": os = new[] { "Segoe UI", "Arial", "Noto Sans" }; break;
            }
            Font f = Resources.Load<Font>("Fonts/" + current.code);
            if (f == null && os != null) f = Font.CreateDynamicFontFromOSFont(os, 16);
            font = f;
            GUI.skin.font = f; // null = Unity's built-in font (English, Turkish and the other Latin languages)
        }

        static void Ensure()
        {
            if (langs != null) return;
            langs = new List<Lang> { new Lang { code = "en", name = "English", map = new Dictionary<string, string>() } };
            foreach (var ta in Resources.LoadAll<TextAsset>("Lang"))
            {
                var map = ParseFlatJson(ta.text);
                if (map == null) { Debug.LogWarning("[Loc] could not read Lang/" + ta.name); continue; }
                string nm; if (!map.TryGetValue("_name", out nm) || string.IsNullOrEmpty(nm)) nm = ta.name;
                if (ta.name == "en") { langs[0].name = nm; continue; }
                langs.Add(new Lang { code = ta.name, name = nm, map = map });
            }
            string saved = PlayerPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(saved)) saved = FromSystem();
            current = langs.Find(l => l.code == saved) ?? langs[0];
            ApplyFont();
        }

        static string FromSystem()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Korean: return "ko";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh";
                default: return "en";
            }
        }

        public static void Set(string code)
        {
            Ensure();
            var l = langs.Find(x => x.code == code);
            if (l == null || l == current) return;
            current = l;
            ApplyFont();
            PlayerPrefs.SetString(PrefKey, code);
            Changed?.Invoke();
        }

        /// <summary>Next language in the list (wraps): for a simple "Language: English" button.</summary>
        public static void Cycle()
        {
            Ensure();
            int i = langs.IndexOf(current);
            Set(langs[(i + 1) % langs.Count].code);
        }

        public static string T(string english)
        {
            Ensure();
            if (string.IsNullOrEmpty(english) || current.map.Count == 0) return english;
            string t;
            return current.map.TryGetValue(english, out t) && !string.IsNullOrEmpty(t) ? t : english;
        }

        public static string F(string english, params object[] args)
        {
            string s = T(english);
            try { return string.Format(s, args); } catch (System.FormatException) { return string.Format(english, args); }
        }

        // ---- tiny parser for a flat {"key": "value", ...} JSON object (strings only) ----

        static Dictionary<string, string> ParseFlatJson(string s)
        {
            var d = new Dictionary<string, string>();
            int i = 0, n = s.Length;
            while (i < n && s[i] != '{') i++;
            if (i >= n) return null;
            i++;
            while (i < n)
            {
                while (i < n && (char.IsWhiteSpace(s[i]) || s[i] == ',')) i++;
                if (i >= n || s[i] == '}') break;
                string k = ReadString(s, ref i); if (k == null) return null;
                while (i < n && (char.IsWhiteSpace(s[i]) || s[i] == ':')) i++;
                string v = ReadString(s, ref i); if (v == null) return null;
                d[k] = v;
            }
            return d;
        }

        static string ReadString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') return null;
            i++;
            var sb = new StringBuilder();
            while (i < s.Length && s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) return null;
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': break;
                    case 'u':
                        if (i + 4 > s.Length) return null;
                        sb.Append((char)System.Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            if (i >= s.Length) return null;
            i++; // closing quote
            return sb.ToString();
        }
    }
}
