using RockBottom.Core;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// One elevator cabin (greybox, built at runtime so every peer gets the same geometry). Two exist: one in the hotel lobby,
    /// one in the cave's first room. Same interior, same orientation, so a player's place inside is kept when the
    /// cabin "travels" (the teleport happens while the doors are shut). Single exit, 3 m wide, on the -Z side.
    /// Inside the back wall: a floor lever, a button and a panel showing the floor.
    /// </summary>
    public class Cabin : MonoBehaviour
    {
        public static Cabin Hotel { get; private set; }
        public static Cabin Cave { get; private set; }

        public const float HalfWidth = 2f, HalfDepth = 2.5f, Height = 3.2f, DoorHalf = 1.5f, DoorHeight = 2.6f;

        [SerializeField] bool inHotel = true;
        [SerializeField] Material wallMat, floorMat, doorMat, trimMat, leverMat, buttonMat, panelMat;

        Transform doorL, doorR, leverHandle, buttonCap;
        Collider doorLCol, doorRCol;
        TextMesh panelText;
        Renderer buttonRenderer;
        float closed; // 0 open .. 1 closed
        bool doorSoundInit, lastWanted;
        public bool InHotel => inHotel;
        public Vector3 Center => transform.position;

        void Awake()
        {
            if (inHotel) Hotel = this; else { Cave = this; BuildBasket(); }
            if (RockBottom.World.Hotel.UseImported) BuildImported(); else Build();
        }

        void OnDestroy() { if (Hotel == this) Hotel = null; if (Cave == this) Cave = null; }

        /// <summary>The lost-and-found basket stands beside the cave cabin (GDD 3.28).</summary>
        void BuildBasket()
        {
            var go = new GameObject("LostItemBasket");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = LostItemBasket.CabinOffset;
            go.AddComponent<LostItemBasket>();
        }

        /// <summary>Inside the cabin's footprint. <paramref name="margin"/> pulls the edge in (use ~0.5 to mean "well inside, clear of the doors").</summary>
        public bool Contains(Vector3 world, float margin = 0f)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            return Mathf.Abs(l.x) <= HalfWidth - margin && Mathf.Abs(l.z) <= HalfDepth - margin && l.y > -0.6f && l.y < Height;
        }

        public Vector3 Interior(int slot) =>
            transform.position + new Vector3(-1.2f + (slot % 4) * 0.8f, 0.1f, -0.6f + (slot / 4) * 0.8f);

        // ---------------- build ----------------

        GameObject Box(string name, Vector3 localCenter, Vector3 size, Material mat, bool collider = true, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = localCenter;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        void Build()
        {
            const float t = 0.15f;
            float w = HalfWidth, d = HalfDepth;
            Box("Floor", new Vector3(0f, -0.05f, 0f), new Vector3(w * 2f + 0.3f, 0.2f, d * 2f + 0.3f), floorMat);
            Box("Ceiling", new Vector3(0f, Height + 0.075f, 0f), new Vector3(w * 2f + 0.3f, 0.15f, d * 2f + 0.3f), wallMat);
            Box("WallL", new Vector3(-w - t / 2f, Height / 2f, 0f), new Vector3(t, Height, d * 2f + 0.3f), wallMat);
            Box("WallR", new Vector3(w + t / 2f, Height / 2f, 0f), new Vector3(t, Height, d * 2f + 0.3f), wallMat);
            Box("WallBack", new Vector3(0f, Height / 2f, d + t / 2f), new Vector3(w * 2f + 0.3f, Height, t), wallMat);
            // front: two jambs and a lintel leave a 3 m opening
            float jamb = w - DoorHalf;
            Box("JambL", new Vector3(-(DoorHalf + jamb / 2f), Height / 2f, -d - t / 2f), new Vector3(jamb + t, Height, t), trimMat);
            Box("JambR", new Vector3(DoorHalf + jamb / 2f, Height / 2f, -d - t / 2f), new Vector3(jamb + t, Height, t), trimMat);
            Box("Lintel", new Vector3(0f, DoorHeight + (Height - DoorHeight) / 2f, -d - t / 2f), new Vector3(DoorHalf * 2f, Height - DoorHeight, t), trimMat);

            // sliding doors, just in front of the jambs
            var dl = Box("DoorL", new Vector3(-DoorHalf / 2f, DoorHeight / 2f + 0.05f, -d - t - 0.05f), new Vector3(DoorHalf, DoorHeight, 0.08f), doorMat);
            var dr = Box("DoorR", new Vector3(DoorHalf / 2f, DoorHeight / 2f + 0.05f, -d - t - 0.05f), new Vector3(DoorHalf, DoorHeight, 0.08f), doorMat);
            doorL = dl.transform; doorR = dr.transform;
            doorLCol = dl.GetComponent<Collider>(); doorRCol = dr.GetComponent<Collider>();

            // control wall: panel, lever, button
            Box("PanelFrame", new Vector3(0f, 2.15f, d - 0.03f), new Vector3(2.3f, 1.0f, 0.06f), panelMat, false);
            var tmGo = new GameObject("PanelText");
            tmGo.transform.SetParent(transform, false);
            tmGo.transform.localPosition = new Vector3(0f, 2.15f, d - 0.08f);
            panelText = tmGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) { panelText.font = font; tmGo.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
            panelText.anchor = TextAnchor.MiddleCenter;
            panelText.alignment = TextAlignment.Center;
            panelText.characterSize = 0.034f;
            panelText.fontSize = 48;
            panelText.color = new Color(1f, 0.85f, 0.4f);

            Box("LeverPlate", new Vector3(-1.2f, 1.25f, d - 0.03f), new Vector3(0.34f, 0.7f, 0.06f), trimMat, false);
            var pivot = new GameObject("LeverPivot").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(-1.2f, 1.25f, d - 0.12f);
            leverHandle = pivot;
            var stick = Box("LeverStick", new Vector3(0f, 0.22f, 0f), new Vector3(0.07f, 0.44f, 0.07f), trimMat, false, pivot);
            Box("LeverKnob", new Vector3(0f, 0.46f, 0f), new Vector3(0.16f, 0.16f, 0.16f), leverMat, false, pivot);
            var leverHit = Box("LeverHit", new Vector3(-1.2f, 1.35f, d - 0.3f), new Vector3(0.7f, 1.0f, 0.5f), null, true);
            Destroy(leverHit.GetComponent<Renderer>());
            var li = leverHit.AddComponent<CabinInteractable>(); li.part = CabinPart.Lever; li.inHotel = inHotel;

            Box("ButtonPlate", new Vector3(1.2f, 1.25f, d - 0.03f), new Vector3(0.34f, 0.34f, 0.06f), trimMat, false);
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "ButtonCap";
            Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(transform, false);
            cap.transform.localPosition = new Vector3(1.2f, 1.25f, d - 0.12f);
            cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            cap.transform.localScale = new Vector3(0.22f, 0.04f, 0.22f);
            buttonRenderer = cap.GetComponent<Renderer>();
            if (buttonMat != null) buttonRenderer.sharedMaterial = buttonMat;
            buttonCap = cap.transform;
            var buttonHit = Box("ButtonHit", new Vector3(1.2f, 1.25f, d - 0.3f), new Vector3(0.6f, 0.6f, 0.5f), null, true);
            Destroy(buttonHit.GetComponent<Renderer>());
            var bi = buttonHit.AddComponent<CabinInteractable>(); bi.part = CabinPart.Button; bi.inHotel = inHotel;

            var lightGo = new GameObject("CabinLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, Height - 0.4f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 8f;
            light.intensity = 1.6f;
            light.color = new Color(1f, 0.93f, 0.8f);
        }


        // ---------------- Blender'dan aktarılan kabin (GDD 3.32): otelde ve mağarada aynı model ----------------
        // Duvarlar, zemin, tavan, kapılar ve düğme paneli Resources/Hotel/CabinImported prefab'ından gelir; burada yalnızca mantık var:
        // kapı çarpıştırıcıları, kapıların kayması, düğme etkileşimleri ve renkleri, kat göstergesi. Mağarada kabinin önüne çelik duvar plakası konur.
        bool imported, impBound;
        Transform modelRoot, impDoorL, impDoorR; Vector3 impClosedL, impClosedR;
        BoxCollider impColL, impColR;
        struct ImpBtn { public Renderer r; public int floor; public CabinPart part; }
        readonly System.Collections.Generic.List<ImpBtn> impBtns = new System.Collections.Generic.List<ImpBtn>();

        void BuildImported()
        {
            imported = true;
            var prefab = Resources.Load<GameObject>("Hotel/CabinImported");
            if (prefab != null)
            {
                var go = Instantiate(prefab, transform); go.name = "CabinModel"; modelRoot = go.transform;
                modelRoot.SetPositionAndRotation(transform.position + HotelLayout.CabinRootOffset, Quaternion.Euler(0f, HotelLayout.RootYaw, 0f));
                if (inHotel) RockBottom.World.Hotel.RegisterLights(go);
            }
            else Debug.LogError("Cabin: Resources/Hotel/CabinImported.prefab yok (menü: Hotel > Build Game Prefab)");
            if (!inHotel)
            {
                var frame = Resources.Load<GameObject>("Hotel/CaveFrameImported");
                if (frame != null)
                {
                    var fg = Instantiate(frame, transform); fg.name = "CabinFrame";
                    fg.transform.SetPositionAndRotation(transform.position + HotelLayout.CabinRootOffset, Quaternion.Euler(0f, HotelLayout.RootYaw, 0f));
                }
            }
            // kapıları kapatan görünmez çarpıştırıcılar (kapı düzlemi kabin ön yüzünün 0,18 m önünde)
            BoxCollider Blocker(string n, float cx)
            {
                var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(cx, DoorHeight / 2f, -HalfDepth - 0.18f);
                var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(DoorHalf, DoorHeight, 0.16f); return bc;
            }
            impColL = Blocker("DoorBlockL", -DoorHalf / 2f); impColR = Blocker("DoorBlockR", DoorHalf / 2f);
            // kat göstergesi: arka duvarda siyah panel ve yazı
            Box("PanelFrame", new Vector3(0f, 2.3f, HalfDepth - 0.04f), new Vector3(2.3f, 0.95f, 0.04f), panelMat, false);
            var tmGo = new GameObject("PanelText");
            tmGo.transform.SetParent(transform, false);
            tmGo.transform.localPosition = new Vector3(0f, 2.3f, HalfDepth - 0.07f);
            panelText = tmGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) { panelText.font = font; tmGo.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
            panelText.anchor = TextAnchor.MiddleCenter; panelText.alignment = TextAlignment.Center;
            panelText.characterSize = 0.034f; panelText.fontSize = 48; panelText.color = new Color(1f, 0.85f, 0.4f);
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        void TryBindImported()
        {
            if (modelRoot == null) return;
            var l = FindDeep(modelRoot, "Elev_Door_0"); var r = FindDeep(modelRoot, "Elev_Door_1");
            if (l == null || r == null) return;
            impDoorL = l; impDoorR = r; impClosedL = impDoorL.position; impClosedR = impDoorR.position;
            string[] names = { "Elev_Btn_L", "Elev_Btn_m1", "Elev_Btn_m2", "Elev_Btn_m3", "Elev_Btn_m4", "Elev_Btn_m5", "Elev_Btn_Alarm" };
            for (int i = 0; i < names.Length; i++)
            {
                var g = FindDeep(modelRoot, names[i]); if (g == null) continue;
                var rend = g.GetComponent<Renderer>(); var mf = g.GetComponent<MeshFilter>();
                if (rend == null || mf == null) continue;
                // hotel: L / floors / alarm; cave: the L button holds the elevator (the only working button), floors only show where you are
                CabinPart part = i == 0 ? (inHotel ? CabinPart.LobbyButton : CabinPart.Button) : (i == names.Length - 1 ? CabinPart.AlarmButton : CabinPart.FloorButton);
                bool interactive = inHotel || part == CabinPart.Button || part == CabinPart.AlarmButton;
                if (interactive)
                {
                    var bc = g.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size + Vector3.one * 0.05f;
                    var ci = g.gameObject.AddComponent<CabinInteractable>(); ci.inHotel = inHotel; ci.part = part; ci.room = (part == CabinPart.FloorButton) ? i : 0;   // 'room' carries the floor number
                }
                rend.material = new Material(rend.sharedMaterial);                          // own copy: colours change at runtime
                impBtns.Add(new ImpBtn { r = rend, floor = (part == CabinPart.FloorButton) ? i : 0, part = part });
            }
            impBound = true;
        }

        static void SetBtn(Renderer r, Color c, float glow)
        {
            var m = r.material; c.a = 0.85f; m.SetFloat("_Smoothness", 0.3f);
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b) * glow);
        }

        void UpdateImported(CaveProgress prog, bool busy)
        {
            if (!impBound) { TryBindImported(); if (!impBound) return; }
            float slide = (1f - closed) * (DoorHalf + 0.15f);                                // slides into the wall thickness (hidden by the walls)
            impDoorL.position = impClosedL - transform.right * slide;
            impDoorR.position = impClosedR + transform.right * slide;
            bool solid = closed > 0.05f; impColL.enabled = solid; impColR.enabled = solid;
            var green = new Color(0.10f, 0.85f, 0.20f); var red = new Color(0.90f, 0.08f, 0.06f); var amber = new Color(0.70f, 0.50f, 0.03f);
            var clock = DayClock.Instance;
            bool caveOpen = !inHotel && clock != null && clock.ElevatorOpen.Value && !clock.DayOver.Value;
            foreach (var b in impBtns)
            {
                if (b.part == CabinPart.LobbyButton) { SetBtn(b.r, green, 0.5f); continue; }
                if (b.part == CabinPart.Button) { SetBtn(b.r, caveOpen ? green : amber, caveOpen ? 0.8f + 0.4f * Mathf.Sin(Time.time * 4f) : 0.25f); continue; }
                if (b.part == CabinPart.AlarmButton) { SetBtn(b.r, amber, 0.3f); continue; }
                bool open = inHotel ? (prog != null && b.floor <= prog.OpenFloors.Value) : (prog != null && b.floor == prog.Floor.Value);
                bool sel = prog != null && open && (inHotel ? b.floor == prog.SelectedFloor.Value : true);
                float glow = open ? (sel ? 1.3f + 0.5f * Mathf.Sin(Time.time * 6f) : 0.55f) : 0.4f;
                if (busy) glow *= 0.4f;
                SetBtn(b.r, open ? green : red, glow);
            }
        }

        // ---------------- runtime ----------------

        void Update()
        {
            var ctl = CabinController.Instance;
            bool wantClosed = ctl != null ? ctl.DoorsClosed(inHotel) : !inHotel;
            if (ctl != null && ctl.IsSpawned)
            {
                // Door sound follows the networked door state, so every peer hears the same thing (first read only syncs, no sound).
                if (!doorSoundInit) { doorSoundInit = true; lastWanted = wantClosed; }
                else if (wantClosed != lastWanted)
                {
                    lastWanted = wantClosed;
                    ElevatorAudio.PlayDoor(transform.TransformPoint(new Vector3(0f, 1.3f, -HalfDepth)), wantClosed);
                }
            }
            closed = Mathf.MoveTowards(closed, wantClosed ? 1f : 0f, Time.deltaTime / 0.9f);
            if (doorL != null)
            {
                float slide = (1f - closed) * DoorHalf; // how far each door has slid outwards
                doorL.localPosition = new Vector3(-DoorHalf / 2f - slide, doorL.localPosition.y, doorL.localPosition.z);
                doorR.localPosition = new Vector3(DoorHalf / 2f + slide, doorR.localPosition.y, doorR.localPosition.z);
                bool solid = closed > 0.05f;
                doorLCol.enabled = solid; doorRCol.enabled = solid;
            }

            var prog = CaveProgress.Instance;
            if (imported) UpdateImported(prog, ctl != null && ctl.Busy.Value);
            if (panelText != null) panelText.text = PanelString(ctl, prog);
            if (leverHandle != null && prog != null)
            {
                float f = prog.OpenFloors.Value <= 1 ? 0.5f : (prog.SelectedFloor.Value - 1f) / (prog.OpenFloors.Value - 1f);
                float target = inHotel ? Mathf.Lerp(-35f, 35f, f) : 0f;
                var cur = leverHandle.localRotation;
                leverHandle.localRotation = Quaternion.Slerp(cur, Quaternion.Euler(0f, 0f, target), Time.deltaTime * 8f);
            }
            if (buttonRenderer != null && ctl != null)
            {
                bool lit = ctl.Busy.Value;
                buttonRenderer.material.color = lit ? new Color(0.95f, 0.25f, 0.2f) : new Color(0.3f, 0.85f, 0.35f);
                float press = lit ? 0.02f : 0.05f;
                buttonCap.localScale = new Vector3(0.22f, press, 0.22f);
            }
        }

        string PanelString(CabinController ctl, CaveProgress prog)
        {
            if (prog == null) return "";
            var clock = DayClock.Instance;
            if (ctl != null && ctl.Riding.Value)
                return ctl.RideDown.Value ? "DESCENDING\n..." : "ASCENDING\n...";
            if (inHotel)
            {
                bool morning = clock != null && !clock.Started.Value && !clock.DayOver.Value;
                if (morning)
                    return $"DESTINATION\nCAVE {prog.Cave.Value}  FLOOR {prog.SelectedFloor.Value}/{CaveProgress.FloorsPerCave}\n(open to {prog.OpenFloors.Value})";
                return "LOBBY\nWELCOME BACK";
            }
            return $"CAVE {prog.Cave.Value}\nFLOOR {prog.Floor.Value}/{CaveProgress.FloorsPerCave}\nUP ONLY";
        }
    }
}
