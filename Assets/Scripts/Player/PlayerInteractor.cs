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
                }
            }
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
