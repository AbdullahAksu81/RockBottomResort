using RockBottom.Core;
using RockBottom.Player;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// The amber shell around a frozen player (Amber Scorpion). Follows the player, can be broken with the pickaxe (3 hits) by a teammate
    /// and dissolves by itself after amberHoldSeconds. Ending it, in any way, thaws the player. Items stay with the player.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class AmberStatue : NetworkBehaviour, IPickaxeTarget
    {
        PlayerHealth victim;
        float left;
        int hits;
        bool done;

        public bool CanBePickaxed => IsSpawned && !done;
        public float HitFeedbackPower => 0.6f;

        void Awake() { var rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; }

        /// <summary>Host: wrap this player.</summary>
        public static AmberStatue Create(PlayerHealth victim)
        {
            var no = MonsterSpawn.Spawn("Monsters/AmberStatueNet", victim.transform.position);
            if (no == null) return null;
            var s = no.GetComponent<AmberStatue>();
            s.victim = victim; s.left = Balance.P.amberHoldSeconds; s.hits = Balance.P.amberShellHits;
            victim.ServerSetFrozen(true);
            return s;
        }

        void Update()
        {
            if (!IsServer || done) return;
            if (victim == null || !victim.IsSpawned || victim.IsDown) { End(false); return; }
            transform.position = victim.transform.position;
            transform.rotation = victim.transform.rotation;
            left -= Time.deltaTime;
            if (left <= 0f) End(false);
        }

        public void ServerPickaxeHit(ulong attackerClientId, Vector3 fromPosition)
        {
            if (!IsServer || done) return;
            hits--;
            HitRpc();
            if (hits <= 0) End(true);
        }

        void End(bool shattered)
        {
            if (done) return;
            done = true;
            if (victim != null && victim.IsSpawned) victim.ServerSetFrozen(false);
            BreakRpc(transform.position + Vector3.up, shattered);
            if (shattered) NoiseEvents.Emit(transform.position, 10f);
            if (IsSpawned) NetworkObject.Despawn(true);
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && victim != null && victim.IsSpawned && !done) victim.ServerSetFrozen(false);
        }

        [Rpc(SendTo.Everyone)]
        void HitRpc() { Sfx.PlayAt(Sfx.Load("Combat/hit_02"), transform.position, 0.9f, 1.3f, 4f, 40f); }

        [Rpc(SendTo.Everyone)]
        void BreakRpc(Vector3 at, bool shattered)
        {
            Sfx.PlayAt(Sfx.Load("Combat/hit_02"), at, 1f, shattered ? 1.8f : 0.9f, 5f, 45f);
            var go = new GameObject("AmberShards");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // a fresh system plays at once, and its duration cannot change while playing
            var main = ps.main; main.startColor = new Color(1f, 0.55f, 0.1f, 0.85f); main.startSize = 0.16f; main.startSpeed = shattered ? 5f : 1.5f; main.startLifetime = 1f; main.gravityModifier = 1f; main.duration = 0.3f; main.loop = false;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, shattered ? 45 : 20) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f;
            go.GetComponent<ParticleSystemRenderer>().material = new Material(Shader.Find("Sprites/Default"));
            ps.Play();
            Object.Destroy(go, 2.5f);
        }
    }
}
