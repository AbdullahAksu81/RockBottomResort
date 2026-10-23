#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>Builds materials + prefabs for the MakeHuman player cast from Assets/Models/Players (FBX + per-character json).</summary>
    public static class PlayerCastBuilder
    {
        const string Dir = "Assets/Models/Players";
        const string MatDir = "Assets/Models/Players/Materials";
        const string PrefabDir = "Assets/Resources/Cast";
        static readonly string[] Names = { "Work_Gary", "Work_Chad", "Work_Milo", "Work_Walt", "Work_Brenda", "Work_Pearl", "Work_Tina" };

        [System.Serializable] class MatInfo { public string name; public float r, g, b; public string tex; public float scale; public bool alpha; }
        [System.Serializable] class CharInfo { public List<MatInfo> mats; }

        [MenuItem("Rock Bottom/Build Player Cast")]
        public static void Build()
        {
            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var n in Names)
            {
                var jsonPath = $"{Dir}/{n}.json";
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{n}.fbx");
                if (fbx == null || !File.Exists(jsonPath)) { Debug.LogWarning("PlayerCast: missing " + n); continue; }
                var info = JsonUtility.FromJson<CharInfo>(File.ReadAllText(jsonPath));
                var mats = new Material[info.mats.Count];
                for (int i = 0; i < mats.Length; i++)
                {
                    var mi = info.mats[i];
                    var path = $"{MatDir}/{n}_{i}_{Clean(mi.name)}.mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                    m.shader = shader;
                    var col = new Color(mi.r, mi.g, mi.b, 1f);
                    bool shoe = string.IsNullOrEmpty(mi.tex) && mi.name.StartsWith("Human.");
                    if (shoe) col = new Color(0.04f, 0.04f, 0.05f);
                    m.SetColor("_BaseColor", string.IsNullOrEmpty(mi.tex) ? col.gamma : Color.white);
                    if (!string.IsNullOrEmpty(mi.tex))
                    {
                        var tpath = $"{Dir}/tex/{mi.tex}";
                        var imp = AssetImporter.GetAtPath(tpath) as TextureImporter;
                        if (imp != null && (imp.maxTextureSize != 512 || imp.wrapMode != TextureWrapMode.Repeat))
                        { imp.wrapMode = TextureWrapMode.Repeat; imp.maxTextureSize = 512; imp.SaveAndReimport(); }
                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tpath);
                        m.SetTexture("_BaseMap", tex);
                        m.SetTextureScale("_BaseMap", new Vector2(mi.scale, mi.scale));
                    }
                    m.SetFloat("_Smoothness", 0.08f); m.SetFloat("_Metallic", 0f);
                    if (mi.alpha) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; }
                    EditorUtility.SetDirty(m);
                    mats[i] = m;
                }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                inst.name = n;
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterials = mats;
                PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabDir}/{n}.prefab");
                Object.DestroyImmediate(inst);
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("PlayerCast: built prefabs in " + PrefabDir);
        }

        static string Clean(string s) => s.Replace("Human.", "").Replace(" ", "_");
    }
}
#endif
