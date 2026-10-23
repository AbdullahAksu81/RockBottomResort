using System;
using RockBottom.Core;
using RockBottom.Monsters;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>
    /// Pickaxe: left click swings. The owner finds the target, the host validates (cooldown, reach),
    /// applies the hit and emits noise (GDD 3.15 / 3.20).
    /// Crystal clusters take hits; spiders are stunned and knocked back (stagger, not a kill).
    /// </summary>
    public class PlayerPickaxe : NetworkBehaviour
    {
        /// <summary>The weapon in hand. Only the pickaxe exists for now; other weapons plug in here.</summary>
        MeleeWeaponDef weapon => MeleeWeapons.Pickaxe;
        float reach => weapon.Reach;
        float swingCooldown => weapon.Cooldown;
        float noiseRadius => weapon.Noise;
        float spiderStunSeconds => Balance.P.spiderStunSeconds;

        Camera cam;
        PlayerHealth health;
        PlayerHallucination hallucination;
        PlayerEnergy energy;
        PlayerHotbar hotbar;
        Transform pickaxeVisual;
        float lastLocalSwing = -99f;
        float lastServerSwing = -99f;
        float swingTime = 1f;
        const float SwingSeconds = 0.38f, SwingWindup = 0.26f, SwingImpact = 0.46f;
        const float WindupAngle = -50f, StrikeAngle = 100f;
        bool hitPending;
        float hitPower = 1f;          // 1 = crystal/crab, more for a spider
        float impactFreeze;
        Vector3 pickaxeBasePos, camBasePos;
        float camKick, camShake;      // impact kick (degrees, look-down) and positional shake, both decay fast

        void Awake()
        {
            cam = GetComponentInChildren<Camera>(true);
            health = GetComponent<PlayerHealth>();
            hallucination = GetComponent<PlayerHallucination>();
            energy = GetComponent<PlayerEnergy>();
            hotbar = GetComponent<PlayerHotbar>();
            pickaxeVisual = transform.Find("CameraPivot/Pickaxe");
            // Blockbench model (Resources/HeldModels/Pickaxe): the head lies in the swing plane, pick end forward (yaw 180).
            ModelVisual.AttachBare(pickaxeVisual, "HeldModels/Pickaxe", new Vector3(0f, -0.25f, 0f), 180f, 0.65f);
            if (pickaxeVisual != null) pickaxeBasePos = pickaxeVisual.localPosition;
            if (cam != null) camBasePos = cam.transform.localPosition;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) enabled = false; // other players' tools are decorative
        }

        void Update()
        {
            bool holding = hotbar == null || hotbar.Holding(GearKind.Pickaxe);
            // Swing animation (owner only; others see the tool at rest). The pickaxe is only in hand while its slot is selected.
            if (pickaxeVisual != null)
            {
                if (pickaxeVisual.gameObject.activeSelf != holding) pickaxeVisual.gameObject.SetActive(holding);
                // Wind up (tool pulls back), fast chop forward and down with a lunge, freeze on impact when something was hit
                // (plus a camera kick and shake), then recover.
                if (hitPending && swingTime >= SwingImpact)
                {
                    hitPending = false;
                    impactFreeze = 0.09f;
                    camKick = 2.6f * hitPower;
                    camShake = 1f * hitPower;
                }
                if (impactFreeze > 0f) impactFreeze -= Time.deltaTime;
                else swingTime += Time.deltaTime / SwingSeconds;
                float angle = 0f;
                if (swingTime < 1f)
                {
                    if (swingTime < SwingWindup) angle = Mathf.Lerp(0f, WindupAngle, Mathf.SmoothStep(0f, 1f, swingTime / SwingWindup));
                    else if (swingTime < SwingImpact) { float k = (swingTime - SwingWindup) / (SwingImpact - SwingWindup); angle = Mathf.Lerp(WindupAngle, StrikeAngle, k * k); }
                    else angle = Mathf.Lerp(StrikeAngle, 0f, Mathf.SmoothStep(0f, 1f, (swingTime - SwingImpact) / (1f - SwingImpact)));
                }
                float lunge = Mathf.Max(0f, angle) / StrikeAngle, pull = Mathf.Max(0f, -angle) / -WindupAngle;
                pickaxeVisual.localPosition = pickaxeBasePos + new Vector3(0f, -0.08f * lunge + 0.03f * pull, 0.2f * lunge - 0.07f * pull);
                pickaxeVisual.localRotation = Quaternion.Euler(angle, 0f, 0f);
            }

            ApplyCameraKick();

            if (!holding) return;
            if (health != null && health.IsDown) return;
            if (energy != null && energy.Exhausted) return; // no energy, no swinging
            if (RockBottom.World.PartItem.BlocksToolsFor(OwnerClientId)) return; // both hands on a heavy part
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (!PlayerControls.Of(this).PrimaryPressed) return;
            if (Time.time - lastLocalSwing < swingCooldown) return;
            lastLocalSwing = Time.time;
            swingTime = 0f;
            hitPending = false;
            impactFreeze = 0f;
            if (hallucination != null && hallucination.TryHitFakeSpider()) return; // hit a hallucinated spider: it dissolves

            // First thing in reach that matters: solid things block the swing, trigger volumes only count if they are a spider hit box.
            var hits = Physics.RaycastAll(new Ray(cam.transform.position, cam.transform.forward), reach, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var spider = hit.collider.GetComponentInParent<SpiderAI>();
                if (spider != null && spider.IsSpawned && !spider.Dying)
                {
                    hitPending = true; hitPower = 1.3f;
                    SwingSpiderRpc(new NetworkObjectReference(spider.NetworkObject));
                    return;
                }
                var bell = hit.collider.GetComponentInParent<BellboyAI>();
                if (bell != null && bell.IsSpawned)
                {
                    hitPending = true; hitPower = 1.3f;
                    SwingBellboyRpc(new NetworkObjectReference(bell.NetworkObject));
                    return;
                }
                var crab = hit.collider.GetComponentInParent<CrabAI>();
                if (crab != null && crab.IsSpawned)
                {
                    hitPending = true; hitPower = 1f;
                    SwingCrabRpc(new NetworkObjectReference(crab.NetworkObject));
                    return;
                }
                var target = hit.collider.GetComponentInParent<IMeleeTarget>();
                if (target is NetworkBehaviour tnb && tnb.IsSpawned && target.CanBeHit)
                {
                    hitPending = true; hitPower = target.HitFeedbackPower;
                    SwingTargetRpc(new NetworkObjectReference(tnb.NetworkObject));
                    return;
                }
                if (hit.collider.isTrigger) continue; // pickups etc.

                var cluster = hit.collider.GetComponentInParent<CrystalCluster>();
                if (cluster != null && cluster.IsSpawned)
                {
                    hitPending = true; hitPower = 1f;
                    SwingHitRpc(new NetworkObjectReference(cluster.NetworkObject));
                    return;
                }
                break; // a wall or other solid thing
            }
            SwingMissRpc();
        }

        /// <summary>Host: make this player's tool swing on their own screen (a Neural Tick is swinging them at a teammate).</summary>
        [Rpc(SendTo.Owner)]
        public void ForceSwingRpc()
        {
            swingTime = 0f; hitPending = true; hitPower = 1f; impactFreeze = 0f;
        }

        void ApplyCameraKick()
        {
            if (cam == null || (camKick <= 0.001f && camShake <= 0.001f)) return;
            float dt = Time.deltaTime;
            camKick = Mathf.MoveTowards(camKick, 0f, dt * 14f);
            camShake = Mathf.MoveTowards(camShake, 0f, dt * 6f);
            var t = cam.transform;
            if (camKick <= 0.001f && camShake <= 0.001f) { t.localRotation = Quaternion.identity; t.localPosition = camBasePos; return; }
            t.localRotation = Quaternion.Euler(camKick, UnityEngine.Random.Range(-1f, 1f) * camShake * 0.8f, UnityEngine.Random.Range(-1f, 1f) * camShake * 0.6f);
            t.localPosition = camBasePos + UnityEngine.Random.insideUnitSphere * (0.012f * camShake);
        }

        [Rpc(SendTo.Server)]
        void SwingHitRpc(NetworkObjectReference target)
        {
            if (!AcceptSwing()) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            var cluster = no.GetComponent<CrystalCluster>();
            if (cluster == null) return;
            NoiseEvents.Emit(transform.position, noiseRadius, OwnerClientId);
            var stats = GetComponent<PlayerStats>();
            if (stats != null) stats.ServerAddNoise(noiseRadius);
            cluster.ServerHit();
        }

        [Rpc(SendTo.Server)]
        void SwingSpiderRpc(NetworkObjectReference target)
        {
            if (!AcceptSwing()) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            var spider = no.GetComponent<SpiderAI>();
            if (spider == null) return;
            NoiseEvents.Emit(transform.position, noiseRadius, OwnerClientId);
            var stats = GetComponent<PlayerStats>();
            if (stats != null) stats.ServerAddNoise(noiseRadius);
            spider.ServerStun(spiderStunSeconds, no.transform.position - transform.position, 1);
        }

        [Rpc(SendTo.Server)]
        void SwingBellboyRpc(NetworkObjectReference target)
        {
            if (!AcceptSwing()) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            var bell = no.GetComponent<BellboyAI>();
            if (bell == null) return;
            NoiseEvents.Emit(transform.position, noiseRadius, OwnerClientId);
            var stats = GetComponent<PlayerStats>();
            if (stats != null) stats.ServerAddNoise(noiseRadius);
            bell.ServerStun(spiderStunSeconds, no.transform.position - transform.position, 1);
        }

        [Rpc(SendTo.Server)]
        void SwingCrabRpc(NetworkObjectReference target)
        {
            if (!AcceptSwing()) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            var crab = no.GetComponent<CrabAI>();
            if (crab == null) return;
            NoiseEvents.Emit(transform.position, noiseRadius, OwnerClientId);
            var stats = GetComponent<PlayerStats>();
            if (stats != null) stats.ServerAddNoise(noiseRadius);
            crab.ServerStun(spiderStunSeconds, no.transform.position - transform.position, 1);
        }

        /// <summary>Generic monster hit (anything implementing IMeleeTarget): the host applies it.</summary>
        [Rpc(SendTo.Server)]
        void SwingTargetRpc(NetworkObjectReference target)
        {
            if (!AcceptSwing()) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            var t = no.GetComponentInChildren<IMeleeTarget>();
            if (t == null || !t.CanBeHit) return;
            NoiseEvents.Emit(transform.position, noiseRadius, OwnerClientId);
            var stats = GetComponent<PlayerStats>();
            if (stats != null) stats.ServerAddNoise(noiseRadius);
            t.ServerMeleeHit(new MeleeHit(OwnerClientId, transform.position, weapon.Damage, weapon.Id));
        }

        [Rpc(SendTo.Server)]
        void SwingMissRpc()
        {
            if (!AcceptSwing()) return;
            NoiseEvents.Emit(transform.position, noiseRadius * 0.4f, OwnerClientId); // a whiff is quieter
        }

        bool AcceptSwing()
        {
            if (health != null && health.IsDown) return false;
            if (energy != null && energy.Exhausted) return false;
            if (Time.time - lastServerSwing < swingCooldown * 0.8f) return false;
            lastServerSwing = Time.time;
            if (energy != null) energy.ServerSpend(PlayerEnergy.SwingCost);
            return true;
        }
    }
}
