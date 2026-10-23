using System.Collections.Generic;
using Unity.Netcode;
using RockBottom.Core;
using UnityEngine;
using UnityEngine.AI;

namespace RockBottom.World
{
    /// <summary>What every peer needs to build the same cave: the seed and the cave level (size and height range grow with depth).</summary>
    public struct CaveSpec : INetworkSerializable, System.IEquatable<CaveSpec>
    {
        public int seed;
        public int level;
        public int layout; // 0 = procedural; cave*10 + floor = a hand-designed floor (Resources/Caves/Cave_{cave}_{floor})
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref seed);
            serializer.SerializeValue(ref level);
            serializer.SerializeValue(ref layout);
        }
        public bool Equals(CaveSpec o) { return seed == o.seed && level == o.level && layout == o.layout; }
    }

    /// <summary>
    /// Seeded modular cave on a grid of rooms. The host picks the seed and syncs it; every peer builds identical geometry from it,
    /// so only the spec (seed + level) travels over the network (GDD 3.11). Rooms sit at different heights (levels) and linked rooms
    /// of different heights are joined by a ramp; the cave grows with depth (cave level = floor - 1 + cave - 1).
    /// </summary>
    public class CaveGenerator : NetworkBehaviour
    {
        public static CaveGenerator Instance { get; private set; }

        [Header("Materials")]
        [SerializeField] Material floorMaterialA;
        [SerializeField] Material floorMaterialB;
        [SerializeField] Material wallMaterial;
        [SerializeField] Material ceilingMaterial;
        [SerializeField] Material pillarMaterial;
        [SerializeField] Material waterMaterial;
        [Tooltip("Visual-only decor prefabs for fixed caves (no colliders). Replace with real art.")]
        [SerializeField] GameObject[] decorFloor, decorWall, decorCeiling;
        [Tooltip("Fraction (0-1) of the baked decor points that actually get a prop, per surface kind. Keeps the cave from feeling crowded.")]
        [SerializeField, Range(0f, 1f)] float decorDensityFloor = 1f, decorDensityWall = 1f, decorDensityCeiling = 1f;

        [Header("Size (grows with depth)")]
        [SerializeField] int baseRooms = 28;
        [SerializeField] int roomsPerLevel = 4;
        [SerializeField] int maxRooms = 50;

        [Header("Layout")]
        [SerializeField] float cellSize = 16f;
        [SerializeField] float ceilingHeight = 4.5f;
        [SerializeField] float doorWidth = 4.5f;
        [SerializeField] float doorHeight = 3.2f;
        [SerializeField] float wallThickness = 0.6f;
        [Range(0f, 1f)] [SerializeField] float extraLoopChance = 0.15f;

        [Header("Height (rooms at different levels are joined by ramps)")]
        [SerializeField] float levelHeight = 3.5f;
        [SerializeField] float rampRun = 7.5f;
        [SerializeField] float rampWidth = 6f;
        [SerializeField] int levelsUp = 1;
        [SerializeField] int baseLevelsDown = 2;

        public NetworkVariable<CaveSpec> Spec = new NetworkVariable<CaveSpec>();

        public bool IsGenerated { get; private set; }
        public int RoomTotal => fixedLayout != null ? fixedLayout.rooms.Count : rooms.Count;
        public bool IsFixed => fixedLayout != null;
        /// <summary>Secret-room stash spots of a hand-designed floor.</summary>
        /// <summary>Shallow-water spots for Welcome Crabs (empty on floors without wading water); fords first.</summary>
        public IReadOnlyList<Vector3> CrabFordPoints => fixedLayout != null && fixedLayout.crabFordPoints != null ? (IReadOnlyList<Vector3>)fixedLayout.crabFordPoints : System.Array.Empty<Vector3>();
        public IReadOnlyList<Vector3> CrabPoints => fixedLayout != null && fixedLayout.crabPoints != null ? (IReadOnlyList<Vector3>)fixedLayout.crabPoints : System.Array.Empty<Vector3>();
        public IReadOnlyList<Vector3> NestPoints => fixedLayout != null && fixedLayout.nestPoints != null ? (IReadOnlyList<Vector3>)fixedLayout.nestPoints : System.Array.Empty<Vector3>();
        public IReadOnlyList<Vector3> SuitcasePoints => fixedLayout != null && fixedLayout.suitcasePoints != null ? (IReadOnlyList<Vector3>)fixedLayout.suitcasePoints : System.Array.Empty<Vector3>();
        public IReadOnlyList<Vector3> StashPoints => fixedLayout != null && fixedLayout.stashPoints != null ? (IReadOnlyList<Vector3>)fixedLayout.stashPoints : System.Array.Empty<Vector3>();
        public int Checksum { get; private set; }
        public int CurrentSeed { get; private set; }
        public int CurrentLevel { get; private set; }
        public int CurrentLayout { get; private set; }

        readonly List<Vector2Int> rooms = new List<Vector2Int>();
        readonly List<int> roomLevel = new List<int>();   // 0 = lobby height; +1 = one level deeper (lower), -1 = one level higher
        readonly List<float> ceilY = new List<float>();
        readonly Dictionary<Vector2Int, int> roomIndex = new Dictionary<Vector2Int, int>();
        readonly HashSet<int> links = new HashSet<int>();
        readonly List<List<int>> adjacency = new List<List<int>>();
        readonly List<Vector4> obstacles = new List<Vector4>(); // x,z = position, w = radius (y unused)
        Transform root;
        CaveLayout fixedLayout;
        NavMeshDataInstance navHandle;
        bool navReady;
        NavMeshPath navPath;
        CaveSpec serverSpec;

        static readonly Vector2Int[] Dirs = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1) };

        void Awake() { Instance = this; navPath = new NavMeshPath(); }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                ServerEnsureGenerated();
                Spec.Value = serverSpec;
            }
            else
            {
                Spec.OnValueChanged += OnSpecChanged;
                if (Spec.Value.seed != 0) Generate(Spec.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            Spec.OnValueChanged -= OnSpecChanged;
        }

        void OnSpecChanged(CaveSpec previous, CaveSpec current)
        {
            if (current.seed != 0 && (!IsGenerated || current.seed != CurrentSeed || current.level != CurrentLevel || current.layout != CurrentLayout)) Generate(current); // new floor / cave = new layout
        }

        /// <summary>Host: make sure the cave exists (callable before this object has spawned).</summary>
        public void ServerEnsureGenerated()
        {
            if (IsGenerated) return;
            if (serverSpec.seed == 0)
            {
                var cp = CaveProgress.Instance;
                serverSpec = cp != null ? new CaveSpec { seed = cp.CurrentFloorSeed(), level = cp.Level, layout = LayoutFor(cp.Cave.Value, cp.Floor.Value) }
                                        : new CaveSpec { seed = Random.Range(1, int.MaxValue), level = 0 };
            }
            Generate(serverSpec);
        }

        /// <summary>Host: switch to another floor / cave layout (no-op if it is the current one).</summary>
        public void ServerSetSeed(int seed, int level, int cave, int floor)
        {
            if (!IsServer || seed == 0) return;
            var spec = new CaveSpec { seed = seed, level = level, layout = LayoutFor(cave, floor) };
            if (IsGenerated && spec.Equals(serverSpec)) return;
            serverSpec = spec;
            Generate(spec);
            Spec.Value = spec;
        }

        float FloorY(int room) { return -roomLevel[room] * levelHeight; }

        /// <summary>Dev switch (F1 panel): build floor 1 from the modular room templates instead of the hand-baked floor. Takes effect on the next floor load.</summary>
        public static bool ModularFloors;
        public const int ModularBase = 1000;

        static string LayoutPath(int layout) { return $"Caves/Cave_{layout / 10}_{layout % 10}"; }
        /// <summary>The id of the hand-designed floor for this cave and floor, or 0 if there is none (then the floor is procedural).</summary>
        public static int LayoutFor(int cave, int floor)
        {
            int id = cave * 10 + floor;
            if (ModularFloors && id == 11) return ModularBase + id; // floor 1 from the modular room templates (see ModularCaveBuilder)
            return Resources.Load<CaveLayout>(LayoutPath(id)) != null ? id : 0;
        }

        /// <summary>A random floor point in a random room other than the lobby (room 0), clear of pillars.</summary>
        public Vector3 RandomSamplePoint(System.Random rng, float minDistanceFromLobby = 0f)
        {
            Vector3 p = Vector3.zero;
            if (fixedLayout != null)
            {
                var pts = fixedLayout.samplePoints;
                if (pts.Count == 0) return p;
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    p = pts[rng.Next(pts.Count)];
                    if (new Vector2(p.x, p.z).magnitude >= minDistanceFromLobby) return p;
                }
                return p;
            }
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int r = Mathf.Min(1 + rng.Next(Mathf.Max(1, rooms.Count - 1)), rooms.Count - 1);
                Vector3 c = RoomCenter(rooms[r]);
                float half = cellSize / 2f - 2.5f;
                p = c + new Vector3((float)(rng.NextDouble() * 2 - 1) * half, FloorY(r), (float)(rng.NextDouble() * 2 - 1) * half);
                bool clear = new Vector2(p.x, p.z).magnitude >= minDistanceFromLobby;
                foreach (var o in obstacles)
                    if ((new Vector2(p.x, p.z) - new Vector2(o.x, o.z)).sqrMagnitude < (o.w + 0.8f) * (o.w + 0.8f)) { clear = false; break; }
                if (clear) return p;
            }
            return p;
        }

        /// <summary>A spot for one mechanical part: a marked candidate point (fixed caves) away from the lobby and from parts already placed.</summary>
        public Vector3 PartPoint(System.Random rng, List<Vector3> taken, string[] preferredRooms = null)
        {
            if (fixedLayout != null && fixedLayout.partPoints != null && fixedLayout.partPoints.Count > 0)
            {
                var pts = fixedLayout.partPoints;
                if (preferredRooms != null && preferredRooms.Length > 0)
                {
                    // Spread over the preferred rooms: among free matching points take one in the room that holds the fewest parts so far.
                    var best = new List<Vector3>(); int bestLoad = int.MaxValue;
                    foreach (var p in pts)
                    {
                        if (new Vector2(p.x, p.z).magnitude < 14f) continue;
                        int ri = RoomIndexAtWithHeight(p);
                        if (ri < 0) continue;
                        string rn = fixedLayout.rooms[ri].name;
                        bool match = false;
                        foreach (var pre in preferredRooms) if (rn.StartsWith(pre)) { match = true; break; }
                        if (!match) continue;
                        bool free = true; int load = 0;
                        foreach (var t in taken)
                        {
                            if ((t - p).sqrMagnitude < 36f) { free = false; break; }
                            if (RoomIndexAtWithHeight(t) == ri) load++;
                        }
                        if (!free) continue;
                        if (load < bestLoad) { bestLoad = load; best.Clear(); }
                        if (load == bestLoad) best.Add(p);
                    }
                    if (best.Count > 0) return best[rng.Next(best.Count)];
                }
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    var p = pts[rng.Next(pts.Count)];
                    if (new Vector2(p.x, p.z).magnitude < 14f) continue;
                    bool free = true;
                    foreach (var t in taken) if ((t - p).sqrMagnitude < 36f) { free = false; break; }
                    if (free) return p;
                }
            }
            return RandomSamplePoint(rng, 14f);
        }

        /// <summary>Like RoomIndexAt but height counts too, so stacked rooms (pit bottom under a hall) are told apart. Fixed layouts only.</summary>
        int RoomIndexAtWithHeight(Vector3 position)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < fixedLayout.rooms.Count; i++)
            {
                var c = fixedLayout.rooms[i].center;
                float dy = (c.y - position.y) * 1.6f;
                float d = new Vector2(c.x - position.x, c.z - position.z).sqrMagnitude + dy * dy;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        public Vector3 RoomCenterByIndex(int index) { if (fixedLayout != null) return fixedLayout.rooms[Mathf.Clamp(index, 0, fixedLayout.rooms.Count - 1)].center; var c = RoomCenter(rooms[index]); c.y = FloorY(index); return c; }

        /// <summary>Room index containing a world position, or -1 outside the cave.</summary>
        public int RoomIndexAt(Vector3 position)
        {
            if (fixedLayout != null)
            {
                int best = -1; float bd = float.MaxValue;
                for (int i = 0; i < fixedLayout.rooms.Count; i++)
                {
                    var c = fixedLayout.rooms[i].center; c.y = position.y;
                    float d = (c - position).sqrMagnitude;
                    if (d < bd) { bd = d; best = i; }
                }
                return best;
            }
            var start = rooms[0];
            var cell = new Vector2Int(start.x + Mathf.RoundToInt(position.x / cellSize), start.y + Mathf.RoundToInt(position.z / cellSize));
            return roomIndex.TryGetValue(cell, out int found) ? found : -1;
        }

        /// <summary>Next point to walk towards on the way to <paramref name="goal"/>: the doorway into the next room, or the goal itself.</summary>
        public Vector3 NextWaypoint(Vector3 from, Vector3 goal)
        {
            if (!IsGenerated) return goal;
            if (fixedLayout != null)
            {
                if (!navReady) return goal;
                if (!NavMesh.SamplePosition(from, out var h1, 4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(goal, out var h2, 8f, NavMesh.AllAreas)) return goal;
                if (NavMesh.CalculatePath(h1.position, h2.position, NavMesh.AllAreas, navPath) && navPath.corners.Length >= 2)
                {
                    var corners = navPath.corners;
                    var first = corners[1];
                    if (corners.Length > 2 && new Vector2(first.x - from.x, first.z - from.z).magnitude < 0.8f) first = corners[2];
                    return first;
                }
                return goal;
            }
            int a = RoomIndexAt(from), b = RoomIndexAt(goal);
            if (a < 0 || b < 0 || a == b) return goal;
            int next = NextRoomOnPath(a, b);
            if (next < 0) return goal;
            Vector3 ca = RoomCenterByIndex(a), cn = RoomCenterByIndex(next);
            // Doorways are at the wall centres; aim a little past the door so the walker actually crosses into the next room.
            return (ca + cn) * 0.5f + (cn - ca).normalized * 1.5f;
        }

        int NextRoomOnPath(int from, int to)
        {
            var parent = new int[rooms.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = -2;
            var queue = new Queue<int>();
            queue.Enqueue(from);
            parent[from] = -1;
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == to) break;
                foreach (var n in adjacency[cur])
                {
                    if (parent[n] != -2) continue;
                    parent[n] = cur;
                    queue.Enqueue(n);
                }
            }
            if (parent[to] == -2) return -1;
            int step = to;
            while (parent[step] != from && parent[step] >= 0) step = parent[step];
            return step;
        }

        Vector3 RoomCenter(Vector2Int cell)
        {
            var start = rooms[0];
            return new Vector3((cell.x - start.x) * cellSize, 0f, (cell.y - start.y) * cellSize);
        }

        static int LinkKey(int a, int b) => Mathf.Min(a, b) * 1000 + Mathf.Max(a, b);

        void Generate(CaveSpec spec)
        {
            CurrentSeed = spec.seed;
            CurrentLevel = spec.level;
            CurrentLayout = spec.layout;
            if (spec.layout >= ModularBase)
            {
                // Modular floor: every machine builds the same cave from the seed; fall back to the hand-baked floor if no layout could be made.
                fixedLayout = ModularCaveBuilder.Build(spec.seed) ?? Resources.Load<CaveLayout>(LayoutPath(spec.layout - ModularBase));
            }
            else fixedLayout = spec.layout != 0 ? Resources.Load<CaveLayout>(LayoutPath(spec.layout)) : null;
            ClearNav();
            if (fixedLayout != null) { GenerateFixed(); return; }
            var rng = new System.Random(spec.seed);
            int level = Mathf.Max(0, spec.level);
            int roomCount = Mathf.Min(maxRooms, baseRooms + roomsPerLevel * level);
            int grid = Mathf.CeilToInt(Mathf.Sqrt(roomCount * 1.7f));
            int maxDown = Mathf.Min(baseLevelsDown + level / 3, 4);

            rooms.Clear(); roomLevel.Clear(); ceilY.Clear(); roomIndex.Clear(); links.Clear(); obstacles.Clear();
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("CaveGeometry").transform;
            root.SetParent(transform, false);

            // 1. Grow rooms as a tree from the middle of the grid; each child sits at the same height or one level up/down.
            var start = new Vector2Int(grid / 2, grid / 2);
            rooms.Add(start); roomIndex[start] = 0; roomLevel.Add(0);
            int guard = 0;
            while (rooms.Count < roomCount && guard++ < 20000)
            {
                int from = rng.Next(rooms.Count);
                var d = Dirs[rng.Next(4)];
                var n = rooms[from] + d;
                double roll = rng.NextDouble();
                if (n.x < 0 || n.y < 0 || n.x >= grid || n.y >= grid || roomIndex.ContainsKey(n)) continue;
                int lvl = Mathf.Clamp(roomLevel[from] + (roll < 0.5 ? 0 : roll < 0.76 ? 1 : -1), -levelsUp, maxDown);
                if (from == 0) lvl = 0; // the lobby (elevator cabin) only opens onto rooms at its own height
                roomIndex[n] = rooms.Count;
                links.Add(LinkKey(from, rooms.Count));
                rooms.Add(n);
                roomLevel.Add(lvl);
            }
            // 2. A few extra loops so the cave is not a pure tree (only between rooms at most one level apart: they need a ramp).
            for (int i = 0; i < rooms.Count; i++)
                for (int k = 0; k < 2; k++) // only +x and +z to visit each pair once
                {
                    if (roomIndex.TryGetValue(rooms[i] + Dirs[k], out int j) && rng.NextDouble() < extraLoopChance && Mathf.Abs(roomLevel[i] - roomLevel[j]) <= ((i == 0 || j == 0) ? 0 : 1))
                        links.Add(LinkKey(i, j));
                }

            adjacency.Clear();
            for (int i = 0; i < rooms.Count; i++) adjacency.Add(new List<int>());
            foreach (var k in links) { int a = k / 1000, b = k % 1000; adjacency[a].Add(b); adjacency[b].Add(a); }

            // Ceiling of a room: ceilingHeight above its own floor, or above the floor of the highest linked neighbour (headroom for the ramp).
            for (int i = 0; i < rooms.Count; i++)
            {
                float top = FloorY(i);
                foreach (var n in adjacency[i]) top = Mathf.Max(top, FloorY(n));
                ceilY.Add(top + ceilingHeight);
            }

            // 3. Ramps first (they reserve floor space), then the rooms.
            var keys = new List<int>(links); keys.Sort();
            foreach (var k in keys)
            {
                int a = k / 1000, b = k % 1000;
                if (roomLevel[a] == roomLevel[b]) continue;
                if (roomLevel[a] < roomLevel[b]) BuildRamp(a, b); else BuildRamp(b, a);
            }
            for (int i = 0; i < rooms.Count; i++) BuildRoom(i, rng);

            // Checksum: layout fingerprint (host and clients should show the same number).
            int h = 17;
            for (int i = 0; i < rooms.Count; i++) h = h * 31 + rooms[i].x * 7 + rooms[i].y * 13 + roomLevel[i] * 101;
            foreach (var k in keys) h = h * 31 + k;
            Checksum = h;
            IsGenerated = true;
        }

        void ClearNav()
        {
            navReady = false;
            if (navHandle.valid) NavMesh.RemoveNavMeshData(navHandle);
        }

        /// <summary>A hand-designed floor: one baked organic shell (floor / wall / ceiling submeshes), water, and a NavMesh on the host for the spiders.</summary>
        void GenerateFixed()
        {
            rooms.Clear(); roomLevel.Clear(); ceilY.Clear(); roomIndex.Clear(); links.Clear(); obstacles.Clear(); adjacency.Clear();
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("CaveGeometry").transform;
            root.SetParent(transform, false);

            var shell = new GameObject("CaveShell");
            shell.transform.SetParent(root, false);
            shell.AddComponent<MeshFilter>().sharedMesh = fixedLayout.shell;
            shell.AddComponent<MeshRenderer>().sharedMaterials = fixedLayout.shell.subMeshCount >= 4
                ? new[] { floorMaterialA, wallMaterial, ceilingMaterial, pillarMaterial != null ? pillarMaterial : wallMaterial }
                : new[] { floorMaterialA, wallMaterial, ceilingMaterial };
            shell.AddComponent<MeshCollider>().sharedMesh = fixedLayout.shell;
            shell.isStatic = true;

            foreach (var w in fixedLayout.water)
            {
                var plane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plane.name = "Water";
                Destroy(plane.GetComponent<Collider>());
                plane.transform.SetParent(root, false);
                plane.transform.position = w.center;
                plane.transform.localScale = new Vector3(w.size.x, 0.05f, w.size.y);
                if (waterMaterial != null) plane.GetComponent<Renderer>().sharedMaterial = waterMaterial;
            }

            SpawnDecor();
            if (fixedLayout.ropes != null)
                foreach (var r in fixedLayout.ropes) RopeZone.Build(root, r.bottom, r.top, wallMaterial);
            if (fixedLayout.wading != null)
                foreach (var w in fixedLayout.wading) WaterZone.Build(root, w, waterMaterial);
            if (fixedLayout.bridges != null)
                foreach (var b in fixedLayout.bridges) CreakZone.Build(root, b);
            if (fixedLayout.collapses != null)
                foreach (var c in fixedLayout.collapses) CollapseZone.Build(root, c, wallMaterial);
            if (fixedLayout.darkZones != null)
                foreach (var d in fixedLayout.darkZones) DarkZone.Build(root, d);

            Checksum = fixedLayout.shell.vertexCount;
            IsGenerated = true;

            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer) BuildNav();
        }

        /// <summary>Visual-only rocks, stalagmites and plants placed on the baked decor points (same on every client; no colliders).</summary>
        void SpawnDecor()
        {
            if (fixedLayout.decor == null || fixedLayout.decor.Count == 0) return;
            var decorRoot = new GameObject("Decor");
            decorRoot.transform.SetParent(root, false);
            var rng = new System.Random(12345);
            foreach (var d in fixedLayout.decor)
            {
                var arr = d.kind == 0 ? decorFloor : d.kind == 1 ? decorWall : decorCeiling;
                float r1 = (float)rng.NextDouble(), r2 = (float)rng.NextDouble(), r3 = (float)rng.NextDouble(), r4 = (float)rng.NextDouble();
                if (arr == null || arr.Length == 0) continue;
                float dens = d.kind == 0 ? decorDensityFloor : d.kind == 1 ? decorDensityWall : decorDensityCeiling;
                if (r4 > dens) continue;
                var prefab = PickDecor(arr, r1);
                if (prefab == null) continue;
                var spec = prefab.GetComponent<DecorSpec>();
                float scale = Mathf.Lerp(spec != null ? spec.minScale : 0.6f, spec != null ? spec.maxScale : 1.6f, r2);
                Vector3 up = d.kind == 0 ? Vector3.Slerp(Vector3.up, d.normal, 0.5f).normalized : d.normal;
                var rot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, r3 * 360f, 0f);
                var go = Instantiate(prefab, d.pos - d.normal * (0.1f * scale), rot, decorRoot.transform);
                go.transform.localScale = prefab.transform.localScale * scale;
                go.isStatic = true;
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            }
            StaticBatchingUtility.Combine(decorRoot);
        }

        /// <summary>Weighted pick (DecorSpec.weight, default 1) so rare props like bones stay rare.</summary>
        static GameObject PickDecor(GameObject[] arr, float r)
        {
            float total = 0f;
            foreach (var p in arr) if (p != null) { var s = p.GetComponent<DecorSpec>(); total += s != null ? s.weight : 1f; }
            float t = r * total; GameObject last = null;
            foreach (var p in arr)
            {
                if (p == null) continue;
                last = p; var s = p.GetComponent<DecorSpec>(); float w = s != null ? s.weight : 1f;
                if (t < w) return p;
                t -= w;
            }
            return last;
        }

        void BuildNav()
        {
            var src = new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = fixedLayout.shell, transform = Matrix4x4.identity, area = 0 };
            var settings = NavMesh.CreateSettings();
            settings.agentRadius = 0.5f; settings.agentHeight = 1.2f; settings.agentSlope = 40f;
            var data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> { src }, fixedLayout.shell.bounds, Vector3.zero, Quaternion.identity);
            navHandle = NavMesh.AddNavMeshData(data);
            navReady = true;
        }

        /// <summary>Ramp from the higher room's doorway down into the lower room (runs along the axis between them).</summary>
        void BuildRamp(int hi, int lo)
        {
            Vector3 ch = RoomCenter(rooms[hi]), cl = RoomCenter(rooms[lo]);
            Vector3 dir = (cl - ch).normalized;
            Vector3 boundary = (ch + cl) * 0.5f;
            float baseY = FloorY(lo), height = FloorY(hi) - baseY;
            Vector3 origin = boundary + dir * (wallThickness * 0.5f);

            var go = new GameObject($"Ramp {hi}>{lo}");
            go.transform.SetParent(root, false);
            go.transform.position = origin + Vector3.up * baseY;
            go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            var mesh = WedgeMesh(rampWidth, rampRun, height);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = floorMaterialA;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;

            foreach (float t in new[] { 1.5f, 4f, 6.5f, 9f }) // keep pillars, rocks and items off the ramp
            {
                Vector3 p = origin + dir * t;
                obstacles.Add(new Vector4(p.x, 0f, p.z, rampWidth * 0.5f + 0.4f));
            }
        }

        static void Face(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 desired, params Vector3[] p)
        {
            desired.Normalize();
            if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), desired) < 0f) System.Array.Reverse(p);
            int first = v.Count;
            for (int i = 0; i < p.Length; i++) { v.Add(p[i]); n.Add(desired); }
            for (int i = 1; i < p.Length - 1; i++) { t.Add(first); t.Add(first + i); t.Add(first + i + 1); }
        }

        /// <summary>Solid wedge: width x (centred), run z, high end (height h) at z = 0 sloping down to 0 at z = len.</summary>
        static Mesh WedgeMesh(float width, float len, float h)
        {
            float hw = width * 0.5f;
            Vector3 A = new Vector3(-hw, 0f, 0f), B = new Vector3(hw, 0f, 0f), C = new Vector3(hw, 0f, len), D = new Vector3(-hw, 0f, len);
            Vector3 E = new Vector3(-hw, h, 0f), F = new Vector3(hw, h, 0f);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            Face(v, n, t, new Vector3(0f, len, h), E, F, C, D);        // sloped top
            Face(v, n, t, new Vector3(0f, 0f, -1f), A, B, F, E);       // back (buried in the wall)
            Face(v, n, t, new Vector3(-1f, 0f, 0f), A, E, D);          // left side
            Face(v, n, t, new Vector3(1f, 0f, 0f), B, F, C);           // right side
            Face(v, n, t, new Vector3(0f, -1f, 0f), A, B, C, D);       // bottom
            var m = new Mesh { name = "RampWedge" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        void BuildRoom(int i, System.Random rng)
        {
            var cell = rooms[i];
            Vector3 c = RoomCenter(cell);
            bool checker = ((cell.x + cell.y) & 1) == 0;
            float floorY = FloorY(i), top = ceilY[i];

            Box($"Floor {i}", c + new Vector3(0f, floorY - 0.5f, 0f), new Vector3(cellSize, 1f, cellSize), checker ? floorMaterialA : floorMaterialB);
            Box($"Ceiling {i}", c + new Vector3(0f, top + 0.5f, 0f), new Vector3(cellSize, 1f, cellSize), ceilingMaterial);

            for (int d = 0; d < 4; d++)
            {
                bool hasNeighbor = roomIndex.TryGetValue(cell + Dirs[d], out int j);
                if (hasNeighbor && d >= 2) continue; // a shared wall is built once, by the room that owns its +x/+z side
                bool connected = hasNeighbor && links.Contains(LinkKey(i, j));
                BuildWall(i, c, d, hasNeighbor ? j : -1, connected);
            }

            if (i == 0) { rng.Next(); return; } // keep the lobby clear (consume rng to stay deterministic)

            int pillars = rng.Next(0, 3);
            for (int p = 0; p < pillars; p++)
            {
                float half = cellSize / 2f - 3.5f;
                float px = (float)(rng.NextDouble() * 2 - 1) * half, pz = (float)(rng.NextDouble() * 2 - 1) * half;
                var pos = c + new Vector3(px, (floorY + top) / 2f, pz);
                if (OnObstacle(pos, 0.9f)) continue;
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"Pillar {i}.{p}";
                pillar.transform.SetParent(root, false);
                pillar.transform.position = pos;
                pillar.transform.localScale = new Vector3(1.4f, (top - floorY) / 2f, 1.4f);
                pillar.GetComponent<Renderer>().sharedMaterial = pillarMaterial;
                pillar.isStatic = true;
                obstacles.Add(new Vector4(pos.x, 0f, pos.z, 0.9f));
            }
            int blocks = rng.Next(0, 3);
            for (int b = 0; b < blocks; b++)
            {
                float half = cellSize / 2f - 3.5f;
                float px = (float)(rng.NextDouble() * 2 - 1) * half, pz = (float)(rng.NextDouble() * 2 - 1) * half;
                var pos = c + new Vector3(px, floorY + 0.6f, pz);
                if (OnObstacle(pos, 1.5f)) continue;
                Box($"Rock {i}.{b}", pos, new Vector3(2f, 1.2f, 2f), wallMaterial);
                obstacles.Add(new Vector4(pos.x, 0f, pos.z, 1.5f));
            }
        }

        bool OnObstacle(Vector3 pos, float radius)
        {
            foreach (var o in obstacles)
            {
                float r = o.w + radius;
                if ((new Vector2(pos.x, pos.z) - new Vector2(o.x, o.z)).sqrMagnitude < r * r) return true;
            }
            return false;
        }

        void BuildWall(int roomIdx, Vector3 center, int dir, int other, bool doorway)
        {
            Vector2Int dv = Dirs[dir];
            bool alongZ = dv.x != 0; // wall plane is perpendicular to X -> it extends along Z
            Vector3 wallCenter = center + new Vector3(dv.x, 0f, dv.y) * (cellSize / 2f);
            float len = cellSize + wallThickness;

            // The wall spans both rooms: from the lower floor up to the higher ceiling.
            float yMin = FloorY(roomIdx), yMax = ceilY[roomIdx];
            if (other >= 0) { yMin = Mathf.Min(yMin, FloorY(other)); yMax = Mathf.Max(yMax, ceilY[other]); }
            float height = yMax - yMin;

            if (!doorway)
            {
                Box($"Wall {roomIdx}.{dir}", wallCenter + Vector3.up * (yMin + height / 2f), WallSize(alongZ, len, height), wallMaterial);
                return;
            }

            float sill = Mathf.Max(FloorY(roomIdx), FloorY(other)); // the doorway opens at the higher floor
            float seg = (cellSize - doorWidth) / 2f + wallThickness / 2f;
            float off = doorWidth / 2f + seg / 2f;
            Vector3 along = alongZ ? Vector3.forward : Vector3.right;
            Box($"WallL {roomIdx}.{dir}", wallCenter + along * off + Vector3.up * (yMin + height / 2f), WallSize(alongZ, seg, height), wallMaterial);
            Box($"WallR {roomIdx}.{dir}", wallCenter - along * off + Vector3.up * (yMin + height / 2f), WallSize(alongZ, seg, height), wallMaterial);
            float bottom = sill + doorHeight, lintelH = yMax - bottom;
            Box($"Lintel {roomIdx}.{dir}", wallCenter + Vector3.up * (bottom + lintelH / 2f), WallSize(alongZ, doorWidth, lintelH), wallMaterial);
            if (sill - yMin > 0.01f) // between rooms of different height: solid under the doorway sill
                Box($"Sill {roomIdx}.{dir}", wallCenter + Vector3.up * (yMin + (sill - yMin) / 2f), WallSize(alongZ, doorWidth, sill - yMin), wallMaterial);
        }

        Vector3 WallSize(bool alongZ, float length, float height) =>
            alongZ ? new Vector3(wallThickness, height, length) : new Vector3(length, height, wallThickness);

        void Box(string name, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
        }
    }
}
