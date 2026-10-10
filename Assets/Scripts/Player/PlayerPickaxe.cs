using RockBottom.Core;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>
    /// Pickaxe: left click swings. The owner finds the target, the host validates (cooldown, reach),
    /// applies the hit and emits noise (GDD 3.15 / 3.20). Prototype 0: crystal clusters only.
    /// </summary>
    public class PlayerPickaxe : NetworkBehaviour
    {
        [SerializeField] float reach = 2.8f;
        [SerializeField] float swingCooldown = 0.45f;
        [SerializeField] float noiseRadius = 12f;

        Camera cam;
        Transform pickaxeVisual;
        float lastLocalSwing = -99f;
        float lastServerSwing = -99f;
        float swingTime = 1f;

        void Awake()
        {
            cam = GetComponentInChildren<Camera>(true);
            pickaxeVisual = transform.Find("CameraPivot/Pickaxe");
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) enabled = false; // other players' tools are decorative
        }

        void Update()
        {
            // Swing animation (owner only; others see the tool at rest).
            if (pickaxeVisual != null)
            {
                swingTime += Time.deltaTime / 0.3f;
                float s = swingTime < 1f ? Mathf.Sin(swingTime * Mathf.PI) : 0f;
                pickaxeVisual.localRotation = Quaternion.Euler(-70f * s, 0f, 0f);
            }

            var mouse = Mouse.current;
            if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (Time.time - lastLocalSwing < swingCooldown) return;
            lastLocalSwing = Time.time;
            swingTime = 0f;

            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out var hit, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                var cluster = hit.collider.GetComponentInParent<CrystalCluster>();
                if (cluster != null && cluster.IsSpawned)
                {
                    SwingHitRpc(new NetworkObjectReference(cluster.NetworkObject));
                    return;
                }
            }
            SwingMissRpc();
        }

        [Rpc(SendTo.Server)]
        void SwingHitRpc(NetworkObjectReference target)
        {
            if (!AcceptSwing()) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            var cluster = no.GetComponent<CrystalCluster>();
            if (cluster == null) return;
            NoiseEvents.Emit(transform.position, noiseRadius);
            cluster.ServerHit();
        }

        [Rpc(SendTo.Server)]
        void SwingMissRpc()
        {
            if (!AcceptSwing()) return;
            NoiseEvents.Emit(transform.position, noiseRadius * 0.4f); // a whiff is quieter
        }

        bool AcceptSwing()
        {
            if (Time.time - lastServerSwing < swingCooldown * 0.8f) return false;
            lastServerSwing = Time.time;
            return true;
        }
    }
}
