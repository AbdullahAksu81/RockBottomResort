using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>Things that live on the hotbar. Samples (moss, crystal) and mechanical parts are NOT gear: they stay counters.</summary>
    public enum GearKind : byte { None = 0, Pickaxe = 1, GlowStick = 2, LampBattery = 3, GranolaBar = 4, LunchTray = 5, Bat = 6, Shovel = 7, Mop = 8, Vacuum = 9, Flashlight = 10, Walkie = 11, Revolver = 12, Sawnoff = 13, Medkit = 14, PillBottle = 15 }

    public struct GearSlot : INetworkSerializable, IEquatable<GearSlot>
    {
        public byte kind;
        public byte count;
        public byte ammo;   // rounds loaded in a gun (revolver 6, sawn-off 2); 0 for everything else
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref kind);
            serializer.SerializeValue(ref count);
            serializer.SerializeValue(ref ammo);
        }
        public bool Equals(GearSlot other) => kind == other.kind && count == other.count && ammo == other.ammo;
    }

    public static class Gear
    {
        public static string Name(GearKind k)
        {
            switch (k)
            {
                case GearKind.Pickaxe: return "Pickaxe";
                case GearKind.GlowStick: return "Glow Stick";
                case GearKind.LampBattery: return "Spare Lamp Battery";
                case GearKind.GranolaBar: return "Granola Bar";
                case GearKind.LunchTray: return "Resort Lunch Tray";
                case GearKind.Bat: return "Baseball Bat";
                case GearKind.Shovel: return "Shovel";
                case GearKind.Mop: return "Mop";
                case GearKind.Vacuum: return "Vacuum Wand";
                case GearKind.Flashlight: return "Flashlight";
                case GearKind.Walkie: return "Walkie-Talkie";
                case GearKind.Revolver: return "Revolver";
                case GearKind.Sawnoff: return "Sawn-off Shotgun";
                case GearKind.Medkit: return "Medkit";
                case GearKind.PillBottle: return "Pill Bottle";
                default: return "";
            }
        }
        /// <summary>Melee weapons (and the pickaxe): one per slot, swing with the left click.</summary>
        /// <summary>Firearms: held in one hand, no melee swing (the shooting comes with the fire system).</summary>
        public static bool IsGun(GearKind k) => k == GearKind.Revolver || k == GearKind.Sawnoff;
        public static bool IsWeapon(GearKind k) => k == GearKind.Pickaxe || k == GearKind.Bat || k == GearKind.Shovel || k == GearKind.Mop || k == GearKind.Vacuum || IsGun(k);
        public static string ShortName(GearKind k) => k == GearKind.LampBattery ? "Battery" : k == GearKind.LunchTray ? "Lunch Tray" : Name(k);
        /// <summary>Rounds a gun holds when full: the revolver 6, the sawn-off 2.</summary>
        public static int Capacity(GearKind k) => k == GearKind.Revolver ? 6 : k == GearKind.Sawnoff ? 2 : 0;
        /// <summary>Most spare rounds a guest can carry for this gun (Balance).</summary>
        public static int ReserveMax(GearKind k) => k == GearKind.Revolver ? RockBottom.Core.Balance.P.reserveMaxRevolver : k == GearKind.Sawnoff ? RockBottom.Core.Balance.P.reserveMaxSawnoff : 0;
        /// <summary>Spare rounds one ammo prize from the slot machines gives.</summary>
        public static int AmmoPerPrize(GearKind k) => k == GearKind.Revolver ? RockBottom.Core.Balance.P.ammoPerRevolverPrize : k == GearKind.Sawnoff ? RockBottom.Core.Balance.P.ammoPerSawnoffPrize : 0;
        public static int MaxStack(GearKind k)
        {
            switch (k)
            {
                case GearKind.GlowStick: return 5;
                case GearKind.LampBattery: return 2;
                case GearKind.GranolaBar: return 3;
                case GearKind.LunchTray: return 2;
                default: return 1;
            }
        }
        /// <summary>Minibar prices (GDD 3.20). 0 = not sold.</summary>
        public static int Price(GearKind k)
        {
            var b = RockBottom.Core.Balance.P;
            switch (k)
            {
                case GearKind.LampBattery: return b.priceLampBattery;
                case GearKind.GlowStick: return b.priceGlowStick;
                case GearKind.GranolaBar: return b.priceGranolaBar;
                case GearKind.LunchTray: return b.priceLunchTray;
                default: return 0;
            }
        }
        public static string Blurb(GearKind k)
        {
            switch (k)
            {
                case GearKind.LampBattery: return "refills your lamp";
                case GearKind.GlowStick: return "repels spiders";
                case GearKind.GranolaBar: return $"+{RockBottom.Core.Balance.P.granolaEnergy:0} energy";
                case GearKind.LunchTray: return $"+{RockBottom.Core.Balance.P.lunchEnergy:0} energy";
                default: return "";
            }
        }
    }

    /// <summary>
    /// Four-slot hotbar (GDD 3.3 / 3.20). All four slots are equal: weapons (pickaxe included) and stackable gear. An empty hand punches.
    /// Keys 1-4 or the mouse wheel select, Q goes back to the previous slot, left click uses the held item.
    /// The host owns the contents (NetworkList); the selected slot is written by the owner so everyone can see it.
    /// </summary>
    public class PlayerHotbar : NetworkBehaviour
    {
        public const int Slots = 4;
        public static int DailyGlowSticks => RockBottom.Core.Balance.P.dailyGlowSticks;

        [SerializeField] Material glowHeldMat;

        public NetworkList<GearSlot> Items = new NetworkList<GearSlot>();
        /// <summary>Spare rounds for the revolver / the sawn-off (they stay with the guest; the rounds IN a gun are on its slot).</summary>
        public NetworkVariable<byte> ReserveRevolver = new NetworkVariable<byte>(0);
        public NetworkVariable<byte> ReserveSawnoff = new NetworkVariable<byte>(0);
        public int Reserve(GearKind k) => k == GearKind.Revolver ? ReserveRevolver.Value : k == GearKind.Sawnoff ? ReserveSawnoff.Value : 0;

        /// <summary>Host: add (or with a negative amount spend) spare rounds, clamped to 0..max. Returns how many really changed.</summary>
        public int ServerAddReserve(GearKind k, int amount, int max)
        {
            var v = k == GearKind.Revolver ? ReserveRevolver : k == GearKind.Sawnoff ? ReserveSawnoff : null;
            if (!IsServer || v == null) return 0;
            int target = Mathf.Clamp(v.Value + amount, 0, Mathf.Max(0, max)), changed = target - v.Value;
            v.Value = (byte)target;
            return changed;
        }
        public NetworkVariable<int> Selected = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        int previous;
        float lastUse = -99f, lastServerUse = -99f;
        float lastWheel = -99f;
        Transform glowHeld;
        PlayerHealth health;

        void Awake() { health = GetComponent<PlayerHealth>(); }

        bool serverInit;

        public override void OnNetworkSpawn()
        {
            if (IsOwner) BuildHeldVisual();
        }

        /// <summary>Host: fill the slots one frame after spawning (writing the list inside OnNetworkSpawn lost the later entries).</summary>
        void ServerInit()
        {
            serverInit = true;
            Items.Clear();
            for (int i = 0; i < Slots; i++) Items.Add(new GearSlot());
            ServerNewDay();
        }

        // ---------------- queries ----------------

        public GearKind SelectedKind
        {
            get
            {
                int s = Selected.Value;
                return s >= 0 && s < Items.Count ? (GearKind)Items[s].kind : GearKind.None;
            }
        }

        public bool Holding(GearKind kind) => SelectedKind == kind;

        /// <summary>Flashlight switched on (owner writes, everyone reads, so others see the beam).</summary>
        public NetworkVariable<bool> FlashOn = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public int CountOf(GearKind kind)
        {
            int n = 0;
            for (int i = 0; i < Items.Count; i++) if (Items[i].kind == (byte)kind) n += Items[i].count;
            return n;
        }

        // ---------------- host side ----------------

        /// <summary>Morning: the daily Glow Sticks are topped up. While Balance.startWithPickaxe is on, a player with no pickaxe gets one (slot 1 if free, else the first free slot).</summary>
        public void ServerNewDay()
        {
            if (!IsServer || Items.Count < Slots) return;
            if (RockBottom.Core.Balance.P.startWithPickaxe && CountOf(GearKind.Pickaxe) == 0)
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    if (Items[i].kind != (byte)GearKind.None) continue;
                    Items[i] = new GearSlot { kind = (byte)GearKind.Pickaxe, count = 1 };
                    break;
                }
            }
            int have = CountOf(GearKind.GlowStick);
            if (have < DailyGlowSticks) ServerAdd(GearKind.GlowStick, DailyGlowSticks - have);
        }

        /// <summary>Puts gear into a matching stack, or the first empty slot. Returns how many did not fit.</summary>
        public int ServerAdd(GearKind kind, int amount)
        {
            if (!IsServer || kind == GearKind.None || amount <= 0) return amount;
            int max = Gear.MaxStack(kind);
            for (int i = 0; i < Items.Count && amount > 0; i++)
            {
                var s = Items[i];
                if (s.kind != (byte)kind || s.count >= max) continue;
                int add = Mathf.Min(max - s.count, amount);
                s.count = (byte)(s.count + add);
                Items[i] = s;
                amount -= add;
            }
            for (int i = 0; i < Items.Count && amount > 0; i++)
            {
                if (Items[i].kind != (byte)GearKind.None) continue;
                int add = Mathf.Min(max, amount);
                Items[i] = new GearSlot { kind = (byte)kind, count = (byte)add, ammo = (byte)Gear.Capacity(kind) };   // a new gun comes fully loaded
                amount -= add;
            }
            return amount;
        }

        /// <summary>Host: add guns that carry <paramref name="loaded"/> rounds (taken out of a lost bag). Returns how many did not fit.</summary>
        public int ServerAddGun(GearKind kind, int amount, int loaded)
        {
            if (!IsServer || !Gear.IsGun(kind) || amount <= 0) return amount;
            for (int i = 0; i < Items.Count && amount > 0; i++)
            {
                if (Items[i].kind != (byte)GearKind.None) continue;
                Items[i] = new GearSlot { kind = (byte)kind, count = 1, ammo = (byte)Mathf.Clamp(loaded, 0, Gear.Capacity(kind)) };
                amount--;
            }
            return amount;
        }

        /// <summary>True if one more of this kind fits (a matching stack with room, or an empty slot).</summary>
        public bool CanFit(GearKind kind)
        {
            if (kind == GearKind.None || Items.Count < Slots) return false;
            int max = Gear.MaxStack(kind);
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].kind == (byte)GearKind.None || (Items[i].kind == (byte)kind && Items[i].count < max)) return true;
            return false;
        }

        /// <summary>Host, on death: empties the hotbar and returns the gear packed for the lost bag (4 bits per kind, kinds 1-15; what does not fit stays on the slot).</summary>
        public ulong ServerTakeAllGearPacked() => ServerTakeAllGearPacked(out _);

        /// <summary>Same, and <paramref name="loaded"/> carries the rounds that were in the guns (4 bits per kind, same layout), so they stay in the gun inside the bag.</summary>
        public ulong ServerTakeAllGearPacked(out ulong loaded)
        {
            ulong packed = 0; loaded = 0;
            if (!IsServer) return 0;
            for (int i = 0; i < Items.Count; i++)
            {
                var s = Items[i];
                if (s.kind == 0 || s.kind > 15 || s.count == 0) continue;
                int shift = 4 * s.kind;
                int cur = (int)((packed >> shift) & 0xFUL);
                int take = Mathf.Min(s.count, 15 - cur);
                if (take <= 0) continue;
                packed += (ulong)take << shift;
                if (Gear.IsGun((GearKind)s.kind))
                {
                    int l = Mathf.Min(15, (int)((loaded >> shift) & 0xFUL) + s.ammo);
                    loaded = (loaded & ~(0xFUL << shift)) | ((ulong)l << shift);
                }
                s.count = (byte)(s.count - take);
                if (s.count == 0) { s.kind = (byte)GearKind.None; s.ammo = 0; }
                Items[i] = s;
            }
            return packed;
        }

        /// <summary>Uses up one (or more) of a gear kind; empty stacks free their slot.</summary>
        public bool ServerConsume(GearKind kind, int amount = 1)
        {
            if (!IsServer || kind == GearKind.None || Gear.IsWeapon(kind) || CountOf(kind) < amount) return false;
            for (int i = Items.Count - 1; i >= 0 && amount > 0; i--)
            {
                var s = Items[i];
                if (s.kind != (byte)kind) continue;
                int take = Mathf.Min(s.count, amount);
                s.count = (byte)(s.count - take);
                if (s.count == 0) s.kind = (byte)GearKind.None;
                Items[i] = s;
                amount -= take;
            }
            return true;
        }

        // ---------------- owner input ----------------

        void Update()
        {
            if (IsServer && IsSpawned && !serverInit) ServerInit();
            if (!IsOwner) return;
            UpdateHeldVisual();
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (health != null && health.IsDown) return;
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) Select(0);
                else if (kb.digit2Key.wasPressedThisFrame) Select(1);
                else if (kb.digit3Key.wasPressedThisFrame) Select(2);
                else if (kb.digit4Key.wasPressedThisFrame) Select(3);
                else if (kb.qKey.wasPressedThisFrame) Select(previous);
            }
            if (PlayerControls.Of(this).PrimaryPressed && Time.time - lastUse > 0.6f && !RockBottom.World.BeachBall.LocalLookingAt
                && !RockBottom.World.PartItem.BlocksToolsFor(OwnerClientId))
            {
                var k = SelectedKind;
                if (k == GearKind.LampBattery || k == GearKind.GranolaBar || k == GearKind.LunchTray) { lastUse = Time.time; UseRpc((byte)k); }
            }
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.1f && Time.time - lastWheel > 0.12f)
                {
                    lastWheel = Time.time;
                    Select((Selected.Value + (wheel > 0f ? -1 : 1) + Slots) % Slots);
                }
            }
        }

        /// <summary>Left click with a consumable in hand. Host validates, applies, and uses one up.</summary>
        [Rpc(SendTo.Server)]
        void UseRpc(byte kindByte)
        {
            var kind = (GearKind)kindByte;
            if (health != null && health.IsDown) return;
            if (Time.time - lastServerUse < 0.5f || CountOf(kind) <= 0) return;
            var en = GetComponent<PlayerEnergy>();
            var ia = GetComponent<PlayerInteractor>();
            if (en == null) return;
            string note;
            switch (kind)
            {
                case GearKind.LampBattery:
                    if (en.Lamp.Value >= PlayerEnergy.Max) { if (ia != null) ia.NoticeRpc("Your lamp is already full"); return; }
                    en.ServerRechargeLamp(); note = "Lamp battery replaced"; break;
                case GearKind.GranolaBar:
                    if (en.Energy.Value >= PlayerEnergy.Max) { if (ia != null) ia.NoticeRpc("You are not hungry"); return; }
                    en.ServerRestore(RockBottom.Core.Balance.P.granolaEnergy); note = $"Granola bar: +{RockBottom.Core.Balance.P.granolaEnergy:0} energy"; break;
                case GearKind.LunchTray:
                    if (en.Energy.Value >= PlayerEnergy.Max) { if (ia != null) ia.NoticeRpc("You are not hungry"); return; }
                    en.ServerRestore(RockBottom.Core.Balance.P.lunchEnergy); note = $"Resort lunch tray: +{RockBottom.Core.Balance.P.lunchEnergy:0} energy"; break;
                default: return;
            }
            lastServerUse = Time.time;
            ServerConsume(kind);
            if (ia != null) ia.NoticeRpc(note);
        }

        void Select(int slot)
        {
            slot = Mathf.Clamp(slot, 0, Slots - 1);
            if (slot == Selected.Value) return;
            previous = Selected.Value;
            Selected.Value = slot;
        }

        // ---------------- first-person held item (placeholder) ----------------

        void BuildHeldVisual()
        {
            var pivot = transform.Find("CameraPivot");
            if (pivot == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "HeldGlowStick";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = new Vector3(0.28f, -0.25f, 0.6f);
            go.transform.localRotation = Quaternion.Euler(70f, 0f, 20f);
            go.transform.localScale = new Vector3(0.04f, 0.15f, 0.04f);
            if (glowHeldMat != null) go.GetComponent<Renderer>().sharedMaterial = glowHeldMat;
            glowHeld = go.transform;
            glowHeld.gameObject.SetActive(false);
        }

        void UpdateHeldVisual()
        {
            if (glowHeld != null) glowHeld.gameObject.SetActive(Holding(GearKind.GlowStick) && CountOf(GearKind.GlowStick) > 0);
        }
    }
}
