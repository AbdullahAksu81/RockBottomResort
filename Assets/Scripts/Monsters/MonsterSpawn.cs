using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>Host-side helper for monsters that live in Resources/Monsters/*.prefab (network prefabs).</summary>
    public static class MonsterSpawn
    {
        public static NetworkObject Spawn(string resourcePath, Vector3 position)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return null;
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) { Debug.LogWarning("[MonsterSpawn] prefab missing: " + resourcePath); return null; }
            var go = Object.Instantiate(prefab, position, Quaternion.Euler(0f, Random.Range(0, 360), 0f));
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            var sp = RockBottom.World.SampleSpawner.Instance;
            if (sp != null) sp.Track(no);
            return no;
        }
    }
}
