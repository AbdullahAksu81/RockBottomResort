using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    /// <summary>
    /// The hotel's beach ball (GDD 3.22, Ideas): a host-simulated physics ball that rolls around the empty pool.
    /// Clients only see it (kinematic + NetworkTransform); hits come in as RPCs from players. It returns home if it ever leaves the hotel.
    /// </summary>
    public class BeachBall : NetworkBehaviour
    {
        /// <summary>Local player is looking at the ball (so left click hits it instead of throwing the held item).</summary>
        public static bool LocalLookingAt;

        Rigidbody rb;
        Vector3 home;

        public override void OnNetworkSpawn()
        {
            rb = GetComponent<Rigidbody>();
            home = transform.position;
            if (!IsServer) rb.isKinematic = true;
        }

        public void ServerHit(Vector3 direction, float power)
        {
            if (!IsServer || !IsSpawned) return;
            direction = direction.normalized;
            rb.linearVelocity = direction * power + Vector3.up * (power * 0.45f);
            rb.angularVelocity = Random.onUnitSphere * power;
        }

        /// <summary>A gentle nudge from walking into it.</summary>
        public void ServerPush(Vector3 direction, float power)
        {
            if (!IsServer || !IsSpawned) return;
            direction.y = 0f;
            rb.linearVelocity = new Vector3(direction.x, 0f, direction.z).normalized * power + new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        void Update()
        {
            if (!IsServer || !IsSpawned) return;
            if (transform.position.y < -6f || (transform.position - Hotel.HubCenter).sqrMagnitude > 60f * 60f)
            {
                rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                transform.position = home;
            }
        }
    }
}
