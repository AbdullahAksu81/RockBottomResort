using RockBottom.Core;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>Owner looks at a Pickup within reach and presses E; host validates and gives the item.</summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] float reach = 3f;

        PlayerInventory inventory;
        Camera cam;
        PlayerHealth health;
        InputAction interact;

        public string PromptText { get; private set; } = "";

        // Hand-to-hand giving (GDD 3.12, first step): look at a teammate, [G] moss, [H] crystal, [J] money.
        public const int MoneyStep = 10;
        public string NoticeText { get; private set; } = "";
        float noticeTimer;

        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            health = GetComponent<PlayerHealth>();
            cam = GetComponentInChildren<Camera>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) { enabled = false; return; }
            interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interact.Enable();
        }

        public override void OnNetworkDespawn() { interact?.Dispose(); }

        void Update()
        {
            PromptText = "";
            if (noticeTimer > 0f) { noticeTimer -= Time.deltaTime; if (noticeTimer <= 0f) NoticeText = ""; }
            if (cam == null || (health != null && health.IsDown)) return;

            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out var hit, reach, ~0, QueryTriggerInteraction.Collide))
            {
                var cluster = hit.collider.GetComponentInParent<CrystalCluster>();
                if (cluster != null && cluster.IsSpawned)
                {
                    PromptText = $"[LMB] Mine crystal cluster ({cluster.HitsRemaining} hits left) - keep a steady rhythm";
                    return;
                }
                var mushroom = hit.collider.GetComponentInParent<Mushroom>();
                if (mushroom != null && mushroom.IsSpawned)
                {
                    PromptText = $"[E] Eat {mushroom.DisplayName}";
                    if (interact.WasPressedThisFrame()) EatRpc(new NetworkObjectReference(mushroom.NetworkObject));
                    return;
                }
                var pickup = hit.collider.GetComponentInParent<Pickup>();
                if (pickup != null && pickup.IsSpawned)
                {
                    PromptText = $"[E] Pick up {pickup.DisplayName}";
                    if (interact.WasPressedThisFrame()) RequestPickup(pickup);
                    return;
                }
                var mate = hit.collider.GetComponentInParent<PlayerInventory>();
                if (mate != null && mate != inventory && mate.IsSpawned)
                {
                    PromptText = $"Give to Player {mate.OwnerClientId}:  [G] moss   [H] crystal   [J] ${MoneyStep}";
                    var kb = Keyboard.current;
                    if (kb != null)
                    {
                        if (kb.gKey.wasPressedThisFrame) GiveRpc(new NetworkObjectReference(mate.NetworkObject), 0);
                        else if (kb.hKey.wasPressedThisFrame) GiveRpc(new NetworkObjectReference(mate.NetworkObject), 1);
                        else if (kb.jKey.wasPressedThisFrame) GiveRpc(new NetworkObjectReference(mate.NetworkObject), 2);
                    }
                }
            }
        }

        /// <summary>Host: one atomic transfer (take from the giver, add to the receiver); nothing is copied or lost (GDD 3.12).</summary>
        [Rpc(SendTo.Server)]
        void GiveRpc(NetworkObjectReference target, byte kind)
        {
            if (health != null && health.IsDown) return;
            if (DayClock.Instance != null && DayClock.Instance.DayOver.Value) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var other = no.GetComponent<PlayerInventory>();
            var otherHealth = no.GetComponent<PlayerHealth>();
            if (other == null || other == inventory || (otherHealth != null && otherHealth.IsDown)) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;

            string what;
            if (kind == 0 || kind == 1)
            {
                var type = kind == 0 ? ItemType.Moss : ItemType.Crystal;
                if (!inventory.ServerTryTake(type, 1)) return;
                other.ServerAdd(type, 1);
                what = kind == 0 ? "1 moss sample" : "1 crystal";
            }
            else
            {
                var mine = GetComponent<PlayerLedger>();
                var theirs = no.GetComponent<PlayerLedger>();
                if (mine == null || theirs == null || mine.Money.Value < MoneyStep) return;
                mine.Money.Value -= MoneyStep;
                theirs.Money.Value += MoneyStep;
                what = $"${MoneyStep}";
            }
            NoticeRpc($"You gave {what} to Player {other.OwnerClientId}");
            var otherInteractor = no.GetComponent<PlayerInteractor>();
            if (otherInteractor != null) otherInteractor.NoticeRpc($"Player {OwnerClientId} gave you {what}");
        }

        [Rpc(SendTo.Owner)]
        void NoticeRpc(string text)
        {
            NoticeText = text;
            noticeTimer = 4f;
        }

        [Rpc(SendTo.Server)]
        void EatRpc(NetworkObjectReference target)
        {
            if (health != null && health.IsDown) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var m = no.GetComponent<Mushroom>();
            if (m == null || Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            m.ServerEat(GetComponent<PlayerEnergy>(), health);
        }

        public void RequestPickup(Pickup pickup)
        {
            PickupRpc(new NetworkObjectReference(pickup.NetworkObject));
        }

        [Rpc(SendTo.Server)]
        void PickupRpc(NetworkObjectReference target)
        {
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var pickup = no.GetComponent<Pickup>();
            if (pickup == null) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return; // basic anti-cheat
            inventory.ServerAdd(pickup.type, 1);
            no.Despawn(true);
        }
    }
}
