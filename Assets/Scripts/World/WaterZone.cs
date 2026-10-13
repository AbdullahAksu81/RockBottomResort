using System.Collections.Generic;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Water on a hand-designed floor (GDD floor 3). A zone is a flat x/z rectangle with a surface height; how deep it is at a spot is
    /// the surface minus the walker's feet, so shape the terrain and the depth follows. Shallow (knee-deep) water slows and is noisy
    /// (<see cref="WadeDepth"/>); deeper than <see cref="DeepDepth"/> it cannot be walked: the current carries you to the shore ramp.
    /// Every peer builds the same zones from the baked layout; the logic is local and deterministic, like <see cref="RopeZone"/>.
    /// </summary>
    public class WaterZone : MonoBehaviour
    {
        public static readonly List<WaterZone> All = new List<WaterZone>();
        /// <summary>Depth (m) above which feet count as wading.</summary>
        public const float WadeDepth = 0.2f;
        /// <summary>Depth (m) above which the water cannot be walked.</summary>
        public const float DeepDepth = 1.25f;

        public Vector3 center;      // y = surface
        public Vector2 size;
        public Vector3 exit;
        public bool hasExit;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public float Surface => center.y;

        bool Contains(Vector3 p)
        {
            return Mathf.Abs(p.x - center.x) <= size.x * 0.5f && Mathf.Abs(p.z - center.z) <= size.y * 0.5f;
        }

        /// <summary>Water depth over the given feet position (0 when dry). Zones whose surface is far below the feet are ignored.</summary>
        public static float DepthAt(Vector3 feet) => DepthAt(feet, out _);

        public static float DepthAt(Vector3 feet, out WaterZone zone)
        {
            zone = null; float best = 0f;
            for (int i = 0; i < All.Count; i++)
            {
                var z = All[i];
                if (!z.Contains(feet)) continue;
                float d = z.Surface - feet.y;
                if (d > best && d < 8f) { best = d; zone = z; }
            }
            return best;
        }

        public static bool IsDeepAt(Vector3 feet) => DepthAt(feet) > DeepDepth;
        /// <summary>Knee-deep water: the only place a Welcome Crab goes.</summary>
        public static bool IsWadeAt(Vector3 feet) { float d = DepthAt(feet); return d > WadeDepth && d <= DeepDepth; }

        /// <summary>Horizontal direction the current pushes someone in deep water (towards the shore ramp), or zero.</summary>
        public Vector3 CurrentFrom(Vector3 feet)
        {
            Vector3 to = hasExit ? exit - feet : center - feet;
            if (!hasExit) to = -to; // no ramp: away from the middle
            to.y = 0f;
            return to.sqrMagnitude > 0.01f ? to.normalized : Vector3.zero;
        }

        public static WaterZone Build(Transform parent, CaveLayout.WadeInfo info, Material material)
        {
            GameObject go;
            if (info.mask != null && info.mask.Length == info.nx * info.nz && info.nx > 0)
            {
                go = new GameObject("WaterZone");
                go.transform.SetParent(parent, false);
                go.transform.position = info.center;
                go.AddComponent<MeshFilter>().sharedMesh = MaskMesh(info);
                var mr = go.AddComponent<MeshRenderer>();
                if (material != null) mr.sharedMaterial = material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "WaterZone";
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.position = info.center;
                go.transform.localScale = new Vector3(info.size.x, 0.05f, info.size.y);
                if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            }
            var wz = go.AddComponent<WaterZone>();
            wz.center = info.center; wz.size = info.size; wz.exit = info.exit; wz.hasExit = info.hasExit;
            return wz;
        }

        /// <summary>One flat quad per open-water cell (double sided), in the zone's local space (origin = zone centre at surface height).</summary>
        static Mesh MaskMesh(CaveLayout.WadeInfo info)
        {
            var verts = new List<Vector3>(); var tris = new List<int>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
            float x0 = -info.size.x * 0.5f, z0 = -info.size.y * 0.5f, c = info.cell;
            for (int iz = 0; iz < info.nz; iz++)
                for (int ix = 0; ix < info.nx; ix++)
                {
                    if (info.mask[iz * info.nx + ix] == 0) continue;
                    float x = x0 + ix * c, z = z0 + iz * c;
                    int v = verts.Count;
                    verts.Add(new Vector3(x, 0, z)); verts.Add(new Vector3(x, 0, z + c)); verts.Add(new Vector3(x + c, 0, z + c)); verts.Add(new Vector3(x + c, 0, z));
                    for (int k = 0; k < 4; k++) { norms.Add(Vector3.up); uvs.Add(new Vector2((info.center.x + verts[v + k].x) * 0.25f, (info.center.z + verts[v + k].z) * 0.25f)); }
                    tris.Add(v); tris.Add(v + 1); tris.Add(v + 2); tris.Add(v); tris.Add(v + 2); tris.Add(v + 3);
                    tris.Add(v); tris.Add(v + 2); tris.Add(v + 1); tris.Add(v); tris.Add(v + 3); tris.Add(v + 2);
                }
            var mesh = new Mesh { name = "WaterSurface" };
            if (verts.Count > 60000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>A wooden bridge: walking over it creaks (noise), local deterministic area like the water zones.</summary>
    public class CreakZone : MonoBehaviour
    {
        public static readonly List<CreakZone> All = new List<CreakZone>();
        public Vector3 center, half;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public static bool OnBridge(Vector3 feet)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var z = All[i];
                if (Mathf.Abs(feet.x - z.center.x) <= z.half.x && Mathf.Abs(feet.z - z.center.z) <= z.half.z && Mathf.Abs(feet.y - z.center.y) <= z.half.y) return true;
            }
            return false;
        }

        public static CreakZone Build(Transform parent, CaveLayout.BridgeInfo info)
        {
            var go = new GameObject("CreakZone");
            go.transform.SetParent(parent, false);
            var cz = go.AddComponent<CreakZone>();
            cz.center = info.center; cz.half = info.half;
            return cz;
        }
    }
}
