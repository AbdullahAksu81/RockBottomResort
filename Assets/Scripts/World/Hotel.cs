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
        /// <summary>Four guest rooms in the east wing, one per guest (4 m wide each along z).</summary>
        /// <summary>Middle of a guest room's door in the hall's east wall (the leaf's closed position).</summary>
        public static Vector3 DoorCenterFor(int room) => Origin + new Vector3(10.15f, 1f, -6f + 4f * Mathf.Clamp(room, 0, 3));
        public static Vector3 BedCenterFor(int room) => Origin + new Vector3(16.4f, 0f, -6f + 4f * Mathf.Clamp(room, 0, 3));
        public static Hotel Instance { get; private set; }

        [SerializeField] Material floorMat, wallMat, ceilingMat, accentMat, deskMat, bedMat, boardMat;
        [SerializeField] GameObject ballPrefab;
        [SerializeField] SupplementProfile supplementProfile;
        bool ballSpawned;
        readonly GameObject[] doors = new GameObject[4];
        readonly GameObject[] bedRoots = new GameObject[4];
        readonly TextMesh[] roomLabels = new TextMesh[4];
        readonly float[] doorOpen = new float[4];
        readonly bool[] doorTarget = new bool[4];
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

        public static Vector3 LobbySpawn(ulong clientId) =>
            Origin + new Vector3(-3.75f + (clientId % 6) * 1.5f, 0.1f, -1f - (clientId / 6) * 1.2f);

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

        /// <summary>Hinged room door (frame + leaf, Resources/Hotel/RoomDoorPrefab). Returns the leaf, which swings about its hinge pivot.</summary>
        GameObject BuildDoor(int room, float zc)
        {
            if (doorPrefab == null) doorPrefab = Resources.Load<GameObject>("Hotel/RoomDoorPrefab");
            if (doorPrefab == null) { Debug.LogWarning("Hotel: Resources/Hotel/RoomDoorPrefab is missing, room " + room + " has no door"); return null; }
            // the door width runs along z in the east wall; with this yaw the hinge sits on the -z side and +90 deg on the leaf swings it east, into the room
            var go = Instantiate(doorPrefab, transform);
            go.name = "RoomDoor" + room;
            go.transform.position = Origin + new Vector3(10.15f, 0f, zc);
            go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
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

        /// <summary>Empty pool: a sloped shallow end (easy to walk out of), a flat deep end, tiled walls. Just for show and for the beach ball.</summary>
        void BuildPool()
        {
            var tile = new Material(wallMat != null ? wallMat : floorMat) { color = new Color(0.55f, 0.82f, 0.92f) };
            // flat bottom of the deep end (z 3.5..5.5, top at y -1.4)
            Box("PoolBottom", new Vector3(6f, -1.5f, 4.5f), new Vector3(6f, 0.2f, 2f), null).GetComponent<Renderer>().sharedMaterial = tile;
            // sloped floor from the south edge (z 0.5, depth 0) down to the deep end (z 3.5, depth 1.4)
            float run = 3f, drop = 1.4f, len = Mathf.Sqrt(run * run + drop * drop);
            float angle = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
            var ramp = Box("PoolSlope", new Vector3(6f, -drop / 2f - 0.1f * Mathf.Cos(angle * Mathf.Deg2Rad), 2f + 0.1f * Mathf.Sin(angle * Mathf.Deg2Rad)),
                           new Vector3(6f, 0.2f, len), null);
            ramp.transform.rotation = Quaternion.Euler(angle, 0f, 0f);
            ramp.GetComponent<Renderer>().sharedMaterial = tile;
            Box("PoolWallWest", new Vector3(2.85f, -0.75f, 3f), new Vector3(0.3f, 1.5f, 5.0f), null).GetComponent<Renderer>().sharedMaterial = tile;
            Box("PoolWallEast", new Vector3(9.15f, -0.75f, 3f), new Vector3(0.3f, 1.5f, 5.0f), null).GetComponent<Renderer>().sharedMaterial = tile;
            Box("PoolWallNorth", new Vector3(6f, -0.75f, 5.65f), new Vector3(6.6f, 1.5f, 0.3f), null).GetComponent<Renderer>().sharedMaterial = tile;
            Label("PoolSign", new Vector3(9.85f, 2.6f, 3f), 90f, "RESORT POOL\nTemporarily drained\nfor your enjoyment", 0.05f, new Color(1f, 0.9f, 0.5f));
            Light("PoolLight", new Vector3(6f, 0.8f, 3f), 8f, 1.0f, new Color(0.6f, 0.85f, 1f));
        }

        void Build()
        {
            const float H = 4.5f, T = 0.3f;
            // hall: x -10..10, z -8..8
            // The floor has a hole for the pool (x 3..9, z 0.5..5.5), so it is built from four pieces.
            Box("HallFloorWest", new Vector3(-3.65f, -0.1f, 0f), new Vector3(13.3f, 0.2f, 16.6f), floorMat);
            Box("HallFloorEast", new Vector3(9.65f, -0.1f, 0f), new Vector3(1.3f, 0.2f, 16.6f), floorMat);
            Box("HallFloorSouth", new Vector3(6f, -0.1f, -3.9f), new Vector3(6f, 0.2f, 8.8f), floorMat);
            Box("HallFloorNorth", new Vector3(6f, -0.1f, 6.9f), new Vector3(6f, 0.2f, 2.8f), floorMat);
            BuildPool();
            Box("HallCeiling", new Vector3(0f, H + 0.1f, 0f), new Vector3(20.6f, 0.2f, 16.6f), ceilingMat);
            Box("WallNorth", new Vector3(0f, H / 2f, 8.15f), new Vector3(20.6f, H, T), wallMat);
            Box("WallSouth", new Vector3(0f, H / 2f, -8.15f), new Vector3(20.6f, H, T), wallMat);
            Box("WallWest", new Vector3(-10.15f, H / 2f, 0f), new Vector3(T, H, 16.6f), wallMat);
            // east wing: four guest rooms (x 10..18, 4 m wide each, z -8..8), one per guest, each behind its own door in the hall's east wall (GDD 3.24)
            Box("RoomFloor", new Vector3(14f, -0.1f, 0f), new Vector3(8.3f, 0.2f, 16.6f), floorMat);
            Box("RoomCeiling", new Vector3(14f, 3.6f, 0f), new Vector3(8.3f, 0.2f, 16.6f), ceilingMat);
            Box("RoomWallNorth", new Vector3(14f, 1.75f, 8.15f), new Vector3(8.3f, 3.5f, T), wallMat);
            Box("RoomWallSouth", new Vector3(14f, 1.75f, -8.15f), new Vector3(8.3f, 3.5f, T), wallMat);
            Box("RoomWallEast", new Vector3(18.15f, 1.75f, 0f), new Vector3(T, 3.5f, 16.6f), wallMat);
            for (int d = 1; d < 4; d++) Box("RoomDivider" + d, new Vector3(14f, 1.75f, -8f + 4f * d), new Vector3(8.3f, 3.5f, T), wallMat);
            for (int i = 0; i < 4; i++)
            {
                float zc = -6f + 4f * i;
                // door in the hall's east wall: two jambs and a lintel around a 1.13 x 2.1 m opening, with the hinged RoomDoor prefab
                const float openW = 1.13f, openH = 2.1f;
                float jambW = 2f - openW / 2f;
                Box("DoorJambA" + i, new Vector3(10.15f, H / 2f, zc - openW / 2f - jambW / 2f), new Vector3(T, H, jambW), wallMat);
                Box("DoorJambB" + i, new Vector3(10.15f, H / 2f, zc + openW / 2f + jambW / 2f), new Vector3(T, H, jambW), wallMat);
                Box("DoorLintel" + i, new Vector3(10.15f, openH + (H - openH) / 2f, zc), new Vector3(T, H - openH, openW), wallMat);
                doors[i] = BuildDoor(i, zc);

                // bed (removed when the rent was not paid); the invisible BedHit stays as the sleeping spot (the floor)
                var root = new GameObject("Bed" + i);
                root.transform.SetParent(transform, false);
                bedRoots[i] = root;
                Box("BedFrame", new Vector3(16.4f, 0.25f, zc), new Vector3(2.0f, 0.5f, 3.0f), bedMat, false, root.transform);
                Box("Mattress", new Vector3(16.4f, 0.6f, zc), new Vector3(1.8f, 0.25f, 2.8f), accentMat, false, root.transform);
                Box("Pillow", new Vector3(16.4f, 0.85f, zc - 1.0f), new Vector3(1.1f, 0.2f, 0.5f), wallMat, false, root.transform);
                Box("Headboard", new Vector3(16.4f, 1.0f, zc - 1.45f), new Vector3(2.0f, 1.2f, 0.2f), bedMat, false, root.transform);
                var bedHit = Box("BedHit" + i, new Vector3(16.4f, 0.8f, zc), new Vector3(2.4f, 1.4f, 3.4f), null, true);
                Destroy(bedHit.GetComponent<Renderer>());
                var bi = bedHit.AddComponent<CabinInteractable>(); bi.part = CabinPart.Bed; bi.inHotel = true; bi.room = i;
                roomLabels[i] = Label("RoomSign" + i, new Vector3(9.85f, 3.3f, zc), 90f, "ROOM " + (i + 1), 0.05f, new Color(1f, 0.9f, 0.5f)); // above the door, read from the hall
                Light("RoomLight" + i, new Vector3(14f, 3.0f, zc), 7f, 1.2f, new Color(1f, 0.85f, 0.7f));
            }

            // lobby lights and decor
            Light("LobbyLightA", new Vector3(-6f, 3.9f, 3f), 14f, 1.6f, new Color(1f, 0.92f, 0.8f));
            Light("LobbyLightB", new Vector3(6f, 3.9f, 3f), 14f, 1.6f, new Color(1f, 0.92f, 0.8f));
            Light("LobbyLightC", new Vector3(0f, 3.9f, -4f), 14f, 1.6f, new Color(1f, 0.92f, 0.8f));
            Light("BoardLight", new Vector3(-8f, 3.6f, 0f), 9f, 1.2f, new Color(1f, 0.95f, 0.85f));

            // notice board on the west wall (text updates live)
            Box("BoardBack", new Vector3(-9.95f, 2.3f, 0f), new Vector3(0.12f, 4.2f, 6.4f), boardMat, false);
            boardText = Label("BoardText", new Vector3(-9.85f, 2.3f, 0f), -90f, "", 0.026f, new Color(1f, 0.97f, 0.88f));

            // shop desks along the south wall: placeholders for what comes next
            string[] names = { "RECEPTION", "MINIBAR", "SPA" };
            string[] subs = { "Complimentary resort credit\n(once per guest)\nSell samples on the desk", "Look at an item, press [E]\nIt goes on your hotbar", "Look at a bottle, press [E] to drink\nOne supplement per day" };
            float[] xs = { -5f, 0f, 5f };
            for (int i = 0; i < 3; i++)
            {
                var desk = Box(names[i] + "Desk", new Vector3(xs[i], 0.55f, -7.0f), new Vector3(3.4f, 1.1f, 1.0f), deskMat);
                Label(names[i] + "Sign", new Vector3(xs[i], 3.15f, -7.95f), 180f, names[i] + "\n" + subs[i], 0.05f, new Color(1f, 0.9f, 0.5f));
                if (i == 0) desk.AddComponent<ShopInteractable>().credit = true;
            }

            // sell spots on the reception desk (Buck's Market, GDD 3.24): look at one and press [E] to sell one unit
            for (int i = 0; i < 2; i++)
            {
                float sx = -6.1f + i * 2.2f;
                var spot = Box(i == 0 ? "SellMoss" : "SellCrystal", new Vector3(sx, 1.3f, -7.0f), new Vector3(0.45f, 0.4f, 0.45f), accentMat);
                if (accentMat != null) spot.GetComponent<Renderer>().material = new Material(accentMat) { color = i == 0 ? new Color(0.45f, 0.8f, 0.35f) : new Color(0.4f, 0.85f, 1f) };
                spot.AddComponent<SellInteractable>().type = i == 0 ? ItemType.Moss : ItemType.Crystal;
                Label(i == 0 ? "SellMossLabel" : "SellCrystalLabel", new Vector3(sx, 1.85f, -7.0f), 180f, i == 0 ? "SELL\nMOSS" : "SELL\nCRYSTAL", 0.024f, Color.white);
            }

            // front desk button: settle tonight's rent and unlock the room door (GDD 3.24)
            var payBox = Box("PayRent", new Vector3(-5f, 1.3f, -7.0f), new Vector3(0.7f, 0.4f, 0.45f), accentMat);
            if (accentMat != null) payBox.GetComponent<Renderer>().material = new Material(accentMat) { color = new Color(1f, 0.8f, 0.25f) };
            payBox.AddComponent<PayRentInteractable>();
            Label("PayRentLabel", new Vector3(-5f, 1.85f, -7.0f), 180f, "FRONT DESK\nPAY RENT", 0.024f, Color.white);

            // spa bottles on the desk: one supplement per guest per day (GDD 3.14)
            if (supplementProfile != null)
            {
                Supplement[] bottles = { Supplement.Vitality, Supplement.NightSight, Supplement.GlowGel };
                Color[] bottleTint = { new Color(1f, 0.55f, 0.2f), new Color(0.5f, 0.7f, 1f), new Color(0.5f, 1f, 0.55f) };
                string[] bottleLabel = { "Vitality\nShot", "Night Sight\nDrops", "Glow\nGel" };
                for (int i = 0; i < bottles.Length; i++)
                {
                    float x = 5f + (i - 1) * 1.05f;
                    var bottle = Box("Spa_" + bottles[i], new Vector3(x, 1.4f, -7.0f), new Vector3(0.28f, 0.6f, 0.28f), accentMat);
                    if (accentMat != null) bottle.GetComponent<Renderer>().material = new Material(accentMat) { color = bottleTint[i] };
                    bottle.AddComponent<ShopInteractable>().supplement = bottles[i];
                    Label("SpaLabel_" + bottles[i], new Vector3(x, 2.0f, -7.0f), 180f, bottleLabel[i] + "\n$" + supplementProfile.Price(bottles[i]), 0.024f, Color.white);
                }
            }

            // minibar items on the desk: look at one and press [E] to buy it onto the hotbar
            GearKind[] stock = { GearKind.LampBattery, GearKind.GlowStick, GearKind.GranolaBar, GearKind.LunchTray };
            Color[] tint = { new Color(0.3f, 0.6f, 1f), new Color(0.4f, 1f, 0.5f), new Color(0.9f, 0.7f, 0.3f), new Color(1f, 0.5f, 0.45f) };
            string[] shortLabel = { "Spare Lamp\nBattery", "Glow\nStick", "Granola\nBar", "Lunch\nTray" };
            for (int i = 0; i < stock.Length; i++)
            {
                float x = -1.275f + i * 0.85f;
                var item = Box("Minibar_" + stock[i], new Vector3(x, 1.35f, -7.0f), new Vector3(0.4f, 0.5f, 0.4f), accentMat);
                if (accentMat != null) item.GetComponent<Renderer>().material = new Material(accentMat) { color = tint[i] };
                item.AddComponent<ShopInteractable>().kind = stock[i];
                Label("MinibarLabel_" + stock[i], new Vector3(x, 1.95f, -7.0f), 180f, shortLabel[i] + "\n$" + Gear.Price(stock[i]), 0.024f, Color.white);
            }

            Label("ElevatorSign", new Vector3(0f, 3.45f, 2.6f), 0f, "CAVE TOUR EXPERIENCE", 0.07f, new Color(1f, 0.85f, 0.4f));
        }

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (!ballSpawned && ballPrefab != null && nm != null && nm.IsServer && nm.IsListening)
            {
                ballSpawned = true;
                var ball = Instantiate(ballPrefab, Origin + new Vector3(6f, 0.7f, 0.9f), Quaternion.identity);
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
                for (int i = 0; i < 4; i++)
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
            for (int i = 0; i < 4; i++)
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
