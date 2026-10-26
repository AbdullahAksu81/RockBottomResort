using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RockBottom.World;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Modular cave rooms (GDD 6.1): defines the room templates in code (SDF shapes + standard sockets), bakes each into
    /// Assets/Resources/Rooms/Room_*.asset, builds the rock collar that hides the seam between two joined rooms, and can assemble a test strip.
    /// Floor 1's monolithic bake (CaveBaker) is untouched; its backup is in ModelBackups/CaveBackups/Floor1.
    /// </summary>
    public static class RoomTemplateBaker
    {
        const string Dir = "Assets/Resources/Rooms";

        // ------------------------------------------------------------------ template definitions
        public static List<RoomSdf> Definitions()
        {
            var list = new List<RoomSdf>();

            // straight corridor with a small bulge in the middle (sockets north and south)
            var c = new RoomSdf("Corridor");
            c.tags.AddRange(new[] { "connector", "main", "branch" });
            c.Box(new Vector3(-6, -2, -10), new Vector3(6, 8, 10));
            c.Room(new Vector3(0, 0, 0), new Vector3(4.5f, 4f, 5.5f), 0f);
            c.Socket(new Vector3(0, 0, -10), Vector3.back);
            c.Socket(new Vector3(0, 0, 10), Vector3.forward);
            list.Add(c);

            // four-way hub
            var h = new RoomSdf("Hub");
            h.tags.AddRange(new[] { "hub", "main", "branch", "parts" });
            h.Box(new Vector3(-14, -2, -14), new Vector3(14, 12, 14));
            h.Room(new Vector3(0, 0, 0), new Vector3(10, 7, 10), 0f);
            h.Pillar(4f, -3f, 1.5f);
            h.Socket(new Vector3(-14, 0, 0), Vector3.left);
            h.Socket(new Vector3(14, 0, 0), Vector3.right);
            h.Socket(new Vector3(0, 0, -14), Vector3.back);
            h.Socket(new Vector3(0, 0, 14), Vector3.forward);
            list.Add(h);

            // dead end cavern (one socket)
            var d = new RoomSdf("DeadEnd");
            d.tags.AddRange(new[] { "deadend", "branch", "parts" });
            d.Box(new Vector3(-9, -2, -12), new Vector3(9, 10, 8));
            d.Room(new Vector3(0, 0, -2), new Vector3(7f, 5.5f, 8f), 0f);
            d.Socket(new Vector3(0, 0, -12), Vector3.back);
            list.Add(d);

            list.AddRange(LibraryFloor1());
            return list;
        }


        // ------------------------------------------------------------------ Cave 1, floor 1 library (derived from the old monolithic floor)
        static List<RoomSdf> LibraryFloor1()
        {
            var L = new List<RoomSdf>();

            // A: elevator cavern. The cabin stands in a niche of the north wall (centre (0,0,11.5)), its door toward -z. West ledge (A2) with a ramp.
            var st = new RoomSdf("F1_Start");
            st.tags.AddRange(new[] { "start", "parts" });
            st.Box(new Vector3(-24, -2, -14), new Vector3(12, 14, 18));
            st.Room(new Vector3(0, 0, -2), new Vector3(11, 9, 12), 0f);
            // elevator niche in the north wall: a tunnel-shaped cavity for the 4 x 5 m cabin (door plane z = 9, cabin centre z = 11.5);
            // the steel facade plate (CaveFrame) closes the mouth. The cabin no longer stands in the middle of the cavern.
            st.Tunnel(new Vector3(0, 0, 9.0f), new Vector3(0, 0, 14.4f), 2.9f, 3.4f);
            st.Room(new Vector3(-14, 3.5f, -4), new Vector3(8, 6.5f, 8), 3.5f);
            st.Wedge(new Vector3(-3, 0, -11), new Vector3(-14, 3.5f, -9), 2.4f, 6f);
            st.Marker("cabin", new Vector3(0, 0, 11.5f));
            st.Socket(new Vector3(0, 0, -14), Vector3.back);
            st.Socket(new Vector3(12, 0, -2), Vector3.right);
            L.Add(st);

            // right-angle bend
            var co = new RoomSdf("F1_Corner");
            co.tags.AddRange(new[] { "connector", "main", "branch" });
            co.Box(new Vector3(-7, -2, -12), new Vector3(12, 9, 7));
            co.Room(new Vector3(0, 0, 0), new Vector3(5, 4.5f, 5), 0f);
            co.Socket(new Vector3(0, 0, -12), Vector3.back);
            co.Socket(new Vector3(12, 0, 0), Vector3.right);
            L.Add(co);

            // T junction
            var tj = new RoomSdf("F1_Tee");
            tj.tags.AddRange(new[] { "connector", "main", "branch" });
            tj.Box(new Vector3(-12, -2, -12), new Vector3(12, 10, 8));
            tj.Room(new Vector3(0, 0, 0), new Vector3(7, 5.5f, 7), 0f);
            tj.Socket(new Vector3(-12, 0, 0), Vector3.left);
            tj.Socket(new Vector3(12, 0, 0), Vector3.right);
            tj.Socket(new Vector3(0, 0, -12), Vector3.back);
            L.Add(tj);

            // D: Great Lake Hall: pit lake, raised plateau reached by a ramp, four doorways (one on the plateau)
            var lk = new RoomSdf("F1_LakeHall");
            lk.tags.AddRange(new[] { "hub", "main", "water", "parts", "goal" });
            lk.Box(new Vector3(-28, -10, -20), new Vector3(28, 16, 20));
            lk.Room(new Vector3(0, 0, 0), new Vector3(24, 14, 18), 0f);
            lk.Pit(new Vector3(-4, 6, -2), new Vector3(12, 8.5f, 10));
            lk.Water(new Vector3(-4, -1.4f, -2), new Vector2(12, 10));
            lk.Plateau(new Vector3(15, 0.5f, 2), new Vector3(10, 4.5f, 10));
            lk.Wedge(new Vector3(4, 0, 12), new Vector3(18, 5, 4), 2.4f, 6f);
            lk.Tunnel(new Vector3(4, 0, 12), new Vector3(18, 5, 4), 2.4f, 3.4f, true);
            lk.Socket(new Vector3(0, 0, 20), Vector3.forward);
            lk.Socket(new Vector3(-10, 0, -20), Vector3.back);
            lk.Socket(new Vector3(-28, 0, -4), Vector3.left);
            lk.Socket(new Vector3(28, 5, 2), Vector3.right);
            L.Add(lk);

            // C / D3: side grotto with a small pit
            var gr = new RoomSdf("F1_Grotto");
            gr.tags.AddRange(new[] { "branch", "parts" });
            gr.Box(new Vector3(-14, -6, -12), new Vector3(14, 10, 12));
            gr.Room(new Vector3(0, 0, 0), new Vector3(10, 7, 9), 0f);
            gr.Pit(new Vector3(-2, 5, 2), new Vector3(4.5f, 6f, 4.5f));
            gr.Socket(new Vector3(-14, 0, 0), Vector3.left);
            gr.Socket(new Vector3(14, 0, 0), Vector3.right);
            L.Add(gr);

            // B / B2: east cavern with a pit, plus a ledge above it reached by a ramp (ledge doorway at +4.5)
            var pc = new RoomSdf("F1_PitCavern");
            pc.tags.AddRange(new[] { "branch", "parts", "loop" });
            pc.Box(new Vector3(-14, -6, -15), new Vector3(26, 14, 13));
            pc.Room(new Vector3(0, 0, 0), new Vector3(12, 8, 11), 0f);
            pc.Pit(new Vector3(6, 1.5f, 6), new Vector3(6, 6, 6));
            pc.Room(new Vector3(16, 4.5f, -6), new Vector3(8, 6, 9), 4.5f);
            pc.Wedge(new Vector3(-4, 0, -5), new Vector3(12, 4.5f, -6), 2.4f, 6f);
            pc.Socket(new Vector3(-14, 0, 0), Vector3.left);
            pc.Socket(new Vector3(0, 0, 13), Vector3.forward);
            pc.Socket(new Vector3(26, 4.5f, -6), Vector3.right);
            L.Add(pc);

            // F: far cavern with a ledge (two levels)
            var fc = new RoomSdf("F1_FarCavern");
            fc.tags.AddRange(new[] { "branch", "parts", "loop" });
            fc.Box(new Vector3(-14, -6, -12), new Vector3(24, 14, 22));
            fc.Room(new Vector3(0, 0, 0), new Vector3(11, 8, 10), 0f);
            fc.Room(new Vector3(4, 4, 10), new Vector3(8, 6, 8), 4f);
            fc.Wedge(new Vector3(-5, 0, -4), new Vector3(4, 4, 12), 2.4f, 6f);
            fc.Socket(new Vector3(-14, 0, 0), Vector3.left);
            fc.Socket(new Vector3(4, 4, 22), Vector3.forward);
            L.Add(fc);

            // H: hidden chamber (stash), two doorways so it can close a loop
            var hc = new RoomSdf("F1_Hidden");
            hc.tags.AddRange(new[] { "secret", "branch", "loop" });
            hc.Box(new Vector3(-8, -2, -8), new Vector3(8, 9, 8));
            hc.Room(new Vector3(0, 0, 0), new Vector3(6, 5, 6), 0f);
            hc.Marker("stash", new Vector3(0, 0, 0));
            hc.Socket(new Vector3(-8, 0, 0), Vector3.left);
            hc.Socket(new Vector3(0, 0, 8), Vector3.forward);
            L.Add(hc);

            // E: deep cavern with pillars (dead end)
            var dc = new RoomSdf("F1_DeepCavern");
            dc.tags.AddRange(new[] { "deadend", "parts" });
            dc.Box(new Vector3(-16, -2, -14), new Vector3(16, 12, 14));
            dc.Room(new Vector3(0, 0, 0), new Vector3(14, 9, 12), 0f);
            dc.Pillar(-6, -2, 1.8f);
            dc.Pillar(6, 4, 1.6f);
            dc.Socket(new Vector3(0, 0, 14), Vector3.forward);
            L.Add(dc);

            return L;
        }

        // ------------------------------------------------------------------ baking
        [MenuItem("Rock Bottom/Rooms/Bake Test Templates")]
        public static void BakeAll()
        {
            System.IO.Directory.CreateDirectory(Dir);
            foreach (var def in Definitions()) Bake(def);
            BuildCollar();
            BuildPlug();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static RoomTemplate Bake(RoomSdf def)
        {
            string err = def.Validate();
            if (err != null) { Debug.LogError("[RoomTemplate] " + err); return null; }
            var t0 = System.Diagnostics.Stopwatch.StartNew();
            var mesh = def.BuildMesh(out var verts, out var normals);
            var samples = def.SamplePoints();
            var parts = new List<Vector3>();
            foreach (var s in samples)
            {
                bool nearDoor = false;
                foreach (var so in def.sockets) if ((s - so.pos).magnitude < 6f) { nearDoor = true; break; }
                if (nearDoor) continue;
                bool apart = true;
                foreach (var q in parts) if ((q - s).sqrMagnitude < 49f) { apart = false; break; }
                if (apart) parts.Add(s);
                if (parts.Count >= 2) break;
            }
            var t = ScriptableObject.CreateInstance<RoomTemplate>();
            t.shell = mesh; t.boundsMin = def.boundsMin; t.boundsMax = def.boundsMax;
            t.sockets = new List<RoomTemplate.Socket>(def.sockets); t.tags = new List<string>(def.tags);
            t.samplePoints = samples; t.partPoints = parts;
            t.water = new List<CaveLayout.WaterInfo>(def.water); t.markers = new List<RoomTemplate.Marker>(def.markers);
            string path = $"{Dir}/Room_{def.name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(t, path);
            AssetDatabase.AddObjectToAsset(mesh, t);
            EditorUtility.SetDirty(t);
            int tris = 0; for (int s = 0; s < mesh.subMeshCount; s++) tris += (int)(mesh.GetIndexCount(s) / 3);
            Debug.Log($"[RoomTemplate] {def.name}: tris={tris} samples={samples.Count} parts={parts.Count} sockets={def.sockets.Count} ({t0.ElapsedMilliseconds} ms)");
            return t;
        }

        // ------------------------------------------------------------------ collar: rock ring + gravel that hides the join
        static Mesh LumpyBlob(Vector3 center, Vector3 radii, Quaternion rot, int seed, List<Vector3> v, List<Vector2> uv, List<int> tr)
        {
            const int rings = 8, segs = 10;
            int baseIdx = v.Count;
            var rng = new System.Random(seed);
            float[] lump = new float[(rings + 1) * segs];
            for (int i = 0; i < lump.Length; i++) lump[i] = 0.78f + (float)rng.NextDouble() * 0.4f;
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s < segs; s++)
                {
                    float th = 2f * Mathf.PI * s / segs;
                    float k = (r == 0 || r == rings) ? 1f : lump[r * segs + s];
                    Vector3 p = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th) * radii.x, Mathf.Cos(phi) * radii.y, Mathf.Sin(phi) * Mathf.Sin(th) * radii.z) * k;
                    Vector3 w = center + rot * p;
                    v.Add(w); uv.Add(new Vector2(w.x, w.y) * 0.25f);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int a = baseIdx + r * segs + s, b = baseIdx + r * segs + (s + 1) % segs, c = a + segs, d = b + segs;
                    tr.Add(a); tr.Add(b); tr.Add(c); tr.Add(b); tr.Add(d); tr.Add(c);
                }
            return null;
        }

        public static void BuildCollar()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            var rng = new System.Random(4242);
            // ellipse of the standard profile in the socket plane (x across, y up, +z = out of the room)
            float sMin = -0.45f; // y >= 0 means sin(theta) >= -Lift/HalfHeight
            float th0 = Mathf.Asin(sMin), th1 = Mathf.PI - th0;
            const int n = 15;
            for (int i = 0; i < n; i++)
            {
                float th = Mathf.Lerp(th0, th1, i / (n - 1f));
                Vector2 on = new Vector2(RoomSocket.HalfWidth * Mathf.Cos(th), RoomSocket.Lift + RoomSocket.HalfHeight * Mathf.Sin(th));
                Vector2 nrm = new Vector2(Mathf.Cos(th) / RoomSocket.HalfWidth, Mathf.Sin(th) / RoomSocket.HalfHeight).normalized;
                float size = 0.75f + (float)rng.NextDouble() * 0.35f;
                Vector2 c2 = on + nrm * (size * 0.45f);          // sits on the rim, mostly inside the rock, a bit into the passage
                if (c2.y < 0.3f) c2.y = 0.3f;
                var rot = Quaternion.Euler((float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f);
                LumpyBlob(new Vector3(c2.x, c2.y, ((float)rng.NextDouble() - 0.5f) * 0.6f), new Vector3(size, size * 0.9f, size * 1.7f), rot, 100 + i, v, uv, tr);
            }
            for (int i = 0; i < 10; i++) // gravel over the floor seam: flat, low (< 0.2 m) so walking and the NavMesh are not disturbed
            {
                float r = 0.10f + (float)rng.NextDouble() * 0.12f;
                float x = ((float)rng.NextDouble() * 2f - 1f) * (RoomSocket.HalfWidth - 0.4f), z = ((float)rng.NextDouble() * 2f - 1f) * 1.4f;
                LumpyBlob(new Vector3(x, r * 0.2f, z), new Vector3(r * 1.5f, r * 0.55f, r * 1.3f), Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), 500 + i, v, uv, tr);
            }
            var mesh = new Mesh { name = "RoomCollar", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tr, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string meshPath = $"{Dir}/RoomCollar_mesh.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            var go = new GameObject("RoomCollar");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CaveWall.mat");
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.isStatic = true;
            string prefabPath = $"{Dir}/RoomCollar.prefab";
            AssetDatabase.DeleteAsset(prefabPath);
            PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            Debug.Log($"[RoomTemplate] collar: {v.Count} verts");
        }


        // ------------------------------------------------------------------ walkability check
        [MenuItem("Rock Bottom/Rooms/Check Walkability")]
        public static void CheckWalkability()
        {
            var guids = AssetDatabase.FindAssets("t:RoomTemplate", new[] { Dir });
            int bad = 0;
            foreach (var g in guids)
            {
                var t = AssetDatabase.LoadAssetAtPath<RoomTemplate>(AssetDatabase.GUIDToAssetPath(g));
                var src = new UnityEngine.AI.NavMeshBuildSource { shape = UnityEngine.AI.NavMeshBuildSourceShape.Mesh, sourceObject = t.shell, transform = Matrix4x4.identity, area = 0 };
                var settings = UnityEngine.AI.NavMesh.CreateSettings();
                settings.agentRadius = 0.5f; settings.agentHeight = 1.2f; settings.agentSlope = 40f;
                var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, new List<UnityEngine.AI.NavMeshBuildSource> { src }, t.shell.bounds, Vector3.zero, Quaternion.identity);
                var h = UnityEngine.AI.NavMesh.AddNavMeshData(data);
                var pts = new List<Vector3>();
                foreach (var so in t.sockets) pts.Add(so.pos - so.dir * 1.5f);
                var path = new UnityEngine.AI.NavMeshPath();
                string res = "";
                bool ok = true;
                for (int i = 0; i < pts.Count; i++)
                {
                    if (!UnityEngine.AI.NavMesh.SamplePosition(pts[i], out var a, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) { res += $" [S{i} OFF-MESH]"; ok = false; continue; }
                    for (int j = i + 1; j < pts.Count; j++)
                    {
                        if (!UnityEngine.AI.NavMesh.SamplePosition(pts[j], out var b, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                        bool reach = UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                        if (!reach) { res += $" [S{i}->S{j} NO PATH]"; ok = false; }
                    }
                }
                foreach (var m in t.markers)
                    if (m.kind == "stash" && !UnityEngine.AI.NavMesh.SamplePosition(m.pos, out _, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) { res += " [stash OFF-MESH]"; ok = false; }
                int onMesh = 0; foreach (var sp in t.samplePoints) if (UnityEngine.AI.NavMesh.SamplePosition(sp, out _, 0.8f, UnityEngine.AI.NavMesh.AllAreas)) onMesh++;
                UnityEngine.AI.NavMesh.RemoveNavMeshData(h);
                if (!ok) bad++;
                Debug.Log($"[RoomWalk] {t.name}: {(ok ? "OK" : "FAIL")} sockets={pts.Count} samples on mesh {onMesh}/{t.samplePoints.Count}{res}");
            }
            Debug.Log($"[RoomWalk] done, failures: {bad}");
        }


        /// <summary>Filler that seals an unused socket (used together with the collar): boulders packed over the whole doorway.</summary>
        public static void BuildPlug()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            var rng = new System.Random(777);
            int k = 0;
            for (float y = 0.5f; y <= 5.2f; y += 1.2f)
                for (float x = -2.4f; x <= 2.41f; x += 1.2f)
                {
                    float ex = x / (RoomSocket.HalfWidth + 0.5f), ey = (y - RoomSocket.Lift) / (RoomSocket.HalfHeight + 0.5f);
                    if (ex * ex + ey * ey > 1.05f) continue;
                    float r = 0.9f + (float)rng.NextDouble() * 0.25f;
                    LumpyBlob(new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 0.4f, y, 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.5f), new Vector3(r, r, r * 1.2f),
                        Quaternion.Euler((float)rng.NextDouble() * 60f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 60f), 900 + k++, v, uv, tr);
                }
            var mesh = new Mesh { name = "RoomPlug", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tr, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string meshPath = $"{Dir}/RoomPlug_mesh.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            Debug.Log($"[RoomTemplate] plug: {v.Count} verts, {k} boulders");
        }


        // ------------------------------------------------------------------ generator test
        [MenuItem("Rock Bottom/Rooms/Test Generator (30 seeds)")]
        public static void TestGenerator()
        {
            ModularCaveBuilder.Verbose = true;
            int fail = 0, unreachable = 0;
            double totalMs = 0; int rooms = 0, loops = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var plan = ModularCaveBuilder.MakePlan(seed);
                var layout = plan == null ? null : ModularCaveBuilder.Build(seed);
                totalMs += sw.Elapsed.TotalMilliseconds;
                if (layout == null) { fail++; Debug.LogWarning($"[GenTest] seed {seed}: no layout"); continue; }
                rooms += plan.rooms.Count; loops += plan.loops;
                var src = new UnityEngine.AI.NavMeshBuildSource { shape = UnityEngine.AI.NavMeshBuildSourceShape.Mesh, sourceObject = layout.shell, transform = Matrix4x4.identity, area = 0 };
                var st = UnityEngine.AI.NavMesh.CreateSettings();
                st.agentRadius = 0.5f; st.agentHeight = 1.2f; st.agentSlope = 40f;
                var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(st, new List<UnityEngine.AI.NavMeshBuildSource> { src }, layout.shell.bounds, Vector3.zero, Quaternion.identity);
                var h = UnityEngine.AI.NavMesh.AddNavMeshData(data);
                string bad = "";
                var path = new UnityEngine.AI.NavMeshPath();
                UnityEngine.AI.NavMesh.SamplePosition(new Vector3(0, 0, -6), out var from, 3f, UnityEngine.AI.NavMesh.AllAreas);
                for (int r = 1; r < plan.rooms.Count; r++)
                {
                    var pr = plan.rooms[r];
                    Vector3 best = Vector3.zero; float bd = 1e9f; bool any = false;
                    var M = Matrix4x4.TRS(pr.pos, pr.rot, Vector3.one);
                    foreach (var sp in pr.t.samplePoints) { var w = M.MultiplyPoint3x4(sp); float d = (w - layout.rooms[r].center).sqrMagnitude; if (d < bd) { bd = d; best = w; any = true; } }
                    if (!any) continue;
                    bool ok = UnityEngine.AI.NavMesh.SamplePosition(best, out var to, 1.5f, UnityEngine.AI.NavMesh.AllAreas)
                        && UnityEngine.AI.NavMesh.CalculatePath(from.position, to.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                    if (!ok) bad += $" {pr.t.name}#{r}";
                }
                foreach (var lk in plan.links)
                {
                    bool o1 = UnityEngine.AI.NavMesh.SamplePosition(lk.a - lk.da * 3f, out var la, 2f, UnityEngine.AI.NavMesh.AllAreas);
                    bool o2 = UnityEngine.AI.NavMesh.SamplePosition(lk.b - lk.db * 3f, out var lb, 2f, UnityEngine.AI.NavMesh.AllAreas);
                    bool pc = o1 && o2 && UnityEngine.AI.NavMesh.CalculatePath(la.position, lb.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                    float plen = 0f; if (pc) for (int c = 0; c < path.corners.Length - 1; c++) plen += (path.corners[c + 1] - path.corners[c]).magnitude;
                    bool direct = pc && plen < lk.length + 12f;
                    Debug.Log($"[GenTest] seed {seed} loop: link {lk.length:0}m, nav path {(pc ? plen.ToString("0") + " m" : "NONE")} {(direct ? "(through the link)" : "(NOT through the link)")}");
                    if (!direct) unreachable++;
                }
                UnityEngine.AI.NavMesh.RemoveNavMeshData(h);
                if (bad != "") { unreachable++; Debug.LogWarning($"[GenTest] seed {seed}: unreachable rooms:{bad}"); }
                Object.DestroyImmediate(layout.shell); Object.DestroyImmediate(layout);
            }
            ModularCaveBuilder.Verbose = false;
            Debug.Log($"[GenTest] 30 seeds: failures={fail}, seeds with unreachable rooms={unreachable}, avg rooms={rooms / 30f:0.0}, loops total={loops}, avg time {totalMs / 30:0} ms");
        }

        // ------------------------------------------------------------------ assembly (also the basis of the generator)
        public static int YawToFace(Vector3 dirLocal, Vector3 want)
        {
            for (int y = 0; y < 360; y += 90)
                if (Vector3.Dot(Quaternion.Euler(0, y, 0) * dirLocal, want) > 0.99f) return y;
            return -1;
        }

        /// <summary>Instantiates the template so that its socket <paramref name="mySocket"/> meets world socket (pos, outward dir); returns the room root.</summary>
        public static GameObject Place(RoomTemplate t, int mySocket, Vector3 worldPos, Vector3 worldOutDir, Transform parent, string name)
        {
            var so = t.sockets[mySocket];
            int yaw = YawToFace(so.dir, -worldOutDir);
            if (yaw < 0) return null;
            var rot = Quaternion.Euler(0, yaw, 0);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = rot;
            go.transform.position = worldPos - rot * so.pos;
            go.AddComponent<MeshFilter>().sharedMesh = t.shell;
            var wall = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CaveWall.mat");
            var floor = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CaveFloorA.mat");
            var ceil = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CaveCeiling.mat");
            var pil = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CavePillar.mat");
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { floor, wall, ceil, pil != null ? pil : wall };
            go.AddComponent<MeshCollider>().sharedMesh = t.shell;
            go.isStatic = true;
            return go;
        }

        [MenuItem("Rock Bottom/Rooms/Build Test Strip (in open scene)")]
        public static void BuildTestStrip()
        {
            var old = GameObject.Find("RoomTestStrip"); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("RoomTestStrip").transform;
            var hub = AssetDatabase.LoadAssetAtPath<RoomTemplate>($"{Dir}/Room_Hub.asset");
            var cor = AssetDatabase.LoadAssetAtPath<RoomTemplate>($"{Dir}/Room_Corridor.asset");
            var end = AssetDatabase.LoadAssetAtPath<RoomTemplate>($"{Dir}/Room_DeadEnd.asset");
            var collar = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/RoomCollar.prefab");
            if (hub == null || cor == null || end == null) { Debug.LogError("Bake the test templates first"); return; }
            Vector3 origin = new Vector3(0, 300, 0);
            var hubGo = new GameObject("Hub"); hubGo.transform.SetParent(root, false); hubGo.transform.position = origin;
            Fill(hubGo, hub);
            // corridor on the hub's +z socket, dead end after it; corridor+dead end on the +x socket too
            Join(hubGo, hub, 3, cor, 0, root, collar, "Corridor_N", out var corN);
            Join(corN, cor, 1, end, 0, root, collar, "DeadEnd_N", out _);
            Join(hubGo, hub, 1, cor, 0, root, collar, "Corridor_E", out var corE);
            Join(corE, cor, 1, end, 0, root, collar, "DeadEnd_E", out _);
            Debug.Log("[RoomTemplate] test strip built at y=300");
        }

        static void Fill(GameObject go, RoomTemplate t)
        {
            go.AddComponent<MeshFilter>().sharedMesh = t.shell;
            var wall = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CaveWall.mat");
            go.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CaveFloorA.mat"), wall,
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CaveCeiling.mat"), AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CavePillar.mat") ?? wall
            };
            go.AddComponent<MeshCollider>().sharedMesh = t.shell;
        }

        static void Join(GameObject parentRoom, RoomTemplate parentT, int parentSocket, RoomTemplate childT, int childSocket, Transform root, GameObject collar, string name, out GameObject child)
        {
            var so = parentT.sockets[parentSocket];
            Vector3 wp = parentRoom.transform.TransformPoint(so.pos);
            Vector3 wd = parentRoom.transform.TransformDirection(so.dir);
            child = Place(childT, childSocket, wp, wd, root, name);
            if (collar != null)
            {
                var cg = (GameObject)PrefabUtility.InstantiatePrefab(collar);
                cg.transform.SetParent(root, false);
                cg.transform.position = wp;
                cg.transform.rotation = Quaternion.LookRotation(wd, Vector3.up);
                cg.name = "Collar_" + name;
            }
        }
    }
}
