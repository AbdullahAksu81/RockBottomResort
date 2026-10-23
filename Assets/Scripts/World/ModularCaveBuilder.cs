using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RockBottom.World
{
    /// <summary>
    /// Builds a cave floor from the baked room templates (Resources/Rooms): a seeded room graph in the spirit of DunGen. A start room, a main
    /// path of connectors and halls ending in the goal hall, branches that grow off open doorways and end in dead ends or a secret room;
    /// unused doorways are plugged with rock. Every join gets a rock collar. The placed rooms are merged into one CaveLayout, so
    /// everything downstream (collider, NavMesh, spawning) works unchanged. Deterministic: same seed, same cave on host and clients.
    /// </summary>
    public static class ModularCaveBuilder
    {
        public class Placed
        {
            public RoomTemplate t; public Quaternion rot; public Vector3 pos; public Bounds box;
            public bool[] used; public int parent = -1; public int depth; public string role = "branch";
            public Vector3 SockPos(int i) { return pos + rot * t.sockets[i].pos; }
            public Vector3 SockDir(int i) { return rot * t.sockets[i].dir; }
        }

        public class Plan
        {
            public List<Placed> rooms = new List<Placed>();
            public List<KeyValuePair<Vector3, Vector3>> joins = new List<KeyValuePair<Vector3, Vector3>>(); // pos, outward dir
            public List<KeyValuePair<Vector3, Vector3>> plugs = new List<KeyValuePair<Vector3, Vector3>>();
            public int attempts, loops, goal = -1;
            public List<Link> links = new List<Link>();
        }

        /// <summary>A free-form tunnel closing a loop between two open doorways (meshed at runtime from the standard tunnel profile).</summary>
        public class Link
        {
            public List<Vector3> pts;            // A (plane), S, bends..., E, B (plane); the first and last stubs are level
            public Vector3 a, da, b, db;
            public List<Bounds> segBoxes = new List<Bounds>();
            public float length;
        }

        public const int MinRooms = 9, MaxRooms = 16, MaxLinkLoops = 2;
        const float LinkStub = 6f, MaxLinkLength = 110f, MaxSlope = 0.35f;
        const float MinY = -28f, MaxY = 20f, MaxExtent = 140f;

        public static bool Verbose;
        static System.Random rng;

        // ------------------------------------------------------------------ pools
        class Pools
        {
            public RoomTemplate start, goal;
            public List<RoomTemplate> connectors = new List<RoomTemplate>(), halls = new List<RoomTemplate>(), deadEnds = new List<RoomTemplate>(), secrets = new List<RoomTemplate>();
        }

        static Pools LoadPools(string set)
        {
            var p = new Pools();
            foreach (var t in Resources.LoadAll<RoomTemplate>("Rooms"))
            {
                if (t.shell == null) continue;
                bool inSet = t.name.Contains(set) || t.name == "Room_Corridor" || t.name == "Room_Hub" || t.name == "Room_DeadEnd";
                if (!inSet) continue;
                if (t.tags.Contains("start")) p.start = t;
                else if (t.tags.Contains("goal")) p.goal = t;
                else if (t.tags.Contains("secret")) p.secrets.Add(t);
                else if (t.tags.Contains("deadend")) p.deadEnds.Add(t);
                else if (t.tags.Contains("connector")) p.connectors.Add(t);
                else if (t.sockets.Count >= 2) p.halls.Add(t);
            }
            Func<RoomTemplate, string> key = t => t.name;
            p.connectors.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            p.halls.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            p.deadEnds.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            p.secrets.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return p;
        }

        static T Pick<T>(List<T> l) { return l[rng.Next(l.Count)]; }

        // ------------------------------------------------------------------ geometry helpers
        static Bounds WorldBox(RoomTemplate t, Quaternion rot, Vector3 pos)
        {
            var b = new Bounds(pos + rot * t.boundsMin, Vector3.zero);
            for (int i = 1; i < 8; i++)
                b.Encapsulate(pos + rot * new Vector3((i & 1) != 0 ? t.boundsMax.x : t.boundsMin.x, (i & 2) != 0 ? t.boundsMax.y : t.boundsMin.y, (i & 4) != 0 ? t.boundsMax.z : t.boundsMin.z));
            return b;
        }

        static int YawFacing(Vector3 localDir, Vector3 want)
        {
            for (int y = 0; y < 360; y += 90) if (Vector3.Dot(Quaternion.Euler(0, y, 0) * localDir, want) > 0.99f) return y;
            return -1;
        }

        static bool Fits(Plan plan, Bounds box)
        {
            if (box.min.y < MinY || box.max.y > MaxY || Mathf.Abs(box.min.x) > MaxExtent || Mathf.Abs(box.max.x) > MaxExtent || Mathf.Abs(box.min.z) > MaxExtent || Mathf.Abs(box.max.z) > MaxExtent) return false;
            var s = box; s.Expand(-3f);
            foreach (var o in plan.rooms)
            {
                var ob = o.box; ob.Expand(-3f);
                if (s.Intersects(ob)) return false;
            }
            return true;
        }

        /// <summary>Tries to hang template t (through its socket k) on socket sockIdx of room parentIdx. Returns null if it does not fit.</summary>
        static Placed TryAttach(Plan plan, int parentIdx, int sockIdx, RoomTemplate t, int k)
        {
            var par = plan.rooms[parentIdx];
            Vector3 P = par.SockPos(sockIdx), D = par.SockDir(sockIdx);
            int yaw = YawFacing(t.sockets[k].dir, -D);
            if (yaw < 0) return null;
            var rot = Quaternion.Euler(0, yaw, 0);
            var pos = P - rot * t.sockets[k].pos;
            var box = WorldBox(t, rot, pos);
            if (!Fits(plan, box)) return null;
            var pl = new Placed { t = t, rot = rot, pos = pos, box = box, used = new bool[t.sockets.Count], parent = parentIdx, depth = par.depth + 1 };
            pl.used[k] = true;
            return pl;
        }

        static int Commit(Plan plan, int parentIdx, int sockIdx, Placed pl, string role)
        {
            var par = plan.rooms[parentIdx];
            par.used[sockIdx] = true;
            pl.role = role;
            plan.rooms.Add(pl);
            plan.joins.Add(new KeyValuePair<Vector3, Vector3>(par.SockPos(sockIdx), par.SockDir(sockIdx)));
            return plan.rooms.Count - 1;
        }

        static bool Attach(Plan plan, int parentIdx, int sockIdx, List<RoomTemplate> pool, string role, out int newIdx, int tries = 14)
        {
            newIdx = -1;
            if (pool == null || pool.Count == 0) return false;
            for (int i = 0; i < tries; i++)
            {
                var t = Pick(pool);
                var pl = TryAttach(plan, parentIdx, sockIdx, t, rng.Next(t.sockets.Count));
                if (pl != null) { newIdx = Commit(plan, parentIdx, sockIdx, pl, role); return true; }
            }
            return false;
        }

        static int FreeSocket(Placed p, bool preferAway)
        {
            var free = new List<int>();
            for (int i = 0; i < p.used.Length; i++) if (!p.used[i]) free.Add(i);
            if (free.Count == 0) return -1;
            if (preferAway)
            {
                // heading for -z (south, the way the old floor ran): prefer doorways that do not point back
                free.Sort((a, b) => p.SockDir(a).z.CompareTo(p.SockDir(b).z));
                if (rng.NextDouble() < 0.6) return free[0];
            }
            return free[rng.Next(free.Count)];
        }

        // ------------------------------------------------------------------ planning
        public static Plan MakePlan(int seed, string set = "F1_")
        {
            var pools = LoadPools(set);
            if (pools.start == null || pools.goal == null || pools.connectors.Count == 0) return null;
            var big = new List<RoomTemplate>(pools.halls);
            var branchPool = new List<RoomTemplate>(pools.halls); branchPool.AddRange(pools.connectors);
            for (int attempt = 0; attempt < 60; attempt++)
            {
                rng = new System.Random(unchecked(seed * 7919 + attempt * 104729 + 17));
                var plan = new Plan { attempts = attempt + 1 };
                plan.rooms.Add(new Placed { t = pools.start, rot = Quaternion.identity, pos = Vector3.zero, box = WorldBox(pools.start, Quaternion.identity, Vector3.zero), used = new bool[pools.start.sockets.Count], role = "start" });
                int cur = 0, curSock = 0;
                for (int i = 0; i < pools.start.sockets.Count; i++) if (pools.start.sockets[i].dir.z < -0.5f) curSock = i;

                bool ok = true;
                int mainLen = 3 + rng.Next(3);
                for (int i = 0; i < mainLen && ok; i++)
                {
                    var pool = rng.NextDouble() < 0.6 ? pools.connectors : big;
                    if (!Attach(plan, cur, curSock, pool, "main", out int ni)) { ok = false; break; }
                    int ns = FreeSocket(plan.rooms[ni], true);
                    if (ns < 0) { ok = false; break; }
                    cur = ni; curSock = ns;
                }
                if (!ok) continue;
                if (!Attach(plan, cur, curSock, new List<RoomTemplate> { pools.goal }, "goal", out int gi, 30)) continue;
                plan.goal = gi;

                // branches grow off every open doorway; chance fades with depth; the rest end in dead ends / the secret room / a plug
                bool secretUsed = false;
                for (int i = 0; i < plan.rooms.Count; i++)
                {
                    var r = plan.rooms[i];
                    if (r.role == "goal") continue;
                    for (int s = 0; s < r.used.Length; s++)
                    {
                        if (r.used[s]) continue;
                        double grow = (r.role == "main" || r.role == "start" ? 0.75 : 0.5) * Math.Pow(0.72, r.depth);
                        bool room = plan.rooms.Count < MaxRooms - 1;
                        if (room && rng.NextDouble() < grow && Attach(plan, i, s, branchPool, "branch", out _)) continue;
                        if (plan.rooms.Count >= MaxRooms) continue;
                        if (!secretUsed && pools.secrets.Count > 0 && rng.NextDouble() < 0.35 && Attach(plan, i, s, pools.secrets, "secret", out _)) { secretUsed = true; continue; }
                        if (rng.NextDouble() < 0.8) Attach(plan, i, s, pools.deadEnds, "deadend", out _);
                    }
                }
                if (plan.rooms.Count < MinRooms) continue;

                // doorways that happen to meet exactly close a loop
                for (int a = 0; a < plan.rooms.Count; a++)
                    for (int sa = 0; sa < plan.rooms[a].used.Length; sa++)
                    {
                        if (plan.rooms[a].used[sa]) continue;
                        for (int b = a + 1; b < plan.rooms.Count && !plan.rooms[a].used[sa]; b++)
                            for (int sb = 0; sb < plan.rooms[b].used.Length; sb++)
                            {
                                if (plan.rooms[b].used[sb]) continue;
                                if ((plan.rooms[a].SockPos(sa) - plan.rooms[b].SockPos(sb)).magnitude < 0.75f && Vector3.Dot(plan.rooms[a].SockDir(sa), plan.rooms[b].SockDir(sb)) < -0.99f)
                                {
                                    plan.rooms[a].used[sa] = plan.rooms[b].used[sb] = true; plan.loops++;
                                    plan.joins.Add(new KeyValuePair<Vector3, Vector3>(plan.rooms[a].SockPos(sa), plan.rooms[a].SockDir(sa)));
                                    break;
                                }
                            }
                    }
                AddLinkLoops(plan, MaxLinkLoops);
                for (int i = 0; i < plan.rooms.Count; i++)
                    for (int s = 0; s < plan.rooms[i].used.Length; s++)
                        if (!plan.rooms[i].used[s]) plan.plugs.Add(new KeyValuePair<Vector3, Vector3>(plan.rooms[i].SockPos(s), plan.rooms[i].SockDir(s)));
                return plan;
            }
            return null;
        }


        // ------------------------------------------------------------------ loops: free-form link tunnels
        static int TreeDist(Plan plan, int a, int b)
        {
            var anc = new Dictionary<int, int>();
            int d = 0, x = a;
            while (x >= 0) { anc[x] = d++; x = plan.rooms[x].parent; }
            d = 0; x = b;
            while (x >= 0) { if (anc.TryGetValue(x, out int da)) return da + d; d++; x = plan.rooms[x].parent; }
            return 99;
        }

        static float Snap(float v) { return Mathf.Round(v / RoomSocket.Lattice) * RoomSocket.Lattice; }

        static Bounds SegBox(Vector3 p, Vector3 q)
        {
            var b = new Bounds(p, Vector3.zero); b.Encapsulate(q);
            b.Expand(new Vector3(6f, 0f, 6f)); // 3 m clearance each side
            Vector3 c = b.center, sz = b.size;
            float lo = Mathf.Min(p.y, q.y) - 1f, hi = Mathf.Max(p.y, q.y) + 7f;
            return new Bounds(new Vector3(c.x, (lo + hi) * 0.5f, c.z), new Vector3(sz.x, hi - lo, sz.z));
        }

        static bool LinkFree(Plan plan, List<Bounds> segs)
        {
            foreach (var sb in segs)
            {
                if (sb.min.y < MinY || sb.max.y > MaxY) return false;
                foreach (var r in plan.rooms) { var rb = r.box; rb.Expand(-3f); if (sb.Intersects(rb)) return false; }
                foreach (var l in plan.links) foreach (var ob in l.segBoxes) if (sb.Intersects(ob)) return false;
            }
            return true;
        }

        /// <summary>Best valid route from open doorway A to open doorway B (level stubs out of both, bends on the 0.5 m lattice), or null.</summary>
        static Link RouteLink(Plan plan, Vector3 A, Vector3 dA, Vector3 B, Vector3 dB)
        {
            Link best = null;
            foreach (float sa in new[] { LinkStub, 12f })
                foreach (float sb in new[] { LinkStub, 12f })
                {
                    var lk = RouteLinkS(plan, A, dA, B, dB, sa, sb);
                    if (lk != null && (best == null || lk.length < best.length)) best = lk;
                }
            return best;
        }

        static Link RouteLinkS(Plan plan, Vector3 A, Vector3 dA, Vector3 B, Vector3 dB, float stubA, float stubB)
        {
            Vector3 S = A + dA * stubA, E = B + dB * stubB;
            var mids = new List<List<Vector3>>();
            Action<Vector3[]> add = m => mids.Add(new List<Vector3>(m));
            add(new Vector3[0]);
            add(new[] { new Vector3(S.x, 0, E.z) });
            add(new[] { new Vector3(E.x, 0, S.z) });
            float[] off = { 0f, 8f, -8f, 16f, -16f, 24f, -24f, 32f, -32f, 44f, -44f };
            foreach (float o in off)
            {
                float xm = Snap((S.x + E.x) * 0.5f + o), zm = Snap((S.z + E.z) * 0.5f + o);
                add(new[] { new Vector3(xm, 0, S.z), new Vector3(xm, 0, E.z) });
                add(new[] { new Vector3(S.x, 0, zm), new Vector3(E.x, 0, zm) });
            }
            Link best = null;
            foreach (var m in mids)
            {
                var pts = new List<Vector3> { A, S };
                foreach (var v in m) pts.Add(new Vector3(v.x, 0, v.z));
                pts.Add(E); pts.Add(B);
                // drop repeated points
                for (int i = pts.Count - 2; i >= 1; i--) if (i > 1 && i < pts.Count - 2 && (new Vector2(pts[i].x - pts[i - 1].x, pts[i].z - pts[i - 1].z)).magnitude < 0.01f) pts.RemoveAt(i);
                bool ok = true;
                float mid = 0f;
                for (int i = 1; i < pts.Count - 2 && ok; i++)
                {
                    Vector3 d = pts[i + 1] - pts[i]; d.y = 0f;
                    float len = d.magnitude;
                    if (len < 0.01f) continue;
                    if (Mathf.Abs(d.x) > 0.01f && Mathf.Abs(d.z) > 0.01f) ok = false; // axis aligned only
                    if (len < 4f && i > 1 && i < pts.Count - 3) ok = false;           // bends need room
                    mid += len;
                }
                if (!ok) continue;
                float dy = B.y - A.y;
                if (Mathf.Abs(dy) > MaxSlope * mid) continue;
                // heights: level stubs, linear ramp between S and E
                float run = 0f;
                var ys = new float[pts.Count];
                ys[0] = A.y; ys[1] = A.y;
                for (int i = 2; i < pts.Count - 1; i++) { run += new Vector2(pts[i].x - pts[i - 1].x, pts[i].z - pts[i - 1].z).magnitude; ys[i] = A.y + dy * (mid > 0.01f ? run / mid : 1f); }
                ys[pts.Count - 1] = B.y;
                for (int i = 0; i < pts.Count; i++) pts[i] = new Vector3(pts[i].x, ys[i], pts[i].z);
                // no reversals at bends, and the route must leave A outward and arrive at B inward
                for (int i = 1; i < pts.Count - 1 && ok; i++)
                {
                    Vector3 d0 = pts[i] - pts[i - 1], d1 = pts[i + 1] - pts[i]; d0.y = d1.y = 0f;
                    if (d0.magnitude < 0.01f || d1.magnitude < 0.01f) continue;
                    if (Vector3.Dot(d0.normalized, d1.normalized) < -0.5f) ok = false;
                }
                if (!ok) continue;
                float length = 0f; var segs = new List<Bounds>();
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    Vector3 p0 = pts[i], p1 = pts[i + 1], dir = (p1 - p0).normalized;
                    length += (p1 - p0).magnitude;
                    // stub boxes start outside the owning room so their clearance margin does not clip it
                    if (i == 0) p0 += dir * 3.5f;
                    if (i == pts.Count - 2) p1 -= dir * 3.5f;
                    segs.Add(SegBox(p0, p1));
                }
                if (length > MaxLinkLength) continue;
                var bb = new Bounds(pts[0], Vector3.zero); foreach (var p in pts) bb.Encapsulate(p);
                if ((bb.size.x / 0.5f + 20) * (bb.size.z / 0.5f + 20) * ((bb.size.y + 12) / 0.5f) > 2.2e6f) continue;
                if (!LinkFree(plan, segs)) continue;
                if (best == null || length < best.length) best = new Link { pts = pts, a = A, da = dA, b = B, db = dB, segBoxes = segs, length = length };
            }
            return best;
        }

        static void AddLinkLoops(Plan plan, int maxLoops)
        {
            var cands = new List<Link>(); var info = new List<int[]>();
            int open = 0, pairs = 0;
            for (int a = 0; a < plan.rooms.Count; a++)
                for (int sa = 0; sa < plan.rooms[a].used.Length; sa++)
                {
                    if (plan.rooms[a].used[sa]) continue;
                    open++;
                    for (int b = a + 1; b < plan.rooms.Count; b++)
                    {
                        if (TreeDist(plan, a, b) < 3) continue;
                        for (int sb = 0; sb < plan.rooms[b].used.Length; sb++)
                        {
                            if (plan.rooms[b].used[sb]) continue;
                            pairs++;
                            var lk = RouteLink(plan, plan.rooms[a].SockPos(sa), plan.rooms[a].SockDir(sa), plan.rooms[b].SockPos(sb), plan.rooms[b].SockDir(sb));
                            if (lk != null) { cands.Add(lk); info.Add(new[] { a, sa, b, sb }); }
                        }
                    }
                }
            if (Verbose) Debug.Log($"[Modular] loop search: open sockets {open}, far pairs {pairs}, routable {cands.Count}");
            var order = new List<int>(); for (int i = 0; i < cands.Count; i++) order.Add(i);
            order.Sort((x, y) => cands[x].length.CompareTo(cands[y].length));
            foreach (int i in order)
            {
                if (plan.loops >= maxLoops) break;
                var lk = cands[i]; var nf = info[i];
                if (plan.rooms[nf[0]].used[nf[1]] || plan.rooms[nf[2]].used[nf[3]]) continue;
                if (!LinkFree(plan, lk.segBoxes)) continue; // an earlier loop may now be in the way
                plan.rooms[nf[0]].used[nf[1]] = plan.rooms[nf[2]].used[nf[3]] = true;
                plan.links.Add(lk); plan.loops++;
                plan.joins.Add(new KeyValuePair<Vector3, Vector3>(lk.a, lk.da));
                plan.joins.Add(new KeyValuePair<Vector3, Vector3>(lk.b, lk.db));
            }
        }

        static void BuildLinkMesh(Link lk, int seed, List<Vector3> V, List<Vector3> N, List<int>[] T, CaveLayout layout)
        {
            var sdf = new RoomSdf("Link");
            var bb = new Bounds(lk.pts[0], Vector3.zero); foreach (var p in lk.pts) bb.Encapsulate(p);
            Vector3 mn = new Vector3(Snap(bb.min.x - 4f), Snap(bb.min.y - 2f), Snap(bb.min.z - 4f)), mx = new Vector3(Snap(bb.max.x + 4f), Snap(bb.max.y + 8f), Snap(bb.max.z + 4f));
            sdf.Box(mn, mx);
            var path = new List<Vector3>(lk.pts);
            path.Insert(0, lk.a - lk.da * 6f);               // runs into room A: the grid clips it, leaving an open end that meets A's stub
            path.Add(lk.b - lk.db * 6f);
            for (int i = 0; i < path.Count - 1; i++) if ((path[i + 1] - path[i]).magnitude > 0.05f) sdf.Tunnel(path[i], path[i + 1], RoomSocket.HalfWidth, RoomSocket.HalfHeight);
            sdf.FadePoint(lk.a); sdf.FadePoint(lk.b);
            var mesh = sdf.BuildMesh(out _, out _);
            AppendMesh(mesh, Matrix4x4.identity, null, V, N, T);
            if (Application.isPlaying) UnityEngine.Object.Destroy(mesh); else UnityEngine.Object.DestroyImmediate(mesh);
            foreach (var sp in sdf.SamplePoints(12, 6f)) layout.samplePoints.Add(sp);
        }

        // ------------------------------------------------------------------ merging into one CaveLayout
        static void AppendMesh(Mesh m, Matrix4x4 M, int[] submeshMap, List<Vector3> V, List<Vector3> N, List<int>[] T)
        {
            var vs = new List<Vector3>(); var ns = new List<Vector3>();
            m.GetVertices(vs); m.GetNormals(ns);
            int baseIdx = V.Count;
            for (int i = 0; i < vs.Count; i++)
            {
                V.Add(M.MultiplyPoint3x4(vs[i]));
                N.Add(ns.Count == vs.Count ? M.MultiplyVector(ns[i]).normalized : Vector3.up);
            }
            for (int s = 0; s < m.subMeshCount; s++)
            {
                int dst = submeshMap != null ? submeshMap[Mathf.Min(s, submeshMap.Length - 1)] : s;
                var idx = new List<int>(); m.GetTriangles(idx, s);
                var list = T[dst];
                for (int i = 0; i < idx.Count; i++) list.Add(idx[i] + baseIdx);
            }
        }

        public static CaveLayout Build(int seed, string set = "F1_")
        {
            var plan = MakePlan(seed, set);
            if (plan == null) { Debug.LogWarning("[Modular] no valid layout, using the fixed floor"); return null; }
            var collar = Resources.Load<Mesh>("Rooms/RoomCollar_mesh");
            var plug = Resources.Load<Mesh>("Rooms/RoomPlug_mesh");
            var V = new List<Vector3>(); var N = new List<Vector3>();
            var T = new List<int>[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            var layout = ScriptableObject.CreateInstance<CaveLayout>();
            layout.rooms = new List<CaveLayout.RoomInfo>();
            layout.water = new List<CaveLayout.WaterInfo>();
            layout.samplePoints = new List<Vector3>(); layout.partPoints = new List<Vector3>(); layout.stashPoints = new List<Vector3>();
            for (int i = 0; i < plan.rooms.Count; i++)
            {
                var r = plan.rooms[i];
                var M = Matrix4x4.TRS(r.pos, r.rot, Vector3.one);
                AppendMesh(r.t.shell, M, null, V, N, T);
                layout.rooms.Add(new CaveLayout.RoomInfo { name = r.t.name.Replace("Room_", "") + "#" + i, center = new Vector3(r.box.center.x, r.pos.y, r.box.center.z) });
                foreach (var p in r.t.samplePoints) layout.samplePoints.Add(M.MultiplyPoint3x4(p));
                if (r.role != "start") foreach (var p in r.t.partPoints) layout.partPoints.Add(M.MultiplyPoint3x4(p));
                foreach (var m in r.t.markers) if (m.kind == "stash") layout.stashPoints.Add(M.MultiplyPoint3x4(m.pos));
                foreach (var w in r.t.water)
                {
                    bool swap = Mathf.Abs(Vector3.Dot(r.rot * Vector3.right, Vector3.right)) < 0.5f;
                    layout.water.Add(new CaveLayout.WaterInfo { center = M.MultiplyPoint3x4(w.center), size = swap ? new Vector2(w.size.y, w.size.x) : w.size });
                }
            }
            foreach (var lk in plan.links) BuildLinkMesh(lk, seed, V, N, T, layout);
            var wallMap = new[] { 1 };
            foreach (var j in plan.joins)
                if (collar != null) AppendMesh(collar, Matrix4x4.TRS(j.Key, Quaternion.LookRotation(j.Value, Vector3.up), Vector3.one), wallMap, V, N, T);
            foreach (var j in plan.plugs)
            {
                var M = Matrix4x4.TRS(j.Key, Quaternion.LookRotation(j.Value, Vector3.up), Vector3.one);
                if (collar != null) AppendMesh(collar, M, wallMap, V, N, T);
                if (plug != null) AppendMesh(plug, M, wallMap, V, N, T);
            }

            var uvs = new Vector2[V.Count];
            for (int v = 0; v < V.Count; v++)
            {
                Vector3 p = V[v], n = N[v];
                if (Mathf.Abs(n.y) > 0.6f) uvs[v] = new Vector2(p.x, p.z) * 0.25f;
                else if (Mathf.Abs(n.x) > Mathf.Abs(n.z)) uvs[v] = new Vector2(p.z, p.y) * 0.25f;
                else uvs[v] = new Vector2(p.x, p.y) * 0.25f;
            }
            var mesh = new Mesh { name = "ModularCave_" + seed, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 4;
            for (int s = 0; s < 4; s++) mesh.SetTriangles(T[s], s);
            mesh.RecalculateBounds();
            layout.shell = mesh;
            layout.decor = MakeDecor(V, N, seed);
            Debug.Log($"[Modular] seed {seed}: {plan.rooms.Count} rooms, {plan.links.Count} link tunnels, {plan.joins.Count} joins, {plan.plugs.Count} plugs, {plan.loops} loops, goal #{plan.goal}, attempts {plan.attempts}, verts {V.Count}");
            return layout;
        }

        static List<CaveLayout.DecorPoint> MakeDecor(List<Vector3> verts, List<Vector3> normals, int seed)
        {
            var r = new System.Random(seed ^ 0x5bd1e995);
            var decor = new List<CaveLayout.DecorPoint>();
            float[] spacing = { 1.7f, 2.3f, 2.8f };
            int[] cap = { 900, 600, 350 };
            var order = new int[verts.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--) { int j = r.Next(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
            var placed = new List<Vector3>[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            foreach (int v in order)
            {
                Vector3 p = verts[v], n = normals[v];
                int kind = n.y > 0.85f ? 0 : (n.y < -0.7f ? 2 : (Mathf.Abs(n.y) < 0.5f ? 1 : -1));
                if (kind < 0 || placed[kind].Count >= cap[kind]) continue;
                if (new Vector2(p.x, p.z).magnitude < 5f && Mathf.Abs(p.y) < 6f) continue; // keep the elevator pad clear
                float sp2 = spacing[kind] * spacing[kind];
                bool far = true;
                foreach (var q in placed[kind]) if ((q - p).sqrMagnitude < sp2) { far = false; break; }
                if (!far) continue;
                placed[kind].Add(p);
                decor.Add(new CaveLayout.DecorPoint { pos = p, normal = n, kind = (byte)kind });
                if (placed[0].Count >= cap[0] && placed[1].Count >= cap[1] && placed[2].Count >= cap[2]) break;
            }
            return decor;
        }
    }
}
