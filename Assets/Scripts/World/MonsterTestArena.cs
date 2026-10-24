using System.Collections;
using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// Monster test scene: builds a small dark arena at runtime (floor with a deep-water basin and a pit, a narrow corridor, pillars, a low ceiling),
    /// starts a host on its own and puts the player at the start point. The PS1 cave look comes from PS1LookController because the arena is far from the hotel.
    /// </summary>
    public class MonsterTestArena : MonoBehaviour
    {
        public static Vector3 StartPoint = new Vector3(0f, 0.15f, 0f);

        [SerializeField] Material floorMat, wallMat, ceilingMat, pillarMat, waterMat;

        const float Height = 4.7f, Half = 28f, Cell = 8f;

        void Awake() { Build(); gameObject.AddComponent<CollectiblesShowcase>(); }

        IEnumerator Start()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) { Debug.LogError("MonsterTestArena: no NetworkManager."); yield break; }
            yield return null;
            if (!nm.IsListening) nm.StartHost();
            while (nm.LocalClient == null || nm.LocalClient.PlayerObject == null) yield return null;
            yield return null;
            var fp = nm.LocalClient.PlayerObject.GetComponent<FirstPersonPlayer>();
            if (fp != null) fp.TeleportToSpawnRpc(StartPoint);
        }

        // ================= geometry =================

        GameObject Box(string name, Vector3 center, Vector3 size, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.rotation = rot ?? Quaternion.identity;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        void Build()
        {
            // floor: 7x7 cells of 8 m, two cells left out for the basin (west) and the pit (east)
            for (int ix = -3; ix <= 3; ix++)
                for (int iz = -3; iz <= 3; iz++)
                {
                    if (iz == -1 && (ix == -2 || ix == 2)) continue;
                    Box($"Floor {ix},{iz}", new Vector3(ix * Cell, -0.2f, iz * Cell), new Vector3(Cell, 0.4f, Cell), floorMat);
                }
            Box("Ceiling", new Vector3(0f, Height + 0.25f, 0f), new Vector3(Half * 2f + 2f, 0.5f, Half * 2f + 2f), ceilingMat);
            float wallY = Height * 0.5f - 0.2f;
            Box("Wall N", new Vector3(0f, wallY, Half + 0.5f), new Vector3(Half * 2f + 2f, Height + 0.4f, 1f), wallMat);
            Box("Wall S", new Vector3(0f, wallY, -Half - 0.5f), new Vector3(Half * 2f + 2f, Height + 0.4f, 1f), wallMat);
            Box("Wall E", new Vector3(Half + 0.5f, wallY, 0f), new Vector3(1f, Height + 0.4f, Half * 2f + 2f), wallMat);
            Box("Wall W", new Vector3(-Half - 0.5f, wallY, 0f), new Vector3(1f, Height + 0.4f, Half * 2f + 2f), wallMat);

            // deep-water basin (west, cell -2,-1)
            Hole(new Vector3(-16f, 0f, -8f), 3.2f, "Basin");
            Ramp(new Vector3(-16f, 0f, -8f), 3.2f, "Basin");
            var water = Box("Water", new Vector3(-16f, -0.4f, -8f), new Vector3(Cell, 0.05f, Cell), waterMat);
            Destroy(water.GetComponent<Collider>());
            var wz = water.AddComponent<WaterZone>();
            wz.center = new Vector3(-16f, -0.4f, -8f); wz.size = new Vector2(Cell, Cell);
            wz.exit = new Vector3(-16f, 0f, -3f); wz.hasExit = true;

            // pit (east, cell 2,-1)
            Hole(new Vector3(16f, 0f, -8f), 6f, "Pit");
            Ramp(new Vector3(16f, 0f, -8f), 6f, "Pit");

            // narrow corridor to the north: 2.4 m wide, 10 m long (Acoustic Crystal)
            Box("Corridor W", new Vector3(-4.2f, Height * 0.5f, 18f), new Vector3(6f, Height, 10f), wallMat);
            Box("Corridor E", new Vector3(4.2f, Height * 0.5f, 18f), new Vector3(6f, Height, 10f), wallMat);

            // pillars for line-of-sight tests
            foreach (var p in new[] { new Vector2(9f, 9f), new Vector2(-9f, 9f), new Vector2(12f, -20f), new Vector2(-12f, -20f), new Vector2(0f, -14f) })
                Box("Pillar", new Vector3(p.x, Height * 0.5f, p.y), new Vector3(1.2f, Height, 1.2f), pillarMat);

            // a little light so the arena is readable (the headlamp does the rest)
            foreach (var p in new[] { new Vector3(-20f, 3.8f, 20f), new Vector3(20f, 3.8f, 20f), new Vector3(-20f, 3.8f, -22f), new Vector3(20f, 3.8f, -22f), new Vector3(0f, 3.8f, 0f) })
            {
                var l = new GameObject("ArenaLight").AddComponent<Light>();
                l.transform.SetParent(transform, false); l.transform.position = p;
                l.type = LightType.Point; l.range = 16f; l.intensity = 1.1f; l.color = new Color(0.8f, 0.85f, 1f); l.shadows = LightShadows.None;
            }
        }

        void Hole(Vector3 c, float depth, string name)
        {
            float h = Cell * 0.5f;
            Box(name + " floor", c + Vector3.down * (depth + 0.2f), new Vector3(Cell, 0.4f, Cell), floorMat);
            Box(name + " wall N", c + new Vector3(0f, -depth * 0.5f, h + 0.25f), new Vector3(Cell + 1f, depth, 0.5f), wallMat);
            Box(name + " wall S", c + new Vector3(0f, -depth * 0.5f, -h - 0.25f), new Vector3(Cell + 1f, depth, 0.5f), wallMat);
            Box(name + " wall E", c + new Vector3(h + 0.25f, -depth * 0.5f, 0f), new Vector3(0.5f, depth, Cell), wallMat);
            Box(name + " wall W", c + new Vector3(-h - 0.25f, -depth * 0.5f, 0f), new Vector3(0.5f, depth, Cell), wallMat);
        }

        /// <summary>A ramp from the hole bottom up to the north edge, so nobody stays stuck.</summary>
        void Ramp(Vector3 c, float depth, string name)
        {
            float run = Cell - 0.6f;                         // from just inside the south wall to the north rim
            float len = Mathf.Sqrt(run * run + depth * depth);
            float angle = Mathf.Atan2(depth, run) * Mathf.Rad2Deg;
            var centre = c + new Vector3(0f, -depth * 0.5f - 0.1f, (-Cell * 0.5f + 0.3f + run * 0.5f) - 0f);
            Box(name + " ramp", centre, new Vector3(3f, 0.3f, len), floorMat, Quaternion.Euler(-angle, 0f, 0f));
        }
    }
}
