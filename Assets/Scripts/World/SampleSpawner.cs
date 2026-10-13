using RockBottom.Core;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Host-only: spawns and clears the day's cave samples. Placeholder random scatter on a flat test room;
    /// replaced by seeded cave generation later (GDD 3.11).
    /// </summary>
    public class SampleSpawner : NetworkBehaviour
    {
        [SerializeField] GameObject mossPrefab;
        [SerializeField] GameObject crystalClusterPrefab;
        [SerializeField] GameObject spiderPrefab;
        [SerializeField] GameObject mushroomPrefab;
        [SerializeField] GameObject bagPrefab;
        [SerializeField] GameObject partPrefab;
        [SerializeField] float areaHalfSize = 15f;
        [SerializeField] float spawnClearRadius = 4f;

        public static SampleSpawner Instance { get; private set; }

        readonly List<NetworkObject> spawned = new List<NetworkObject>();
        System.Random rng;

        void Awake() { Instance = this; }

        /// <summary>Register a runtime-spawned object (e.g. crystal drops) so it is cleaned up with the day.</summary>
        public void Track(NetworkObject no) { if (IsServer) spawned.Add(no); }

        /// <summary>Host: drop a downed player's samples in a lost bag at their feet (GDD 3.8).</summary>
        public void ServerDropBag(Vector3 pos, ulong ownerId, int moss, int crystal, ulong gear = 0)
        {
            if (!IsServer || bagPrefab == null || (moss + crystal <= 0 && gear == 0)) return;
            var go = Instantiate(bagPrefab, new Vector3(pos.x, pos.y + 0.25f, pos.z), Quaternion.identity);
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            var bag = go.GetComponent<LostBag>();
            bag.Moss.Value = moss; bag.Crystal.Value = crystal; bag.Gear.Value = gear; bag.OriginalOwner.Value = ownerId;
            spawned.Add(no);
        }

        /// <summary>Supply per GDD: more than demand so that trading and surplus are possible.</summary>
        public void SpawnDay(int day, int totalOrderMoss, int totalOrderCrystal, int seedSalt = 0, int totalOrderParts = 0)
        {
            if (!IsServer) return;
            if (CaveGenerator.Instance != null) CaveGenerator.Instance.ServerEnsureGenerated();
            rng = new System.Random(day * 7919 + 1234 + seedSalt);
            SpawnMany(mossPrefab, totalOrderMoss * 2 + 4);
            SpawnMany(crystalClusterPrefab, Mathf.CeilToInt((totalOrderCrystal * 3 + 1) / 2f)); // each cluster yields 1-2 crystals
            SpawnMushrooms(2 + Mathf.CeilToInt(totalOrderMoss / 2f));
            SpawnParts(totalOrderParts);
        }

        /// <summary>Mechanical parts (GDD 3.16): about 25% more part units than the lists ask for, in mixed sizes.</summary>
        void SpawnParts(int totalUnitsAsked)
        {
            if (partPrefab == null || totalUnitsAsked <= 0 || CaveGenerator.Instance == null || !CaveGenerator.Instance.IsGenerated) return;
            if (rng == null) rng = new System.Random(55);
            int players = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClientsList.Count : 1;
            bool largeExists = false;
            foreach (var p in PartItem.All) if (p.Size == PartSize.Large) { largeExists = true; break; }
            int target = Mathf.CeilToInt(totalUnitsAsked * 1.25f) + 1, units = 0;
            while (units < target)
            {
                // With a team there is always one heavy two-person part (the co-op moment); otherwise small/medium.
                PartSize size = (players >= 2 && !largeExists) ? PartSize.Large : rng.NextDouble() < 0.5 ? PartSize.Medium : PartSize.Small;
                if (size == PartSize.Large) largeExists = true;
                SpawnPartAt(size, CaveGenerator.Instance.RandomSamplePoint(rng, 14f));
                PartItem last = PartItem.All.Count > 0 ? PartItem.All[PartItem.All.Count - 1] : null;
                units += last != null ? last.Units : 1;
            }
        }

        /// <summary>Host: spawn one part of a given size at a floor point (also used by the F6 test key).</summary>
        public PartItem SpawnPartAt(PartSize size, Vector3 pos)
        {
            if (!IsServer || partPrefab == null) return null;
            var go = Instantiate(partPrefab, pos, Quaternion.Euler(0f, rng != null ? rng.Next(0, 360) : 0, 0f));
            var part = go.GetComponent<PartItem>();
            part.SizeValue.Value = (byte)size;
            part.RestPos.Value = new Vector3(pos.x, pos.y + part.Height * 0.5f, pos.z);
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            spawned.Add(no);
            return part;
        }

        /// <summary>Extra supply when a player joins mid-day.</summary>
        public void AddSupply(int orderMoss, int orderCrystal, int orderParts = 0)
        {
            if (!IsServer) return;
            if (CaveGenerator.Instance != null) CaveGenerator.Instance.ServerEnsureGenerated();
            if (rng == null) rng = new System.Random(99);
            SpawnMany(mossPrefab, orderMoss * 2);
            SpawnMany(crystalClusterPrefab, Mathf.CeilToInt(orderCrystal * 3 / 2f));
            SpawnMushrooms(1 + orderMoss / 2);
            SpawnParts(orderParts);
        }

        /// <summary>Host only: spawn one spider at an exact point (used by the director).</summary>
        public void SpawnSpiderAt(Vector3 pos)
        {
            if (!IsServer || spiderPrefab == null) return;
            var go = Instantiate(spiderPrefab, pos, Quaternion.Euler(0f, Random.Range(0, 360), 0f));
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            spawned.Add(no);
        }

        public void SpawnSpiders(int count)
        {
            if (!IsServer || spiderPrefab == null || CaveGenerator.Instance == null || !CaveGenerator.Instance.IsGenerated) return;
            if (rng == null) rng = new System.Random(77);
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = CaveGenerator.Instance.RandomSamplePoint(rng, 14f); // keep them away from the lobby
                var go = Instantiate(spiderPrefab, pos, Quaternion.Euler(0f, rng.Next(0, 360), 0f));
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                spawned.Add(no);
            }
        }

        int epoch; // bumped on ClearAll so pending respawns from a previous day are dropped

        /// <summary>Host only: a spider died; a new one wanders in after the delay.</summary>
        public void ScheduleSpiderRespawn(float delay)
        {
            if (!IsServer) return;
            StartCoroutine(RespawnSpider(delay, epoch));
        }

        System.Collections.IEnumerator RespawnSpider(float delay, int myEpoch)
        {
            yield return new WaitForSeconds(delay);
            if (myEpoch != epoch || spiderPrefab == null) yield break;
            if (DayClock.Instance != null && DayClock.Instance.DayOver.Value) yield break;
            if (CaveGenerator.Instance == null || !CaveGenerator.Instance.IsGenerated) yield break;
            if (rng == null) rng = new System.Random(55);
            Vector3 pos = Vector3.zero;
            for (int i = 0; i < 12; i++) // prefer a spot away from every player
            {
                pos = CaveGenerator.Instance.RandomSamplePoint(rng, 14f);
                bool far = true;
                foreach (var c in NetworkManager.Singleton.ConnectedClientsList)
                    if (c.PlayerObject != null && (c.PlayerObject.transform.position - pos).magnitude < 25f) { far = false; break; }
                if (far) break;
            }
            var go = Instantiate(spiderPrefab, pos, Quaternion.Euler(0f, rng.Next(0, 360), 0f));
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            spawned.Add(no);
        }

        public void ClearAll()
        {
            if (!IsServer) return;
            epoch++;
            foreach (var no in spawned)
                if (no != null && no.IsSpawned) no.Despawn(true);
            spawned.Clear();
        }

        void SpawnMushrooms(int count)
        {
            if (mushroomPrefab == null) return;
            count = Mathf.CeilToInt(count * RockBottom.Core.RunModifiers.MushroomCount);
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = CaveGenerator.Instance != null && CaveGenerator.Instance.IsGenerated
                    ? CaveGenerator.Instance.RandomSamplePoint(rng) : new Vector3(5f + i, 0f, 5f);
                var go = Instantiate(mushroomPrefab, new Vector3(pos.x, pos.y + mushroomPrefab.transform.position.y, pos.z), Quaternion.identity);
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                int roll = rng.Next(100); // mostly white, some red, a few blue
                go.GetComponent<Mushroom>().Kind.Value = (byte)(roll < 55 ? MushroomKind.White : roll < 85 ? MushroomKind.Red : MushroomKind.Blue);
                spawned.Add(no);
            }
        }

        void SpawnMany(GameObject prefab, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 pos;
                if (CaveGenerator.Instance != null && CaveGenerator.Instance.IsGenerated)
                {
                    pos = CaveGenerator.Instance.RandomSamplePoint(rng);
                }
                else
                {
                    float x, z;
                    do
                    {
                        x = (float)(rng.NextDouble() * areaHalfSize * 2 - areaHalfSize);
                        z = (float)(rng.NextDouble() * areaHalfSize * 2 - areaHalfSize);
                    } while (x * x + z * z < spawnClearRadius * spawnClearRadius);
                    pos = new Vector3(x, 0f, z);
                }

                var go = Instantiate(prefab, new Vector3(pos.x, pos.y + prefab.transform.position.y, pos.z),
                    Quaternion.Euler(0f, rng.Next(0, 90), 0f));
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                spawned.Add(no);
            }
        }
    }
}
