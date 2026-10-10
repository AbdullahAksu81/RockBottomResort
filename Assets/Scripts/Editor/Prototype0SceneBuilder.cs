#if UNITY_EDITOR
using RockBottom.Core;
using RockBottom.Player;
using RockBottom.UI;
using RockBottom.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Menu: Rock Bottom > Build Prototype 0 Bootstrap.
    /// Creates the Player prefab and the Bootstrap scene (NetworkManager, day clock, test room, samples).
    /// Re-running rebuilds both from scratch.
    /// </summary>
    public static class Prototype0SceneBuilder
    {
        const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        [MenuItem("Rock Bottom/Build Prototype 0 Bootstrap")]
        public static void Build()
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Materials");

            var playerPrefab = BuildPlayerPrefab();
            BuildScene(playerPrefab);

            AssetDatabase.SaveAssets();
            Debug.Log("Rock Bottom: Bootstrap scene and Player prefab created. Press Play.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        static Material GetMaterial(string name, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("Player");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            root.AddComponent<NetworkObject>();
            root.AddComponent<ClientNetworkTransform>();
            root.AddComponent<PlayerInventory>();
            root.AddComponent<PlayerLedger>();
            root.AddComponent<PlayerInteractor>();
            var fp = root.AddComponent<FirstPersonPlayer>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            var listener = camGo.AddComponent<AudioListener>();

            var so = new SerializedObject(fp);
            so.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
            so.FindProperty("playerCamera").objectReferenceValue = cam;
            so.FindProperty("audioListener").objectReferenceValue = listener;
            so.FindProperty("bodyRenderer").objectReferenceValue = body.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void BuildScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Test room: floor + a few boxes to move around.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            for (int i = 0; i < 5; i++)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = $"Box {i}";
                box.transform.position = new Vector3(4f + i * 2f, 0.5f + i * 0.5f, 6f);
                box.transform.localScale = new Vector3(1.5f, 1f + i, 1.5f);
            }

            // Sample prefabs (spawned by the host at runtime) + day clock/manager (in-scene network object).
            var mossPrefab = BuildSamplePrefab(ItemType.Moss, GetMaterial("Moss", new Color(0.35f, 0.85f, 0.3f)));
            var crystalPrefab = BuildSamplePrefab(ItemType.Crystal, GetMaterial("Crystal", new Color(0.4f, 0.9f, 1f)));

            var clockGo = new GameObject("DayClock");
            RefreshNetworkObject(clockGo.AddComponent<NetworkObject>());
            clockGo.AddComponent<DayClock>();
            var spawner = clockGo.AddComponent<SampleSpawner>();
            clockGo.AddComponent<DayManager>();
            var spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("mossPrefab").objectReferenceValue = mossPrefab;
            spawnerSo.FindProperty("crystalPrefab").objectReferenceValue = crystalPrefab;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            new GameObject("HUD").AddComponent<HudBasic>();

            var nmGo = new GameObject("NetworkManager");
            var nm = nmGo.AddComponent<NetworkManager>();
            var utp = nmGo.AddComponent<UnityTransport>();
            if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = utp;
            nm.NetworkConfig.PlayerPrefab = playerPrefab;
            var defaults = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (defaults != null)
            {
                foreach (var prefab in new[] { mossPrefab, crystalPrefab })
                {
                    if (!defaults.Contains(prefab)) defaults.Add(new NetworkPrefab { Prefab = prefab });
                }
                EditorUtility.SetDirty(defaults);
                if (!nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Contains(defaults))
                    nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(defaults);
            }
            nmGo.AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Scene-object hashes need an asset-backed scene, so refresh them after the first save, then save again.
            foreach (var no in Object.FindObjectsByType<NetworkObject>(FindObjectsSortMode.None)) RefreshNetworkObject(no);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>
        /// NetworkObjects added from script have no GlobalObjectIdHash / in-scene flag until the
        /// component's editor validation runs; without it the host never spawns them.
        /// </summary>
        static void RefreshNetworkObject(NetworkObject no)
        {
            var validate = typeof(NetworkObject).GetMethod("OnValidate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            validate?.Invoke(no, null);
            EditorUtility.SetDirty(no);
        }

        static GameObject BuildSamplePrefab(ItemType type, Material mat)
        {
            var go = GameObject.CreatePrimitive(type == ItemType.Moss ? PrimitiveType.Sphere : PrimitiveType.Cube);
            go.name = type.ToString();
            go.transform.position = new Vector3(0f, type == ItemType.Moss ? 0.2f : 0.3f, 0f); // spawn height
            go.transform.localScale = type == ItemType.Moss ? Vector3.one * 0.4f : new Vector3(0.4f, 0.6f, 0.4f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Collider>().isTrigger = true; // walk through; still hit by the interact raycast
            go.AddComponent<NetworkObject>();
            go.AddComponent<Pickup>().type = type;
            string path = $"Assets/Prefabs/{type}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
#endif
