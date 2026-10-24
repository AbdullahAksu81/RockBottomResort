using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Builds Resources/Avatar/HazmatArms.prefab: the Hazmat avatar with the body mesh cut down to the arms and gloves (the 2-finger mitten hands),
    /// same skeleton, scale and material as HazmatAvatar. The first-person view parents it to the camera and drives it with IK.
    /// </summary>
    public static class HazmatArmsBuilder
    {
        const string FbxPath = "Assets/Models/Players/Hazmat/Mixamo/Hazmat_Mixamo.fbx";
        const string MeshPath = "Assets/Models/Players/Hazmat/HazmatArms_Mesh.asset";
        const string PrefabPath = "Assets/Resources/Avatar/HazmatArms.prefab";

        [MenuItem("Tools/Characters/Build Hazmat first-person arms")]
        public static void Build()
        {
            var imp = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (imp != null && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
            var avatar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Avatar/HazmatAvatar.prefab");
            if (avatar == null) { Debug.LogError("[HazmatArms] HazmatAvatar.prefab missing"); return; }
            var root = (GameObject)PrefabUtility.InstantiatePrefab(avatar);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "HazmatArms";
            SkinnedMeshRenderer body = null;
            foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (!s.name.Contains("Hat") && !s.name.Contains("Headless") && s.sharedMesh != null && (body == null || s.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = s;
            if (body == null) { Debug.LogError("[HazmatArms] body renderer not found"); Object.DestroyImmediate(root); return; }
            var src = body.sharedMesh;
            if (!src.isReadable) { Debug.LogError("[HazmatArms] mesh not readable"); Object.DestroyImmediate(root); return; }

            var bones = body.bones; var keepBone = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                string n = bones[i] != null ? bones[i].name : "";
                keepBone[i] = (n.Contains("Arm") || n.Contains("Hand")) && !n.Contains("Shoulder");
            }
            var bw = src.boneWeights; int vc = src.vertexCount; var keep = new bool[vc]; var remap = new int[vc]; int kept = 0;
            for (int v = 0; v < vc; v++)
            {
                var w = bw[v]; float a = 0f;
                if (keepBone[w.boneIndex0]) a += w.weight0; if (keepBone[w.boneIndex1]) a += w.weight1;
                if (keepBone[w.boneIndex2]) a += w.weight2; if (keepBone[w.boneIndex3]) a += w.weight3;
                keep[v] = a >= 0.5f; remap[v] = keep[v] ? kept++ : -1;
            }
            var mesh = new Mesh { name = "HazmatArms" };
            var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>(); var BW = new List<BoneWeight>();
            var sv = src.vertices; var sn = src.normals; var st = src.tangents; var su = src.uv;
            for (int v = 0; v < vc; v++) if (keep[v])
            {
                V.Add(sv[v]); if (sn.Length > v) N.Add(sn[v]); if (st.Length > v) T.Add(st[v]); if (su.Length > v) U.Add(su[v]); BW.Add(bw[v]);
            }
            mesh.SetVertices(V); if (N.Count == V.Count) mesh.SetNormals(N); if (T.Count == V.Count) mesh.SetTangents(T); if (U.Count == V.Count) mesh.SetUVs(0, U);
            mesh.boneWeights = BW.ToArray(); mesh.bindposes = src.bindposes;
            mesh.subMeshCount = src.subMeshCount; int tris = 0;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var idx = src.GetTriangles(s); var o = new List<int>();
                for (int i = 0; i < idx.Length; i += 3)
                    if (keep[idx[i]] && keep[idx[i + 1]] && keep[idx[i + 2]]) { o.Add(remap[idx[i]]); o.Add(remap[idx[i + 1]]); o.Add(remap[idx[i + 2]]); }
                mesh.SetTriangles(o, s); tris += o.Count / 3;
            }
            mesh.RecalculateBounds();
            // drop the vertices no triangle uses
            AssetDatabase.CreateAsset(mesh, MeshPath);
            body.sharedMesh = mesh;
            body.updateWhenOffscreen = true;
            // no hat, no back number mount, no other renderers
            var kill = new List<GameObject>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r != body) kill.Add(r.gameObject);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "BackMount") kill.Add(t.gameObject);
            foreach (var g in kill) if (g != null) Object.DestroyImmediate(g);
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Avatar")) AssetDatabase.CreateFolder("Assets/Resources", "Avatar");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[HazmatArms] built " + PrefabPath + ": " + kept + " of " + vc + " vertices, " + tris + " triangles");
        }
    }
}
