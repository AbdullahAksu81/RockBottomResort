#if UNITY_EDITOR
using System.Collections.Generic;
using RockBottom.Core;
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
    /// Menu: Rock Bottom > Create Monster Test Scene. Builds Assets/Scenes/MonsterTest.unity: the real Player prefab, an arena built at runtime,
    /// a host that starts by itself, the monster test panel (F2) and the usual dev panel (F1). The PS1 cave look needs no setup.
    /// </summary>
    public static class MonsterTestSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/MonsterTest.unity";

        static Material Mat(string name, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        static T Asset<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [MenuItem("Rock Bottom/Create Monster Test Scene")]
        public static string Create()
        {
            MonsterPrefabBuilder.BuildAll();
            MonsterPrefabBuilder.BuildDummy();

            var player = Asset<GameObject>("Assets/Prefabs/Player.prefab");
            if (player == null) { Debug.LogError("Assets/Prefabs/Player.prefab is missing: run Rock Bottom > Build Prototype 0 Bootstrap first."); return null; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.15f, 0.2f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.05f, 0.08f);
            RenderSettings.fogDensity = 0.03f;

            var balanceGo = new GameObject("Balance");
            var balanceSo = new SerializedObject(balanceGo.AddComponent<BalanceHolder>());
            balanceSo.FindProperty("profile").objectReferenceValue = Asset<GameBalanceProfile>("Assets/Settings/GameBalanceProfile.asset");
            balanceSo.ApplyModifiedPropertiesWithoutUndo();

            var lightingGo = new GameObject("CaveLighting");
            var lightingSo = new SerializedObject(lightingGo.AddComponent<CaveLighting>());
            lightingSo.FindProperty("profile").objectReferenceValue = Asset<CaveLightingProfile>("Assets/Settings/CaveLightingProfile.asset");
            lightingSo.ApplyModifiedPropertiesWithoutUndo();

            var arenaGo = new GameObject("MonsterTestArena");
            var arenaSo = new SerializedObject(arenaGo.AddComponent<MonsterTestArena>());
            arenaSo.FindProperty("floorMat").objectReferenceValue = Mat("CaveFloorA", new Color(0.86f, 0.78f, 0.88f));
            arenaSo.FindProperty("wallMat").objectReferenceValue = Mat("CaveWall", new Color(0.62f, 0.82f, 0.82f));
            arenaSo.FindProperty("ceilingMat").objectReferenceValue = Mat("CaveCeiling", new Color(0.52f, 0.58f, 0.72f));
            arenaSo.FindProperty("pillarMat").objectReferenceValue = Mat("CavePillar", new Color(0.96f, 0.76f, 0.66f));
            arenaSo.FindProperty("waterMat").objectReferenceValue = Mat("CaveWater", new Color(0.25f, 0.62f, 0.72f));
            arenaSo.ApplyModifiedPropertiesWithoutUndo();

            new GameObject("HUD").AddComponent<HudBasic>();
            new GameObject("MonsterTestPanel").AddComponent<MonsterTestPanel>();
            new GameObject("AnimTestPanel").AddComponent<RockBottom.UI.AnimTestPanel>();

            var devGo = new GameObject("DevPanel");
            var devSo = new SerializedObject(devGo.AddComponent<DevPanel>());
            devSo.FindProperty("balanceProfile").objectReferenceValue = Asset<GameBalanceProfile>("Assets/Settings/GameBalanceProfile.asset");
            devSo.FindProperty("directorProfile").objectReferenceValue = Asset<DirectorProfile>("Assets/Settings/DirectorProfile.asset");
            devSo.FindProperty("lightingProfile").objectReferenceValue = Asset<CaveLightingProfile>("Assets/Settings/CaveLightingProfile.asset");
            devSo.FindProperty("supplementProfile").objectReferenceValue = Asset<SupplementProfile>("Assets/Settings/SupplementProfile.asset");
            devSo.FindProperty("modifierProfile").objectReferenceValue = Asset<ModifierProfile>("Assets/Settings/ModifierProfile.asset");
            devSo.ApplyModifiedPropertiesWithoutUndo();

            var nmGo = new GameObject("NetworkManager");
            var nm = nmGo.AddComponent<NetworkManager>();
            var utp = nmGo.AddComponent<UnityTransport>();
            if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = utp;
            nm.NetworkConfig.PlayerPrefab = player;
            var defaults = Asset<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (defaults != null && !nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Contains(defaults))
                nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(defaults);
            utp.SetConnectionData("127.0.0.1", 7777, "127.0.0.1");

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) { scenes.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
            AssetDatabase.SaveAssets();
            Debug.Log("Rock Bottom: monster test scene created at " + ScenePath);
            return ScenePath;
        }
    }
}
#endif
