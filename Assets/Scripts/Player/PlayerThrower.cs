using RockBottom.Core;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>
    /// Self-defense kit (GDD 3.20): right click = throw a rock (free, noisy lure); with a Glow Stick on the hotbar,
    /// left click throws it (limited, repels spiders from its light). Owner asks, host validates and spawns.
    /// </summary>
    public class PlayerThrower : NetworkBehaviour
    {
        [SerializeField] GameObject rockPrefab;
        [SerializeField] GameObject glowPrefab;
        float rockCooldown => Balance.P.rockCooldown;
        float throwSpeed => Balance.P.throwSpeed;

        Camera cam;
        PlayerHealth health;
        PlayerHotbar hotbar;
        float lastLocal = -99f, lastServerRock = -99f, lastServerGlow = -99f;

        void Awake()
        {
            cam = GetComponentInChildren<Camera>(true);
            health = GetComponent<PlayerHealth>();
            hotbar = GetComponent<PlayerHotbar>();
        }

        public override void OnNetworkSpawn() { if (!IsOwner) enabled = false; }

        /// <summary>New morning: the daily Glow Sticks are topped up (they live on the hotbar now).</summary>
        public void ServerReset() { if (IsServer && hotbar != null) hotbar.ServerNewDay(); }

        void Update()
        {
            if (health != null && health.IsDown) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (RockBottom.World.PartItem.BlocksToolsFor(OwnerClientId)) return; // both hands on a heavy part
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && Time.time - lastLocal > rockCooldown)
            {
                lastLocal = Time.time;
                ThrowRpc(cam.transform.position + cam.transform.forward * 0.6f, cam.transform.forward, false);
            }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Time.time - lastLocal > 0.5f
                && !BeachBall.LocalLookingAt && hotbar != null && hotbar.Holding(GearKind.GlowStick) && hotbar.CountOf(GearKind.GlowStick) > 0)
            {
                lastLocal = Time.time;
                ThrowRpc(cam.transform.position + cam.transform.forward * 0.6f, cam.transform.forward, true);
            }
        }

        [Rpc(SendTo.Server)]
        void ThrowRpc(Vector3 origin, Vector3 direction, bool glow)
        {
            if (health != null && health.IsDown) return;
            if (Vector3.Distance(origin, transform.position) > 3f) return; // anti-cheat: must start at the thrower
            direction = direction.normalized;
            if (glow)
            {
                if (hotbar == null || hotbar.CountOf(GearKind.GlowStick) <= 0 || Time.time - lastServerGlow < 0.4f) return;
                lastServerGlow = Time.time;
                hotbar.ServerConsume(GearKind.GlowStick);
            }
            else
            {
                if (Time.time - lastServerRock < rockCooldown * 0.8f) return;
                lastServerRock = Time.time;
            }
            var prefab = glow ? glowPrefab : rockPrefab;
            if (prefab == null) return;
            var go = Instantiate(prefab, origin, Quaternion.identity);
            var no = go.GetComponent<NetworkObject>();
            no.Spawn(true);
            go.GetComponent<Throwable>().ServerLaunch(direction * throwSpeed + Vector3.up * 2.5f, GetComponent<CharacterController>());
            if (SampleSpawner.Instance != null) SampleSpawner.Instance.Track(no);
        }
    }
}
