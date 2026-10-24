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
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Players/Hazmat/Mixamo/Hazmat_Mixamo.fbx");
            if (fbx == null) { Debug.LogError("[HazmatAvatarBuilder] Hazmat_Mixamo.fbx not found"); return; }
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
            // the hat is its own mesh (exported from the Blender scene in the body's coordinates, body 0.978 tall), parented to the Head bone
            var hatFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Players/Hazmat/Hazmat_Hat.fbx");
            var head = FindBone(m.transform, "mixamorig:Head");
            if (hatFbx != null && head != null && !first)
            {
                var h = (GameObject)PrefabUtility.InstantiatePrefab(hatFbx, root.transform);
                h.name = "Hat";
                float hk = Height / 0.978f;
                const float HatUp = 0.025f, HatBack = 0.015f;
                h.transform.position = new Vector3(b.center.x, root.transform.position.y, b.center.z) + new Vector3(0f, 0f, 0f);
                h.transform.localScale = Vector3.one * hk;   // keep the FBX's own -90 degree X import rotation (Blender Z-up to Unity Y-up)
                foreach (var r in h.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = hat;
                h.transform.position += new Vector3(0f, HatUp, -HatBack);   // the brim covered the top of the mask lenses: lifted and moved back a little
                h.transform.SetParent(head, true);
            }
            else Debug.LogWarning("[HazmatAvatarBuilder] hat not attached (hat fbx=" + (hatFbx != null) + " head=" + (head != null) + ")");
            // BackMount: a point just outside the back of the torso (on Spine2) where the guest's back number is drawn
            var spine = FindBone(m.transform, "mixamorig:Spine2");
            var smr = m.GetComponentInChildren<SkinnedMeshRenderer>();
            if (spine != null && smr != null)
            {
                float zmin = float.MaxValue; var l2w = smr.transform.localToWorldMatrix;
                foreach (var v in smr.sharedMesh.vertices)
                {
                    var w = l2w.MultiplyPoint3x4(v);
                    if (Mathf.Abs(w.y - spine.position.y) < 0.08f && Mathf.Abs(w.x - spine.position.x) < 0.15f) zmin = Mathf.Min(zmin, w.z);
                }
                if (zmin < float.MaxValue)
                {
                    var mount = new GameObject("BackMount").transform;
                    mount.position = new Vector3(spine.position.x, spine.position.y - 0.04f, zmin - 0.012f);
                    mount.rotation = Quaternion.identity;   // text faces +Z: readable from behind the guest
                    mount.SetParent(spine, true);
                }
            }
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Avatar")) AssetDatabase.CreateFolder("Assets/Resources", "Avatar");
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Avatar/HazmatAvatar.prefab");
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[HazmatAvatarBuilder] built Assets/Resources/Avatar/HazmatAvatar.prefab (" + (first ? "no renderers" : b.size.ToString()) + ")");
        }

        static Transform FindBone(Transform t, string n)
        {
            if (t.name == n) return t;
            foreach (Transform c in t) { var r = FindBone(c, n); if (r != null) return r; }
            return null;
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
