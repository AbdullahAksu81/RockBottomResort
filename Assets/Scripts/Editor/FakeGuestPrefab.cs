#if UNITY_EDITOR
using RockBottom.Monsters;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    public static class FakeGuestPrefab
    {
        [MenuItem("Tools/Monsters/Build Fake Guest prefab")]
        public static void Build()
        {
            MonsterPrefabBuilder.Build("FakeGuestNet", "", go =>
            {
                var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.35f; cap.height = 1.8f; cap.center = new Vector3(0f, 0.9f, 0f);
                go.AddComponent<FakeGuestAI>();
            });
        }
    }
}
#endif
