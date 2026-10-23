#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>Builds shared materials + prefabs for the modular player parts from Assets/Models/Players/Modular.</summary>
    public static class ModularCastBuilder
    {
        const string Dir = "Assets/Models/Players/Modular";
        const string Tex = "Assets/Models/Players/tex";
        const string MatDir = Dir + "/Materials";
        const string PrefabDir = "Assets/Resources/Modular";
        static readonly string[] Bodies = { "M1", "M2", "M3", "F1", "F2", "F3" };

        static Material Mat(string name, Color col, string tex = null, bool clip = false, float smooth = 0.05f)
        {
            var path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            if (tex != null)
            {
                var tp = $"{Tex}/{tex}";
                var imp = AssetImporter.GetAtPath(tp) as TextureImporter;
                if (imp != null && (imp.wrapMode != TextureWrapMode.Repeat || imp.maxTextureSize != 512)) { imp.wrapMode = TextureWrapMode.Repeat; imp.maxTextureSize = 512; imp.SaveAndReimport(); }
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
            }
            if (clip) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; }
            EditorUtility.SetDirty(m); return m;
        }

        [MenuItem("Rock Bottom/Build Modular Cast")]
        public static void Build()
        {
            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(PrefabDir); AssetDatabase.Refresh();
            var skin = Mat("Mod_Skin", Color.white, null, false, 0.04f);
            var suit = Mat("Mod_Suit", Color.white, "neutral_suit.png", false, 0.05f);
            var shoe = Mat("Mod_Shoes", new Color(0.12f, 0.12f, 0.13f), null, false, 0.08f);
            var eyes = Mat("Mod_Eyes", Color.white, "brown_eye.png", false, 0.35f);
            var brow = Mat("Mod_Brow", Color.white, "eyebrow001.png", true, 0.02f);
            var hair = Mat("Mod_Hair", Color.white, null, false, 0.12f);
            var glass = Mat("Mod_Glasses", new Color(0.04f, 0.04f, 0.05f), null, false, 0.4f);
            AssetDatabase.SaveAssets();

            foreach (var f in Directory.GetFiles(Dir, "*.fbx"))
            {
                var name = Path.GetFileNameWithoutExtension(f);
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{name}.fbx");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx); inst.name = name;
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                {
                    var src = r.sharedMaterials; var dst = new Material[src.Length];
                    for (int i = 0; i < src.Length; i++)
                    {
                        string n = src[i] != null ? src[i].name : "";
                        dst[i] = n == "Skin" ? skin : n == "Top" ? suit : n == "brow" ? brow : n == "Eyes" ? eyes :
                                 n.StartsWith("Human.") && name.StartsWith("Body") ? shoe : name.StartsWith("Hair") ? hair : name.StartsWith("Glasses") ? glass : shoe;
                    }
                    r.sharedMaterials = dst;
                }
                if (name.StartsWith("Body")) AddBackAnchor(inst);
                PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabDir}/{name}.prefab"); Object.DestroyImmediate(inst);
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("ModularCast: built into " + PrefabDir);
        }

        /// <summary>Back-number anchor: upper back, centred, just behind the suit surface (model faces +Z).</summary>
        static void AddBackAnchor(GameObject body)
        {
            var mf = body.GetComponentInChildren<MeshFilter>(); if (mf == null) return;
            var mesh = mf.sharedMesh; var vs = mesh.vertices; var b = mesh.bounds;
            float h = b.size.y, y0 = b.min.y, yc = y0 + 0.735f * h, minZ = float.MaxValue, sumX = 0; int n = 0;
            foreach (var v in vs) if (v.y > y0 + 0.66f * h && v.y < y0 + 0.80f * h && Mathf.Abs(v.x) < 0.12f * h) { if (v.z < minZ) minZ = v.z; sumX += v.x; n++; }
            if (n == 0) return;
            var a = new GameObject("BackAnchor"); a.transform.SetParent(body.transform, false);
            a.transform.localPosition = new Vector3(sumX / n, yc, minZ - 0.012f);
            a.transform.localRotation = Quaternion.identity;
        }
    }
}
#endif
