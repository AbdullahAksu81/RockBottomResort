using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using RockBottom.Core;
using RockBottom.Player;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.UI
{
    /// <summary>
    /// Developer panel (F1 opens and closes it). Cheats and every tunable number in one place, so test conveniences do not need
    /// their own keys. Profiles are edited live; their original values from the start of the session can be restored per profile.
    /// Host-only actions: cheats and the host-side numbers (balance, director). Lighting and supplement values are per window.
    /// </summary>
    public class DevPanel : MonoBehaviour
    {
        public static bool Open;
        public static bool ShowDirector;

        [SerializeField] GameBalanceProfile balanceProfile;
        [SerializeField] DirectorProfile directorProfile;
        [SerializeField] CaveLightingProfile lightingProfile;
        [SerializeField] SupplementProfile supplementProfile;
        [SerializeField] ModifierProfile modifierProfile;

        enum Tab { Cheats, Balance, Director, Light, Visual, Supplements, Activities, Audio, Dummies }
        static readonly string[] TabNames = { "Cheats", "Balance", "Director", "Light", "Visual", "Supplements", "Activities", "Audio", "Dummies" };

        Tab tab;
        Vector2 scroll;
        int target;                       // 0 = all players, 1.. = a specific player in the list
        string status = "";
        GUIStyle label, header, button, field, toggle, title;
        readonly Dictionary<string, string> buffers = new Dictionary<string, string>();
        readonly Dictionary<string, float> sliderMax = new Dictionary<string, float>();
        readonly Dictionary<ScriptableObject, string> snapshots = new Dictionary<ScriptableObject, string>();

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                Open = !Open;
                Cursor.lockState = Open ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = Open;
                if (Open) Snapshot();
            }
        }

        void Snapshot()
        {
            foreach (var so in new ScriptableObject[] { balanceProfile, directorProfile, lightingProfile, supplementProfile, modifierProfile, CaveAmbience.Profile })
                if (so != null && !snapshots.ContainsKey(so)) snapshots[so] = JsonUtility.ToJson(so);
        }

        void Styles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = false };
            header = new GUIStyle(label) { fontSize = 15, fontStyle = FontStyle.Bold };
            header.normal.textColor = new Color(1f, 0.85f, 0.4f);
            title = new GUIStyle(label) { fontSize = 18, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 14 };
            toggle = new GUIStyle(GUI.skin.toggle) { fontSize = 14 };
        }

        void OnGUI()
        {
            if (!Open) return;
            Styles();
            float w = Mathf.Min(620f, Screen.width - 20f);
            var area = new Rect(Screen.width - w - 10f, 10f, w, Screen.height - 20f);
            var prevColor = GUI.color;
            GUI.color = new Color(0.07f, 0.07f, 0.09f, 0.97f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = prevColor;
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 10f, area.y + 8f, area.width - 20f, area.height - 16f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("DEVELOPER PANEL  (F1 closes)", title);
            GUILayout.EndHorizontal();
            tab = (Tab)GUILayout.SelectionGrid((int)tab, TabNames, 4, button);
            scroll = GUILayout.BeginScrollView(scroll);
            switch (tab)
            {
                case Tab.Cheats: DrawCheats(); break;
                case Tab.Balance: DrawProfile(balanceProfile, "Game balance (host-side numbers)"); break;
                case Tab.Director: DrawProfile(directorProfile, "Director (host-side numbers)"); break;
                case Tab.Light: DrawProfile(lightingProfile, "Cave darkness and helmet lamp (this window only)"); break;
                case Tab.Visual: DrawVisual(); break;
                case Tab.Supplements: DrawProfile(supplementProfile, "Spa supplements (this window only)"); break;
                case Tab.Activities: DrawActivities(); break;
                case Tab.Dummies: DrawDummies(); break;
                case Tab.Audio: DrawProfile(CaveAmbience.Profile, "Cave soundscape (this window only)"); GUILayout.Space(6f); GUILayout.Label(CaveAmbience.DebugLine, label); break;
            }
            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status, header);
            GUILayout.EndArea();
        }

        /// <summary>Test dummies: one button per held item and per animation, applied to every dummy in the scene (visual only, on this machine).</summary>
        void DrawDummies()
        {
            var dummies = new List<DummyPlayer>(Roster.Dummies);
            GUILayout.Label("Dummy players (" + dummies.Count + ") - buttons apply to all of them", header);
            var nm = NetworkManager.Singleton;
            bool host = nm != null && nm.IsServer;
            var me = host && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            if (!host) GUILayout.Label("Adding dummies needs the host.", label);
            else
            {
                GUILayout.BeginHorizontal();
                if (Btn("Add dummy (4 m ahead)")) AddDummy(me);
                if (Btn("Remove all")) { foreach (var d in dummies) if (d != null) d.GetComponent<NetworkObject>().Despawn(true); status = "Dummies removed"; }
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (Btn("Stand")) SetDummyMode(DummyPlayer.Mode.Stand);
                if (Btn("Follow me")) SetDummyMode(DummyPlayer.Mode.FollowHost);
                if (Btn("Wander")) SetDummyMode(DummyPlayer.Mode.Wander);
                GUILayout.EndHorizontal();
                if (me != null && Btn("Bring dummies to me")) { int i = 0; foreach (var d in dummies) d.ServerTeleport(me.transform.position + me.transform.forward * (3f + i++ * 1.2f) + Vector3.up * 0.2f); }
            }
            if (dummies.Count == 0) { GUILayout.Label("No dummy yet.", label); return; }
            GUILayout.Label("Held item", header);
            if (Btn("Empty hand")) HoldAll(dummies, GearKind.None);
            foreach (var k in RemoteHoldDriver.AllKinds) if (Btn(Gear.Name(k))) HoldAll(dummies, k);
            GUILayout.Space(6f);
            DrawHoldTuning();
            GUILayout.Label("Animations (loop)", header);
            foreach (var st in AnimTestPanel.States) if (Btn(st)) foreach (var d in dummies) { var a = d.GetComponentInChildren<HazmatAnimDriver>(true); if (a != null) a.Force(st); }
            if (Btn("Back to normal")) foreach (var d in dummies) { var a = d.GetComponentInChildren<HazmatAnimDriver>(true); if (a != null) a.Force("Locomotion"); }
            GUILayout.Label("One-shot (upper body)", header);
            foreach (var tr in AnimTestPanel.Triggers) if (Btn(tr)) foreach (var d in dummies) { var a = d.GetComponentInChildren<HazmatAnimDriver>(true); if (a != null) a.Trigger(tr); }
        }

        GearKind tuneKind = GearKind.None;

        float Slider(string name, float v, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, label, GUILayout.Width(70f));
            float nv = GUILayout.HorizontalSlider(v, min, max);
            GUILayout.Label(nv.ToString("F3", CultureInfo.InvariantCulture), label, GUILayout.Width(52f));
            GUILayout.EndHorizontal();
            return nv;
        }

        /// <summary>Per-item correction of how it sits in a hand: the item picked above, live on the dummies.</summary>
        void DrawHoldTuning()
        {
            if (tuneKind == GearKind.None) { GUILayout.Label("Pick an item above to adjust how it sits in the hand.", label); return; }
            var t = HandHoldTuning.Get(tuneKind);
            GUILayout.Label("Hand fit: " + Gear.Name(tuneKind), header);
            var p = t.pos; var e = t.euler; float sc = t.scale;
            p.x = Slider("Move X", p.x, -0.4f, 0.4f); p.y = Slider("Move Y", p.y, -0.4f, 0.4f); p.z = Slider("Move Z", p.z, -0.4f, 0.4f);
            e.x = Slider("Turn X", e.x, -180f, 180f); e.y = Slider("Turn Y", e.y, -180f, 180f); e.z = Slider("Turn Z", e.z, -180f, 180f);
            sc = Slider("Size", sc, 0.5f, 1.6f);
            if (p != t.pos || e != t.euler || sc != t.scale) { t.pos = p; t.euler = e; t.scale = sc; HandHoldTuning.Touch(); }
            GUILayout.Label("Move: X back of hand, Y thumb side, Z towards the knuckles. Turn pivots in the fist.", label);
            if (Btn("Reset this item")) HandHoldTuning.Reset(tuneKind);
            if (Btn("SAVE all items (Resources/HandSocketTuning.json)")) status = HandHoldTuning.Save();
            GUILayout.Space(6f);
        }

        void AddDummy(NetworkObject me)
        {
            var prefab = Resources.Load<GameObject>("Test/DummyPlayerNet");
            if (prefab == null) { status = "Dummy prefab missing (Resources/Test/DummyPlayerNet)"; return; }
            Vector3 p = me != null ? me.transform.position + me.transform.forward * 4f : Vector3.up;
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore)) p = hit.point;
            var go = Instantiate(prefab, p + Vector3.up * 0.2f, Quaternion.identity);
            go.GetComponent<NetworkObject>().Spawn(true);
            status = "Dummy added";
        }

        void SetDummyMode(DummyPlayer.Mode m) { foreach (var d in Roster.Dummies) d.mode = m; status = "Dummy mode: " + m; }

        void HoldAll(List<DummyPlayer> dummies, GearKind kind)
        {
            tuneKind = kind;
            foreach (var d in dummies)
            {
                var h = d.GetComponent<RemoteHoldDriver>();
                if (h == null) h = d.gameObject.AddComponent<RemoteHoldDriver>();
                h.SetKind(kind);
            }
            status = kind == GearKind.None ? "Dummies: empty hand" : "Dummies hold: " + Gear.Name(kind);
        }

        void DrawActivities()
        {
            var state = DayModifierState.Instance;
            GUILayout.Label("Today's activity (host forces it; all peers apply the numbers below)", header);
            GUILayout.Label("Now: " + (state != null ? DayModifierState.Name(state.Current) : "n/a"), label);
            if (state != null)
            {
                GUILayout.BeginHorizontal();
                foreach (DayModifier m in System.Enum.GetValues(typeof(DayModifier)))
                    if (Btn(m == DayModifier.None ? "None" : DayModifierState.Name(m))) { state.ServerForce(m); status = "Activity: " + DayModifierState.Name(m); }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(8f);
            DrawProfile(modifierProfile, "Activity numbers");
        }

        // ------------------------------------------------------------------ cheats

        List<NetworkObject> Players()
        {
            var list = new List<NetworkObject>();
            var nm = NetworkManager.Singleton;
            if (nm == null) return list;
            foreach (var c in nm.ConnectedClientsList) if (c.PlayerObject != null) list.Add(c.PlayerObject);
            return list;
        }

        List<NetworkObject> Targets(List<NetworkObject> all) => target <= 0 || target > all.Count ? all : new List<NetworkObject> { all[target - 1] };

        bool Btn(string text) => GUILayout.Button(text, button, GUILayout.Height(26f));

        void DrawCheats()
        {
            var nm = NetworkManager.Singleton;
            var local = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;

            GUILayout.Label("This window", header);
            if (local != null)
            {
                var hp = local.GetComponent<PlayerHealth>();
                if (hp != null) hp.GodMode = GUILayout.Toggle(hp.GodMode, "God mode (no damage)", toggle);
            }
            ShowDirector = GUILayout.Toggle(ShowDirector, "Show director state on screen (host)", toggle);
            TestOptions.SafeLobby = GUILayout.Toggle(TestOptions.SafeLobby, "Safe lobby: spiders cannot enter the cabin area (test only)", toggle);

            if (nm == null || !nm.IsServer)
            {
                GUILayout.Space(8f);
                GUILayout.Label("The cheats below need the host. Lighting and Supplements tabs still work here.", label);
                return;
            }

            var all = Players();
            GUILayout.Space(8f);
            GUILayout.Label("Target player", header);
            var names = new List<string> { "All" };
            foreach (var p in all) names.Add("Player " + p.OwnerClientId + (p == local ? " (you)" : ""));
            target = GUILayout.SelectionGrid(Mathf.Clamp(target, 0, names.Count - 1), names.ToArray(), Mathf.Min(names.Count, 4), button);

            GUILayout.Space(6f);
            GUILayout.Label("Player", header);
            GUILayout.BeginHorizontal();
            if (Btn("+$100")) { foreach (var p in Targets(all)) p.GetComponent<PlayerLedger>().Money.Value += 100; status = "Gave $100"; }
            if (Btn("Clear unpaid flag")) { foreach (var p in Targets(all)) p.GetComponent<PlayerLedger>().Unpaid.Value = false; status = "Unpaid flag cleared"; }
            if (Btn("Complete order list")) { foreach (var p in Targets(all)) CompleteList(p.GetComponent<PlayerInventory>()); status = "Order list filled"; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Btn("Refill health, energy, lamp")) { foreach (var p in Targets(all)) { p.GetComponent<PlayerHealth>().ServerReset(); p.GetComponent<PlayerEnergy>().ServerReset(); } status = "Refilled"; }
            if (Btn("Revive")) { foreach (var p in Targets(all)) p.GetComponent<PlayerHealth>().ServerRevive(); status = "Revived downed players"; }
            if (Btn("Hallucination")) { foreach (var p in Targets(all)) { var h = p.GetComponent<PlayerHallucination>(); if (h != null) h.TriggerRpc(35f); } status = "Hallucination started"; }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Team and day", header);
            var prog = CaveProgress.Instance;
            var clock = DayClock.Instance;
            GUILayout.BeginHorizontal();
            if (Btn("Floor parts: all") && prog != null) { prog.ServerDebugPartsAll(); status = "Floor part list delivered"; }
            if (Btn("Complete cave (evening: wrap-up)") && prog != null)
            {
                if (clock.DayOver.Value) { prog.ServerDebugComplete(); DayManager.Instance.RequestNextDay(); status = "Cave wrap-up started"; }
                else status = "Only in the evening";
            }
            if (Btn("Floor parts: all but one") && prog != null) { prog.ServerDebugPartsAlmost(); status = "One part missing"; }
            if (Btn("Skip to 18:00") && clock != null) { if (clock.Running) { clock.ServerForceDayEnd(); status = "Skipped to 18:00"; } else status = "The cave day is not running"; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Btn("Force descent (morning)") && clock != null && CabinController.Instance != null)
            { if (!clock.Started.Value && !clock.DayOver.Value) { CabinController.Instance.ServerRequestDescend(true, nm.LocalClientId); status = "Descending"; } else status = "Only in the morning"; }
            if (Btn("Next morning (evening)") && clock != null && DayManager.Instance != null)
            { if (clock.DayOver.Value) { DayManager.Instance.RequestNextDay(); status = "Next morning"; } else status = "Only in the evening"; }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Cave layout", header);
            GUILayout.BeginHorizontal();
            if (Btn(CaveGenerator.ModularFloors ? "Floor 1: MODULAR (on)" : "Floor 1: hand-baked (on)"))
            {
                CaveGenerator.ModularFloors = !CaveGenerator.ModularFloors;
                status = CaveGenerator.ModularFloors ? "Floor 1 will be built from room templates at the next descent" : "Floor 1 uses the hand-baked cave at the next descent";
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Spawn (in front of you, cave day only)", header);
            GUILayout.BeginHorizontal();
            if (Btn("Large part")) Spawn(local, clock, true);
            if (Btn("Spider")) Spawn(local, clock, false);
            if (Btn("Lost item"))
            {
                if (local == null || SampleSpawner.Instance == null || !NetworkManager.Singleton.IsServer) status = "Host only";
                else
                {
                    var rnd = new System.Random();
                    int idx = CollectibleCatalog.Roll(rnd, rnd.Next(1, 6), false, null);
                    var spot = local.transform.position + local.transform.forward * 2.5f;
                    if (Physics.Raycast(spot + Vector3.up * 2f, Vector3.down, out var gh, 6f, ~0, QueryTriggerInteraction.Ignore)) spot = gh.point;
                    SampleSpawner.Instance.SpawnCollectibleAt(idx, spot);
                    status = "Lost item: " + CollectibleCatalog.All[idx].Name + " ($" + CollectibleCatalog.All[idx].Value + ")";
                }
            }
            if (Btn("Animatör"))
            {
                status = AnimatorEvent.Instance != null && AnimatorEvent.Instance.ServerBegin() ? "Animatör event started" : "Animatör could not start (host only, cave day, not already running)";
            }
            if (Btn("Cast lineup")) status = local == null ? "No local player" : RockBottom.Dev.CastLineup.Toggle(local.transform);
            if (Btn("Bellboy"))
            {
                if (local == null || clock == null || !clock.Running || SampleSpawner.Instance == null) status = "Only during the cave day";
                else { SampleSpawner.Instance.SpawnBellboyAt(local.transform.position + local.transform.forward * 12f); status = "Bellboy spawned (12 m ahead)"; }
            }
            GUILayout.EndHorizontal();

            // Monsters added through MonsterRegistry (everything except the two buttons above) show up here by themselves.
            GUILayout.BeginHorizontal();
            int shown = 0;
            foreach (var def in RockBottom.Monsters.MonsterRegistry.All)
            {
                if (def.id == "spider" || def.id == "bellboy") continue;
                if (shown > 0 && shown % 4 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                shown++;
                if (Btn(def.label))
                {
                    if (local == null || clock == null || !clock.Running) status = "Only during the cave day";
                    else if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) status = "Host only";
                    else { RockBottom.Monsters.MonsterRegistry.Spawn(def.id, local.transform.position + local.transform.forward * 10f); status = def.label + " spawned (10 m ahead)"; }
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Weapons / flashlight (host): put in the selected hotbar slot", header);
            var wHotbar = local != null ? local.GetComponent<PlayerHotbar>() : null;
            GUILayout.Label("In hand: " + (wHotbar == null ? "-" : wHotbar.SelectedKind == GearKind.None ? "Fists (empty slot)" : Gear.Name(wHotbar.SelectedKind)), label);
            GUILayout.BeginHorizontal();
            if (Btn("Fists")) GiveWeapon(local, GearKind.None);
            foreach (var wk in new[] { GearKind.Pickaxe, GearKind.Bat, GearKind.Shovel, GearKind.Mop, GearKind.Vacuum, GearKind.Flashlight, GearKind.Walkie, GearKind.Revolver, GearKind.Sawnoff, GearKind.Medkit, GearKind.PillBottle })
                if (Btn(Gear.Name(wk))) GiveWeapon(local, wk);
            GUILayout.EndHorizontal();

            if (Director.Instance != null)
            {
                GUILayout.Space(6f);
                GUILayout.Label("Director", header);
                GUILayout.Label(Director.Instance.DebugText.Replace("  ", "\n"), label);
            }
        }

        /// <summary>Replaces whatever is in the selected hotbar slot with the weapon (None = empty hand, so the fists).</summary>
        void GiveWeapon(NetworkObject local, GearKind kind)
        {
            if (local == null) { status = "No local player"; return; }
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) { status = "Host only"; return; }
            var hb = local.GetComponent<PlayerHotbar>();
            if (hb == null || hb.Items.Count < PlayerHotbar.Slots) { status = "No hotbar"; return; }
            int slot = Mathf.Clamp(hb.Selected.Value, 0, PlayerHotbar.Slots - 1);
            hb.Items[slot] = kind == GearKind.None ? new GearSlot() : new GearSlot { kind = (byte)kind, count = 1, ammo = (byte)Gear.Capacity(kind) };
            status = kind == GearKind.None ? "Slot " + (slot + 1) + " emptied (fists)" : Gear.Name(kind) + " in slot " + (slot + 1);
        }

        void CompleteList(PlayerInventory inv)
        {
            if (inv == null) return;
            int m = inv.OrderMoss.Value - inv.Moss.Value, c = inv.OrderCrystal.Value - inv.Crystal.Value;
            if (m > 0) inv.ServerAdd(ItemType.Moss, m);
            if (c > 0) inv.ServerAdd(ItemType.Crystal, c);
        }

        void Spawn(NetworkObject local, DayClock clock, bool part)
        {
            if (local == null || clock == null || !clock.Running || SampleSpawner.Instance == null) { status = "Only during the cave day"; return; }
            var pos = local.transform.position + local.transform.forward * (part ? 3f : 8f);
            if (part) SampleSpawner.Instance.SpawnPartAt(PartKind.Shaft, pos); else SampleSpawner.Instance.SpawnSpiderAt(pos);
            status = part ? "Shaft spawned" : "Spider spawned";
        }

        // ------------------------------------------------------------------ visual look (PS1 / Lethal Company)

        void DrawVisual()
        {
            GUILayout.Label("Visual look (this window only)", title);
            var c = PS1LookController.Instance;
            if (c == null) { GUILayout.Label("(PS1LookController is not running)", label); return; }

            PS1LookController.Enabled = GUILayout.Toggle(PS1LookController.Enabled, "  Look on  (F3 also toggles)", toggle);
            PS1LookController.CaveLookInHotel = GUILayout.Toggle(PS1LookController.CaveLookInHotel, "  Cave look in the hotel / lobby  (saved)", toggle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Hotel light amount (lamps + ambient)", label, GUILayout.Width(230f));
            float hl = Sld("visual.hotellight", RockBottom.World.Hotel.LightScale, 0f, 3f);
            if (!Mathf.Approximately(hl, RockBottom.World.Hotel.LightScale)) RockBottom.World.Hotel.LightScale = hl;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Preview look", label, GUILayout.Width(230f));
            c.force = (PS1LookController.ForceLook)GUILayout.SelectionGrid((int)c.force, new[] { "Auto", "Hotel", "Cave" }, 3, button);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Blend speed", label, GUILayout.Width(230f));
            c.blendSpeed = Sld("visual.blend", c.blendSpeed, 0.1f, 10f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Scene fog multiplier", label, GUILayout.Width(230f));
            CaveLighting.FogScale = Sld("visual.fogscale", CaveLighting.FogScale, 0f, 3f);
            GUILayout.EndHorizontal();

            if (Btn("Reset visuals to the values from the start of this session")) { c.ResetToDefaults(); buffers.Clear(); status = "Visuals reset"; }
            if (Btn("Copy both looks as C# code to the clipboard (paste into PS1LookController.cs to keep them)"))
            {
                GUIUtility.systemCopyBuffer = c.ToCode();
                status = "Copied to clipboard";
            }
            c.hotel = DrawLook("HOTEL look  (Machine Party)", "hotel", c.hotel);
            c.cave = DrawLook("CAVE look  (Lethal Company)", "cave", c.cave);
        }

        float Sld(string id, float v, float min, float max)
        {
            float nv = GUILayout.HorizontalSlider(Mathf.Clamp(v, min, max), min, max, GUILayout.Width(190f));
            if (Mathf.Abs(nv - Mathf.Clamp(v, min, max)) < 1e-6f) nv = v;
            return Text(id, nv);
        }

        PS1LookController.Look DrawLook(string heading, string prefix, PS1LookController.Look look)
        {
            GUILayout.Space(12f);
            GUILayout.Label(heading, title);
            object boxed = look;
            foreach (var f in typeof(PS1LookController.Look).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var h = f.GetCustomAttribute<HeaderAttribute>();
                if (h != null) { GUILayout.Space(8f); GUILayout.Label(h.header, header); }
                string id = prefix + "." + f.Name;
                GUILayout.BeginHorizontal();
                GUILayout.Label(Nice(f.Name), label, GUILayout.Width(230f));
                if (f.FieldType == typeof(float))
                {
                    float v = (float)f.GetValue(boxed);
                    float nv = Slider(id, v, f);
                    if (!Mathf.Approximately(nv, v)) f.SetValue(boxed, nv);
                }
                else if (f.FieldType == typeof(Color))
                {
                    var v = (Color)f.GetValue(boxed);
                    v.r = Text(id + ".r", v.r); v.g = Text(id + ".g", v.g); v.b = Text(id + ".b", v.b); v.a = Text(id + ".a", v.a);
                    f.SetValue(boxed, v);
                }
                GUILayout.EndHorizontal();
            }
            return (PS1LookController.Look)boxed;
        }

        // ------------------------------------------------------------------ generic profile editor

        void DrawProfile(ScriptableObject so, string heading)
        {
            GUILayout.Label(heading, title);
            if (so == null) { GUILayout.Label("(no profile assigned)", label); return; }
            if (!(NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer) && (so is GameBalanceProfile || so is DirectorProfile))
                GUILayout.Label("These numbers only matter on the host.", label);
            if (snapshots.TryGetValue(so, out var snap) && Btn("Reset this tab to the values from the start of this session"))
            {
                JsonUtility.FromJsonOverwrite(snap, so);
                buffers.Clear();
                status = "Restored " + so.name;
            }
            foreach (var f in so.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var h = f.GetCustomAttribute<HeaderAttribute>();
                if (h != null) { GUILayout.Space(8f); GUILayout.Label(h.header, header); }
                DrawField(so, f);
            }
        }

        void DrawField(ScriptableObject so, FieldInfo f)
        {
            string id = so.name + "." + f.Name;
            var tip = f.GetCustomAttribute<TooltipAttribute>();
            var content = new GUIContent(Nice(f.Name), tip != null ? tip.tooltip : "");
            GUILayout.BeginHorizontal();
            GUILayout.Label(content, label, GUILayout.Width(230f));
            if (f.FieldType == typeof(float))
            {
                float v = (float)f.GetValue(so);
                float nv = Slider(id, v, f);
                if (!Mathf.Approximately(nv, v)) f.SetValue(so, nv);
            }
            else if (f.FieldType == typeof(int))
            {
                int v = (int)f.GetValue(so);
                int nv = Mathf.RoundToInt(Slider(id, v, f));
                if (nv != v) f.SetValue(so, nv);
            }
            else if (f.FieldType == typeof(bool))
            {
                bool v = (bool)f.GetValue(so);
                bool nv = GUILayout.Toggle(v, "", toggle);
                if (nv != v) f.SetValue(so, nv);
            }
            else if (f.FieldType == typeof(Vector2))
            {
                var v = (Vector2)f.GetValue(so);
                v.x = Text(id + ".x", v.x); v.y = Text(id + ".y", v.y);
                f.SetValue(so, v);
            }
            else if (f.FieldType == typeof(Color))
            {
                var v = (Color)f.GetValue(so);
                v.r = Text(id + ".r", v.r); v.g = Text(id + ".g", v.g); v.b = Text(id + ".b", v.b);
                f.SetValue(so, v);
            }
            GUILayout.EndHorizontal();
        }

        float Slider(string id, float value, FieldInfo f)
        {
            var range = f.GetCustomAttribute<RangeAttribute>();
            if (!sliderMax.TryGetValue(id, out float max))
                sliderMax[id] = max = range != null ? range.max : Mathf.Max(1f, Mathf.Abs(value) * 3f);
            float min = range != null ? range.min : 0f;
            float nv = GUILayout.HorizontalSlider(Mathf.Clamp(value, min, max), min, max, GUILayout.Width(190f));
            if (Mathf.Abs(nv - Mathf.Clamp(value, min, max)) < 1e-6f) nv = value; // untouched: keep exact (also values outside the slider range)
            return Text(id, nv);
        }

        /// <summary>Numeric text field with its own edit buffer, so typing "0." does not get reformatted under the cursor.</summary>
        float Text(string id, float value)
        {
            GUI.SetNextControlName(id);
            bool focused = GUI.GetNameOfFocusedControl() == id;
            string cur = focused && buffers.TryGetValue(id, out var b) ? b : value.ToString("0.####", CultureInfo.InvariantCulture);
            string ns = GUILayout.TextField(cur, field, GUILayout.Width(66f));
            if (ns != cur)
            {
                buffers[id] = ns;
                if (float.TryParse(ns, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)) return parsed;
            }
            return value;
        }

        static string Nice(string name)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (i == 0) sb.Append(char.ToUpper(c));
                else if (char.IsUpper(c)) sb.Append(' ').Append(char.ToLower(c));
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
