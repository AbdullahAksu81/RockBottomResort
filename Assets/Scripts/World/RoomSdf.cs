using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using RockBottom.World;

namespace RockBottom.World
{
    /// <summary>
    /// One cave room as a signed distance field (same shape vocabulary as CaveBaker: Room, Pit, Tunnel, Wedge, Plateau, Pillar) plus
    /// standard sockets. Local coordinates; air is negative. Meshed with Surface Nets by Mesh(). Instance based, so several rooms can be baked
    /// independently (CaveBaker itself is untouched).
    /// </summary>
    public class RoomSdf
    {
        struct Shape
        {
            public int kind;        // 0 ellipsoid room, 1 tunnel, 2 pillar (solid), 3 plateau (solid box), 4 wedge (solid ramp)
            public Vector3 a, b, r;
            public float floorY;
            public Vector3 n;
            public float lift;
            public bool post;
            public Vector3 bmin, bmax;
        }

        public string name;
        public List<string> tags = new List<string>();
        public Vector3 boundsMin, boundsMax;
        public readonly List<RoomTemplate.Socket> sockets = new List<RoomTemplate.Socket>();
        public readonly List<CaveLayout.WaterInfo> water = new List<CaveLayout.WaterInfo>();
        public readonly List<RoomTemplate.Marker> markers = new List<RoomTemplate.Marker>();
        public void Water(Vector3 center, Vector2 size) { water.Add(new CaveLayout.WaterInfo { center = center, size = size }); }
        /// <summary>Marks a point where wall noise must fade out (an open end that has to match a neighbour's profile).</summary>
        public void FadePoint(Vector3 pos) { sockets.Add(new RoomTemplate.Socket { pos = pos, dir = Vector3.forward }); }
        public void Marker(string kind, Vector3 pos) { markers.Add(new RoomTemplate.Marker { kind = kind, pos = pos }); }
        readonly List<Shape> shapes = new List<Shape>();
        readonly List<Vector3> pillars = new List<Vector3>();
        public const float Cell = 0.5f;
        /// <summary>Smooth-union width. Small on purpose: where a room and a tunnel share a floor plane the blend digs a trench of K/4, and steps above the agent climb (0.4 m) break the NavMesh.</summary>
        const float BlendK = 0.4f;
        bool finished;

        public RoomSdf(string name) { this.name = name; }

        // ---- shape vocabulary (mirrors CaveBaker) ----
        public void Box(Vector3 min, Vector3 max) { boundsMin = min; boundsMax = max; }
        public void Room(Vector3 center, Vector3 radii, float floorY)
        {
            shapes.Add(new Shape { kind = 0, a = new Vector3(center.x, floorY + radii.y * 0.35f, center.z), r = radii, floorY = floorY });
        }
        public void Pit(Vector3 center, Vector3 radii) { shapes.Add(new Shape { kind = 0, a = center, r = radii, floorY = -1e9f }); }
        public void Tunnel(Vector3 floorA, Vector3 floorB, float halfWidth, float halfHeight, bool post = false)
        {
            Vector3 dir = (floorB - floorA).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 n = Vector3.Cross(dir, side).normalized;
            shapes.Add(new Shape { kind = 1, a = floorA, b = floorB, r = new Vector3(halfWidth, halfHeight, 0), n = n, lift = halfHeight * 0.45f, post = post });
        }
        public void Wedge(Vector3 floorA, Vector3 floorB, float halfWidth, float thick) { shapes.Add(new Shape { kind = 4, a = floorA, b = floorB, r = new Vector3(halfWidth, thick, 0) }); }
        public void Plateau(Vector3 center, Vector3 half) { shapes.Add(new Shape { kind = 3, a = center, r = half }); }
        public void Pillar(float x, float z, float radius)
        {
            shapes.Add(new Shape { kind = 2, a = new Vector3(x, -30, z), b = new Vector3(x, 40, z), r = new Vector3(radius, 0, 0) });
            pillars.Add(new Vector3(x, z, radius));
        }

