using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>Builds Resources/Avatar/HazmatAvatar.prefab (the model every player sees) from the rigged FBX, with tintable suit and hat materials.</summary>
    public static class HazmatAvatarBuilder
    {
        public const float Height = 1.8f;

        [MenuItem("Tools/Characters/Build Hazmat avatar prefab")]
        public static void Build()
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Players/Hazmat/Hazmat_Rigged.fbx");
            if (fbx == null) { Debug.LogError("[HazmatAvatarBuilder] Hazmat_Rigged.fbx not found"); return; }
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Players")) AssetDatabase.CreateFolder("Assets/Materials", "Players");
            var suit = Mat("Assets/Materials/Players/HazmatSuit.mat", "Assets/Models/Players/Hazmat/Hazmat_Suit_Tint_512.png");
            var hat = Mat("Assets/Materials/Players/HazmatHat.mat", "Assets/Models/Players/Hazmat/Hazmat_Hat_Tint_512.png");

            var root = new GameObject("HazmatAvatar");
            var m = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            m.name = "Hazmat";
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("Headless")) { r.gameObject.SetActive(false); continue; }   // the headless variant is for a first-person own body; not used yet
                r.sharedMaterial = r.name.Contains("Hat") ? hat : suit;
                var sk = r as SkinnedMeshRenderer; if (sk != null) sk.updateWhenOffscreen = true;
            }
            // normalise to a 1.8 m figure standing on the root
            var b = new Bounds(); bool first = true;
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            { if (!r.gameObject.activeInHierarchy) continue; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            if (!first && b.size.y > 0.01f)
            {
                float k = Height / b.size.y;
                m.transform.localScale = Vector3.one * k;
                m.transform.localPosition = new Vector3(0f, -(b.min.y - m.transform.position.y) * k, 0f);
            }
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Avatar")) AssetDatabase.CreateFolder("Assets/Resources", "Avatar");
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Avatar/HazmatAvatar.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[HazmatAvatarBuilder] built Assets/Resources/Avatar/HazmatAvatar.prefab (" + (first ? "no renderers" : b.size.ToString()) + ")");
        }

        static Material Mat(string path, string tex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
            if (t != null) mat.SetTexture("_BaseMap", t);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
