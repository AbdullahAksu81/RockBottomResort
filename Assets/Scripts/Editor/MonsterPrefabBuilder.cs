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

        [MenuItem("Tools/Monsters/Build all new monster prefabs")]
        public static void BuildAll() { BuildAlarmLamp(); BuildStoneShark(); }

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