        /// <summary>
        /// A standard doorway: floorPoint must lie on a face of the box, dirOut is the (horizontal) outward axis. Adds the standard
        /// tunnel running from inside the room to past the box (it is clipped by the bake grid, leaving an open end).
        /// </summary>
        public void Socket(Vector3 floorPoint, Vector3 dirOut)
        {
            dirOut.y = 0f; dirOut.Normalize();
            Tunnel(floorPoint - dirOut * 8f, floorPoint + dirOut * (RoomSocket.Overlap + 6f), RoomSocket.HalfWidth, RoomSocket.HalfHeight);
            sockets.Add(new RoomTemplate.Socket { pos = floorPoint, dir = dirOut });
        }

        // ---- field ----
        void Finish()
        {
            if (finished) return;
            for (int i = 0; i < shapes.Count; i++)
            {
                var s = shapes[i];
                Vector3 lo, hi; const float m = 8f;
                switch (s.kind)
                {
                    case 0: case 3: lo = s.a - s.r; hi = s.a + s.r; break;
                    case 2: lo = new Vector3(s.a.x - s.r.x, -1000, s.a.z - s.r.x); hi = new Vector3(s.a.x + s.r.x, 1000, s.a.z + s.r.x); break;
                    default:
                        float ext = Mathf.Max(s.r.x, s.r.y) + s.lift + 2f;
                        lo = Vector3.Min(s.a, s.b) - Vector3.one * ext; hi = Vector3.Max(s.a, s.b) + Vector3.one * ext; break;
                }
                s.bmin = lo - Vector3.one * m; s.bmax = hi + Vector3.one * m;
                shapes[i] = s;
            }
            finished = true;
        }

