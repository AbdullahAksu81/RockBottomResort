using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using RockBottom.World;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Bakes a hand-designed organic cave (SDF + Surface Nets) into a CaveLayout asset.
    /// Coordinates: the cabin stands in a niche of the lobby cavern's north wall (centre (0,0,11.5)), door toward -z. Submeshes: 0 floor, 1 wall, 2 ceiling.
    /// </summary>
    public static class CaveBaker
    {
        struct Shape
        {
            public int kind;        // 0 ellipsoid room, 1 tunnel, 2 pillar (solid)
            public Vector3 a, b, r;
            public float floorY;    // kind 0: cut plane (-1e9 = none)
            public Vector3 n;       // tunnel floor plane normal
            public float lift;
            public bool post;
            public Vector3 bmin, bmax;
        }

        static List<Shape> shapes;
        static List<Vector3> pillars; // x, z, radius
        const float Cell = 0.5f;

        static void Room(Vector3 center, Vector3 radii, float floorY)
        {
            shapes.Add(new Shape { kind = 0, a = new Vector3(center.x, floorY + radii.y * 0.35f, center.z), r = radii, floorY = floorY });
        }
        static void Pit(Vector3 center, Vector3 radii)
        {
            shapes.Add(new Shape { kind = 0, a = center, r = radii, floorY = -1e9f });
        }
        static void Tunnel(Vector3 floorA, Vector3 floorB, float halfWidth, float halfHeight, bool post = false)
        {
            Vector3 dir = (floorB - floorA).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 n = Vector3.Cross(dir, side).normalized;
            float lift = halfHeight * 0.45f;
            shapes.Add(new Shape
            {
                kind = 1, a = floorA, b = floorB, r = new Vector3(halfWidth, halfHeight, 0), n = n, lift = lift, post = post
            });
        }
        static void Wedge(Vector3 floorA, Vector3 floorB, float halfWidth, float thick)
        {
            shapes.Add(new Shape { kind = 4, a = floorA, b = floorB, r = new Vector3(halfWidth, thick, 0) });
        }
        static void Plateau(Vector3 center, Vector3 half)
        {
            shapes.Add(new Shape { kind = 3, a = center, r = half });
        }
        static void Pillar(float x, float z, float radius)
        {
            shapes.Add(new Shape { kind = 2, a = new Vector3(x, -30, z), b = new Vector3(x, 40, z), r = new Vector3(radius, 0, 0) });
            pillars.Add(new Vector3(x, z, radius));
        }

        // Per-floor bake settings (set by BakeFloor)
        static int curFloor = 1;
        static float sampleMinY = -7f, decorMinY = -7.2f;
        static Vector3 bakeMin, bakeMax;

        static void BuildShapes()
        {
            shapes = new List<Shape>();
            pillars = new List<Vector3>();
            if (curFloor == 5) BuildFloor5Shapes(); else if (curFloor == 4) BuildFloor4Shapes(); else if (curFloor == 3) BuildFloor3Shapes(); else if (curFloor == 2) BuildFloor2Shapes(); else BuildFloor1Shapes();
            FinishShapes();
        }

        static void BuildFloor1Shapes()
        {
            // A: elevator cavern (flat floor y=0 around the cabin)
            Room(new Vector3(0, 0, -2), new Vector3(11, 9, 12), 0f);
            // elevator niche in the north wall of the lobby cavern (cabin centre (0,0,11.5), door plane z = 9): cavity for the 4 x 5 m cabin
            Tunnel(new Vector3(0, 0, 9.0f), new Vector3(0, 0, 14.4f), 2.9f, 3.4f);
            // A2: ledge above A (west) + ramp up
            Room(new Vector3(-14, 3.5f, -4), new Vector3(8, 6.5f, 8), 3.5f);
            Wedge(new Vector3(-3, 0, -11), new Vector3(-14, 3.5f, -9), 2.4f, 6f);
            // A -> D winding corridor (floor points)
            Vector3[] p =
            {
                new Vector3(3, 0, -10), new Vector3(6, -0.5f, -24), new Vector3(-4, -2.5f, -34),
                new Vector3(-6, -4, -44), new Vector3(-2, -6, -54)
            };
            for (int i = 0; i < p.Length - 1; i++) Tunnel(p[i], p[i + 1], 2.2f, 3.5f);
            // D: Great Lake Hall
            Room(new Vector3(-2, -6, -68), new Vector3(24, 14, 18), -6f);
            Pit(new Vector3(-6, 0, -70), new Vector3(12, 8.5f, 10));
            // D2: solid plateau (top y=-1) + ramp carved after it
            Plateau(new Vector3(18, -5.5f, -66), new Vector3(9, 4.5f, 10));
            Wedge(new Vector3(2, -6, -56), new Vector3(16, -1, -64), 2.4f, 6f);
            Tunnel(new Vector3(2, -6, -56), new Vector3(16, -1, -64), 2.4f, 3.4f, true);
            // D3: west side chamber
            Room(new Vector3(-22, -6, -72), new Vector3(9, 8, 9), -6f);
            // B: east cavern with a pit, off the A->D corridor; B2: ledge above it
            Tunnel(new Vector3(6, -0.5f, -24), new Vector3(14, -1, -27), 2.2f, 3.5f);
            Tunnel(new Vector3(14, -1, -27), new Vector3(21, -1, -30), 2.2f, 3.5f);
            Room(new Vector3(26, -1, -30), new Vector3(12, 8, 11), -1f);
            Pit(new Vector3(32, 0.5f, -24), new Vector3(6, 6, 6));
            Room(new Vector3(42, 3.5f, -36), new Vector3(8, 6, 9), 3.5f);
            Wedge(new Vector3(22, -1, -35), new Vector3(38, 3.5f, -36), 2.4f, 6f);
            // C: west grotto
            Tunnel(new Vector3(-4, -2.5f, -34), new Vector3(-12, -3, -36), 2.2f, 3.5f);
            Tunnel(new Vector3(-12, -3, -36), new Vector3(-21, -3, -38), 2.2f, 3.5f);
            Room(new Vector3(-30, -3, -38), new Vector3(10, 7, 9), -3f);
            // E: lower cavern beyond the lake hall
            Vector3[] pe =
            {
                new Vector3(-12, -6, -80), new Vector3(-12, -7.5f, -90), new Vector3(-18, -9.5f, -98), new Vector3(-16, -12, -106)
            };
            for (int i = 0; i < pe.Length - 1; i++) Tunnel(pe[i], pe[i + 1], 2.2f, 3.5f);
            Room(new Vector3(-16, -12, -118), new Vector3(14, 9, 12), -12f);
            Pillar(-22, -116, 1.8f);
            Pillar(-10, -122, 1.6f);
            // F: far east cavern via the D2 plateau; F2 ledge above it
            Tunnel(new Vector3(21, -1, -68), new Vector3(30, -1, -70), 2.2f, 3.5f);
            Tunnel(new Vector3(30, -1, -70), new Vector3(40, 2, -72), 2.2f, 3.5f);
            Tunnel(new Vector3(40, 2, -72), new Vector3(46, 2, -72), 2.2f, 3.5f);
            Room(new Vector3(52, 2, -72), new Vector3(11, 8, 10), 2f);
            Room(new Vector3(56, 6, -62), new Vector3(8, 6, 8), 6f);
            Wedge(new Vector3(47, 2, -76), new Vector3(55.5f, 6, -61), 2.4f, 6f);
            // H: hidden chamber closing the loop B2 -> H -> F2
            Room(new Vector3(58, 5, -42), new Vector3(6, 5, 6), 5f);
            Tunnel(new Vector3(46, 3.5f, -36), new Vector3(54, 4.5f, -40), 2.0f, 3.2f);
            Tunnel(new Vector3(58, 5, -46), new Vector3(58, 6, -56), 2.0f, 3.2f);
            // pillars
            Pillar(10, -76, 2.0f);
            Pillar(-16, -60, 1.8f);
            Pillar(-14, -82, 1.6f);
        }

        /// <summary>Floor 2, Scenic Overlook (GDD 3.24): a tourist path around the Great Pit. Schematic plan x*0.14, z*0.2.</summary>
        static void BuildFloor2Shapes()
        {
            const float tw = 2.2f, th = 3.5f;
            Room(new Vector3(0, 0, -2), new Vector3(11, 9, 12), 0f);                       // Lobby Cavern
            // elevator niche in the north wall of the lobby cavern (cabin centre (0,0,11.5), door plane z = 9): cavity for the 4 x 5 m cabin
            Tunnel(new Vector3(0, 0, 9.0f), new Vector3(0, 0, 14.4f), 2.9f, 3.4f);
            Room(new Vector3(-31, -2, -18), new Vector3(10, 6.5f, 7.5f), -2f);            // Souvenir Gallery
            Room(new Vector3(-17, -3, -38), new Vector3(8, 5.5f, 6f), -3f);               // Tour Path
            Room(new Vector3(4, -4, -52), new Vector3(17, 8, 11), -4f);                   // Overlook Hall
            Pit(new Vector3(4, -7.5f, -52), new Vector3(6.5f, 6.5f, 6.5f));               // the Great Pit
            Room(new Vector3(4, -14, -56), new Vector3(13, 5.5f, 10), -14f);              // Pit Bottom
            Room(new Vector3(35, -2, -20), new Vector3(10, 6.5f, 7.5f), -2f);             // Crystal Garden
            Room(new Vector3(20, -3, -34), new Vector3(6.5f, 5f, 5f), -3f);               // Wishing Well
            Room(new Vector3(39, -4, -54), new Vector3(10, 6.5f, 7.5f), -4f);             // Observation Deck
            Room(new Vector3(-46, -8, -42), new Vector3(7.5f, 5.5f, 6f), -8f);            // Photo Alcove
            Room(new Vector3(-41, -11, -70), new Vector3(8.5f, 6f, 7f), -11f);            // Guest Cave
            Room(new Vector3(-21, -14, -84), new Vector3(10, 4.5f, 5f), -14f);            // Drain Tunnel
            Room(new Vector3(31, -14, -84), new Vector3(9, 6f, 7f), -14f);                // Echo Room
            Room(new Vector3(51, -14, -84), new Vector3(5f, 4f, 4f), -14f);               // Staff Closet (secret)
            // links
            Tunnel(new Vector3(-8, 0, -8), new Vector3(-24, -2, -16), tw, th);            // lobby -> Souvenir
            Tunnel(new Vector3(8, 0, -8), new Vector3(27, -2, -18), tw, th);              // lobby -> Crystal Garden
            Tunnel(new Vector3(-28, -2, -24), new Vector3(-19, -3, -35), tw, th);         // Souvenir -> Tour Path
            Tunnel(new Vector3(-14, -3, -41), new Vector3(-6, -4, -47), tw, th);          // Tour Path -> Overlook Hall
            Tunnel(new Vector3(28, -2, -24), new Vector3(14, -4, -45), tw, th);           // Crystal Garden -> Hall (ramp)
            Tunnel(new Vector3(30, -2, -22), new Vector3(22, -3, -31), tw, th);           // Crystal Garden -> Wishing Well
            Tunnel(new Vector3(18, -4, -52), new Vector3(32, -4, -54), 1.6f, 3.2f);       // Hall -> Observation Deck (narrow ledge path)
            Tunnel(new Vector3(-35, -2, -22), new Vector3(-44, -8, -38), tw, th);         // Souvenir -> Photo Alcove
            Tunnel(new Vector3(-46, -8, -47), new Vector3(-42, -11, -64), tw, th);        // Photo Alcove -> Guest Cave
            Tunnel(new Vector3(-38, -11, -74), new Vector3(-26, -14, -82), tw, th);       // Guest Cave -> Drain Tunnel
            Tunnel(new Vector3(-14, -14, -82), new Vector3(-4, -14, -66), tw, th);        // Drain Tunnel -> Pit Bottom
            Tunnel(new Vector3(10, -14, -64), new Vector3(24, -14, -80), tw, th);         // Pit Bottom -> Echo Room
            Tunnel(new Vector3(40, -4, -58), new Vector3(34, -14, -78), tw, th);          // Observation Deck -> Echo Room (ramp)
            Tunnel(new Vector3(37, -14, -84), new Vector3(46, -14, -84), 1.2f, 2.6f);     // Echo Room -> Staff Closet (hidden crawl)
        }


        // ---- Floor 3: Flooded Galleries (GDD 3.24). Plan schematic x*0.14, z*0.2. ----
        const float RiverSurface = -6.0f;

        static CaveLayout.WadeInfo Wade(float cx, float surface, float cz, float sx, float sz, Vector3? exit = null)
        {
            var w = new CaveLayout.WadeInfo { center = new Vector3(cx, surface, cz), size = new Vector2(sx, sz) };
            if (exit.HasValue) { w.exit = exit.Value; w.hasExit = true; }
            return w;
        }

        /// <summary>Bakes the visible water footprint: a cell shows water only where there is open air at the surface and at least a calf-deep column of it, so the surface never floats over rock or ledges.</summary>
        static CaveLayout.WadeInfo WithMask(CaveLayout.WadeInfo w)
        {
            const float cell = 0.5f;
            w.cell = cell;
            w.nx = Mathf.CeilToInt(w.size.x / cell); w.nz = Mathf.CeilToInt(w.size.y / cell);
            w.mask = new byte[w.nx * w.nz];
            float x0 = w.center.x - w.size.x * 0.5f, z0 = w.center.z - w.size.y * 0.5f;
            for (int iz = 0; iz < w.nz; iz++)
                for (int ix = 0; ix < w.nx; ix++)
                {
                    float x = x0 + (ix + 0.5f) * cell, z = z0 + (iz + 0.5f) * cell;
                    bool open = Field(new Vector3(x, w.center.y + 0.05f, z)) < 0f && Field(new Vector3(x, w.center.y - 0.18f, z)) < 0f;
                    w.mask[iz * w.nx + ix] = (byte)(open ? 1 : 0);
                }
            return w;
        }

        /// <summary>Lowers a point to the real floor below it (first solid under open air), so hand-placed spots never hover.</summary>
        static Vector3 SnapToFloor(Vector3 p, float range = 4f)
        {
            float prevY = p.y + range;
            float prev = Field(new Vector3(p.x, prevY, p.z));
            for (float y = p.y + range - 0.05f; y > p.y - range; y -= 0.05f)
            {
                float d = Field(new Vector3(p.x, y, p.z));
                if (prev < 0f && d >= 0f)
                {
                    float lo = y, hi = prevY; // lo solid, hi air
                    for (int i = 0; i < 12; i++) { float mid = (lo + hi) * 0.5f; if (Field(new Vector3(p.x, mid, p.z)) < 0f) hi = mid; else lo = mid; }
                    return new Vector3(p.x, hi, p.z);
                }
                prev = d; prevY = y;
            }
            return p;
        }

        /// <summary>Water bodies of floor 3 (also used to keep items out of deep water and to place crabs).</summary>
        static List<CaveLayout.WadeInfo> Floor3Water()
        {
            return new List<CaveLayout.WadeInfo>
            {
                Wade(0, RiverSurface, -31, 16, 16, new Vector3(0, -0.55f, -19)),                 // river, north reach (bridge crosses it)
                Wade(0, RiverSurface, -50, 26, 22, new Vector3(0, -4.6f, -45.5f)),                // river around the Pump Chamber island
                Wade(0, RiverSurface, -68, 16, 14, new Vector3(0, -4.6f, -54)),                   // river, south reach
                Wade(-13, RiverSurface, -63.5f, 7, 5, new Vector3(-5.5f, -4.6f, -52)),             // west ford shallows
                Wade(13, RiverSurface, -63.5f, 7, 5, new Vector3(5.5f, -4.6f, -52)),               // east ford shallows
                Wade(-21, -6.5f, -69, 16.5f, 13.5f, new Vector3(-27.5f, -7f, -69)),               // Lower Pool
                Wade(41, -4.0f, -14, 19.5f, 15, new Vector3(35.5f, -4.6f, -14)),                  // Crystal Lagoon
                Wade(3, -7.4f, -90, 22, 14),                                                      // Waterfall Hall pool (shallow only)
            };
        }

        static float Floor3DepthAt(Vector3 p)
        {
            float best = 0f;
            foreach (var w in Floor3Water())
            {
                if (Mathf.Abs(p.x - w.center.x) > w.size.x * 0.5f || Mathf.Abs(p.z - w.center.z) > w.size.y * 0.5f) continue;
                float d = w.center.y - p.y;
                if (d > best && d < 8f) best = d;
            }
            return best;
        }

        static void BuildFloor3Shapes()
        {
            const float tw = 2.2f, th = 3.5f;
            Room(new Vector3(0, 0, -2), new Vector3(11, 9, 12), 0f);                       // A  Lobby Cavern
            // elevator niche in the north wall of the lobby cavern (cabin centre (0,0,11.5), door plane z = 9): cavity for the 4 x 5 m cabin
            Tunnel(new Vector3(0, 0, 9.0f), new Vector3(0, 0, 14.4f), 2.9f, 3.4f);
            // --- the river: three trench reaches along x=0, the Pump Chamber island in the middle ---
            Room(new Vector3(0, -9.5f, -31), new Vector3(9, 9, 8.5f), -9.5f);              // north reach
            Room(new Vector3(0, -9.5f, -50), new Vector3(14, 9, 12), -9.5f);               // middle reach
            Room(new Vector3(0, -9.5f, -68), new Vector3(9, 9, 7f), -9.5f);                // south reach
            Room(new Vector3(0, -4.6f, -50), new Vector3(9.8f, 7, 8.8f), -4.6f);           // E  Pump Chamber (air above the island)
            Plateau(new Vector3(0, -8f, -50), new Vector3(8.5f, 3.4f, 6.5f));              //    island body (top y=-4.6)
            // bridge A -> E over the north and middle reach (fast, creaks)
            Tunnel(new Vector3(0, 0, -10), new Vector3(0, -0.5f, -22), tw, th);
            Wedge(new Vector3(0, -0.6f, -21), new Vector3(0, -5.0f, -47), 1.8f, 5f);
            // --- west bank ---
            Room(new Vector3(-35, -2, -16), new Vector3(9.8f, 6.5f, 7.6f), -2f);           // B  Boat Dock
            Room(new Vector3(-24, -1.5f, -33), new Vector3(6.2f, 4.5f, 4.8f), -1.5f);      // P  High Ledge Path
            Room(new Vector3(-42, -4, -48), new Vector3(9.2f, 6, 6.8f), -4f);              // C  West Gallery
            Room(new Vector3(-21, -7, -69), new Vector3(8.4f, 6, 6.8f), -7f);              // M  Lower Pool
            Pit(new Vector3(-21, -7.3f, -69), new Vector3(4.0f, 2.8f, 3.2f));              //    deep bowl
            Wedge(new Vector3(-19, -9.9f, -69), new Vector3(-26, -7f, -69), 3.2f, 5f);     //    shore ramp out of the bowl
            Room(new Vector3(-45, -7, -84), new Vector3(8.7f, 5.5f, 6.4f), -7f);           // H  Drained Wing
            Room(new Vector3(-25, -9, -101), new Vector3(10.4f, 4.5f, 4.4f), -9f);         // J  Overflow Tunnel
            // --- east bank ---
            Room(new Vector3(27, -3, -28), new Vector3(7.8f, 5.6f, 5.6f), -3f);            // N  Maintenance Alcove
            Room(new Vector3(41, -4.6f, -14), new Vector3(9.8f, 6.5f, 7.6f), -4.6f);       // F  Crystal Lagoon
            Pit(new Vector3(43, -4.9f, -14), new Vector3(5f, 2.7f, 3.8f));                 //    deep bowl
            Wedge(new Vector3(46, -7.3f, -14), new Vector3(38.5f, -4.6f, -14), 3.8f, 5f);  //    shore ramp out of the bowl
            Room(new Vector3(43, -4, -48), new Vector3(9, 6, 6.8f), -4f);                  // D  East Gallery
            Room(new Vector3(22, -7, -70), new Vector3(9.8f, 6, 6.8f), -7f);               // L  Stalactite Gallery
            Room(new Vector3(48, -5, -86), new Vector3(6.4f, 4.5f, 5.6f), -5f);            // K  Cistern (secret)
            // --- the hall at the end of the river ---
            Room(new Vector3(0, -8, -90), new Vector3(15.7f, 9, 10.4f), -8f);              // G  Waterfall Hall
            Wedge(new Vector3(-9.5f, -8, -92), new Vector3(-14, -5.8f, -92), 3f, 5f);      //    cable-drum shelf (rolls back down)
            Pillar(-4, -93, 1.8f);
            Pillar(8, -86, 1.6f);
            // --- links ---
            Tunnel(new Vector3(-8, 0, -8), new Vector3(-27, -2, -14), tw, th);             // A -> B
            Tunnel(new Vector3(8, 0, -8), new Vector3(21, -3, -25), tw, th);               // A -> N
            Tunnel(new Vector3(-33, -2, -22), new Vector3(-27, -1.5f, -30), tw, th);       // B -> P
            Tunnel(new Vector3(-19, -1.5f, -35), new Vector3(-10, -2.2f, -41), 1.6f, 3.2f);// P -> E  narrow ledge path
            Wedge(new Vector3(-10, -2.2f, -41), new Vector3(-6.5f, -4.6f, -45), 1.6f, 5f); //          plank over the trench corner
            Tunnel(new Vector3(-38, -2, -23), new Vector3(-41, -4, -42), tw, th);          // B -> C
            Tunnel(new Vector3(-38, -4, -54), new Vector3(-27, -7, -65), tw, th);          // C -> M
            Tunnel(new Vector3(-27, -7, -73), new Vector3(-39, -7, -80), tw, th);          // M -> H
            Tunnel(new Vector3(-17, -7, -74), new Vector3(-11, -8, -83), tw, th);          // M -> G
            Tunnel(new Vector3(-15, -6.5f, -67), new Vector3(-11, -6.45f, -61.5f), tw, th);   // M -> E west ford: flat stretch under knee-deep water
            Tunnel(new Vector3(-11, -6.45f, -61.5f), new Vector3(-7.5f, -4.7f, -56), tw, th); //   then up onto the island
            Wedge(new Vector3(-11, -6.45f, -61.5f), new Vector3(-7.5f, -4.7f, -56), 2.2f, 5f); //   (solid underneath, the trench is deep here)
            Tunnel(new Vector3(31, -3, -24), new Vector3(36, -4.6f, -18), tw, th);         // N -> F
            Tunnel(new Vector3(30, -3, -33), new Vector3(39, -4, -44), tw, th);            // N -> D
            Tunnel(new Vector3(41, -4, -54), new Vector3(29, -7, -66), tw, th);            // D -> L
            Tunnel(new Vector3(15, -6.5f, -67), new Vector3(11, -6.45f, -61.5f), tw, th);     // L -> E east ford: flat stretch under knee-deep water
            Tunnel(new Vector3(11, -6.45f, -61.5f), new Vector3(7.5f, -4.7f, -56), tw, th);   //   then up onto the island
            Wedge(new Vector3(11, -6.45f, -61.5f), new Vector3(7.5f, -4.7f, -56), 2.2f, 5f);   //   (solid underneath, the trench is deep here)
            Tunnel(new Vector3(16, -7, -72), new Vector3(11, -8, -83), tw, th);            // L -> G
            Tunnel(new Vector3(-43, -7, -90), new Vector3(-33, -9, -99.5f), tw, th);       // H -> J
            Tunnel(new Vector3(-17, -9, -100), new Vector3(-12, -8, -96), tw, th);         // J -> G
            // F -> K: the hidden crawl along the east edge
            Vector3[] sec =
            {
                new Vector3(47, -4.6f, -19), new Vector3(54, -4.8f, -30), new Vector3(57, -5, -44),
                new Vector3(57, -5, -60), new Vector3(54, -5, -76), new Vector3(50, -5, -83)
            };
            for (int i = 0; i < sec.Length - 1; i++) Tunnel(sec[i], sec[i + 1], 1.3f, 2.7f);
        }

        // ---- Floor 4: Abandoned Staff Camp (GDD 3.24). Plan schematic x*0.14, z*0.2. ----
        static void BuildFloor4Shapes()
        {
            const float tw = 2.2f, th = 3.5f;
            Room(new Vector3(0, 0, -2), new Vector3(11, 9, 12), 0f);                        // A  Lobby Cavern
            // elevator niche in the north wall of the lobby cavern (cabin centre (0,0,11.5), door plane z = 9): cavity for the 4 x 5 m cabin
            Tunnel(new Vector3(0, 0, 9.0f), new Vector3(0, 0, 14.4f), 2.9f, 3.4f);
            Room(new Vector3(0, -0.5f, -18), new Vector3(5.5f, 5f, 5f), -0.5f);             // B  Cold Corridor
            Room(new Vector3(0, -3f, -42), new Vector3(14.6f, 8f, 11.2f), -3f);             // C  Old Camp (hub)
            Pillar(-8, -35, 1.5f);
            Pillar(9, -47, 1.6f);
            Room(new Vector3(-27, -3.5f, -36), new Vector3(8.7f, 6f, 6.4f), -3.5f);         // D  Mess Tent
            Room(new Vector3(29, -3.5f, -36), new Vector3(8.7f, 6f, 6.4f), -3.5f);          // E  Storage
            Room(new Vector3(50.5f, -4f, -32), new Vector3(7.3f, 4.5f, 5.6f), -4f);         // M  Foreman's Office (secret)
            Room(new Vector3(-21, -5f, -62), new Vector3(8.4f, 6f, 6.4f), -5f);             // L  Bunk Room
            Room(new Vector3(17, -5f, -62), new Vector3(8.4f, 6f, 6f), -5f);                // N  Tool Cave
            Room(new Vector3(39, -6f, -64), new Vector3(9.2f, 7f, 7.6f), -6f);              // J  Workshop
            Room(new Vector3(-33, -6f, -78), new Vector3(11.8f, 8f, 10f), -6f);             // F  Collapse Hall
            Room(new Vector3(-36, -11f, -93), new Vector3(12f, 9f, 6f), -11f);              // P  Mine Cart Track (the chasm under the weak bridge)
            Room(new Vector3(-36, -6f, -104), new Vector3(7.3f, 6f, 5.6f), -6f);            // G  Far Ledge
            Room(new Vector3(0, -10f, -86), new Vector3(12.6f, 9f, 10.8f), -10f);           // H  Spider Nest
            Pillar(-5, -82, 1.7f);
            Pillar(5, -91, 1.6f);
            Room(new Vector3(49, -8f, -90), new Vector3(7.8f, 6f, 6f), -8f);                // Q  Shaft Overlook
            Room(new Vector3(27, -11f, -100), new Vector3(8.7f, 6f, 5.6f), -11f);           // K  Dark Drift
            // --- links ---
            Tunnel(new Vector3(0, 0, -11), new Vector3(0, -0.5f, -21), tw, th);             // A -> B
            Tunnel(new Vector3(0, -0.5f, -21), new Vector3(0, -3f, -33), tw, th);           // B -> C
            Tunnel(new Vector3(-13, -3f, -39), new Vector3(-22, -3.5f, -37), tw, th);       // C -> D
            Tunnel(new Vector3(13, -3f, -39), new Vector3(24, -3.5f, -37), tw, th);         // C -> E
            Tunnel(new Vector3(-27, -3.5f, -41), new Vector3(-23, -5f, -57), tw, th);       // D -> L
            Tunnel(new Vector3(-26, -5f, -65), new Vector3(-30, -6f, -72), tw, th);         // L -> F
            Tunnel(new Vector3(7, -3f, -49), new Vector3(12, -5f, -58), tw, th);            // C -> N
            Tunnel(new Vector3(33, -3.5f, -41), new Vector3(37, -6f, -58), tw, th);         // E -> J
            Tunnel(new Vector3(15, -5f, -67), new Vector3(6, -10f, -80), tw, th);           // N -> H
            Tunnel(new Vector3(43, -6f, -70), new Vector3(48, -8f, -86), tw, th);           // J -> Q
            Tunnel(new Vector3(43, -8f, -92), new Vector3(33, -11f, -98), tw, th);          // Q -> K
            Tunnel(new Vector3(20, -11f, -98), new Vector3(8, -10f, -92), tw, th);          // K -> H
            Tunnel(new Vector3(-27, -11f, -93), new Vector3(-8, -10f, -90), tw, th);        // P -> H
            Tunnel(new Vector3(-41, -6f, -103.5f), new Vector3(-48, -8.3f, -101f), tw, th); // G -> P (down the west side)
            Room(new Vector3(-50f, -8.3f, -100.5f), new Vector3(3f, 2.8f, 3f), -8.3f);   // landing at the switchback
            Tunnel(new Vector3(-50, -8.3f, -99.5f), new Vector3(-45, -11f, -95), tw, th);
            Wedge(new Vector3(-31, -11f, -92), new Vector3(-25, -6f, -82), 3f, 5f);          // P -> F: the way out of the chasm
            // E -> M: the hidden crawl to the Foreman's Office
            Tunnel(new Vector3(36, -3.5f, -36), new Vector3(44, -4f, -33), 1.3f, 2.7f);
            Tunnel(new Vector3(44, -4f, -33), new Vector3(48, -4f, -32), 1.3f, 2.7f);
        }

        // ---- Floor 5: Machine Room (GDD 3.24). Great Shaft around (0,-56); ring ramp spirals down its wall. ----
        static void BuildFloor5Shapes()
        {
            const float tw = 2.2f, th = 3.5f;
            Room(new Vector3(0, 0, -2), new Vector3(11, 9, 12), 0f);                        // Lobby Cavern
            // elevator niche in the north wall of the lobby cavern (cabin centre (0,0,11.5), door plane z = 9): cavity for the 4 x 5 m cabin
            Tunnel(new Vector3(0, 0, 9.0f), new Vector3(0, 0, 14.4f), 2.9f, 3.4f);
            Room(new Vector3(0, -1f, -20), new Vector3(5f, 5f, 5f), -1f);                   // Service Corridor
            Room(new Vector3(-28, -3f, -34), new Vector3(9f, 6f, 7f), -3f);                 // Boiler Room
            Room(new Vector3(28, -3f, -34), new Vector3(9f, 6f, 7f), -3f);                  // Generator Room
            Room(new Vector3(50, -4f, -30), new Vector3(5f, 4f, 4.5f), -4f);                // Cable Vault (secret)
            Room(new Vector3(-30, -6f, -52), new Vector3(9f, 6f, 7f), -6f);                 // Control Gallery
            Room(new Vector3(30, -6f, -52), new Vector3(9f, 6f, 7f), -6f);                  // Pipe Gallery
            Room(new Vector3(0, -6f, -56), new Vector3(16f, 8f, 11f), -6f);                 // Engine Hall
            Pit(new Vector3(0, -9f, -56), new Vector3(6.5f, 11.5f, 6.5f));                  // the Great Shaft
            Room(new Vector3(0, -20f, -58), new Vector3(11f, 5f, 9f), -20f);                // Shaft Bottom
            Room(new Vector3(-30, -11f, -80), new Vector3(8f, 6f, 6f), -11f);               // Gear Gallery
            Room(new Vector3(30, -11f, -80), new Vector3(8f, 6f, 6f), -11f);                // Piston Hall
            Room(new Vector3(-34, -17f, -96), new Vector3(9f, 6f, 7f), -17f);               // Flywheel Cave (nest, dark)
            Room(new Vector3(34, -17f, -96), new Vector3(9f, 6f, 7f), -17f);                // Coolant Sump (dark)
            Room(new Vector3(0, -6f, -78), new Vector3(9f, 6f, 8f), -6f);                   // Catwalk Landing
            Room(new Vector3(0, -9.5f, -92), new Vector3(10f, 8f, 5.5f), -9.5f);              // Upper Catwalk (the chasm under the weak plank walk)
            Room(new Vector3(0, -6f, -104), new Vector3(10f, 6.5f, 7f), -6f);               // Drive Room
            // --- ring ramp down the shaft wall: 8 segments of 45 deg, 1.75 m each ---
            for (int k = 0; k < 8; k++)
            {
                float a0 = (90f + 45f * k) * Mathf.Deg2Rad, a1 = (90f + 45f * (k + 1)) * Mathf.Deg2Rad;
                Tunnel(new Vector3(9f * Mathf.Cos(a0), -6f - 1.75f * k, -56f + 9f * Mathf.Sin(a0)),
                       new Vector3(9f * Mathf.Cos(a1), -6f - 1.75f * (k + 1), -56f + 9f * Mathf.Sin(a1)), tw, th);
            }
            Tunnel(new Vector3(0, -20f, -47f), new Vector3(0, -20f, -54f), tw, th);           // ring end -> Shaft Bottom
            // --- upper level ---
            Tunnel(new Vector3(0, 0, -11), new Vector3(0, -1f, -17), tw, th);                // Lobby -> Service
            Tunnel(new Vector3(-4, -1f, -23), new Vector3(-22, -3f, -31), tw, th);           // Service -> Boiler
            Tunnel(new Vector3(4, -1f, -23), new Vector3(22, -3f, -31), tw, th);             // Service -> Generator
            Tunnel(new Vector3(-28, -3f, -36), new Vector3(-30, -6f, -47), tw, th);          // Boiler -> Control Gallery
            Tunnel(new Vector3(28, -3f, -36), new Vector3(30, -6f, -47), tw, th);            // Generator -> Pipe Gallery
            Tunnel(new Vector3(-24, -6f, -54), new Vector3(-17, -6f, -55), tw, th);          // Control Gallery -> Engine Hall
            Tunnel(new Vector3(24, -6f, -54), new Vector3(17, -6f, -55), tw, th);            // Pipe Gallery -> Engine Hall
            Tunnel(new Vector3(36, -3f, -32), new Vector3(46, -4f, -30), 1.3f, 2.7f);        // Generator -> Cable Vault (hidden crawl)
            // --- down to the mid galleries and the bottom ---
            Tunnel(new Vector3(-30, -6f, -57), new Vector3(-30, -11f, -77), tw, th);         // Control Gallery -> Gear Gallery
            Tunnel(new Vector3(30, -6f, -57), new Vector3(30, -11f, -77), tw, th);           // Pipe Gallery -> Piston Hall
            Tunnel(new Vector3(-26, -11f, -79), new Vector3(-10, -20f, -60), tw, th);        // Gear Gallery -> Shaft Bottom
            Tunnel(new Vector3(26, -11f, -79), new Vector3(10, -20f, -60), tw, th);          // Piston Hall -> Shaft Bottom
            Tunnel(new Vector3(-8, -20f, -62), new Vector3(-28.5f, -17f, -92), tw, th);        // Shaft Bottom -> Flywheel Cave
            Tunnel(new Vector3(8, -20f, -62), new Vector3(28.5f, -17f, -92), tw, th);          // Shaft Bottom -> Coolant Sump
            Tunnel(new Vector3(-26, -17f, -95), new Vector3(-8, -9.5f, -92), tw, th);         // Flywheel Cave -> Upper Catwalk floor
            Tunnel(new Vector3(26, -17f, -95), new Vector3(8, -9.5f, -92), tw, th);           // Coolant Sump -> Upper Catwalk floor
            // --- the catwalk shortcut ---
            Tunnel(new Vector3(0, -6f, -66), new Vector3(0, -6f, -73), tw, th);              // Engine Hall -> Catwalk Landing
            Tunnel(new Vector3(4, -9.5f, -87.2f), new Vector3(6, -6f, -79), tw, th);               // chasm floor -> Landing (the way out)
            Tunnel(new Vector3(-26, -17f, -100f), new Vector3(-9, -6f, -104f), tw, th);        // Flywheel Cave -> Drive Room (the long way round)
        }

        static void FinishShapes()
        {
            for (int i = 0; i < shapes.Count; i++)
            {
                var s = shapes[i];
                Vector3 lo, hi; const float m = 8f;
                switch (s.kind)
                {
                    case 0: lo = s.a - s.r; hi = s.a + s.r; break;
                    case 3: lo = s.a - s.r; hi = s.a + s.r; break;
                    case 2: lo = new Vector3(s.a.x - s.r.x, -1000, s.a.z - s.r.x); hi = new Vector3(s.a.x + s.r.x, 1000, s.a.z + s.r.x); break;
                    default:
                        float ext = Mathf.Max(s.r.x, s.r.y) + s.lift + 2f;
                        lo = Vector3.Min(s.a, s.b) - Vector3.one * ext; hi = Vector3.Max(s.a, s.b) + Vector3.one * ext; break;
                }
                s.bmin = lo - Vector3.one * m; s.bmax = hi + Vector3.one * m;
                shapes[i] = s;
            }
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
            if (s.kind == 0)
            {
                float d = Ellipsoid(p, s.a, s.r);
                return Mathf.Max(d, s.floorY - p.y);
            }
            if (s.kind == 1)
            {
                Vector3 a = s.a + Vector3.up * s.lift, b = s.b + Vector3.up * s.lift;
                Vector3 pa = p - a, ba = b - a;
                float h = Mathf.Clamp01(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba));
                Vector3 dv = pa - ba * h;
                dv.y *= s.r.x / s.r.y;
                float cap = dv.magnitude - s.r.x;
                float fl = -Vector3.Dot(p - s.a, s.n);
                return Mathf.Max(cap, fl);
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
            else
            {
                Vector3 pa = p - s.a, ba = s.b - s.a;
                float h = Mathf.Clamp01(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba));
                return (pa - ba * h).magnitude - s.r.x; // negative inside pillar
            }
        }

        // ---- noise ----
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
        static float Field(Vector3 p)
        {
            float d = 1000f, pillar = 1000f, plateau = 1000f, post = 1000f;
            for (int i = 0; i < shapes.Count; i++)
            {
                var s = shapes[i];
                float sd = ShapeD(s, p);
                if (s.kind == 2) { pillar = Mathf.Min(pillar, sd); continue; }
                if (s.kind == 3 || s.kind == 4) { plateau = Mathf.Min(plateau, sd); continue; }
                if (s.post) { post = post > 999f ? sd : SMin(post, sd, 1.0f); continue; }
                d = SMin(d, sd, 1.5f);
            }
            d = Mathf.Max(d, -plateau);
            if (post < 999f) d = SMin(d, post, 1.0f);
            d = Mathf.Max(d, -pillar);
            float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 7f) / 5f));
            // elevator pad: no surface noise in the niche and the landing in front of it (cabin floor is a flat plane at y=0; noise made a 0.5 m trough at the door)
            float padDz = Mathf.Max(0f, Mathf.Max(5.5f - p.z, p.z - 14.5f));
            w *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sqrt(p.x * p.x + padDz * padDz) - 3.0f) / 3.0f));
            if (w > 0f)
                d += (Noise(p, 0.11f) * 0.45f + Noise(p + new Vector3(31, 7, 12), 0.45f) * 0.07f) * w;
            // elevator pad: the smooth union of the cavern and the niche carves a ~0.4 m trough at the door; keep the floor flat at y=0 under the cabin and its landing (cut plane eases down to -1.5 away from the pad)
            float padD = Mathf.Sqrt(p.x * p.x + padDz * padDz);
            float pm = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((padD - 3.2f) / 2.5f));
            d = Mathf.Max(d, Mathf.Lerp(-1.5f, 0f, pm) - p.y);
            return d;
        }

        static Vector3 Normal(Vector3 p)
        {
            const float e = 0.25f;
            Vector3 g = new Vector3(
                Field(p + new Vector3(e, 0, 0)) - Field(p - new Vector3(e, 0, 0)),
                Field(p + new Vector3(0, e, 0)) - Field(p - new Vector3(0, e, 0)),
                Field(p + new Vector3(0, 0, e)) - Field(p - new Vector3(0, 0, e)));
            if (g.sqrMagnitude < 1e-12f) return Vector3.up;
            return -g.normalized; // toward air
        }

        static bool IsSecretRoom(string name) { return name.StartsWith("Staff") || name == "Cistern" || name.StartsWith("Foreman") || name.StartsWith("Cable Vault"); }

        [MenuItem("Rock Bottom/Bake Cave 1 Floor 1")]
        public static void Bake() { BakeFloor(1); }

        [MenuItem("Rock Bottom/Bake Cave 1 Floor 2")]
        public static void BakeFloor2() { BakeFloor(2); }

        [MenuItem("Rock Bottom/Bake Cave 1 Floor 3")]
        public static void BakeFloor3() { BakeFloor(3); }

        [MenuItem("Rock Bottom/Bake Cave 1 Floor 5")]
        public static void BakeFloor5() { BakeFloor(5); }

        [MenuItem("Rock Bottom/Bake Cave 1 Floor 4")]
        public static void BakeFloor4() { BakeFloor(4); }

        public static void BakeFloor(int floor)
        {
            curFloor = floor;
            sampleMinY = floor >= 2 ? -20f : -7f;
            decorMinY = floor >= 2 ? -20f : -7.2f;
            BuildShapes();
            Vector3 min = floor == 5 ? new Vector3(-72, -30, -124) : floor == 4 ? new Vector3(-68, -22, -114) : floor == 3 ? new Vector3(-62, -16, -112) : floor == 2 ? new Vector3(-62, -24, -100) : new Vector3(-50, -18, -136);
            Vector3 max = floor == 5 ? new Vector3(72, 14, 18) : floor == 4 ? new Vector3(68, 14, 18) : floor == 3 ? new Vector3(66, 14, 18) : floor == 2 ? new Vector3(70, 16, 18) : new Vector3(68, 22, 18);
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
            var verts = new List<Vector3>();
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
                        vmap[(k * ny + j) * nx + i] = verts.Count;
                        verts.Add(min + (new Vector3(i, j, k) + acc) * Cell);
                    }

            var normals = new Vector3[verts.Count];
            Parallel.For(0, verts.Count, v => { normals[v] = Normal(verts[v]); });

            var tris = new List<int>[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            Func<int, int, int, int> V = (i, j, k) => vmap[(k * ny + j) * nx + i];
            Action<int, int, int, int> Quad = (a, b, c, d) =>
            {
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                Vector3 desired = normals[a] + normals[b] + normals[c] + normals[d];
                Vector3 gn = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                bool flip = Vector3.Dot(gn, desired) < 0;
                int[,] t = flip ? new int[,] { { a, c, b }, { a, d, c } } : new int[,] { { a, b, c }, { a, c, d } };
                for (int q = 0; q < 2; q++)
                {
                    Vector3 n = (normals[t[q, 0]] + normals[t[q, 1]] + normals[t[q, 2]]).normalized;
                    int sm = n.y > 0.6f ? 0 : (n.y < -0.5f ? 2 : 1);
                    if (sm == 1)
                    {
                        Vector3 cen = (verts[t[q, 0]] + verts[t[q, 1]] + verts[t[q, 2]]) / 3f;
                        foreach (var pl in pillars)
                            if (new Vector2(cen.x - pl.x, cen.z - pl.y).magnitude < pl.z + 0.9f) { sm = 3; break; }
                    }
                    tris[sm].Add(t[q, 0]); tris[sm].Add(t[q, 1]); tris[sm].Add(t[q, 2]);
                }
            };
            for (int k = 1; k < nz; k++)
                for (int j = 1; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                        if ((f[(k * gy + j) * gx + i] < 0) != (f[(k * gy + j) * gx + i + 1] < 0))
                            Quad(V(i, j - 1, k - 1), V(i, j, k - 1), V(i, j, k), V(i, j - 1, k));
            for (int k = 1; k < nz; k++)
                for (int j = 0; j < ny; j++)
                    for (int i = 1; i < nx; i++)
                        if ((f[(k * gy + j) * gx + i] < 0) != (f[(k * gy + j + 1) * gx + i] < 0))
                            Quad(V(i - 1, j, k - 1), V(i, j, k - 1), V(i, j, k), V(i - 1, j, k));
            for (int k = 0; k < nz; k++)
                for (int j = 1; j < ny; j++)
                    for (int i = 1; i < nx; i++)
                        if ((f[(k * gy + j) * gx + i] < 0) != (f[((k + 1) * gy + j) * gx + i] < 0))
                            Quad(V(i - 1, j - 1, k), V(i, j - 1, k), V(i, j, k), V(i - 1, j, k));

            var uvs = new Vector2[verts.Count];
            for (int v = 0; v < verts.Count; v++)
            {
                Vector3 p = verts[v], n = normals[v];
                if (Mathf.Abs(n.y) > 0.6f) uvs[v] = new Vector2(p.x, p.z) * 0.25f;
                else if (Mathf.Abs(n.x) > Mathf.Abs(n.z)) uvs[v] = new Vector2(p.z, p.y) * 0.25f;
                else uvs[v] = new Vector2(p.x, p.y) * 0.25f;
            }

            var mesh = new Mesh { name = $"Cave_1_{floor}_Shell", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 4;
            for (int s = 0; s < 4; s++) mesh.SetTriangles(tris[s], s);
            mesh.RecalculateBounds();

            // sample points
            var rng = new System.Random(7);
            var cand = new List<Vector3>();
            for (float x = min.x + 2; x < max.x - 2; x += 1.5f)
                for (float z = min.z + 2; z < max.z - 2; z += 1.5f)
                {
                    float px = x + (float)rng.NextDouble() * 1.2f, pz = z + (float)rng.NextDouble() * 1.2f;
                    float prev = Field(new Vector3(px, max.y, pz));
                    for (float y = max.y - 0.25f; y > min.y; y -= 0.25f)
                    {
                        float d = Field(new Vector3(px, y, pz));
                        if (prev < 0 && d >= 0)
                        {
                            float lo = y, hi = y + 0.25f;
                            for (int it = 0; it < 6; it++)
                            {
                                float mid = (lo + hi) * 0.5f;
                                if (Field(new Vector3(px, mid, pz)) >= 0) lo = mid; else hi = mid;
                            }
                            Vector3 fp = new Vector3(px, hi, pz);
                            if (fp.y < sampleMinY) { prev = d; continue; }
                            if (floor == 3 && Floor3DepthAt(fp) > 1.1f) { prev = d; continue; } // never place items in deep water
                            if (Normal(fp).y < 0.93f) { prev = d; continue; }
                            bool ok = true;
                            for (float h = 0.6f; h <= 3.6f; h += 0.6f)
                                if (Field(fp + Vector3.up * h) >= 0) { ok = false; break; }
                            for (int a = 0; ok && a < 8; a++)
                            {
                                float ang = a * Mathf.PI / 4f;
                                if (Field(fp + new Vector3(Mathf.Cos(ang), 1f, Mathf.Sin(ang)) * 1.2f) >= 0) ok = false;
                            }
                            if (ok) cand.Add(fp);
                        }
                        prev = d;
                    }
                }
            for (int i = cand.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = cand[i]; cand[i] = cand[j]; cand[j] = t; }
            var samples = new List<Vector3>();
            foreach (var c in cand)
            {
                bool far = true;
                foreach (var s in samples) if ((s - c).sqrMagnitude < 16f) { far = false; break; }
                if (far) samples.Add(c);
                if (samples.Count >= 260) break;
            }

            // decor points (visual-only rocks / stalagmites / plants), spread by minimum spacing per kind
            var decor = new List<CaveLayout.DecorPoint>();
            float[] spacing = { 1.7f, 2.3f, 2.8f };
            int[] cap = { 900, 600, 350 };
            var order = new List<int>();
            for (int v = 0; v < verts.Count; v++) order.Add(v);
            for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
            var placed = new List<Vector3>[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            foreach (int v in order)
            {
                Vector3 p = verts[v], n = normals[v];
                int kind = n.y > 0.85f ? 0 : (n.y < -0.7f ? 2 : (Mathf.Abs(n.y) < 0.5f ? 1 : -1));
                if (kind < 0 || placed[kind].Count >= cap[kind]) continue;
                if (new Vector2(p.x, p.z).magnitude < 5f || new Vector2(p.x, p.z - 7f).magnitude < 5f) continue; // keep the elevator pad and the cabin door area clear
                if (kind == 0 && p.y < decorMinY) continue;           // lake bed
                if (kind == 1 && (p.y < decorMinY)) continue;
                bool far = true;
                float sp2 = spacing[kind] * spacing[kind];
                foreach (var q in placed[kind]) if ((q - p).sqrMagnitude < sp2) { far = false; break; }
                if (!far) continue;
                placed[kind].Add(p);
                decor.Add(new CaveLayout.DecorPoint { pos = p, normal = n, kind = (byte)kind });
            }

            var layout = ScriptableObject.CreateInstance<CaveLayout>();
            layout.shell = mesh;
            if (floor == 5)
            {
                layout.rooms = new List<CaveLayout.RoomInfo>
                {
                    new CaveLayout.RoomInfo { name = "Lobby Cavern", center = new Vector3(0, 0, -2) },
                    new CaveLayout.RoomInfo { name = "Service Corridor", center = new Vector3(0, -1, -20) },
                    new CaveLayout.RoomInfo { name = "Boiler Room", center = new Vector3(-28, -3, -34) },
                    new CaveLayout.RoomInfo { name = "Generator Room", center = new Vector3(28, -3, -34) },
                    new CaveLayout.RoomInfo { name = "Cable Vault", center = new Vector3(50, -4, -30) },
                    new CaveLayout.RoomInfo { name = "Control Gallery", center = new Vector3(-30, -6, -52) },
                    new CaveLayout.RoomInfo { name = "Pipe Gallery", center = new Vector3(30, -6, -52) },
                    new CaveLayout.RoomInfo { name = "Engine Hall", center = new Vector3(0, -6, -56) },
                    new CaveLayout.RoomInfo { name = "Shaft Bottom", center = new Vector3(0, -20, -58) },
                    new CaveLayout.RoomInfo { name = "Gear Gallery", center = new Vector3(-30, -11, -80) },
                    new CaveLayout.RoomInfo { name = "Piston Hall", center = new Vector3(30, -11, -80) },
                    new CaveLayout.RoomInfo { name = "Flywheel Cave", center = new Vector3(-34, -17, -96) },
                    new CaveLayout.RoomInfo { name = "Coolant Sump", center = new Vector3(34, -17, -96) },
                    new CaveLayout.RoomInfo { name = "Catwalk Landing", center = new Vector3(0, -6, -78) },
                    new CaveLayout.RoomInfo { name = "Upper Catwalk", center = new Vector3(0, -9.5f, -92) },
                    new CaveLayout.RoomInfo { name = "Drive Room", center = new Vector3(0, -6, -104) },
                };
                layout.water = new List<CaveLayout.WaterInfo>();
                // rope from Shaft Bottom up to the rim of Engine Hall (small parts only)
                layout.ropes = new List<CaveLayout.RopeInfo> { new CaveLayout.RopeInfo { bottom = new Vector3(0, -20, -50.6f), top = new Vector3(0, -5.4f, -50.6f) } };
                var deckA = SnapToFloor(new Vector3(0, -6f, -84.6f));
                var deckB = SnapToFloor(new Vector3(0, -6f, -98.9f));
                Debug.Log($"[CaveBaker] catwalk deck {deckA} -> {deckB}");
                layout.collapses = new List<CaveLayout.CollapseInfo> { new CaveLayout.CollapseInfo { a = deckA, b = deckB, halfWidth = 1.2f } };
                layout.bridges = new List<CaveLayout.BridgeInfo> { new CaveLayout.BridgeInfo { center = (deckA + deckB) * 0.5f, half = new Vector3(1.4f, 1.5f, 7.2f) } };
                layout.darkZones = new List<CaveLayout.DarkInfo>
                {
                    new CaveLayout.DarkInfo { center = new Vector3(-34, -14, -96), size = new Vector3(22, 12, 18) },   // Flywheel Cave
                    new CaveLayout.DarkInfo { center = new Vector3(34, -14, -96), size = new Vector3(22, 12, 18) },    // Coolant Sump
                    new CaveLayout.DarkInfo { center = new Vector3(0, -8, -93), size = new Vector3(24, 14, 30) },      // Upper Catwalk + Drive Room
                };
                layout.nestPoints = new List<Vector3>
                {
                    SnapToFloor(new Vector3(-37, -17, -93)), SnapToFloor(new Vector3(-30, -17, -100))
                };
                layout.suitcasePoints = new List<Vector3>();
            }
            else if (floor == 4)
            {
                layout.rooms = new List<CaveLayout.RoomInfo>
                {
                    new CaveLayout.RoomInfo { name = "Lobby Cavern", center = new Vector3(0, 0, -2) },
                    new CaveLayout.RoomInfo { name = "Cold Corridor", center = new Vector3(0, -0.5f, -18) },
                    new CaveLayout.RoomInfo { name = "Old Camp", center = new Vector3(0, -3, -42) },
                    new CaveLayout.RoomInfo { name = "Mess Tent", center = new Vector3(-27, -3.5f, -36) },
                    new CaveLayout.RoomInfo { name = "Storage", center = new Vector3(29, -3.5f, -36) },
                    new CaveLayout.RoomInfo { name = "Foreman's Office", center = new Vector3(50.5f, -4, -32) },
                    new CaveLayout.RoomInfo { name = "Bunk Room", center = new Vector3(-21, -5, -62) },
                    new CaveLayout.RoomInfo { name = "Tool Cave", center = new Vector3(17, -5, -62) },
                    new CaveLayout.RoomInfo { name = "Workshop", center = new Vector3(39, -6, -64) },
                    new CaveLayout.RoomInfo { name = "Collapse Hall", center = new Vector3(-33, -6, -78) },
                    new CaveLayout.RoomInfo { name = "Mine Cart Track", center = new Vector3(-36, -11, -93) },
                    new CaveLayout.RoomInfo { name = "Far Ledge", center = new Vector3(-36, -6, -104) },
                    new CaveLayout.RoomInfo { name = "Spider Nest", center = new Vector3(0, -10, -86) },
                    new CaveLayout.RoomInfo { name = "Shaft Overlook", center = new Vector3(49, -8, -90) },
                    new CaveLayout.RoomInfo { name = "Dark Drift", center = new Vector3(27, -11, -100) },
                };
                layout.water = new List<CaveLayout.WaterInfo>();
                layout.ropes = new List<CaveLayout.RopeInfo>();
                // The weak plank bridge over the chasm: deck end points on the real rims (snapped), a creak area for slow walkers.
                var deckA = SnapToFloor(new Vector3(-36, -6f, -86.4f));
                var deckB = SnapToFloor(new Vector3(-36, -6f, -99.6f));
                Debug.Log($"[CaveBaker] weak bridge deck {deckA} -> {deckB}");
                layout.collapses = new List<CaveLayout.CollapseInfo> { new CaveLayout.CollapseInfo { a = deckA, b = deckB, halfWidth = 1.2f } };
                layout.bridges = new List<CaveLayout.BridgeInfo> { new CaveLayout.BridgeInfo { center = (deckA + deckB) * 0.5f, half = new Vector3(1.4f, 1.5f, 7f) } };
                layout.darkZones = new List<CaveLayout.DarkInfo>
                {
                    new CaveLayout.DarkInfo { center = new Vector3(0, -6, -86), size = new Vector3(26, 14, 23) },    // Spider Nest
                    new CaveLayout.DarkInfo { center = new Vector3(27, -8, -100), size = new Vector3(18, 12, 12) },  // Dark Drift
                };
                layout.nestPoints = new List<Vector3>
                {
                    SnapToFloor(new Vector3(-7, -10, -88)), SnapToFloor(new Vector3(6, -10, -82)), SnapToFloor(new Vector3(2, -10, -94))
                };
                layout.suitcasePoints = new List<Vector3>
                {
                    SnapToFloor(new Vector3(-10, -3, -44)), SnapToFloor(new Vector3(4, -3, -36)), SnapToFloor(new Vector3(10, -3, -40))
                };
            }
            else if (floor == 3)
            {
                layout.rooms = new List<CaveLayout.RoomInfo>
                {
                    new CaveLayout.RoomInfo { name = "Lobby Cavern", center = new Vector3(0, 0, -2) },
                    new CaveLayout.RoomInfo { name = "Boat Dock", center = new Vector3(-35, -2, -16) },
                    new CaveLayout.RoomInfo { name = "High Ledge Path", center = new Vector3(-24, -1.5f, -33) },
                    new CaveLayout.RoomInfo { name = "West Gallery", center = new Vector3(-42, -4, -48) },
                    new CaveLayout.RoomInfo { name = "Lower Pool", center = new Vector3(-21, -7, -69) },
                    new CaveLayout.RoomInfo { name = "Drained Wing", center = new Vector3(-45, -7, -84) },
                    new CaveLayout.RoomInfo { name = "Pump Chamber", center = new Vector3(0, -4.6f, -50) },
                    new CaveLayout.RoomInfo { name = "Maintenance Alcove", center = new Vector3(27, -3, -28) },
                    new CaveLayout.RoomInfo { name = "Crystal Lagoon", center = new Vector3(41, -4.6f, -14) },
                    new CaveLayout.RoomInfo { name = "East Gallery", center = new Vector3(43, -4, -48) },
                    new CaveLayout.RoomInfo { name = "Stalactite Gallery", center = new Vector3(22, -7, -70) },
                    new CaveLayout.RoomInfo { name = "Waterfall Hall", center = new Vector3(0, -8, -90) },
                    new CaveLayout.RoomInfo { name = "Overflow Tunnel", center = new Vector3(-25, -9, -101) },
                    new CaveLayout.RoomInfo { name = "Cistern", center = new Vector3(48, -5, -86) },
                };
                layout.water = new List<CaveLayout.WaterInfo>();
                layout.ropes = new List<CaveLayout.RopeInfo>();
                layout.wading = Floor3Water().ConvertAll(WithMask);
                layout.bridges = new List<CaveLayout.BridgeInfo> { new CaveLayout.BridgeInfo { center = new Vector3(0, -2.6f, -32.5f), half = new Vector3(1.8f, 2.7f, 11.5f) } };
                // Welcome Crab spots: knee-deep samples; the first two sit on the stone fords.
                layout.crabFordPoints = new List<Vector3> { new Vector3(-13, -6.6f, -63.5f), new Vector3(13, -6.6f, -63.5f) };
                layout.crabPoints = new List<Vector3>();
                foreach (var sp in samples)
                {
                    float dep = Floor3DepthAt(sp);
                    if (dep >= 0.3f && dep <= 1.0f) layout.crabPoints.Add(sp);
                }
                layout.crabPoints.AddRange(layout.crabFordPoints);
            }
            else if (floor == 2)
            {
                layout.rooms = new List<CaveLayout.RoomInfo>
                {
                    new CaveLayout.RoomInfo { name = "Lobby Cavern", center = new Vector3(0, 0, -2) },
                    new CaveLayout.RoomInfo { name = "Souvenir Gallery", center = new Vector3(-31, -2, -18) },
                    new CaveLayout.RoomInfo { name = "Tour Path", center = new Vector3(-17, -3, -38) },
                    new CaveLayout.RoomInfo { name = "Overlook Hall", center = new Vector3(4, -4, -52) },
                    new CaveLayout.RoomInfo { name = "Pit Bottom", center = new Vector3(4, -14, -56) },
                    new CaveLayout.RoomInfo { name = "Crystal Garden", center = new Vector3(35, -2, -20) },
                    new CaveLayout.RoomInfo { name = "Wishing Well", center = new Vector3(20, -3, -34) },
                    new CaveLayout.RoomInfo { name = "Observation Deck", center = new Vector3(39, -4, -54) },
                    new CaveLayout.RoomInfo { name = "Photo Alcove", center = new Vector3(-46, -8, -42) },
                    new CaveLayout.RoomInfo { name = "Guest Cave", center = new Vector3(-41, -11, -70) },
                    new CaveLayout.RoomInfo { name = "Drain Tunnel", center = new Vector3(-21, -14, -84) },
                    new CaveLayout.RoomInfo { name = "Echo Room", center = new Vector3(31, -14, -84) },
                    new CaveLayout.RoomInfo { name = "Staff Closet", center = new Vector3(51, -14, -84) },
                };
                layout.water = new List<CaveLayout.WaterInfo>();
                // rope from Pit Bottom up to the lip of Overlook Hall (needs both hands: small parts only)
                layout.ropes = new List<CaveLayout.RopeInfo> { new CaveLayout.RopeInfo { bottom = new Vector3(4, -14, -47.6f), top = new Vector3(4, -3.4f, -47.6f) } };
            }
            else
            {
                layout.rooms = new List<CaveLayout.RoomInfo>
            {
                new CaveLayout.RoomInfo { name = "A", center = new Vector3(0, 0, 0) },
                new CaveLayout.RoomInfo { name = "D", center = new Vector3(-2, -6, -68) },
                new CaveLayout.RoomInfo { name = "D2", center = new Vector3(19, -1, -66) },
                new CaveLayout.RoomInfo { name = "A2", center = new Vector3(-14, 3.5f, -4) },
                new CaveLayout.RoomInfo { name = "D3", center = new Vector3(-22, -6, -72) },
                new CaveLayout.RoomInfo { name = "B", center = new Vector3(26, -1, -30) },
                new CaveLayout.RoomInfo { name = "B2", center = new Vector3(42, 3.5f, -36) },
                new CaveLayout.RoomInfo { name = "C", center = new Vector3(-30, -3, -38) },
                new CaveLayout.RoomInfo { name = "E", center = new Vector3(-16, -12, -118) },
                new CaveLayout.RoomInfo { name = "F", center = new Vector3(52, 2, -72) },
                new CaveLayout.RoomInfo { name = "F2", center = new Vector3(56, 6, -62) },
                new CaveLayout.RoomInfo { name = "H", center = new Vector3(58, 5, -42) },
            };
            layout.water = new List<CaveLayout.WaterInfo>
            {
                new CaveLayout.WaterInfo { center = new Vector3(-6, -7.4f, -70), size = new Vector2(12, 10) }
            };
            }
            layout.samplePoints = samples;
            // marked candidate spots for the floor's mechanical parts: up to 3 per room (not the elevator cavern), well apart
            var partPts = new List<Vector3>();
            for (int r = 1; r < layout.rooms.Count; r++)
            {
                if (IsSecretRoom(layout.rooms[r].name)) continue; // secret rooms hold no parts
                var rc = layout.rooms[r].center;
                var near = new List<Vector3>();
                foreach (var s in samples)
                    if (Mathf.Abs(s.y - rc.y) < 5f && new Vector2(s.x - rc.x, s.z - rc.z).magnitude < 12f) near.Add(s);
                near.Sort((a, b) => new Vector2(a.x - rc.x, a.z - rc.z).sqrMagnitude.CompareTo(new Vector2(b.x - rc.x, b.z - rc.z).sqrMagnitude));
                int got = 0;
                foreach (var s in near)
                {
                    bool apart = true;
                    foreach (var q in partPts) if ((q - s).sqrMagnitude < 49f) { apart = false; break; }
                    if (!apart) continue;
                    partPts.Add(s);
                    if (++got >= 3) break;
                }
            }
            if (floor == 3) partPts.Add(SnapToFloor(new Vector3(-12.2f, -6.7f, -92))); // cable-drum shelf in the Waterfall Hall (snapped to the real floor)
            layout.partPoints = partPts;
            // secret-room stash: floor point under the room centre
            layout.stashPoints = new List<Vector3>();
            foreach (var room in layout.rooms)
            {
                if (!IsSecretRoom(room.name)) continue;
                float prevD = Field(new Vector3(room.center.x, room.center.y + 4f, room.center.z));
                for (float y = room.center.y + 4f; y > room.center.y - 4f; y -= 0.1f)
                {
                    float dd = Field(new Vector3(room.center.x, y, room.center.z));
                    if (prevD < 0 && dd >= 0) { layout.stashPoints.Add(new Vector3(room.center.x, y, room.center.z)); break; }
                    prevD = dd;
                }
            }
            layout.decor = decor;

            System.IO.Directory.CreateDirectory("Assets/Resources/Caves");
            string path = $"Assets/Resources/Caves/Cave_1_{floor}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(layout, path);
            AssetDatabase.AddObjectToAsset(mesh, layout);
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CaveBaker] verts={verts.Count} tris floor={tris[0].Count / 3} wall={tris[1].Count / 3} ceil={tris[2].Count / 3} samples={samples.Count} parts={partPts.Count} decor={decor.Count} pillar tris={tris[3].Count / 3}");
        }
    }
}
