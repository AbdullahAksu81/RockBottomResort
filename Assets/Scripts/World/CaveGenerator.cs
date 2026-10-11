using System.Collections.Generic;
using Unity.Netcode;
using RockBottom.Core;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Seeded modular cave (single flat layer for Prototype 0). The host picks the seed and syncs it;
    /// every peer builds identical geometry from it, so only the seed travels over the network (GDD 3.11).
    /// Layout: rooms on a grid, grown as a connected tree plus a few loops; doorways link linked rooms.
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

        [Header("Layout")]
        [SerializeField] int gridWidth = 6;
        [SerializeField] int gridHeight = 6;
        [SerializeField] int roomCount = 16;
        [SerializeField] float cellSize = 16f;
        [SerializeField] float ceilingHeight = 4.5f;
        [SerializeField] float doorWidth = 4.5f;
        [SerializeField] float doorHeight = 3.2f;
        [SerializeField] float wallThickness = 0.6f;
        [Range(0f, 1f)] [SerializeField] float extraLoopChance = 0.15f;

        public NetworkVariable<int> Seed = new NetworkVariable<int>(0);

        public bool IsGenerated { get; private set; }
        public int RoomTotal => rooms.Count;
        public int Checksum { get; private set; }
        public int CurrentSeed { get; private set; }

        readonly List<Vector2Int> rooms = new List<Vector2Int>();
        readonly Dictionary<Vector2Int, int> roomIndex = new Dictionary<Vector2Int, int>();
        readonly HashSet<int> links = new HashSet<int>();
        readonly List<List<int>> adjacency = new List<List<int>>();
        readonly List<Vector4> obstacles = new List<Vector4>(); // x,z,radius in w? (x, y=unused, z, w=radius)
        Transform root;
        int serverSeed;

        static readonly Vector2Int[] Dirs = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1) };

        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                ServerEnsureGenerated();
                Seed.Value = serverSeed;
            }
            else
            {
                Seed.OnValueChanged += OnSeedChanged;
                if (Seed.Value != 0) Generate(Seed.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            Seed.OnValueChanged -= OnSeedChanged;
        }

        void OnSeedChanged(int previous, int current)
        {
            if (current != 0 && (!IsGenerated || current != CurrentSeed)) Generate(current); // new floor / cave = new layout
        }

        /// <summary>Host: make sure the cave exists (callable before this object has spawned).</summary>
        public void ServerEnsureGenerated()
        {
            if (IsGenerated) return;
            if (serverSeed == 0) serverSeed = CaveProgress.Instance != null ? CaveProgress.Instance.CurrentFloorSeed() : Random.Range(1, int.MaxValue);
            Generate(serverSeed);
        }

        /// <summary>Host: switch to another floor / cave layout (no-op if it is the current one).</summary>
        public void ServerSetSeed(int seed)
        {
            if (!IsServer || seed == 0) return;
            if (IsGenerated && seed == CurrentSeed) return;
            serverSeed = seed;
            Generate(seed);
            Seed.Value = seed;
        }

        /// <summary>A random floor point in a random room other than the lobby (room 0), clear of pillars.</summary>
        public Vector3 RandomSamplePoint(System.Random rng, float minDistanceFromLobby = 0f)
        {
            Vector3 p = Vector3.zero;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                int r = 1 + rng.Next(Mathf.Max(1, rooms.Count - 1));
                Vector3 c = RoomCenter(rooms[Mathf.Min(r, rooms.Count - 1)]);
                float half = cellSize / 2f - 2.5f;
                p = c + new Vector3((float)(rng.NextDouble() * 2 - 1) * half, 0f, (float)(rng.NextDouble() * 2 - 1) * half);
                bool clear = new Vector2(p.x, p.z).magnitude >= minDistanceFromLobby;
                foreach (var o in obstacles)
                    if ((new Vector2(p.x, p.z) - new Vector2(o.x, o.z)).sqrMagnitude < (o.w + 0.8f) * (o.w + 0.8f)) { clear = false; break; }
                if (clear) return p;
            }
            return p;
        }

        public Vector3 RoomCenterByIndex(int index) => RoomCenter(rooms[index]);

        /// <summary>Room index containing a world position, or -1 outside the cave.</summary>
        public int RoomIndexAt(Vector3 position)
        {
            var start = rooms[0];
            var cell = new Vector2Int(start.x + Mathf.RoundToInt(position.x / cellSize), start.y + Mathf.RoundToInt(position.z / cellSize));
            return roomIndex.TryGetValue(cell, out int i) ? i : -1;
        }

        /// <summary>Next point to walk towards on the way to <paramref name="goal"/>: the doorway into the next room, or the goal itself.</summary>
        public Vector3 NextWaypoint(Vector3 from, Vector3 goal)
        {
            if (!IsGenerated) return goal;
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

        void Generate(int seed)
        {
            CurrentSeed = seed;
            var rng = new System.Random(seed);

            rooms.Clear(); roomIndex.Clear(); links.Clear(); obstacles.Clear();
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("CaveGeometry").transform;
            root.SetParent(transform, false);

            // 1. Grow rooms as a tree from the middle of the grid.
            var start = new Vector2Int(gridWidth / 2, gridHeight / 2);
            rooms.Add(start); roomIndex[start] = 0;
            int guard = 0;
            while (rooms.Count < roomCount && guard++ < 5000)
            {
                int from = rng.Next(rooms.Count);
                var d = Dirs[rng.Next(4)];
                var n = rooms[from] + d;
                if (n.x < 0 || n.y < 0 || n.x >= gridWidth || n.y >= gridHeight || roomIndex.ContainsKey(n)) continue;
                roomIndex[n] = rooms.Count;
                rooms.Add(n);
                links.Add(LinkKey(from, roomIndex[n]));
            }
            // 2. A few extra loops so the cave is not a pure tree.
            for (int i = 0; i < rooms.Count; i++)
                for (int k = 0; k < 2; k++) // only +x and +z to visit each pair once
                {
                    if (roomIndex.TryGetValue(rooms[i] + Dirs[k], out int j) && rng.NextDouble() < extraLoopChance)
                        links.Add(LinkKey(i, j));
                }

            adjacency.Clear();
            for (int i = 0; i < rooms.Count; i++) adjacency.Add(new List<int>());
            foreach (var k in links) { int a = k / 1000, b = k % 1000; adjacency[a].Add(b); adjacency[b].Add(a); }

            // 3. Geometry.
            for (int i = 0; i < rooms.Count; i++) BuildRoom(i, rng);

            // Checksum: layout fingerprint (host and clients should show the same number).
            int h = 17;
            foreach (var r in rooms) h = h * 31 + r.x * 7 + r.y;
            var keys = new List<int>(links); keys.Sort();
            foreach (var k in keys) h = h * 31 + k;
            Checksum = h;
            IsGenerated = true;
        }

        void BuildRoom(int i, System.Random rng)
        {
            var cell = rooms[i];
            Vector3 c = RoomCenter(cell);
            bool checker = ((cell.x + cell.y) & 1) == 0;

            Box($"Floor {i}", c + new Vector3(0f, -0.5f, 0f), new Vector3(cellSize, 1f, cellSize), checker ? floorMaterialA : floorMaterialB);
            Box($"Ceiling {i}", c + new Vector3(0f, ceilingHeight + 0.5f, 0f), new Vector3(cellSize, 1f, cellSize), ceilingMaterial);

            for (int d = 0; d < 4; d++)
            {
                bool hasNeighbor = roomIndex.TryGetValue(cell + Dirs[d], out int j);
                if (hasNeighbor && d >= 2) continue; // a shared wall is built once, by the room that owns its +x/+z side
                bool connected = hasNeighbor && links.Contains(LinkKey(i, j));
                BuildWall(i, c, d, connected);
            }

            if (i == 0) { rng.Next(); return; } // keep the lobby clear (consume rng to stay deterministic)

            int pillars = rng.Next(0, 3);
            for (int p = 0; p < pillars; p++)
            {
                float half = cellSize / 2f - 3.5f;
                var pos = c + new Vector3((float)(rng.NextDouble() * 2 - 1) * half, ceilingHeight / 2f, (float)(rng.NextDouble() * 2 - 1) * half);
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"Pillar {i}.{p}";
                pillar.transform.SetParent(root, false);
                pillar.transform.position = pos;
                pillar.transform.localScale = new Vector3(1.4f, ceilingHeight / 2f, 1.4f);
                pillar.GetComponent<Renderer>().sharedMaterial = pillarMaterial;
                pillar.isStatic = true;
                obstacles.Add(new Vector4(pos.x, 0f, pos.z, 0.9f));
            }
            int blocks = rng.Next(0, 3);
            for (int b = 0; b < blocks; b++)
            {
                float half = cellSize / 2f - 3.5f;
                var pos = c + new Vector3((float)(rng.NextDouble() * 2 - 1) * half, 0.6f, (float)(rng.NextDouble() * 2 - 1) * half);
                Box($"Rock {i}.{b}", pos, new Vector3(2f, 1.2f, 2f), wallMaterial);
                obstacles.Add(new Vector4(pos.x, 0f, pos.z, 1.5f));
            }
        }

        void BuildWall(int roomIdx, Vector3 center, int dir, bool doorway)
        {
            Vector2Int dv = Dirs[dir];
            bool alongZ = dv.x != 0; // wall plane is perpendicular to X -> it extends along Z
            Vector3 wallCenter = center + new Vector3(dv.x, 0f, dv.y) * (cellSize / 2f);
            float len = cellSize + wallThickness;

            if (!doorway)
            {
                Box($"Wall {roomIdx}.{dir}", wallCenter + Vector3.up * ceilingHeight / 2f, WallSize(alongZ, len, ceilingHeight), wallMaterial);
                return;
            }

            float seg = (cellSize - doorWidth) / 2f + wallThickness / 2f;
            float off = doorWidth / 2f + seg / 2f;
            Vector3 along = alongZ ? Vector3.forward : Vector3.right;
            Box($"WallL {roomIdx}.{dir}", wallCenter + along * off + Vector3.up * ceilingHeight / 2f, WallSize(alongZ, seg, ceilingHeight), wallMaterial);
            Box($"WallR {roomIdx}.{dir}", wallCenter - along * off + Vector3.up * ceilingHeight / 2f, WallSize(alongZ, seg, ceilingHeight), wallMaterial);
            float lintelH = ceilingHeight - doorHeight;
            Box($"Lintel {roomIdx}.{dir}", wallCenter + Vector3.up * (doorHeight + lintelH / 2f), WallSize(alongZ, doorWidth, lintelH), wallMaterial);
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
