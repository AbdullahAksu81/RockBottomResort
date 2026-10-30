using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Weapons > Build Prefabs: turns the Blender export (Tools/export_weapons.py → Assets/Weapons) into prefabs under Resources/Weapons.
    /// Every prefab: root (unit scale, metres) → Model (the FBX with its materials), Grip (the pivot, where the hand holds it) and, for guns,
    /// Muzzle (the barrel tip). Guns face +Z, up is +Y. Safe to run again.
    /// </summary>
    public static class WeaponImporter
    {
        const string Root = "Assets/Weapons";

        [System.Serializable] class Entry { public string name, kind, fbx, source; public string[] slots; }
        [System.Serializable] class Manifest { public Entry[] weapons; }

        [MenuItem("Weapons/Build Prefabs")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var man = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "/weapons_manifest.json"));
            Directory.CreateDirectory(Root + "/Materials"); Directory.CreateDirectory("Assets/Resources/Weapons");
            foreach (var e in man.weapons) BuildOne(e);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        }

        static void BuildOne(Entry e)
        {
            string fbxPath = Root + "/" + e.fbx;
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) { Debug.LogError("[Weapons] FBX not found: " + fbxPath); return; }
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.globalScale = 1f; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.None;
            mi.meshCompression = ModelImporterMeshCompression.Off; mi.isReadable = false; mi.importCameras = false; mi.importLights = false;
            mi.SaveAndReimport();

            // materials: one URP Lit per distinct texture
            var mats = new Dictionary<string, Material>();
            var slotMats = new List<Material>();
            foreach (var s in e.slots)
            {
                if (string.IsNullOrEmpty(s)) { slotMats.Add(null); continue; }
                if (!mats.TryGetValue(s, out var m))
                {
                    string texPath = Root + "/Textures/" + s;
                    var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                    if (ti != null)
                    {
                        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.alphaSource = TextureImporterAlphaSource.None;
                        ti.maxTextureSize = 1024; ti.wrapMode = TextureWrapMode.Repeat; ti.filterMode = FilterMode.Bilinear; ti.SaveAndReimport();
                    }
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                    string matPath = Root + "/Materials/" + Path.GetFileNameWithoutExtension(s) + ".mat";
                    m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, matPath); }
                    m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f);
                    EditorUtility.SetDirty(m); mats[s] = m;
                }
                slotMats.Add(m);
            }

            // prefab
            var root = new GameObject(e.name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath));
            model.name = "Model"; model.transform.SetParent(root.transform, false);
            Bounds b = new Bounds(Vector3.zero, Vector3.zero); bool first = true; Vector3 muzzle = Vector3.zero;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>(); int n = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : slotMats.Count;
                var arr = new Material[n];
                for (int i = 0; i < n; i++) arr[i] = slotMats[Mathf.Min(i, slotMats.Count - 1)];
                r.sharedMaterials = arr;
                var rb = r.bounds; if (first) { b = rb; first = false; } else b.Encapsulate(rb);
                if (e.kind == "gun" && mf != null && mf.sharedMesh != null)
                {
                    var vs = mf.sharedMesh.vertices; float maxZ = float.MinValue;
                    foreach (var v in vs) { var w = r.transform.TransformPoint(v); if (w.z > maxZ) maxZ = w.z; }
                    Vector3 sum = Vector3.zero; int cnt = 0;
                    foreach (var v in vs) { var w = r.transform.TransformPoint(v); if (w.z > maxZ - 0.004f) { sum += w; cnt++; } }
                    if (cnt > 0) muzzle = sum / cnt;
                }
            }
            var grip = new GameObject("Grip"); grip.transform.SetParent(root.transform, false);
            if (e.kind == "gun") { var mz = new GameObject("Muzzle"); mz.transform.SetParent(root.transform, false); mz.transform.localPosition = muzzle; }
            string prefabPath = "Assets/Resources/Weapons/" + e.name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[Weapons] prefab built: " + e.name + "  size=" + b.size.ToString("0.000") + "  muzzle=" + muzzle.ToString("0.000"));
        }
    }
}
