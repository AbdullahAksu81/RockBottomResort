using System.Collections.Generic;
using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.World
{
    public enum ThrowKind { Rock, GlowStick }

    /// <summary>
    /// Thrown item (GDD 3.20). Host simulates the physics, everyone sees the synced transform.
    /// Rock: free, clatters on impact = noise that lures monsters away from the thrower.
    /// Glow Stick: burns for a while and repels light-averse monsters from a radius around it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Throwable : NetworkBehaviour
    {
        public static readonly List<Throwable> ActiveGlow = new List<Throwable>();

        public ThrowKind kind;
        float lifetime => Balance.P.glowStickBurnSeconds;
        float rockNoiseRadius => Balance.P.rockNoise;
        float glowRepelRadius => Balance.P.glowStickRepelRadius;
        public float GlowRepelRadius => glowRepelRadius;

        Rigidbody rb;
        Light glow;
        float age;
        bool landed;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            glow = GetComponentInChildren<Light>(true);
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
            {
                rb.isKinematic = true;
                foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            }
            else if (kind == ThrowKind.GlowStick) ActiveGlow.Add(this);
            if (kind == ThrowKind.Rock && glow != null) glow.enabled = false;
        }

        public override void OnNetworkDespawn() { ActiveGlow.Remove(this); }

        /// <summary>Host only: launch from a thrower, ignoring that player's own collider.</summary>
        public void ServerLaunch(Vector3 velocity, Collider ignore)
        {
            if (ignore != null) foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, ignore);
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
        }

        void Update()
        {
            age += Time.deltaTime;
            float max = kind == ThrowKind.Rock ? 8f : lifetime;
            if (glow != null && kind == ThrowKind.GlowStick)
                glow.intensity = 4f * Mathf.Clamp01((max - age) / 4f) * (0.92f + 0.08f * Mathf.Sin(Time.time * 17f));
            if (IsServer && age >= max && IsSpawned) NetworkObject.Despawn(true);
        }

        void OnCollisionEnter(Collision col)
        {
            if (!IsServer || landed) return;
            if (col.relativeVelocity.magnitude < 1.5f) return;
            landed = true;
            if (kind == ThrowKind.Rock) { var rt = col.collider.GetComponentInParent<RockBottom.Monsters.IRockTarget>(); if (rt != null) rt.ServerRockHit(transform.position); }
            if (kind == ThrowKind.Rock) { NoiseEvents.Emit(transform.position, rockNoiseRadius); RockLandRpc(transform.position); }
            else NoiseEvents.Emit(transform.position, 4f);
        }

        [Rpc(SendTo.Everyone)]
        void RockLandRpc(Vector3 where)
        {
            Sfx.PlayAt(Sfx.Load("Combat/rock_land"), where, CaveAmbience.Profile.rockLandVolume, Random.Range(0.94f, 1.06f), 4f, 45f);
        }

        /// <summary>Host only: is this world position inside a burning glow stick's light? Returns the stick or null.</summary>
        public static Throwable LitBy(Vector3 position, float extra = 0f)
        {
            for (int i = ActiveGlow.Count - 1; i >= 0; i--)
            {
                var g = ActiveGlow[i];
                if (g == null || !g.IsSpawned) { ActiveGlow.RemoveAt(i); continue; }
                if (g.age > g.lifetime - 1f) continue; // nearly out
                var d = position - g.transform.position; d.y = 0f;
                if (d.magnitude <= g.glowRepelRadius + extra) return g;
            }
            return null;
        }
    }
}
