using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>Owner side of playing with the hotel beach ball: left click on it hits it, walking into it nudges it. The host applies the force.</summary>
    public class PlayerBallPlay : NetworkBehaviour
    {
        Camera cam;
        PlayerHealth health;
        float lastHit = -9f, lastPush = -9f;

        void Awake()
        {
            cam = GetComponentInChildren<Camera>(true);
            health = GetComponent<PlayerHealth>();
        }

        void Update()
        {
            if (!IsOwner || !IsSpawned) return;
            BeachBall.LocalLookingAt = false;
            if (cam == null || (health != null && health.IsDown) || Cursor.lockState != CursorLockMode.Locked) return;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward, out var h, 3.2f, ~0, QueryTriggerInteraction.Ignore)) return;
            var ball = h.collider.GetComponentInParent<BeachBall>();
            if (ball == null || !ball.IsSpawned) return;
            BeachBall.LocalLookingAt = true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Time.time - lastHit > 0.25f)
            {
                lastHit = Time.time;
                HitRpc(ball.NetworkObject, cam.transform.forward, 7f, true);
            }
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!IsOwner || !IsSpawned || Time.time - lastPush < 0.2f) return;
            var ball = hit.collider.GetComponentInParent<BeachBall>();
            if (ball == null || !ball.IsSpawned) return;
            lastPush = Time.time;
            HitRpc(ball.NetworkObject, hit.moveDirection, 3.2f, false);
        }

        [Rpc(SendTo.Server)]
        void HitRpc(NetworkObjectReference target, Vector3 direction, float power, bool strong)
        {
            if (health != null && health.IsDown) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            var ball = no.GetComponent<BeachBall>();
            if (ball == null || Vector3.Distance(transform.position, no.transform.position) > 5f) return;
            power = Mathf.Clamp(power, 1f, 8f);
            if (strong) ball.ServerHit(direction, power); else ball.ServerPush(direction, power);
        }
    }
}
