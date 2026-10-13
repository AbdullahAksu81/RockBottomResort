using System.Collections.Generic;
using Unity.Netcode;
using RockBottom.Core;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>What every peer needs to build the same cave: the seed and the cave level (size and height range grow with depth).</summary>
    public struct CaveSpec : INetworkSerializable, System.IEquatable<CaveSpec>
    {
        public int seed;
        public int level;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref seed);
            serializer.SerializeValue(ref level);
        }
        public bool Equals(CaveSpec o) { return seed == o.seed && level == o.level; }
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
        public int RoomTotal => rooms.Count;
        public int Checksum { get; private set; }
        public int CurrentSeed { get; private set; }
        public int CurrentLevel { get; private set; }

        readonly List<Vector2Int> rooms = new List<Vector2Int>();
        readonly List<int> roomLevel = new List<int>();   // 0 = lobby height; +1 = one level deeper (lower), -1 = one level higher
        readonly List<float> ceilY = new List<float>();
        readonly Dictionary<Vector2Int, int> roomIndex = new Dictionary<Vector2Int, int>();
        readonly HashSet<int> links = new HashSet<int>();
        readonly List<List<int>> adjacency = new List<List<int>>();
        readonly List<Vector4> obstacles = new List<Vector4>(); // x,z = position, w = radius (y unused)
        Transform root;
        CaveSpec serverSpec;

        static readonly Vector2Int[] Dirs = { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1) };

        void Awake() { Instance = this; }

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
            if (current.seed != 0 && (!IsGenerated || current.seed != CurrentSeed || current.level != CurrentLevel)) Generate(current); // new floor / cave = new layout
        }

        /// <summary>Host: make sure the cave exists (callable before this object has spawned).</summary>
        public void ServerEnsureGenerated()
        {
            if (IsGenerated) return;
            if (serverSpec.seed == 0)
            {
                var cp = CaveProgress.Instance;
                serverSpec = cp != null ? new CaveSpec { seed = cp.CurrentFloorSeed(), level = cp.Level }
                                        : new CaveSpec { seed = Random.Range(1, int.MaxValue), level = 0 };
            }
            Generate(serverSpec);
        }

        /// <summary>Host: switch to another floor / cave layout (no-op if it is the current one).</summary>
        public void ServerSetSeed(int seed, int level)
        {
            if (!IsServer || seed == 0) return;
            var spec = new CaveSpec { seed = seed, level = level };
            if (IsGenerated && spec.Equals(serverSpec)) return;
            serverSpec = spec;
            Generate(spec);
            Spec.Value = spec;
        }

        float FloorY(int room) { return -roomLevel[room] * levelHeight; }

        /// <summary>A random floor point in a random room other than the lobby (room 0), clear of pillars.</summary>
        public Vector3 RandomSamplePoint(System.Random rng, float minDistanceFromLobby = 0f)
        {
            Vector3 p = Vector3.zero;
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

        public Vector3 RoomCenterByIndex(int index) { var c = RoomCenter(rooms[index]); c.y = FloorY(index); return c; }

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

        void Generate(CaveSpec spec)
        {
            CurrentSeed = spec.seed;
            CurrentLevel = spec.level;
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
