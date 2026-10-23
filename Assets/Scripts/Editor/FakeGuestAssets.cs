using System.IO;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Makes the materials the Sahte Misafir head effect needs, as assets in Resources/Avatar so they ship with a build:
    /// FakeGuestSmoke.mat (URP Particles/Unlit, transparent, soft dot) and FakeGuestEye.mat (URP Unlit, glowing yellow). Menu: Tools > Characters > Build Fake Guest assets.
    /// </summary>
    public static class FakeGuestAssets
    {
        const string Dir = "Assets/Resources/Avatar";

        [MenuItem("Tools/Characters/Build Fake Guest assets")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Resources", "Avatar");
            string dotPath = Dir + "/SoftDot.png";
            if (!File.Exists(dotPath))
            {
                const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - d) * 1.5f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                File.WriteAllBytes(dotPath, t.EncodeToPNG()); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(dotPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(dotPath); ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            }
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(dotPath);

            // plain URP Unlit, transparent (same set-up as the monsters' see-through materials); fade is done by the particle size, not vertex colour
            MonsterPrefabBuilder.TransparentMaterial(Dir + "/FakeGuestSmokeU.mat", dotPath, new Color(0.07f, 0.07f, 0.09f, 1f));

            var eye = Load(Dir + "/FakeGuestEye.mat", "Universal Render Pipeline/Unlit");
            eye.SetColor("_BaseColor", new Color(1f, 0.85f, 0.25f));
            EditorUtility.SetDirty(eye);
            AssetDatabase.SaveAssets();
            Debug.Log("[FakeGuestAssets] built " + Dir + "/FakeGuestSmoke.mat and FakeGuestEye.mat");
        }

        static Material Load(string path, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            return m;
        }
    }
}
