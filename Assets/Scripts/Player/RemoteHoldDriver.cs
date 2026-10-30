using System.Collections.Generic;
using RockBottom.World;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// What another player (or a test dummy) holds, seen from outside. Builds the item models into the avatar's hand socket (<see cref="RemoteArmIK"/>),
    /// shows the one for the selected hotbar slot and switches the flashlight beam. Not used for the local player (their first-person rig does this).
    /// </summary>
    public class RemoteHoldDriver : MonoBehaviour
    {
        static readonly GearKind[] Kinds = { GearKind.Pickaxe, GearKind.Bat, GearKind.Shovel, GearKind.Mop, GearKind.Vacuum, GearKind.Flashlight, GearKind.Walkie, GearKind.Revolver, GearKind.Sawnoff };
        public static GearKind[] AllKinds => Kinds;

        PlayerHotbar hotbar;
        HeadLamp lamp;
        bool manual;                       // test dummies have no hotbar: the dev panel sets what they hold
        GearKind manualKind = GearKind.None;
        RemoteArmIK ik;
        readonly Dictionary<GearKind, HeldItemBuilder.Built> items = new Dictionary<GearKind, HeldItemBuilder.Built>();
        GearKind shown = (GearKind)255;
        int tuneVersion = -1;

        /// <summary>Test dummies only: what they hold (None = empty hand).</summary>
        public void SetKind(GearKind k) { manualKind = k; }
        public bool Holding { get; private set; }

        void Start()
        {
            hotbar = GetComponent<PlayerHotbar>();
            lamp = GetComponent<HeadLamp>();
            manual = hotbar == null;
            var src = transform.Find("CameraPivot/Pickaxe");   // the owner's first-person pickaxe: never shown to others
            if (src != null) foreach (Transform c in src) if (c.name == "BBModel") c.gameObject.SetActive(false);
        }

        void Rebuild()
        {
            items.Clear();
            shown = (GearKind)255;
            if (ik == null || ik.Socket == null) return;
            foreach (var k in Kinds)
            {
                var b = HeldItemBuilder.BuildForHand(k, ik.Socket);
                if (b.box != null) items[k] = b;
            }
        }

        void Update()
        {
            if (ik == null)   // first frame, or the avatar was rebuilt (new look): the old items went with the old hand
            {
                var anim = GetComponentInChildren<Animator>(true);
                if (anim == null) return;
                ik = anim.GetComponent<RemoteArmIK>();
                if (ik == null) ik = anim.gameObject.AddComponent<RemoteArmIK>();
                Rebuild();
            }
            var kind = manual ? manualKind : hotbar.SelectedKind;
            if (kind != shown || tuneVersion != HandHoldTuning.Version)
            {
                shown = kind; tuneVersion = HandHoldTuning.Version;
                foreach (var kv in items)
                {
                    var t = HandHoldTuning.Get(kv.Key);
                    var tr = kv.Value.box.transform;
                    var q = Quaternion.Euler(t.euler);   // turned round the fist centre
                    tr.localPosition = q * kv.Value.basePos + t.pos;
                    tr.localRotation = q * kv.Value.baseRot;
                    tr.localScale = kv.Value.baseScale * t.scale;
                    kv.Value.box.SetActive(kv.Key == kind);
                }
            }
            Holding = items.ContainsKey(kind);
            ik.Holding = Holding;
            ik.Aiming = Holding && Gear.IsGun(kind);
            ik.AimPitch = manual ? 0f : lamp != null ? lamp.Pitch.Value : 0f;
            if (items.TryGetValue(GearKind.Flashlight, out var fl) && fl.light != null)
            {
                bool on = kind == GearKind.Flashlight && (manual || (hotbar.FlashOn.Value && transform.position.x < Hotel.Origin.x - 100f));
                fl.light.enabled = on;
                float pitch = !manual && lamp != null ? lamp.Pitch.Value : 10f;
                if (on) fl.light.transform.rotation = Quaternion.Euler(pitch, transform.eulerAngles.y, 0f);   // the beam goes where that player looks
            }
        }
    }
}
