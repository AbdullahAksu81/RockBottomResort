#if UNITY_EDITOR
using RockBottom.Monsters;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>Builds the network prefabs of the new monsters in Assets/Resources/Monsters and registers them in DefaultNetworkPrefabs.</summary>
    public static class MonsterPrefabBuilder
    {
        const string Dir = "Assets/Resources/Monsters/";

        [MenuItem("Tools/Monsters/Build Alarm Lamp prefab")]
        public static void BuildAlarmLamp()
        {
            Build("AlarmLampNet", "Assets/Models/Monsters/AlarmLamp/AlarmLamp.fbx", go =>
            {
                var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.32f; sc.center = new Vector3(0f, 0.05f, 0f);
                go.AddComponent<AlarmLampAI>();
            });
        }

        [MenuItem("Tools/Monsters/Build Stone Shark prefab")]
        public static void BuildStoneShark()
        {
            Build("StoneSharkNet", "Assets/Models/Monsters/StoneShark/StoneShark_Static.fbx", go => go.AddComponent<StoneSharkAI>());
        }

        [MenuItem("Tools/Monsters/Build Anti-Gravity Foam prefab")]
        public static void BuildFoam()
        {
            var mat = TransparentMaterial("Assets/Materials/Monsters/FoamBubble.mat", "Assets/Models/Monsters/AntiGravityFoam/BubbleIridescence.png", new Color(1f, 1f, 1f, 0.38f));
            Build("AntiGravityFoamNet", "Assets/Models/Monsters/AntiGravityFoam/AntiGravityFoam.fbx", go =>
            {
                var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.5f; sc.isTrigger = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                go.AddComponent<AntiGravityFoamAI>();
            });
        }

        [MenuItem("Tools/Monsters/Build Acoustic Crystal prefab")]
        public static void BuildCrystal()
        {
            var mat = TransparentMaterial("Assets/Materials/Monsters/CrystalGlow.mat", "Assets/Models/Monsters/AcousticCrystal/AcousticCrystal_tex.png", new Color(1f, 1f, 1f, 0.92f));
            Build("AcousticCrystalNet", "Assets/Models/Monsters/AcousticCrystal/AcousticCrystal.fbx", go =>
            {
                go.AddComponent<SphereCollider>();
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                go.AddComponent<AcousticCrystalAI>();
            });
        }

        [MenuItem("Tools/Monsters/Build Amber Scorpion prefabs")]
        public static void BuildScorpion()
        {
            var body = TransparentMaterial("Assets/Materials/Monsters/ScorpionBody.mat", "Assets/Models/Monsters/AmberScorpion/AmberScorpion_tex.png", new Color(1f, 1f, 1f, 1f));
            var resin = TransparentMaterial("Assets/Materials/Monsters/ResinAmber.mat", "Assets/Models/Monsters/AmberScorpion/Resin_tex.png", new Color(1f, 0.75f, 0.35f, 0.55f));
            Build("AmberScorpionNet", "Assets/Models/Monsters/AmberScorpion/AmberScorpion_Rigged.fbx", go =>
            {
                go.transform.Find("Model").localScale = Vector3.one * 0.6f;   // imported model is ~3 m long: scale to a ~1.8 m scorpion
                var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.5f; cap.height = 1.6f; cap.center = new Vector3(0f, 0.45f, 0.1f); cap.direction = 2;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = body;
                go.AddComponent<AmberScorpionAI>();
            });
            Build("AmberStatueNet", "Assets/Models/Monsters/AmberScorpion/AmberShell.fbx", go =>
            {
                var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.5f; cap.height = 1.9f; cap.center = new Vector3(0f, 0.95f, 0f); cap.isTrigger = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = resin;
                go.AddComponent<AmberStatue>();
            });
        }

        [MenuItem("Tools/Monsters/Build Disco Eye prefab")]
        public static void BuildDiscoEye()
        {
            var mat = TransparentMaterial("Assets/Materials/Monsters/DiscoEye.mat", "Assets/Models/Monsters/DiscoEye/DiscoEye_tex.png", new Color(1f, 1f, 1f, 1f));
            Build("DiscoEyeNet", "Assets/Models/Monsters/DiscoEye/DiscoEye.fbx", go =>
            {
                var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.6f; sc.center = new Vector3(0f, -1.4f, 0f); sc.isTrigger = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                go.AddComponent<DiscoEyeAI>();
            });
        }

        [MenuItem("Tools/Monsters/Build Neural Tick prefab")]
        public static void BuildTick()
        {
            var mat = TransparentMaterial("Assets/Materials/Monsters/NeuralTick.mat", "Assets/Models/Monsters/NeuralTick/NeuralTick_tex.png", new Color(1f, 1f, 1f, 0.85f));
            Build("NeuralTickNet", "Assets/Models/Monsters/NeuralTick/NeuralTick_Rigged.fbx", go =>
            {
                go.transform.Find("Model").localScale = Vector3.one * 1.5f;   // imported tick is only ~0.5 m: readable on a player's back
                var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.3f; cap.height = 0.9f; cap.center = new Vector3(0f, 0.25f, 0f); cap.direction = 2;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                go.AddComponent<NeuralTickAI>();
            });
        }

        [MenuItem("Tools/Monsters/Build Soul Swapper prefab")]
        public static void BuildSoulSwapper()
        {
            var mat = TransparentMaterial("Assets/Materials/Monsters/SoulJelly.mat", "Assets/Models/Monsters/RuhDegistirici/RuhDegistirici_tex_gray.png", new Color(0.62f, 0.3f, 1f, 0.55f));
            Build("SoulSwapperNet", "Assets/Models/Monsters/RuhDegistirici/RuhDegistirici.fbx", go =>
            {
                var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.5f; sc.center = new Vector3(0f, -0.15f, 0f); sc.isTrigger = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
                go.AddComponent<SoulSwapperAI>();
            });
        }

        [MenuItem("Tools/Monsters/Build Dummy Player prefab")]
        public static void BuildDummy()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Test")) AssetDatabase.CreateFolder("Assets/Resources", "Test");
            var root = new GameObject("DummyPlayerNet");
            var cc = root.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();
            root.AddComponent<RockBottom.Player.PlayerHealth>();
            root.AddComponent<RockBottom.Player.DummyPlayer>();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Players/Hazmat/Hazmat_Rigged.fbx");
            if (model != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                m.name = "Model";
                var suit = StandardMaterial("Assets/Materials/Monsters/DummySuit.mat", "Assets/Models/Players/Hazmat/Hazmat_Suit_Tint_512.png", new Color(1f, 0.55f, 0.15f));
                var hat = StandardMaterial("Assets/Materials/Monsters/DummyHat.mat", "Assets/Models/Players/Hazmat/Hazmat_Hat_Tint_512.png", new Color(1f, 0.85f, 0.1f));
                foreach (var r in m.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.Contains("Headless")) { r.gameObject.SetActive(false); continue; }
                    r.sharedMaterial = r.name.Contains("Hat") ? hat : suit;
                }
                // normalise to a 1.8 m tall figure standing on the root
                var b = new Bounds(); bool first = true;
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                { if (!r.gameObject.activeInHierarchy) continue; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                if (!first && b.size.y > 0.01f)
                {
                    float k = 1.8f / b.size.y;
                    m.transform.localScale = Vector3.one * k;
                    m.transform.localPosition = new Vector3(0f, -(b.min.y - m.transform.position.y) * k, 0f);
                }
            }
            var path = "Assets/Resources/Test/DummyPlayerNet.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (list != null && !list.Contains(prefab)) { list.Add(new NetworkPrefab { Prefab = prefab }); EditorUtility.SetDirty(list); }
            AssetDatabase.SaveAssets();
            Debug.Log("[MonsterPrefabBuilder] built " + path);
        }

        static Material StandardMaterial(string path, string texturePath, Color tint)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Unlit URP material with alpha blending. Saved as an asset so it ships with the build.</summary>
        public static Material TransparentMaterial(string path, string texturePath, Color tint)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Monsters")) AssetDatabase.CreateFolder("Assets/Materials", "Monsters");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null) { mat.SetTexture("_BaseMap", tex); }
            mat.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Tools/Monsters/Build all new monster prefabs")]
        public static void BuildAll() { BuildAlarmLamp(); BuildStoneShark(); BuildFoam(); BuildCrystal(); BuildScorpion(); BuildDiscoEye(); BuildTick(); BuildSoulSwapper(); }

        /// <summary>Root with NetworkObject + server-authoritative NetworkTransform + kinematic Rigidbody, model as child.</summary>
        public static GameObject Build(string name, string modelPath, System.Action<GameObject> addParts)
        {
            var root = new GameObject(name);
            root.AddComponent<NetworkObject>();
            var nt = root.AddComponent<NetworkTransform>();
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                m.name = "Model"; m.transform.localPosition = Vector3.zero;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            }
            else Debug.LogWarning("[MonsterPrefabBuilder] model missing: " + modelPath);
            addParts?.Invoke(root);
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Monsters")) AssetDatabase.CreateFolder("Assets/Resources", "Monsters");
            var path = Dir + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (list != null && !list.Contains(prefab)) { list.Add(new NetworkPrefab { Prefab = prefab }); EditorUtility.SetDirty(list); }
            AssetDatabase.SaveAssets();
            Debug.Log("[MonsterPrefabBuilder] built " + path);
            return prefab;
        }
    }
}
#endif
