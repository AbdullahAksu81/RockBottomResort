using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RockBottom.World;

namespace RockBottom.EditorTools
{
    /// <summary>Builds the Tripo cave decor prefabs (Resources/DecorModels) and fills the CaveGenerator decor lists.
    /// Ceiling prefabs get a 180 degree "Flip" container because CaveGenerator rotates ceiling decor so +Y points down.</summary>
    public static class DecorPrefabBuilder
    {
        const string Dir = "Assets/Prefabs/Decor/";

        static GameObject Make(string kind, int idx, bool ceiling, float weight, float min, float max)
        {
            string name = $"Decor_{kind}_{idx}";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/DecorModels/{name}.fbx");
            if (fbx == null) { Debug.LogWarning("[Decor] missing model " + name); return null; }
            var root = new GameObject(name);
            var flip = new GameObject("Flip");
            flip.transform.SetParent(root.transform, false);
            if (ceiling) flip.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx, flip.transform);
            model.transform.localPosition = Vector3.zero;
            var spec = root.AddComponent<DecorSpec>();
            spec.weight = weight; spec.minScale = min; spec.maxScale = max;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dir + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void EnsureSpec(GameObject asset, float weight)
        {
            if (asset == null) return;
            string path = AssetDatabase.GetAssetPath(asset);
            var contents = PrefabUtility.LoadPrefabContents(path);
            var spec = contents.GetComponent<DecorSpec>() ?? contents.AddComponent<DecorSpec>();
            spec.weight = weight;
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        static void Set(SerializedObject so, string field, List<GameObject> arr)
        {
            var prop = so.FindProperty(field);
            prop.arraySize = arr.Count;
            for (int i = 0; i < arr.Count; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = arr[i];
        }

        public static void Clear(SerializedObject caveSo)
        {
            Set(caveSo, "decorFloor", new List<GameObject>());
            Set(caveSo, "decorWall", new List<GameObject>());
            Set(caveSo, "decorCeiling", new List<GameObject>());
        }

        /// <summary>Fills the decor lists with the Tripo models only (no placeholders). Weights/scales live in DecorSpec.</summary>
        public static void Apply(SerializedObject caveSo)
        {
            var floor = new List<GameObject>();
            var wall = new List<GameObject>();
            var ceiling = new List<GameObject>();
            for (int i = 0; i < 4; i++)
            {
                floor.Add(Make("Stump", i, false, 2f, 0.7f, 1.5f));
                floor.Add(Make("Bones", i, false, 0.25f, 0.7f, 1.2f));
                floor.Add(Make("Plate", i, false, 0.3f, 0.8f, 1.4f));
                wall.Add(Make("WallCrystal", i, false, 1f, 0.7f, 1.3f));
                ceiling.Add(Make("Roots", i, true, 3f, 0.7f, 1.4f));
            }
            float[] pipeW = { 0.5f, 0.4f, 0.3f, 0.5f };
            for (int i = 0; i < 4; i++) ceiling.Add(Make("Pipe", i, true, pipeW[i], 0.7f, 1.2f));
            floor.RemoveAll(g => g == null); wall.RemoveAll(g => g == null); ceiling.RemoveAll(g => g == null);
            Set(caveSo, "decorFloor", floor); Set(caveSo, "decorWall", wall); Set(caveSo, "decorCeiling", ceiling);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Rock Bottom/Apply Decor Models To Cave")]
        static void ApplyToOpenScene() => Run(true);

        [MenuItem("Rock Bottom/Clear Cave Decor")]
        static void ClearOpenScene() => Run(false);

        static void Run(bool place)
        {
            var cave = Object.FindFirstObjectByType<CaveGenerator>();
            if (cave == null) { Debug.LogError("[Decor] no CaveGenerator in the open scene"); return; }
            var so = new SerializedObject(cave);
            if (place) Apply(so); else Clear(so);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(cave);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cave.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log(place ? "[Decor] decor models placed" : "[Decor] decor cleared");
        }

    }
}
