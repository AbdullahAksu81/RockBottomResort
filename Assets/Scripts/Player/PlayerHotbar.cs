using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>Things that live on the hotbar. Samples (moss, crystal) and mechanical parts are NOT gear: they stay counters.</summary>
    public enum GearKind : byte { None = 0, Pickaxe = 1, GlowStick = 2 }

    public struct GearSlot : INetworkSerializable, IEquatable<GearSlot>
    {
        public byte kind;
        public byte count;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref kind);
            serializer.SerializeValue(ref count);
        }
        public bool Equals(GearSlot other) => kind == other.kind && count == other.count;
    }

    public static class Gear
    {
        public static string Name(GearKind k)
        {
            switch (k)
            {
                case GearKind.Pickaxe: return "Pickaxe";
                case GearKind.GlowStick: return "Glow Stick";
                default: return "";
            }
        }
        public static int MaxStack(GearKind k) => k == GearKind.GlowStick ? 5 : 1;
    }

    /// <summary>
    /// Four-slot hotbar (GDD 3.3 / 3.20). Slot 1 holds the pickaxe for good; the rest carry stackable gear.
    /// Keys 1-4 or the mouse wheel select, Q goes back to the previous slot, left click uses the held item.
    /// The host owns the contents (NetworkList); the selected slot is written by the owner so everyone can see it.
    /// </summary>
    public class PlayerHotbar : NetworkBehaviour
    {
        public const int Slots = 4;
        public const int DailyGlowSticks = 2;

        [SerializeField] Material glowHeldMat;

        public NetworkList<GearSlot> Items = new NetworkList<GearSlot>();
        public NetworkVariable<int> Selected = new NetworkVariable<int>(0,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        int previous;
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

        public int CountOf(GearKind kind)
        {
            int n = 0;
            for (int i = 0; i < Items.Count; i++) if (Items[i].kind == (byte)kind) n += Items[i].count;
            return n;
        }

        // ---------------- host side ----------------

        /// <summary>Morning: the pickaxe is always in slot 1, and the daily Glow Sticks are topped up to the daily amount.</summary>
        public void ServerNewDay()
        {
            if (!IsServer || Items.Count < Slots) return;
            Items[0] = new GearSlot { kind = (byte)GearKind.Pickaxe, count = 1 };
            int have = CountOf(GearKind.GlowStick);
            if (have < DailyGlowSticks) ServerAdd(GearKind.GlowStick, DailyGlowSticks - have);
        }

        /// <summary>Puts gear into a matching stack, or the first empty slot (never slot 1). Returns how many did not fit.</summary>
        public int ServerAdd(GearKind kind, int amount)
        {
            if (!IsServer || kind == GearKind.None || amount <= 0) return amount;
            int max = Gear.MaxStack(kind);
            for (int i = 1; i < Items.Count && amount > 0; i++)
            {
                var s = Items[i];
                if (s.kind != (byte)kind || s.count >= max) continue;
                int add = Mathf.Min(max - s.count, amount);
                s.count = (byte)(s.count + add);
                Items[i] = s;
                amount -= add;
            }
            for (int i = 1; i < Items.Count && amount > 0; i++)
            {
                if (Items[i].kind != (byte)GearKind.None) continue;
                int add = Mathf.Min(max, amount);
                Items[i] = new GearSlot { kind = (byte)kind, count = (byte)add };
                amount -= add;
            }
            return amount;
        }

        /// <summary>Uses up one (or more) of a gear kind; empty stacks free their slot.</summary>
        public bool ServerConsume(GearKind kind, int amount = 1)
        {
            if (!IsServer || kind == GearKind.None || kind == GearKind.Pickaxe || CountOf(kind) < amount) return false;
            for (int i = Items.Count - 1; i >= 1 && amount > 0; i--)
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
