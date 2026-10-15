#if UNITY_EDITOR
using System.IO;
using RockBottom.Player;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Builds Assets/Resources/Avatar/GuestAvatar.prefab from the character FBX (rig + clothing meshes + face decal) and wires
    /// <see cref="GuestAvatarParts"/> to the outfit materials. Re-run after re-exporting the FBX from Blender.
    /// </summary>
    public static class GuestAvatarPrefabBuilder
    {
        const string FbxPath = "Assets/Models/character_male/character_male_outfits.fbx";
        const string MatDir = "Assets/Materials/Character/";
        const string PrefabPath = "Assets/Resources/Avatar/GuestAvatar.prefab";

        static Material Mat(string name) { return AssetDatabase.LoadAssetAtPath<Material>(MatDir + name + ".mat"); }

        static SkinnedMeshRenderer Find(GameObject go, string n)
        {
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == n || (n == "Body" && r.name.StartsWith("tripo"))) return r;
            return null;
        }

        /// <summary>One material per facial feature (FacePart shader + its own atlas), created on first use.</summary>
        static Material[] PartMats()
        {
            string[] names = { "EyeL", "EyeR", "BrowL", "BrowR", "Mouth" };
            var shader = Shader.Find("RockBottom/FacePart");
            var mats = new Material[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = MatDir + "FacePart_" + names[i] + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Character/Parts/face_" + names[i] + ".png"));
                EditorUtility.SetDirty(m);
                mats[i] = m;
            }
            return mats;
        }

        static void EnsureLayoutAsset()
        {
            string path = "Assets/Resources/Avatar/FaceLayout.asset";
            if (AssetDatabase.LoadAssetAtPath<FaceLayout>(path) != null) return;
            var l = ScriptableObject.CreateInstance<FaceLayout>();
            l.ResetAll();
            AssetDatabase.CreateAsset(l, path);
        }

        [MenuItem("Rock Bottom/Build Guest Avatar Prefab")]
        public static string Build()
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbx == null) return "FBX not found: " + FbxPath;

            // skin material: plain white-based lit material that AvatarLook.Skins tints per guest
            string skinPath = MatDir + "Avatar_Skin.mat";
            var skin = AssetDatabase.LoadAssetAtPath<Material>(skinPath);
            if (skin == null)
            {
                skin = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                skin.SetFloat("_Smoothness", 0.15f);
                AssetDatabase.CreateAsset(skin, skinPath);
            }

            Directory.CreateDirectory("Assets/Resources/Avatar");
            EnsureLayoutAsset();
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            inst.name = "GuestAvatar";
            var parts = inst.AddComponent<GuestAvatarParts>();
            parts.body = Find(inst, "Body");
            parts.topShort = Find(inst, "Top_Short");
            parts.topLong = Find(inst, "Top_Long");
            parts.bottomShorts = Find(inst, "Bottom_Shorts");
            parts.bottomLong = Find(inst, "Bottom_Long");
            parts.face = Find(inst, "Face");
            parts.skinMat = skin;
            parts.partMats = PartMats();
            parts.outfits = new[]
            {
                new GuestAvatarParts.Outfit { name = "Resort shirt",   top = GuestAvatarParts.Kind.Short, bottom = GuestAvatarParts.Kind.Short, topMat = Mat("Outfit1_Top"), bottomMat = Mat("Outfit1_Bottom") },
                new GuestAvatarParts.Outfit { name = "Hotel staff",    top = GuestAvatarParts.Kind.Long,  bottom = GuestAvatarParts.Kind.Long,  topMat = Mat("Outfit2_Top"), bottomMat = Mat("Outfit2_Bottom") },
                new GuestAvatarParts.Outfit { name = "Spelunker suit", top = GuestAvatarParts.Kind.Long,  bottom = GuestAvatarParts.Kind.Long,  topMat = Mat("Outfit3_Suit"), bottomMat = Mat("Outfit3_Suit") },
                new GuestAvatarParts.Outfit { name = "Swim trunks",    top = GuestAvatarParts.Kind.None,  bottom = GuestAvatarParts.Kind.Short, topMat = null, bottomMat = Mat("Outfit5_Bottom") },
                new GuestAvatarParts.Outfit { name = "Tracksuit",      top = GuestAvatarParts.Kind.Long,  bottom = GuestAvatarParts.Kind.Long,  topMat = Mat("Outfit6_Top"), bottomMat = Mat("Outfit6_Bottom") },
            };
            // the decal is a thin overlay: no shadows, no culling surprises when the rig moves
            foreach (var d in new[] { parts.face }) if (d != null) { d.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; d.updateWhenOffscreen = true; }

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath);
            Object.DestroyImmediate(inst);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Built " + PrefabPath;
        }
    }
}
#endif
