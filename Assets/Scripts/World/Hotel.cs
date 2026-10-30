using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// The hotel (greybox, built at runtime on every peer, far away from the cave so cave geometry never overlaps it):
    /// a bright lobby with the elevator cabin at the north wall, a notice board, placeholder desks for the shops that come
    /// later, and a guest room with a bed at the east side. Morning and evening happen here; the day happens in the cave.
    /// </summary>
    public class Hotel : MonoBehaviour
    {
        public static readonly Vector3 Origin = new Vector3(600f, 0f, 0f);
        public static readonly Vector3 CabinCenter = Origin + new Vector3(0f, 0f, 5.5f);
        /// <summary>Middle of the main hall (shops, notice board): interactions with the front desk and shops are only allowed near here.</summary>
        public static readonly Vector3 HubCenter = UseImported ? HotelLayout.Hub : Origin + new Vector3(0f, 0f, -7f);
        /// <summary>true: Blender'dan aktarılan otel (Resources/Hotel/HotelImported) kullanılır; false: eski kodla kurulan otel.</summary>
        public const bool UseImported = true;
        /// <summary>Ambient light and reflection strength inside the imported hotel (dark: the lamps do the lighting). CaveLighting uses these in the hotel.</summary>
        public static readonly Color ImportedAmbient = new Color(0.10f, 0.09f, 0.09f);
        public const float ImportedReflection = 0.3f;
        // F1 panel slider: scales every lamp in the imported hotel and its ambient light (1 = as built). Saved between sessions.
        static readonly System.Collections.Generic.List<(Light light, float baseIntensity)> hotelLights = new System.Collections.Generic.List<(Light, float)>();
        static float lightScale = -1f;
        public static float LightScale
        {
            get { if (lightScale < 0f) lightScale = PlayerPrefs.GetFloat("hotel.lightScale", 1f); return lightScale; }
            set { lightScale = Mathf.Clamp(value, 0f, 3f); PlayerPrefs.SetFloat("hotel.lightScale", lightScale); ApplyLightScale(); }
        }
        /// <summary>Lights created by other hotel parts (the elevator cabin) join the F1 light-amount slider.</summary>
        public static void RegisterLights(GameObject root)
        {
            foreach (var l in root.GetComponentsInChildren<Light>(true)) hotelLights.Add((l, l.intensity));
            ApplyLightScale();
        }
        static void ApplyLightScale()
        {
            foreach (var (l, b) in hotelLights)
            {
                if (l == null) continue;
                l.intensity = b * LightScale;
                var f = l.GetComponent<FlickerLight>(); if (f != null) f.baseIntensity = b * LightScale;
            }
        }
        public const int RoomCount = 6;
        const float T = 0.3f, H = 4.5f, RoomPitch = 4.8f;
        /// <summary>Six guest rooms along the corridor (GDD 3.30): rooms 1-4 belong to the guests, 5 and 6 are always locked. Even index = east side of the corridor, odd = west side; two rooms per pitch.</summary>
        static float RoomSide(int room) => room % 2 == 0 ? 1f : -1f;
        static float RoomZ(int room) => -32.9f - RoomPitch * (Mathf.Clamp(room, 0, RoomCount - 1) / 2) - 2.25f;
        /// <summary>Middle of a guest room's door in the corridor wall (the leaf's closed position).</summary>
        public static Vector3 DoorCenterFor(int room) => UseImported ? HotelLayout.Doors[Mathf.Clamp(room, 0, RoomCount - 1)] : Origin + new Vector3(1.45f * RoomSide(Mathf.Clamp(room, 0, RoomCount - 1)), 1f, RoomZ(room));
        public static Vector3 BedCenterFor(int room) => UseImported ? HotelLayout.Beds[Mathf.Clamp(room, 0, RoomCount - 1)] : Origin + new Vector3(5.2f * RoomSide(Mathf.Clamp(room, 0, RoomCount - 1)), 0f, RoomZ(room));
        public static Hotel Instance { get; private set; }

        [SerializeField] Material floorMat, wallMat, ceilingMat, accentMat, deskMat, bedMat, boardMat;
        [SerializeField] GameObject ballPrefab;
        [SerializeField] SupplementProfile supplementProfile;
        bool ballSpawned;
        readonly GameObject[] doors = new GameObject[RoomCount];
        readonly GameObject[] bedRoots = new GameObject[RoomCount];
        readonly TextMesh[] roomLabels = new TextMesh[RoomCount];
        readonly float[] doorOpen = new float[RoomCount];
        readonly bool[] doorTarget = new bool[RoomCount];
        float roomTimer;

        TextMesh boardText;
        float boardTimer;

        static readonly string[] BuckLines =
        {
            "Welcome to paradise! Today's activities are mandatory, and therefore, all-inclusive.",
            "Rise and shine! Our caves are open and our staff are legally required to be enthusiastic.",
            "A reminder: guest satisfaction is measured by what you leave behind. Mostly samples.",
            "Management loves feedback! Please direct it to the suggestion box. It is a very deep box.",
        };

        public static Vector3 LobbySpawn(ulong clientId) => UseImported
            ? CabinCenter + new Vector3(-3.75f + (clientId % 6) * 1.5f, 0.1f, -4.5f - (clientId / 6) * 1.2f)
            : Origin + new Vector3(-3.75f + (clientId % 6) * 1.5f, 0.1f, -1f - (clientId / 6) * 1.2f);

        void Awake() { Instance = this; Build(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        GameObject Box(string name, Vector3 local, Vector3 size, Material mat, bool collider = true, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.position = Origin + local;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject doorPrefab;

        /// <summary>Hinged room door (frame + leaf, Resources/Hotel/RoomDoorPrefab) in the corridor wall. Returns the leaf, which swings about its hinge pivot.</summary>
        GameObject BuildDoor(int room, float zc, float side)
        {
            if (doorPrefab == null) doorPrefab = Resources.Load<GameObject>("Hotel/RoomDoorPrefab");
            if (doorPrefab == null) { Debug.LogWarning("Hotel: Resources/Hotel/RoomDoorPrefab is missing, room " + room + " has no door"); return null; }
            // the door width runs along z; with yaw -90 the hinge sits on the -z side and +90 deg on the leaf swings east into the room (east side rooms).
            // West side rooms use yaw +90 (the same door turned half a circle), so the same +90 swing opens it west into the room.
            var go = Instantiate(doorPrefab, transform);
            go.name = "RoomDoor" + room;
            go.transform.position = Origin + new Vector3(1.45f * side, 0f, zc);
            go.transform.rotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
            var leaf = go.transform.Find("Door_Leaf");
            if (leaf == null) return null;
            // [E] on the leaf opens or closes the door (host validates in CabinController, GDD 3.24); paying the rent only unlocks it
            var ci = leaf.gameObject.AddComponent<CabinInteractable>();
            ci.part = CabinPart.Door; ci.inHotel = true; ci.room = room;
            return leaf.gameObject;
        }

        TextMesh Label(string name, Vector3 local, float yaw, string text, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = Origin + local;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) { tm.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.characterSize = size;
            tm.fontSize = 48;
            tm.color = color;
            tm.text = text;
            return tm;
        }

        void Light(string name, Vector3 local, float range, float intensity, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = Origin + local;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = color;
        }

        // ---------------- layout helpers (GDD 3.30) ----------------
        // The floor plan (docs/hotel_plan.png) is drawn north-up with x east and y north. In the game it is turned a quarter circle so the
        // elevator cabin (door on its -z side) keeps its place: game x = plan y - 8, game z = 2.7 - plan x. All numbers below are game-local metres.
        struct Rc { public float x0, z0, x1, z1; public Rc(float a, float b, float c, float d) { x0 = a; z0 = b; x1 = c; z1 = d; } public float Cx => (x0 + x1) / 2f; public float Cz => (z0 + z1) / 2f; }
        struct Gap { public float c, w, h; public Gap(float c, float w, float h) { this.c = c; this.w = w; this.h = h; } }
        static Rc P(float px0, float py0, float px1, float py1) => new Rc(py0 - 8f, 2.7f - px1, py1 - 8f, 2.7f - px0);

        /// <summary>One wall slab (y from -0.2 to y1), optionally yawed.</summary>
        GameObject Slab(string name, float cx, float cz, float sx, float sz, float y0, float y1, Material mat)
        {
            return Box(name, new Vector3(cx, (y0 + y1) / 2f, cz), new Vector3(sx, y1 - y0, sz), mat);
        }

        /// <summary>A straight wall with doorways. alongZ: the wall runs along z at x = fixedC (else along x at z = fixedC), from a0 to a1; each gap has a lintel above it.</summary>
        void Wall(string name, bool alongZ, float fixedC, float a0, float a1, params Gap[] gaps)
        {
            System.Array.Sort(gaps, (p, q) => p.c.CompareTo(q.c));
            float cur = a0; int n = 0;
            void Seg(float a, float b, float y0, float y1)
            {
                if (b - a < 0.01f) return;
                float c = (a + b) / 2f, len = b - a;
                string nm = name + "_" + (n++);
                if (alongZ) Slab(nm, fixedC, c, T, len, y0, y1, wallMat); else Slab(nm, c, fixedC, len, T, y0, y1, wallMat);
            }
            foreach (var g in gaps)
            {
                Seg(cur, g.c - g.w / 2f, -0.2f, H);
                if (g.h < H) Seg(g.c - g.w / 2f, g.c + g.w / 2f, g.h, H);
                cur = g.c + g.w / 2f;
            }
            Seg(cur, a1, -0.2f, H);
        }

        /// <summary>Floor and ceiling of one space.</summary>
        void Space(string name, Rc r, float ceilH)
        {
            Box(name + "Floor", new Vector3(r.Cx, -0.1f, r.Cz), new Vector3(r.x1 - r.x0, 0.2f, r.z1 - r.z0), floorMat);
            Box(name + "Ceiling", new Vector3(r.Cx, ceilH + 0.1f, r.Cz), new Vector3(r.x1 - r.x0, 0.2f, r.z1 - r.z0), ceilingMat);
        }

        void Diagonal(string name, float cx, float cz, float yaw)
        {
            var g = Box(name, new Vector3(cx, H / 2f - 0.1f, cz), new Vector3(T, H + 0.2f, 1.5f * 1.4142f), wallMat);
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Empty pool: a sloped shallow end (easy to walk out of), a flat deep end, tiled walls. Just for show and for the beach ball. Centred on (xc, zc), 6 x 5 m.</summary>
        void BuildPool(float xc, float zc)
        {
            var tile = new Material(wallMat != null ? wallMat : floorMat) { color = new Color(0.55f, 0.82f, 0.92f) };
            // flat bottom of the deep end (zc+0.5..zc+2.5, top at y -1.4)
            Box("PoolBottom", new Vector3(xc, -1.5f, zc + 1.5f), new Vector3(6f, 0.2f, 2f), null).GetComponent<Renderer>().sharedMaterial = tile;
            // sloped floor from the south edge (zc-2.5, depth 0) down to the deep end (zc+0.5, depth 1.4)
            float run = 3f, drop = 1.4f, len = Mathf.Sqrt(run * run + drop * drop);
            float angle = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
            var ramp = Box("PoolSlope", new Vector3(xc, -drop / 2f - 0.1f * Mathf.Cos(angle * Mathf.Deg2Rad), zc - 1f + 0.1f * Mathf.Sin(angle * Mathf.Deg2Rad)),
                           new Vector3(6f, 0.2f, len), null);
            ramp.transform.rotation = Quaternion.Euler(angle, 0f, 0f);
            ramp.GetComponent<Renderer>().sharedMaterial = tile;
            Box("PoolWallWest", new Vector3(xc - 3.15f, -0.75f, zc), new Vector3(0.3f, 1.5f, 5.0f), null).GetComponent<Renderer>().sharedMaterial = tile;
            Box("PoolWallEast", new Vector3(xc + 3.15f, -0.75f, zc), new Vector3(0.3f, 1.5f, 5.0f), null).GetComponent<Renderer>().sharedMaterial = tile;
            Box("PoolWallNorth", new Vector3(xc, -0.75f, zc + 2.65f), new Vector3(6.6f, 1.5f, 0.3f), null).GetComponent<Renderer>().sharedMaterial = tile;
            Box("PoolWallSouth", new Vector3(xc, -0.2f, zc - 2.65f), new Vector3(6.6f, 0.4f, 0.3f), null).GetComponent<Renderer>().sharedMaterial = tile;
            Label("PoolSign", new Vector3(-1.9f, 2.6f, zc), 90f, "RESORT POOL\nTemporarily drained\nfor your enjoyment", 0.05f, new Color(1f, 0.9f, 0.5f));
            Light("PoolLight", new Vector3(xc, 2.2f, zc), 9f, 1.0f, new Color(0.6f, 0.85f, 1f));
        }

        public static Vector3 PoolCenter => UseImported ? HotelLayout.Pool : Origin + new Vector3(-5.6f, 0f, -27.6f);

        void Build()
        {
            if (UseImported) { BuildImported(); return; }
            // ---------------- main hall: x -8..8, z -17.3..2.7, corners chamfered 1.5 m ----------------
            var hall = P(0f, 0f, 20f, 16f);
            Space("Hall", hall, H);
            const float c = 1.5f;
            Wall("HallNorth", false, hall.z1 + T / 2f, hall.x0 + c, hall.x1 - c, new Gap(0f, 3f, 3.2f), new Gap(5f, 1.1f, 2.4f), new Gap(-5f, 1.1f, 2.4f)); // elevator, manager's office, security room
            Wall("HallSouth", false, hall.z0 - T / 2f, hall.x0 + c, hall.x1 - c, new Gap(0f, 2.6f, 3.4f));                                                   // corridor
            Wall("HallWest", true, hall.x0 - T / 2f, hall.z0 + c, hall.z1 - c, new Gap(-7.3f, 3f, 3.4f));                                                    // main entrance
            Wall("HallEast", true, hall.x1 + T / 2f, hall.z0 + c, hall.z1 - c, new Gap(-10.75f, 1f, 2.4f));                                                  // staff room behind reception
            float h2 = 0.7071f * T / 2f, m = c / 2f;
            Diagonal("HallCornerNE", hall.x1 - m + h2, hall.z1 - m + h2, 135f);
            Diagonal("HallCornerNW", hall.x0 + m - h2, hall.z1 - m + h2, -135f);
            Diagonal("HallCornerSE", hall.x1 - m + h2, hall.z0 + m - h2, 45f);
            Diagonal("HallCornerSW", hall.x0 + m - h2, hall.z0 + m - h2, -45f);

            // ---------------- west wing: elevator room (the cabin stands in it), manager's office, security room ----------------
            var elev = P(-7f, 5.3f, -0.3f, 10.7f);
            Space("ElevatorRoom", elev, 4f);
            Wall("ElevRoomNorth", false, elev.z1 + T / 2f, elev.x0 - T, elev.x1 + T);
            Wall("ElevRoomWest", true, elev.x0 - T / 2f, elev.z0, elev.z1);
            Wall("ElevRoomEast", true, elev.x1 + T / 2f, elev.z0, elev.z1);
            var mgr = P(-7f, 11f, -0.3f, 16f);
            Space("Manager", mgr, 3.5f);
            Wall("ManagerNorth", false, mgr.z1 + T / 2f, mgr.x0, mgr.x1 + T);
            Wall("ManagerEast", true, mgr.x1 + T / 2f, mgr.z0, mgr.z1);
            Wall("ManagerSouth", false, mgr.z0 - T / 2f, 6.4f, mgr.x1 + T);                                                     // closes the gap behind the hall's chamfered corner
            var sec = P(-7f, 0f, -0.3f, 5f);
            Space("Security", sec, 3.5f);
            Wall("SecurityNorth", false, sec.z1 + T / 2f, sec.x0 - T, sec.x1);
            Wall("SecurityWest", true, sec.x0 - T / 2f, sec.z0, sec.z1);
            Wall("SecuritySouth", false, sec.z0 - T / 2f, sec.x0 - T, -6.4f);

            // ---------------- staff room behind reception ----------------
            var staff = P(6f, 16.3f, 14f, 21.3f);
            Space("StaffRoom", staff, 3.5f);
            Wall("StaffNorth", false, staff.z1 + T / 2f, staff.x0 - T, staff.x1 + T);
            Wall("StaffSouth", false, staff.z0 - T / 2f, staff.x0 - T, staff.x1 + T);
            Wall("StaffEast", true, staff.x1 + T / 2f, staff.z0, staff.z1);

            // ---------------- WC and cleaning room flank the corridor mouth ----------------
            var wc = P(20.3f, 9.6f, 25f, 16f);
            Space("WC", wc, 3.5f);
            Wall("WCEast", true, wc.x1 + T / 2f, wc.z0 - T, wc.z1 + T);
            Wall("WCNorth", false, wc.z1 + T / 2f, 6.4f, wc.x1 + T);
            var clean = P(20.3f, 0f, 25f, 6.4f);
            Space("Cleaning", clean, 3.5f);
            Wall("CleaningWest", true, clean.x0 - T / 2f, clean.z0 - T, clean.z1 + T);
            Wall("CleaningNorth", false, clean.z1 + T / 2f, clean.x0 - T, -6.4f);

            // ---------------- corridor: x -1.3..1.3, z -17.6..-47.6, 2.6 m wide ----------------
            var corr = P(20.3f, 6.7f, 50.3f, 9.3f);
            Space("Corridor", corr, 3.5f);
            var eastGaps = new System.Collections.Generic.List<Gap> { new Gap(-19.9f, 1f, 2.4f), new Gap(-27.6f, 1.5f, 2.6f) };   // WC, bar
            var westGaps = new System.Collections.Generic.List<Gap> { new Gap(-19.9f, 1f, 2.4f), new Gap(-27.6f, 1.5f, 2.6f) };   // cleaning room, pool room
            for (int i = 0; i < RoomCount; i++) (RoomSide(i) > 0f ? eastGaps : westGaps).Add(new Gap(RoomZ(i), 1.13f, 2.1f));
            Wall("CorridorEast", true, corr.x1 + T / 2f, corr.z0 - T, corr.z1, eastGaps.ToArray());
            Wall("CorridorWest", true, corr.x0 - T / 2f, corr.z0 - T, corr.z1, westGaps.ToArray());
            // the corridor ends in a closed wall: the Hall of Fame behind it is "closed for renovation" (GDD 3.23)
            Wall("CorridorEnd", false, corr.z0 - T / 2f, -6.3f, 6.3f);
            Label("HofSign", new Vector3(0f, 2.7f, corr.z0 + 0.05f), 180f, "PEAK AMUSEMENT WING\nClosed for renovation\nWe apologise for the excitement", 0.045f, new Color(1f, 0.9f, 0.5f));

            // ---------------- bar (east of the corridor) and pool room (west) ----------------
            var bar = P(25.3f, 9.6f, 35.3f, 17.6f);
            Space("Bar", bar, 4f);
            Wall("BarNorth", false, bar.z1 + T / 2f, bar.x0 - T, bar.x1 + T);
            Wall("BarSouth", false, bar.z0 - T / 2f, bar.x0 - T, bar.x1 + T);
            Wall("BarEast", true, bar.x1 + T / 2f, bar.z0, bar.z1);
            Label("BarSign", new Vector3(bar.x0 + 0.15f, 2.6f, bar.Cz), -90f, "BAR\nTemporarily out of ice\nand other things", 0.05f, new Color(1f, 0.9f, 0.5f));
            var poolRoom = P(25.3f, -1.6f, 35.3f, 6.4f);
            Light("BarLight", new Vector3(bar.Cx, 3.4f, bar.Cz), 11f, 1.2f, new Color(1f, 0.8f, 0.6f));
            // floor with a hole for the pool (6 x 5 m, centred in the room)
            float pxc = poolRoom.Cx, pzc = poolRoom.Cz;
            Box("PoolRoomFloorWest", new Vector3((poolRoom.x0 + pxc - 3f) / 2f, -0.1f, pzc), new Vector3(pxc - 3f - poolRoom.x0, 0.2f, poolRoom.z1 - poolRoom.z0), floorMat);
            Box("PoolRoomFloorEast", new Vector3((pxc + 3f + poolRoom.x1) / 2f, -0.1f, pzc), new Vector3(poolRoom.x1 - pxc - 3f, 0.2f, poolRoom.z1 - poolRoom.z0), floorMat);
            Box("PoolRoomFloorSouth", new Vector3(pxc, -0.1f, (poolRoom.z0 + pzc - 2.5f) / 2f), new Vector3(6f, 0.2f, pzc - 2.5f - poolRoom.z0), floorMat);
            Box("PoolRoomFloorNorth", new Vector3(pxc, -0.1f, (pzc + 2.5f + poolRoom.z1) / 2f), new Vector3(6f, 0.2f, poolRoom.z1 - pzc - 2.5f), floorMat);
            Box("PoolRoomCeiling", new Vector3(pxc, 4.1f, pzc), new Vector3(poolRoom.x1 - poolRoom.x0, 0.2f, poolRoom.z1 - poolRoom.z0), ceilingMat);
            Wall("PoolRoomNorth", false, poolRoom.z1 + T / 2f, poolRoom.x0 - T, poolRoom.x1 + T);
            Wall("PoolRoomSouth", false, poolRoom.z0 - T / 2f, poolRoom.x0 - T, poolRoom.x1 + T);
            Wall("PoolRoomWest", true, poolRoom.x0 - T / 2f, poolRoom.z0, poolRoom.z1);
            BuildPool(pxc, pzc);

            // ---------------- Hall of Fame shell (closed, placeholder) ----------------
            var hof = P(50.6f, 2f, 64.6f, 14f);
            Space("HallOfFame", hof, 5f);
            Wall("HofSouth", false, hof.z0 - T / 2f, hof.x0 - T, hof.x1 + T);
            Wall("HofWest", true, hof.x0 - T / 2f, hof.z0, hof.z1);
            Wall("HofEast", true, hof.x1 + T / 2f, hof.z0, hof.z1);

            // ---------------- guest rooms: 4.5 x 5.2 m, three per side (GDD 3.30), each behind its own hinged door in the corridor wall ----------------
            for (int i = 0; i < RoomCount; i++)
            {
                float side = RoomSide(i), zc = RoomZ(i);
                float xa = 1.6f, xb = 6.8f;
                var rr = side > 0f ? new Rc(xa, zc - 2.25f, xb, zc + 2.25f) : new Rc(-xb, zc - 2.25f, -xa, zc + 2.25f);
                Space("Room" + i, rr, 3.5f);
                if (i % 2 == 0)                                                                                 // wall behind this room pair, shared with the next pair (the corridor stays open)
                {
                    Wall("RoomWallEndE" + i, false, rr.z0 - T / 2f, 1.3f, 7.1f);
                    Wall("RoomWallEndW" + i, false, rr.z0 - T / 2f, -7.1f, -1.3f);
                }
                Wall("RoomWallBack" + i, true, side * (xb + T / 2f), rr.z0 - T, rr.z1 + T);                   // far wall; the closed bathroom door is in it
                // bathroom door: closed for good ("OUT OF ORDER" note), the bathroom behind it is just solid mass
                float bz = rr.z1 - 1.0f;
                Box("BathDoor" + i, new Vector3(side * (xb - 0.03f), 1.05f, bz), new Vector3(0.06f, 2.1f, 1.0f), deskMat, false);
                Label("BathSign" + i, new Vector3(side * (xb - 0.09f), 1.5f, bz), side > 0f ? 90f : -90f, "OUT OF\nORDER", 0.03f, new Color(0.1f, 0.1f, 0.12f));
                doors[i] = BuildDoor(i, zc, side);

                // bed (removed when the rent was not paid); the invisible BedHit stays as the sleeping spot (the floor)
                var root = new GameObject("Bed" + i);
                root.transform.SetParent(transform, false);
                bedRoots[i] = root;
                float bx = 5.2f * side;
                Box("BedFrame", new Vector3(bx, 0.25f, zc), new Vector3(3.0f, 0.5f, 2.0f), bedMat, false, root.transform);
                Box("Mattress", new Vector3(bx, 0.6f, zc), new Vector3(2.8f, 0.25f, 1.8f), accentMat, false, root.transform);
                Box("Pillow", new Vector3(bx + side * 1.0f, 0.85f, zc), new Vector3(0.5f, 0.2f, 1.1f), wallMat, false, root.transform);
                Box("Headboard", new Vector3(bx + side * 1.45f, 1.0f, zc), new Vector3(0.2f, 1.2f, 2.0f), bedMat, false, root.transform);
                var bedHit = Box("BedHit" + i, new Vector3(bx, 0.8f, zc), new Vector3(3.4f, 1.4f, 2.4f), null, true);
                Destroy(bedHit.GetComponent<Renderer>());
                var bi = bedHit.AddComponent<CabinInteractable>(); bi.part = CabinPart.Bed; bi.inHotel = true; bi.room = i;
                roomLabels[i] = Label("RoomSign" + i, new Vector3(side * 1.25f, 3.3f, zc), side > 0f ? 90f : -90f, "ROOM " + (i + 1), 0.05f, new Color(1f, 0.9f, 0.5f)); // above the door, read from the corridor
                Light("RoomLight" + i, new Vector3(side * 4.2f, 3.0f, zc), 7f, 1.2f, new Color(1f, 0.85f, 0.7f));
            }
            Light("CorridorLightA", new Vector3(0f, 3.0f, -24f), 9f, 1.2f, new Color(1f, 0.92f, 0.8f));
            Light("CorridorLightB", new Vector3(0f, 3.0f, -32f), 9f, 1.2f, new Color(1f, 0.92f, 0.8f));
            Light("CorridorLightC", new Vector3(0f, 3.0f, -40f), 9f, 1.2f, new Color(1f, 0.92f, 0.8f));
            Light("CorridorLightD", new Vector3(0f, 3.0f, -46f), 9f, 1.0f, new Color(1f, 0.92f, 0.8f));

            // lobby lights and decor
            Light("LobbyLightA", new Vector3(-5f, 3.9f, -3f), 14f, 1.6f, new Color(1f, 0.92f, 0.8f));
            Light("LobbyLightB", new Vector3(5f, 3.9f, -3f), 14f, 1.6f, new Color(1f, 0.92f, 0.8f));
            Light("LobbyLightC", new Vector3(0f, 3.9f, -12f), 14f, 1.6f, new Color(1f, 0.92f, 0.8f));
            Light("BoardLight", new Vector3(-6.5f, 3.6f, -13f), 9f, 1.2f, new Color(1f, 0.95f, 0.85f));
            Light("ElevatorRoomLight", new Vector3(0f, 3.5f, 6f), 8f, 1.0f, new Color(1f, 0.92f, 0.8f));

            // notice board on the hall's west wall (text updates live)
            Box("BoardBack", new Vector3(-7.85f, 2.3f, -13f), new Vector3(0.12f, 4.2f, 5.6f), boardMat, false);
            boardText = Label("BoardText", new Vector3(-7.75f, 2.3f, -13f), -90f, "", 0.026f, new Color(1f, 0.97f, 0.88f));

            // shop desks along the hall's east wall (the old south-wall layout turned a quarter circle): reception, minibar, spa
            string[] names = { "RECEPTION", "MINIBAR", "SPA" };
            string[] subs = { "Complimentary resort credit\n(once per guest)\nSell samples on the desk", "Look at an item, press [E]\nIt goes on your hotbar", "Look at a bottle, press [E] to drink\nOne supplement per day" };
            float[] xs = { -5f, 0f, 5f };
            for (int i = 0; i < 3; i++)
            {
                var desk = DeskBox(names[i] + "Desk", new Vector3(xs[i], 0.55f, -7.0f), new Vector3(3.4f, 1.1f, 1.0f), deskMat);
                DeskLabel(names[i] + "Sign", new Vector3(xs[i], 3.15f, -7.95f), 180f, names[i] + "\n" + subs[i], 0.05f, new Color(1f, 0.9f, 0.5f));
                if (i == 0) desk.AddComponent<ShopInteractable>().credit = true;
            }

            // sell spots on the reception desk (Buck's Market, GDD 3.24): look at one and press [E] to sell one unit
            for (int i = 0; i < 2; i++)
            {
                float sx = -6.1f + i * 2.2f;
                var spot = DeskBox(i == 0 ? "SellMoss" : "SellCrystal", new Vector3(sx, 1.3f, -7.0f), new Vector3(0.45f, 0.4f, 0.45f), accentMat);
                if (accentMat != null) spot.GetComponent<Renderer>().material = new Material(accentMat) { color = i == 0 ? new Color(0.45f, 0.8f, 0.35f) : new Color(0.4f, 1f, 1f) };
                spot.AddComponent<SellInteractable>().type = i == 0 ? ItemType.Moss : ItemType.Crystal;
                DeskLabel(i == 0 ? "SellMossLabel" : "SellCrystalLabel", new Vector3(sx, 1.85f, -7.0f), 180f, i == 0 ? "SELL\nMOSS" : "SELL\nCRYSTAL", 0.024f, Color.white);
            }

            // front desk button: settle tonight's rent and unlock the room door (GDD 3.24)
            var payBox = DeskBox("PayRent", new Vector3(-5f, 1.3f, -7.0f), new Vector3(0.7f, 0.4f, 0.45f), accentMat);
            if (accentMat != null) payBox.GetComponent<Renderer>().material = new Material(accentMat) { color = new Color(1f, 0.8f, 0.25f) };
            payBox.AddComponent<PayRentInteractable>();
            DeskLabel("PayRentLabel", new Vector3(-5f, 1.85f, -7.0f), 180f, "FRONT DESK\nPAY RENT", 0.024f, Color.white);

            // spa bottles on the desk: one supplement per guest per day (GDD 3.14)
            if (supplementProfile != null)
            {
                Supplement[] bottles = { Supplement.Vitality, Supplement.NightSight, Supplement.GlowGel };
                Color[] bottleTint = { new Color(1f, 0.55f, 0.2f), new Color(0.5f, 0.7f, 1f), new Color(0.5f, 1f, 0.55f) };
                string[] bottleLabel = { "Vitality\nShot", "Night Sight\nDrops", "Glow\nGel" };
                for (int i = 0; i < bottles.Length; i++)
                {
                    float x = 5f + (i - 1) * 1.05f;
                    var bottle = DeskBox("Spa_" + bottles[i], new Vector3(x, 1.4f, -7.0f), new Vector3(0.28f, 0.6f, 0.28f), accentMat);
                    if (accentMat != null) bottle.GetComponent<Renderer>().material = new Material(accentMat) { color = bottleTint[i] };
                    bottle.AddComponent<ShopInteractable>().supplement = bottles[i];
                    DeskLabel("SpaLabel_" + bottles[i], new Vector3(x, 2.0f, -7.0f), 180f, bottleLabel[i] + "\n$" + supplementProfile.Price(bottles[i]), 0.024f, Color.white);
                }
            }

            // minibar items on the desk: look at one and press [E] to buy it onto the hotbar
            GearKind[] stock = { GearKind.LampBattery, GearKind.GlowStick, GearKind.GranolaBar, GearKind.LunchTray };
            Color[] tint = { new Color(0.3f, 0.6f, 1f), new Color(0.4f, 1f, 0.5f), new Color(0.9f, 0.7f, 0.3f), new Color(1f, 0.5f, 0.45f) };
            string[] shortLabel = { "Spare Lamp\nBattery", "Glow\nStick", "Granola\nBar", "Lunch\nTray" };
            for (int i = 0; i < stock.Length; i++)
            {
                float x = -1.275f + i * 0.85f;
                var item = DeskBox("Minibar_" + stock[i], new Vector3(x, 1.35f, -7.0f), new Vector3(0.4f, 0.5f, 0.4f), accentMat);
                if (accentMat != null) item.GetComponent<Renderer>().material = new Material(accentMat) { color = tint[i] };
                item.AddComponent<ShopInteractable>().kind = stock[i];
                DeskLabel("MinibarLabel_" + stock[i], new Vector3(x, 1.95f, -7.0f), 180f, shortLabel[i] + "\n$" + Gear.Price(stock[i]), 0.024f, Color.white);
            }

            Label("ElevatorSign", new Vector3(0f, 3.45f, 2.6f), 0f, "CAVE TOUR EXPERIENCE", 0.07f, new Color(1f, 0.85f, 0.4f));
        }


        // ---------------- Blender'dan aktarılan otel (GDD 3.32): modeller + oyun etkileşimleri ----------------
        static Vector3 FromB(float bx, float by, float bz) => HotelLayout.FromBlender(bx, by, bz);

        void BuildImported()
        {
            var prefab = Resources.Load<GameObject>("Hotel/HotelImported");
            if (prefab == null) { Debug.LogError("Hotel: Resources/Hotel/HotelImported.prefab yok (menü: Hotel > Build Game Prefab)"); return; }
            var root = Instantiate(prefab, transform);
            root.name = "HotelImported";
            root.transform.SetPositionAndRotation(HotelLayout.RootPosition, Quaternion.Euler(0f, HotelLayout.RootYaw, 0f));
            hotelLights.RemoveAll(x => x.light == null);
            foreach (var l in root.GetComponentsInChildren<Light>(true)) hotelLights.Add((l, l.intensity));
            ApplyLightScale();
            // modelin birleşik kapı+çerçeveleri yerine dönen kapı prefab'ı kullanılır
            var drop = new System.Collections.Generic.List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("RDoor_")) drop.Add(t.gameObject);
            foreach (var g in drop) Destroy(g);

            for (int i = 0; i < RoomCount; i++)
            {
                float side = RoomSide(i);
                doors[i] = BuildDoorImported(i, side);
                // yatak: ödenmeyen kirada kalkar; yatılan yer (BedHit) yataktan biraz geniş görünmez kutu
                Transform bed = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("R" + (i + 1) + "_tripo_54f0fc")) { bed = t; break; }
                var bedRoot = new GameObject("Bed" + i); bedRoot.transform.SetParent(transform, false); bedRoots[i] = bed != null ? bed.gameObject : bedRoot;
                Bounds bb = new Bounds(BedCenterFor(i) + Vector3.up * 0.4f, new Vector3(2.2f, 0.9f, 2.0f));
                if (bed != null) { var rr = bed.GetComponentInChildren<Renderer>(); if (rr != null) bb = rr.bounds; }
                var hit = new GameObject("BedHit" + i); hit.transform.SetParent(transform, false); hit.transform.position = bb.center;
                var bc = hit.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = bb.size + new Vector3(0.3f, 0.3f, 0.3f);   // yalnız bakış için; yürümeyi engellemez
                var bi = hit.AddComponent<CabinInteractable>(); bi.part = CabinPart.Bed; bi.inHotel = true; bi.room = i;
                var dc = DoorCenterFor(i);
                roomLabels[i] = Label("RoomSign" + i, new Vector3(dc.x - Origin.x - side * 0.18f, 1.75f, dc.z - Origin.z + 0.95f), side > 0f ? 90f : -90f, "ROOM " + (i + 1), 0.022f, new Color(1f, 0.9f, 0.5f));
            }

            // canlı pano yazısı: asansörün solundaki kara tahta (+x Blender = lobiye bakar)
            boardText = Label("BoardText", HotelLayout.Board - Origin + new Vector3(0f, 0f, -0.03f), 0f, "", 0.0095f, new Color(0.95f, 0.97f, 0.9f));
            BuildReceptionImported();
            SlotMachineView.Build(root.transform);   // casino slot machines (GDD 3.31)
        }

        /// <summary>Hinged room door in the corridor wall of the imported hotel (same prefab and swing as the old build).</summary>
        GameObject BuildDoorImported(int room, float side)
        {
            if (doorPrefab == null) doorPrefab = Resources.Load<GameObject>("Hotel/RoomDoorPrefab");
            if (doorPrefab == null) { Debug.LogWarning("Hotel: Resources/Hotel/RoomDoorPrefab is missing, room " + room + " has no door"); return null; }
            var dc = DoorCenterFor(room);
            var go = Instantiate(doorPrefab, transform);
            go.name = "RoomDoor" + room;
            go.transform.position = new Vector3(dc.x, 0f, dc.z);
            go.transform.rotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
            var leaf = go.transform.Find("Door_Leaf");
            if (leaf == null) return null;
            var ci = leaf.gameObject.AddComponent<CabinInteractable>();
            ci.part = CabinPart.Door; ci.inHotel = true; ci.room = room;
            return leaf.gameObject;
        }

        /// <summary>Reception desk of the imported hotel: free credit, sell spots, rent, minibar and spa items on its top (Blender coordinates; the desk's long axis is Blender x).</summary>
        void BuildReceptionImported()
        {
            const float yFront = 49.55f, zTop = 1.08f; const float yawFront = 90f;
            // free credit: the front of the desk, proud of the desk box so rays hit it first (trigger: does not block walking)
            var desk = Box("ReceptionDeskHit", FromB(5.5f, 49.2f, 0.55f) - Origin, new Vector3(0.5f, 1.1f, 3.4f), null, true);
            Destroy(desk.GetComponent<Renderer>());
            desk.GetComponent<Collider>().isTrigger = true;
            desk.AddComponent<ShopInteractable>().credit = true;
            Label("ReceptionSign", FromB(5.5f, 49.0f, 2.05f) - Origin, yawFront, "RECEPTION  -  free resort credit (once per guest)", 0.02f, new Color(1f, 0.9f, 0.5f));

            // front desk button: settle tonight's rent and unlock the room door (GDD 3.24)
            var pay = Box("PayRent", FromB(5.5f, yFront, zTop + 0.15f) - Origin, new Vector3(0.28f, 0.3f, 0.5f), null);
            if (accentMat != null) pay.GetComponent<Renderer>().material = new Material(accentMat) { color = new Color(1f, 0.8f, 0.25f) }; else pay.GetComponent<Renderer>().material.color = new Color(1f, 0.8f, 0.25f);
            pay.AddComponent<PayRentInteractable>();
            Label("PayRentLabel", FromB(5.5f, yFront, zTop + 0.55f) - Origin, yawFront, "FRONT DESK\nPAY RENT", 0.022f, Color.white);

            // lost items (GDD 3.28): carry one here and press [E] to sell it
            var sellItem = Box("SellLostItems", FromB(6.5f, yFront, zTop + 0.15f) - Origin, new Vector3(0.28f, 0.3f, 0.5f), null);
            var sellCol = new Color(0.75f, 0.45f, 1f);
            if (accentMat != null) sellItem.GetComponent<Renderer>().material = new Material(accentMat) { color = sellCol }; else sellItem.GetComponent<Renderer>().material.color = sellCol;
            sellItem.AddComponent<SellItemInteractable>();
            Label("SellLostItemsLabel", FromB(6.5f, yFront, zTop + 0.55f) - Origin, yawFront, "LOST ITEMS\nCOLLECT / SELL", 0.022f, Color.white);
        }

        // The shop desks keep their old south-wall coordinates (z = -7, front towards +z); these helpers turn them onto the east wall
        // (front towards -x): a -90 degree yaw about (0, -7) then a shift to x = 7, z = DeskRowZ + old x.
        const float DeskRowZ = -8.5f;
        static Vector3 DeskPos(Vector3 old) => new Vector3(7f - (old.z + 7f), old.y, DeskRowZ + old.x);
        GameObject DeskBox(string name, Vector3 oldLocal, Vector3 oldSize, Material mat) => Box(name, DeskPos(oldLocal), new Vector3(oldSize.z, oldSize.y, oldSize.x), mat);
        TextMesh DeskLabel(string name, Vector3 oldLocal, float oldYaw, string text, float size, Color color) => Label(name, DeskPos(oldLocal), oldYaw - 90f, text, size, color);

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!ballSpawned && ballPrefab != null && nm != null && nm.IsServer && nm.IsListening)
            {
                ballSpawned = true;
                var ball = Instantiate(ballPrefab, PoolCenter + new Vector3(0f, 0.7f, 0.9f), Quaternion.identity);
                ball.GetComponent<NetworkObject>().Spawn(true);
            }
            UpdateRooms();
            boardTimer -= Time.deltaTime;
            if (boardTimer > 0f || boardText == null) return;
            boardTimer = 0.4f;
            var clock = DayClock.Instance;
            var prog = CaveProgress.Instance;
            if (clock == null || prog == null) return;
            string phase = clock.DayOver.Value ? "Evening" : (clock.Started.Value ? "Cave day" : "Morning");
            string line = BuckLines[(clock.Day.Value - 1 + BuckLines.Length) % BuckLines.Length];
            var mod = DayModifierState.Instance != null ? DayModifierState.Instance.Current : DayModifier.None;
            string activity = mod == DayModifier.None ? "" : $"ACTIVITY: {DayModifierState.Name(mod)}\n{Wrap(DayModifierState.Description(mod), 34)}\n";
            string text =
                "ROCK BOTTOM RESORT\n" +
                $"Day {clock.Day.Value} - {phase}\n\n" +
                $"TODAY'S TOUR: Cave {prog.Cave.Value}, Floor {prog.SelectedFloor.Value}\n" +
                $"Floors open: {prog.OpenFloors.Value}   FLOOR {prog.OpenFloors.Value} PARTS\n" + FloorParts.Lines(prog.PartsNeed, prog.PartsHave.Value) + "\n\n" +
                activity + (activity.Length > 0 ? "\n" : "") +
                "BUCK'S MARKET (sell at reception)\n" +
                $"Moss ${Market.Price(ItemType.Moss)}{Market.DemandTag(ItemType.Moss)}\nCrystal ${Market.Price(ItemType.Crystal)}{Market.DemandTag(ItemType.Crystal)}\n" +
                $"Tonight's rent: ${Market.RentTonight()}\n\n" +
                "GUEST LOANS (not our business)\n" + (prog.DebtText.Value.Length > 0 ? prog.DebtText.Value.ToString() : "None. Suspiciously trusting.") + "\n\n" +
                "\"" + Wrap(line, 34) + "\"";
            boardText.text = text;
        }

        /// <summary>Doors open or closed and beds present or removed, following each guest's ledger (replicated, so every peer sees it).</summary>
        void UpdateRooms()
        {
            roomTimer -= Time.deltaTime;
            if (roomTimer <= 0f)
            {
                roomTimer = 0.25f;
                for (int i = 0; i < RoomCount; i++)
                {
                    doorTarget[i] = false;
                    if (bedRoots[i] != null && !bedRoots[i].activeSelf) bedRoots[i].SetActive(true);
                    if (roomLabels[i] != null) roomLabels[i].text = $"ROOM {i + 1}";
                }
                foreach (var led in FindObjectsByType<PlayerLedger>(FindObjectsSortMode.None))
                {
                    int r = Mathf.Clamp(led.Room.Value % 4, 0, 3);
                    doorTarget[r] = led.RoomOpen.Value && led.DoorAjar.Value;
                    if (bedRoots[r] != null) bedRoots[r].SetActive(led.HasBed.Value);
                    if (roomLabels[r] != null) roomLabels[r].text = $"ROOM {r + 1}\n{PlayerAppearance.NameOf(led.OwnerClientId)}";
                }
            }
            for (int i = 0; i < RoomCount; i++)
            {
                if (doors[i] == null) continue;
                doorOpen[i] = Mathf.MoveTowards(doorOpen[i], doorTarget[i] ? 1f : 0f, Time.deltaTime * 1.8f);
                // the leaf is a child of the door root; it swings about its hinge pivot (+90 deg opens into the room, see BuildDoor)
                doors[i].transform.localRotation = Quaternion.Euler(0f, 90f * Mathf.SmoothStep(0f, 1f, doorOpen[i]), 0f);
            }
        }

        static string Wrap(string s, int width)
        {
            var sb = new System.Text.StringBuilder();
            int col = 0;
            foreach (var word in s.Split(' '))
            {
                if (col + word.Length > width) { sb.Append('\n'); col = 0; }
                else if (col > 0) { sb.Append(' '); col++; }
                sb.Append(word); col += word.Length;
            }
            return sb.ToString();
        }
    }
}