        static float SMin(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }
        static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
        {
            Vector3 q = p - c;
            float k0 = new Vector3(q.x / r.x, q.y / r.y, q.z / r.z).magnitude;
            float k1 = new Vector3(q.x / (r.x * r.x), q.y / (r.y * r.y), q.z / (r.z * r.z)).magnitude;
            if (k1 < 1e-6f) return -Mathf.Min(r.x, Mathf.Min(r.y, r.z));
            return k0 * (k0 - 1f) / k1;
        }
        static float ShapeD(in Shape s, Vector3 p)
        {
            if (p.x < s.bmin.x || p.y < s.bmin.y || p.z < s.bmin.z || p.x > s.bmax.x || p.y > s.bmax.y || p.z > s.bmax.z) return 1000f;
            if (s.kind == 0) return Mathf.Max(Ellipsoid(p, s.a, s.r), s.floorY - p.y);
            if (s.kind == 1)
            {
                Vector3 a = s.a + Vector3.up * s.lift, b = s.b + Vector3.up * s.lift;
                Vector3 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba));
                Vector3 dv = pa - ba * h;
                dv.y *= s.r.x / s.r.y;
                return Mathf.Max(dv.magnitude - s.r.x, -Vector3.Dot(p - s.a, s.n));
            }
            if (s.kind == 4)
            {
                Vector3 ab = s.b - s.a; float len = ab.magnitude; Vector3 dir = ab / len;
                Vector3 side = Vector3.Cross(Vector3.up, dir).normalized; Vector3 nn = Vector3.Cross(dir, side).normalized;
                Vector3 c = (s.a + s.b) * 0.5f - dir * 0.6f - nn * (s.r.y * 0.5f);
                Vector3 pc = p - c;
                Vector3 q = new Vector3(Mathf.Abs(Vector3.Dot(pc, dir)) - (len + 1.2f) * 0.5f, Mathf.Abs(Vector3.Dot(pc, side)) - s.r.x, Mathf.Abs(Vector3.Dot(pc, nn)) - s.r.y * 0.5f);
                return new Vector3(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0), Mathf.Max(q.z, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f);
            }
            if (s.kind == 3)
            {
                Vector3 hb = s.r - Vector3.one * 1.5f;
                Vector3 q = new Vector3(Mathf.Abs(p.x - s.a.x), Mathf.Abs(p.y - s.a.y), Mathf.Abs(p.z - s.a.z)) - hb;
                return new Vector3(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0), Mathf.Max(q.z, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - 1.5f;
            }
            Vector3 pp = p - s.a, bb = s.b - s.a;
            float hh = Mathf.Clamp01(Vector3.Dot(pp, bb) / Vector3.Dot(bb, bb));
            return (pp - bb * hh).magnitude - s.r.x;
        }

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + z * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f * 2f - 1f;
            }
        }
        static float Noise(Vector3 p, float freq)
        {
            p *= freq;
            int ix = Mathf.FloorToInt(p.x), iy = Mathf.FloorToInt(p.y), iz = Mathf.FloorToInt(p.z);
            float fx = p.x - ix, fy = p.y - iy, fz = p.z - iz;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float c00 = Mathf.Lerp(Hash(ix, iy, iz), Hash(ix + 1, iy, iz), fx);
            float c10 = Mathf.Lerp(Hash(ix, iy + 1, iz), Hash(ix + 1, iy + 1, iz), fx);
            float c01 = Mathf.Lerp(Hash(ix, iy, iz + 1), Hash(ix + 1, iy, iz + 1), fx);
            float c11 = Mathf.Lerp(Hash(ix, iy + 1, iz + 1), Hash(ix + 1, iy + 1, iz + 1), fx);
            return Mathf.Lerp(Mathf.Lerp(c00, c10, fy), Mathf.Lerp(c01, c11, fy), fz);
        }

        /// <summary>Air is negative.</summary>
        public float Field(Vector3 p)
        {
            float d = 1000f, pillar = 1000f, plateau = 1000f, post = 1000f;
            for (int i = 0; i < shapes.Count; i++)
            {
                var s = shapes[i];
                float sd = ShapeD(s, p);
                if (s.kind == 2) { pillar = Mathf.Min(pillar, sd); continue; }
                if (s.kind == 3 || s.kind == 4) { plateau = Mathf.Min(plateau, sd); continue; }
                if (s.post) { post = post > 999f ? sd : SMin(post, sd, BlendK); continue; }
                d = SMin(d, sd, BlendK);
            }
            d = Mathf.Max(d, -plateau);
            if (post < 999f) d = SMin(d, post, BlendK);
            d = Mathf.Max(d, -pillar);
            // wall noise, faded out near every socket so the doorway profile stays standard
            float nearest = 1000f;
            foreach (var so in sockets) nearest = Mathf.Min(nearest, (p - so.pos).magnitude);
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((nearest - RoomSocket.NoiseFadeStart) / (RoomSocket.NoiseFadeEnd - RoomSocket.NoiseFadeStart)));
            if (w > 0f) d += (Noise(p, 0.11f) * 0.45f + Noise(p + new Vector3(31, 7, 12), 0.45f) * 0.07f) * w;
            return d;
        }

        public Vector3 Normal(Vector3 p)
        {
            const float e = 0.25f;
            Vector3 g = new Vector3(
                Field(p + new Vector3(e, 0, 0)) - Field(p - new Vector3(e, 0, 0)),
                Field(p + new Vector3(0, e, 0)) - Field(p - new Vector3(0, e, 0)),
                Field(p + new Vector3(0, 0, e)) - Field(p - new Vector3(0, 0, e)));
            return g.sqrMagnitude < 1e-12f ? Vector3.up : -g.normalized;
        }

        // ---- checks ----
        public string Validate()
        {
            Func<float, bool> onLattice = v => Mathf.Abs(v / RoomSocket.Lattice - Mathf.Round(v / RoomSocket.Lattice)) < 1e-3f;
            foreach (var v in new[] { boundsMin.x, boundsMin.y, boundsMin.z, boundsMax.x, boundsMax.y, boundsMax.z })
                if (!onLattice(v)) return $"{name}: box corner {v} is not a multiple of {RoomSocket.Lattice} m";
            foreach (var s in sockets)
            {
                bool onFace = Mathf.Abs(Mathf.Abs(s.dir.x) > 0.5f ? (s.dir.x > 0 ? s.pos.x - boundsMax.x : s.pos.x - boundsMin.x) : (s.dir.z > 0 ? s.pos.z - boundsMax.z : s.pos.z - boundsMin.z)) < 1e-3f;
                if (!onFace) return $"{name}: socket {s.pos} dir {s.dir} is not on the matching box face";
                if (Mathf.Abs(s.dir.x) > 0.5f && Mathf.Abs(s.dir.z) > 0.5f) return $"{name}: socket direction must be along x or z";
                if (!onLattice(s.pos.y)) return $"{name}: socket height {s.pos.y} not on the lattice";
            }
            return null;
        }

        // ---- meshing (Surface Nets) ----
        /// <summary>Bakes the shell. The grid covers the box plus RoomSocket.Overlap on every side; tunnels run past it, so each socket ends as an open face.</summary>
        public Mesh BuildMesh(out List<Vector3> verts, out List<Vector3> normals)
        {
            Finish();
            Vector3 min = boundsMin - Vector3.one * RoomSocket.Overlap, max = boundsMax + Vector3.one * RoomSocket.Overlap;
            int nx = Mathf.RoundToInt((max.x - min.x) / Cell), ny = Mathf.RoundToInt((max.y - min.y) / Cell), nz = Mathf.RoundToInt((max.z - min.z) / Cell);
            int gx = nx + 1, gy = ny + 1, gz = nz + 1;
            float[] f = new float[gx * gy * gz];
            Parallel.For(0, gz, k =>
            {
                for (int j = 0; j < gy; j++)
                    for (int i = 0; i < gx; i++)
                        f[(k * gy + j) * gx + i] = Field(min + new Vector3(i, j, k) * Cell);
            });
            int[] vmap = new int[nx * ny * nz];
            for (int i = 0; i < vmap.Length; i++) vmap[i] = -1;
            var vl = new List<Vector3>();
            int[,] corner = new int[8, 3];
            for (int c = 0; c < 8; c++) { corner[c, 0] = c & 1; corner[c, 1] = (c >> 1) & 1; corner[c, 2] = (c >> 2) & 1; }
            int[] edges = { 0, 1, 2, 3, 4, 5, 6, 7, 0, 2, 1, 3, 4, 6, 5, 7, 0, 4, 1, 5, 2, 6, 3, 7 };
            float[] cv = new float[8];
            for (int k = 0; k < nz; k++)
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        int neg = 0;
                        for (int c = 0; c < 8; c++)
                        {
                            cv[c] = f[((k + corner[c, 2]) * gy + (j + corner[c, 1])) * gx + (i + corner[c, 0])];
                            if (cv[c] < 0) neg++;
                        }
                        if (neg == 0 || neg == 8) continue;
                        Vector3 acc = Vector3.zero; int cnt = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            int c0 = edges[e * 2], c1 = edges[e * 2 + 1];
                            if ((cv[c0] < 0) == (cv[c1] < 0)) continue;
                            float t = cv[c0] / (cv[c0] - cv[c1]);
                            acc += new Vector3(
                                corner[c0, 0] + (corner[c1, 0] - corner[c0, 0]) * t,
                                corner[c0, 1] + (corner[c1, 1] - corner[c0, 1]) * t,
                                corner[c0, 2] + (corner[c1, 2] - corner[c0, 2]) * t);
                            cnt++;
                        }
                        acc /= cnt;
                        vmap[(k * ny + j) * nx + i] = vl.Count;
                        vl.Add(min + (new Vector3(i, j, k) + acc) * Cell);
                    }
            var nl = new Vector3[vl.Count];
            Parallel.For(0, vl.Count, v => { nl[v] = Normal(vl[v]); });

            var tris = new List<int>[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            Func<int, int, int, int> V = (i, j, k) => vmap[(k * ny + j) * nx + i];
            Action<int, int, int, int> Quad = (a, b, c, d) =>
            {
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                Vector3 desired = nl[a] + nl[b] + nl[c] + nl[d];
                Vector3 gn = Vector3.Cross(vl[b] - vl[a], vl[c] - vl[a]);
                bool flip = Vector3.Dot(gn, desired) < 0;
                int[,] t = flip ? new int[,] { { a, c, b }, { a, d, c } } : new int[,] { { a, b, c }, { a, c, d } };
                for (int q = 0; q < 2; q++)
                {
                    Vector3 n = (nl[t[q, 0]] + nl[t[q, 1]] + nl[t[q, 2]]).normalized;
                    int sm = n.y > 0.6f ? 0 : (n.y < -0.5f ? 2 : 1);
                    if (sm == 1)
                    {
                        Vector3 cen = (vl[t[q, 0]] + vl[t[q, 1]] + vl[t[q, 2]]) / 3f;
                        foreach (var pl in pillars)
                            if (new Vector2(cen.x - pl.x, cen.z - pl.y).magnitude < pl.z + 0.9f) { sm = 3; break; }
                    }
                    tris[sm].Add(t[q, 0]); tris[sm].Add(t[q, 1]); tris[sm].Add(t[q, 2]);
                }
            };
            for (int k = 1; k < nz; k++) for (int j = 1; j < ny; j++) for (int i = 0; i < nx; i++)
                if ((f[(k * gy + j) * gx + i] < 0) != (f[(k * gy + j) * gx + i + 1] < 0)) Quad(V(i, j - 1, k - 1), V(i, j, k - 1), V(i, j, k), V(i, j - 1, k));
            for (int k = 1; k < nz; k++) for (int j = 0; j < ny; j++) for (int i = 1; i < nx; i++)
                if ((f[(k * gy + j) * gx + i] < 0) != (f[(k * gy + j + 1) * gx + i] < 0)) Quad(V(i - 1, j, k - 1), V(i, j, k - 1), V(i, j, k), V(i - 1, j, k));
            for (int k = 0; k < nz; k++) for (int j = 1; j < ny; j++) for (int i = 1; i < nx; i++)
                if ((f[(k * gy + j) * gx + i] < 0) != (f[((k + 1) * gy + j) * gx + i] < 0)) Quad(V(i - 1, j - 1, k), V(i, j - 1, k), V(i, j, k), V(i - 1, j, k));

            var uvs = new Vector2[vl.Count];
            for (int v = 0; v < vl.Count; v++)
            {
                Vector3 p = vl[v], n = nl[v];
                if (Mathf.Abs(n.y) > 0.6f) uvs[v] = new Vector2(p.x, p.z) * 0.25f;
                else if (Mathf.Abs(n.x) > Mathf.Abs(n.z)) uvs[v] = new Vector2(p.z, p.y) * 0.25f;
                else uvs[v] = new Vector2(p.x, p.y) * 0.25f;
            }
            var mesh = new Mesh { name = "Room_" + name + "_Shell", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vl); mesh.SetNormals(nl); mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 4;
            for (int s = 0; s < 4; s++) mesh.SetTriangles(tris[s], s);
            mesh.RecalculateBounds();
            verts = vl; normals = new List<Vector3>(nl);
            return mesh;
        }

        /// <summary>Walkable floor points inside the box (never in the overlap strip), spread out.</summary>
        public List<Vector3> SamplePoints(int cap = 120, float spacing = 4f)
        {
            Finish();
            var rng = new System.Random(name.GetHashCode() & 0x7fffffff);
            var cand = new List<Vector3>();
            Vector3 lo = boundsMin, hi = boundsMax;
            for (float x = lo.x + 2; x < hi.x - 2; x += 1.5f)
                for (float z = lo.z + 2; z < hi.z - 2; z += 1.5f)
                {
                    float px = x + (float)rng.NextDouble() * 1.2f, pz = z + (float)rng.NextDouble() * 1.2f;
                    float prev = Field(new Vector3(px, hi.y, pz));
                    for (float y = hi.y - 0.25f; y > lo.y; y -= 0.25f)
                    {
                        float d = Field(new Vector3(px, y, pz));
                        if (prev < 0 && d >= 0)
                        {
                            float a = y, b = y + 0.25f;
                            for (int it = 0; it < 6; it++) { float mid = (a + b) * 0.5f; if (Field(new Vector3(px, mid, pz)) >= 0) a = mid; else b = mid; }
                            Vector3 fp = new Vector3(px, b, pz);
                            bool ok = Normal(fp).y >= 0.93f;
                            for (float h = 0.6f; ok && h <= 3.6f; h += 0.6f) if (Field(fp + Vector3.up * h) >= 0) ok = false;
                            for (int q = 0; ok && q < 8; q++) { float ang = q * Mathf.PI / 4f; if (Field(fp + new Vector3(Mathf.Cos(ang), 1f, Mathf.Sin(ang)) * 1.2f) >= 0) ok = false; }
                            if (ok) cand.Add(fp);
                        }
                        prev = d;
                    }
                }
            for (int i = cand.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = cand[i]; cand[i] = cand[j]; cand[j] = t; }
            var res = new List<Vector3>();
            foreach (var c in cand)
            {
                bool far = true;
                foreach (var s in res) if ((s - c).sqrMagnitude < spacing * spacing) { far = false; break; }
                if (far) res.Add(c);
                if (res.Count >= cap) break;
            }
            return res;
        }
    }
}
