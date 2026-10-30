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
        [SerializeField] GameObject crabPrefab;
        GameObject bellboyPrefab; // loaded from Resources/Monsters/BellboyNet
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
        public void ServerDropBag(Vector3 pos, ulong ownerId, int moss, int crystal, ulong gear = 0, ulong loaded = 0)
        {
            if (!IsServer || bagPrefab == null || (moss + crystal <= 0 && gear == 0)) return;
            var go = Instantiate(bagPrefab, new Vector3(pos.x, pos.y + 0.25f, pos.z), Quaternion.identity);
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            var bag = go.GetComponent<LostBag>();
            bag.Moss.Value = moss; bag.Crystal.Value = crystal; bag.Gear.Value = gear; bag.Loaded.Value = loaded; bag.OriginalOwner.Value = ownerId;
            spawned.Add(no);
        }

        /// <summary>Supply per GDD: more than demand so that trading and surplus are possible.</summary>
        public void SpawnDay(int day, int totalOrderMoss, int totalOrderCrystal, int seedSalt = 0)
        {
            if (!IsServer) return;
            if (CaveGenerator.Instance != null) CaveGenerator.Instance.ServerEnsureGenerated();
            rng = new System.Random(day * 7919 + 1234 + seedSalt);
            SpawnMany(mossPrefab, totalOrderMoss * 2 + 4);
            SpawnMany(crystalClusterPrefab, Mathf.CeilToInt((totalOrderCrystal * 3 + 1) / 2f)); // each cluster yields 1-2 crystals
            SpawnMushrooms(2 + Mathf.CeilToInt(totalOrderMoss / 2f));
            SpawnFloorParts();
            SpawnStashes();
            SpawnCollectibles();
        }

        /// <summary>
        /// Lost items (GDD 3.28): 5 + floor of them (6-10) at random floor points, rarity by floor; every secret-room point also gets one from a better table.
        /// Seeded with the day, so a reload gives the same finds.
        /// </summary>
        void SpawnCollectibles()
        {
            var cave = CaveGenerator.Instance; var prog = CaveProgress.Instance;
            if (partPrefab == null || cave == null || prog == null || !cave.IsGenerated || rng == null) return;
            int floor = prog.Floor.Value;
            int count = Mathf.Clamp(Balance.P.lostItemsBase + floor, 1, 14);
            var used = new HashSet<int>(); var taken = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                Vector3 p = cave.RandomSamplePoint(rng, 14f);
                for (int tries = 0; tries < 8; tries++)
                {
                    bool free = true;
                    foreach (var t in taken) if ((t - p).sqrMagnitude < 9f) { free = false; break; }
                    if (free) break;
                    p = cave.RandomSamplePoint(rng, 14f);
                }
                taken.Add(p);
                SpawnCollectibleAt(CollectibleCatalog.Roll(rng, floor, false, used), p);
            }
            foreach (var pt in cave.StashPoints)
                SpawnCollectibleAt(CollectibleCatalog.Roll(rng, floor, true, used), new Vector3(pt.x + 0.9f, pt.y, pt.z));
        }

        /// <summary>Host: one lost item (catalog index) on the floor at pos (also used by the dev panel).</summary>
        public PartItem SpawnCollectibleAt(int catalogIndex, Vector3 pos)
        {
            if (!IsServer || partPrefab == null || catalogIndex < 0 || catalogIndex >= CollectibleCatalog.All.Count) return null;
            var go = Instantiate(partPrefab, pos, Quaternion.Euler(0f, rng != null ? rng.Next(0, 360) : 0, 0f));
            var part = go.GetComponent<PartItem>();
            part.Collectible.Value = (byte)(catalogIndex + 1);
            part.ServerOrigin = pos;
            part.RestPos.Value = new Vector3(pos.x, pos.y + part.Height * 0.5f, pos.z);
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            spawned.Add(no);
            return part;
        }

        /// <summary>
        /// Secret-room stashes (GDD floor plans): money plus a few samples, restocked every day. Placeholder amounts that grow with the floor.
        /// </summary>
        void SpawnStashes()
        {
            var cave = CaveGenerator.Instance; var prog = CaveProgress.Instance;
            if (bagPrefab == null || cave == null || prog == null) return;
            foreach (var pt in cave.StashPoints)
            {
                int floor = prog.Floor.Value;
                var go = Instantiate(bagPrefab, new Vector3(pt.x, pt.y + 0.25f, pt.z), Quaternion.Euler(0f, 20f, 0f));
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                var bag = go.GetComponent<LostBag>();
                bag.Cash.Value = 30 * floor; bag.Moss.Value = 2 + floor / 2; bag.Crystal.Value = 1 + floor / 3;
                bag.OriginalOwner.Value = LostBag.StashOwner;
                spawned.Add(no);
            }
            // Lost suitcases (floor 4 Old Camp): small, refilled every day.
            foreach (var pt in cave.SuitcasePoints)
            {
                int floor = prog.Floor.Value;
                var go = Instantiate(bagPrefab, new Vector3(pt.x, pt.y + 0.25f, pt.z), Quaternion.Euler(0f, 20f + pt.x * 37f, 0f));
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                var bag = go.GetComponent<LostBag>();
                bag.Cash.Value = Balance.P.suitcaseCashPerFloor * floor; bag.Moss.Value = 1; bag.Crystal.Value = 0;
                bag.OriginalOwner.Value = LostBag.StashOwner;
                spawned.Add(no);
            }
        }

        /// <summary>
        /// The deepest open floor's fixed part list (GDD 3.24): exactly what is still missing is placed at random
        /// candidate points. Solo play gets two shaft segments instead of the heavy shaft. Parts already delivered persist.
        /// </summary>
        void SpawnFloorParts()
        {
            var prog = CaveProgress.Instance;
            var cave = CaveGenerator.Instance;
            if (partPrefab == null || prog == null || cave == null || !cave.IsGenerated) return;
            if (prog.Floor.Value != prog.OpenFloors.Value || prog.PartsComplete) return; // cleared floors have no parts
            if (rng == null) rng = new System.Random(55);
            var need = prog.PartsNeed; var have = prog.PartsHave.Value;
            var taken = new List<Vector3>();
            for (int i = 0; i < FloorParts.MaxKinds; i++)
            {
                var kind = (PartKind)i;
                int missing = need.Get(kind) - have.Get(kind);
                if (missing <= 0) continue;
                if (FloorParts.UnitsOf(kind) == 2)
                {
                    // Large part: whole in a team, two medium halves when playing alone.
                    if (prog.PartsSolo.Value) SpawnKind(kind, missing, true, cave, taken, prog);
                    else SpawnKind(kind, (missing + 1) / 2, false, cave, taken, prog);
                }
                else SpawnKind(kind, missing, false, cave, taken, prog);
            }
        }

        void SpawnKind(PartKind kind, int count, bool half, CaveGenerator cave, List<Vector3> taken, CaveProgress prog)
        {
            for (int i = 0; i < count; i++)
            {
                var p = cave.PartPoint(rng, taken, FloorParts.PreferredRooms(prog.Cave.Value, prog.Floor.Value, kind));
                taken.Add(p);
                SpawnPartAt(kind, p, half);
            }
        }

        /// <summary>Host: spawn one part of a given kind at a floor point (also used by the F6 test key).</summary>
        public PartItem SpawnPartAt(PartKind kind, Vector3 pos, bool half = false)
        {
            if (!IsServer || partPrefab == null) return null;
            var go = Instantiate(partPrefab, pos, Quaternion.Euler(0f, rng != null ? rng.Next(0, 360) : 0, 0f));
            var part = go.GetComponent<PartItem>();
            part.KindValue.Value = (byte)kind;
            part.Half.Value = half;
            part.ServerOrigin = pos;
            part.RestPos.Value = new Vector3(pos.x, pos.y + part.Height * 0.5f, pos.z);
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            spawned.Add(no);
            return part;
        }

        /// <summary>Extra supply when a player joins mid-day.</summary>
        public void AddSupply(int orderMoss, int orderCrystal)
        {
            if (!IsServer) return;
            if (CaveGenerator.Instance != null) CaveGenerator.Instance.ServerEnsureGenerated();
            if (rng == null) rng = new System.Random(99);
            SpawnMany(mossPrefab, orderMoss * 2);
            SpawnMany(crystalClusterPrefab, Mathf.CeilToInt(orderCrystal * 3 / 2f));
            SpawnMushrooms(1 + orderMoss / 2);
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

        /// <summary>Host only: spawn one Bellboy at an exact point (used by the director and the dev panel).</summary>
        public void SpawnBellboyAt(Vector3 pos)
        {
            if (!IsServer) return;
            if (bellboyPrefab == null) bellboyPrefab = Resources.Load<GameObject>("Monsters/BellboyNet");
            if (bellboyPrefab == null) { Debug.LogWarning("[SampleSpawner] Monsters/BellboyNet prefab missing"); return; }
            var go = Instantiate(bellboyPrefab, pos, Quaternion.Euler(0f, Random.Range(0, 360), 0f));
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            spawned.Add(no);
        }

        /// <summary>Host: the sleeping spiders of the Spider Nest (floor 4).</summary>
        public void SpawnNestSpiders()
        {
            var cave = CaveGenerator.Instance;
            if (!IsServer || spiderPrefab == null || cave == null || !cave.IsGenerated) return;
            if (rng == null) rng = new System.Random(66);
            foreach (var pt in cave.NestPoints)
            {
                var go = Instantiate(spiderPrefab, pt, Quaternion.Euler(0f, rng.Next(0, 360), 0f));
                var no = go.GetComponent<NetworkObject>();
                no.Spawn(true);
                spawned.Add(no);
                var ai = go.GetComponent<RockBottom.Monsters.SpiderAI>();
                if (ai != null) ai.ServerSetNest(pt);
            }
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

        /// <summary>Host: Welcome Crabs (floor 3) in the shallow water. One always waits at a stone ford (the "Crab var" crossing); floors without wading water get none.</summary>
        public void SpawnCrabs(int count)
        {
            var cave = CaveGenerator.Instance;
            if (!IsServer || crabPrefab == null || cave == null || !cave.IsGenerated || cave.CrabPoints.Count == 0) return;
            if (rng == null) rng = new System.Random(88);
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = i == 0 && cave.CrabFordPoints.Count > 0
                    ? cave.CrabFordPoints[rng.Next(cave.CrabFordPoints.Count)]
                    : cave.CrabPoints[rng.Next(cave.CrabPoints.Count)];
                SpawnCrabAt(pos);
            }
        }

        void SpawnCrabAt(Vector3 pos)
        {
            var go = Instantiate(crabPrefab, pos, Quaternion.Euler(0f, rng.Next(0, 360), 0f));
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            spawned.Add(no);
        }

        /// <summary>Host only: a crab died; a new one scuttles in after the delay.</summary>
        public void ScheduleCrabRespawn(float delay)
        {
            if (!IsServer) return;
            StartCoroutine(RespawnCrab(delay, epoch));
        }

        System.Collections.IEnumerator RespawnCrab(float delay, int myEpoch)
        {
            yield return new WaitForSeconds(delay);
            var cave = CaveGenerator.Instance;
            if (myEpoch != epoch || crabPrefab == null || cave == null || !cave.IsGenerated || cave.CrabPoints.Count == 0) yield break;
            if (DayClock.Instance != null && DayClock.Instance.DayOver.Value) yield break;
            if (rng == null) rng = new System.Random(66);
            Vector3 pos = cave.CrabPoints[rng.Next(cave.CrabPoints.Count)];
            for (int i = 0; i < 12; i++) // prefer a spot away from every player
            {
                pos = cave.CrabPoints[rng.Next(cave.CrabPoints.Count)];
                bool far = true;
                foreach (var c in NetworkManager.Singleton.ConnectedClientsList)
                    if (c.PlayerObject != null && (c.PlayerObject.transform.position - pos).magnitude < 15f) { far = false; break; }
                if (far) break;
            }
            SpawnCrabAt(pos);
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
            var keep = new List<NetworkObject>();
            foreach (var no in spawned)
            {
                if (no == null || !no.IsSpawned) continue;
                // a lost item still in someone's hands rides along to the hotel (to be sold at reception)
                var item = no.GetComponent<PartItem>();
                if (item != null && item.IsCollectible && item.AnyoneHolds) { keep.Add(no); continue; }
                no.Despawn(true);
            }
            spawned.Clear();
            spawned.AddRange(keep);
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
