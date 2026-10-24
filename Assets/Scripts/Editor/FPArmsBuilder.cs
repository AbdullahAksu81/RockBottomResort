using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>Builds Resources/Avatar/FPArms.prefab: the Hazmat avatar with only the arms and hands left in its mesh (first-person view model).</summary>
    public static class FPArmsBuilder
    {
        [MenuItem("Tools/Characters/Build first-person arms prefab")]
        public static void Build()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Avatar/HazmatAvatar.prefab");
            if (src == null) { Debug.LogError("[FPArmsBuilder] HazmatAvatar.prefab missing"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var mesh = smr.sharedMesh; var bones = smr.bones;
            var keepBone = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                string n = bones[i] != null ? bones[i].name : "";
                keepBone[i] = !n.Contains("Shoulder") && (n.Contains("Arm") || n.Contains("Hand"));   // Arm, ForeArm, Hand, fingers (not UpLeg etc.)
                if (n.Contains("UpLeg")) keepBone[i] = false;
            }
            var bw = mesh.boneWeights; var verts = mesh.vertices; var keepV = new bool[verts.Length];
            for (int v = 0; v < verts.Length; v++)
            {
                var w = bw[v]; int best = w.boneIndex0; float bwgt = w.weight0;
                if (w.weight1 > bwgt) { best = w.boneIndex1; bwgt = w.weight1; }
                if (w.weight2 > bwgt) { best = w.boneIndex2; bwgt = w.weight2; }
                if (w.weight3 > bwgt) { best = w.boneIndex3; }
                keepV[v] = keepBone[best];
            }
            var tris = mesh.triangles; var map = new int[verts.Length]; for (int i = 0; i < map.Length; i++) map[i] = -1;
            var nt = new List<int>(); var order = new List<int>();
            for (int t = 0; t < tris.Length; t += 3)
            {
                if (!(keepV[tris[t]] && keepV[tris[t + 1]] && keepV[tris[t + 2]])) continue;
                for (int k = 0; k < 3; k++) { int v = tris[t + k]; if (map[v] < 0) { map[v] = order.Count; order.Add(v); } nt.Add(map[v]); }
            }
            var m = new Mesh { name = "FPArmsMesh", indexFormat = order.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            var nv = new Vector3[order.Count]; var nn = new Vector3[order.Count]; var nu = new Vector2[order.Count]; var nb = new BoneWeight[order.Count];
            var norms = mesh.normals; var uvs = mesh.uv;
            for (int i = 0; i < order.Count; i++) { nv[i] = verts[order[i]]; nn[i] = norms[order[i]]; nu[i] = uvs[order[i]]; nb[i] = bw[order[i]]; }
            m.vertices = nv; m.normals = nn; m.uv = nu; m.boneWeights = nb; m.bindposes = mesh.bindposes; m.triangles = nt.ToArray();
            m.RecalculateBounds(); m.bounds = new Bounds(m.bounds.center, m.bounds.size + Vector3.one * 0.5f);
            AssetDatabase.CreateAsset(m, "Assets/Resources/Avatar/FPArmsMesh.asset");
            smr.sharedMesh = m; smr.updateWhenOffscreen = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (r != smr && r.name.Contains("Hat")) Object.DestroyImmediate(r.gameObject);
            PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/Avatar/FPArms.prefab");
            Object.DestroyImmediate(go);
            Debug.Log("[FPArmsBuilder] built FPArms.prefab: " + order.Count + " verts, " + nt.Count / 3 + " tris of " + tris.Length / 3);
        }
    }
}
