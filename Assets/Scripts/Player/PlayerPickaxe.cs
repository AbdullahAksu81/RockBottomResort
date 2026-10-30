using System;
using System.Collections.Generic;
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
        /// <summary>The weapon in hand (bare fists when the slot is empty). The host reads the owner's selected slot, so a client cannot claim a better weapon.</summary>
        GearKind HeldKind => hotbar == null ? GearKind.Pickaxe : hotbar.SelectedKind;
        MeleeWeaponDef cachedWeapon; GearKind cachedKind; int cachedFrame = -1;
        MeleeWeaponDef weapon
        {
            get
            {
                var k = HeldKind;
                if (cachedWeapon == null || cachedFrame != Time.frameCount || cachedKind != k)
                { cachedWeapon = MeleeWeapons.Of(k); cachedKind = k; cachedFrame = Time.frameCount; }
                return cachedWeapon;
            }
        }
        GameObject pickaxeBox;                                           // the hand-tuned pickaxe model
        readonly Dictionary<GearKind, GameObject> heldModels = new Dictionary<GearKind, GameObject>();
        public static float WalkieHeight = 0.34f;                        // metres, antenna included
        public static Vector3 WalkieUp = new Vector3(-0.20f, 0.93f, 0.30f), WalkieFace = new Vector3(-0.20f, 0.35f, -1f);   // long axis (top leans away and left) and the screen normal (towards the eye)
        GameObject flashBox;                                             // the flashlight in hand (Held_Flashlight)
        Light flashLight;
        bool flashOn;                                                    // toggled with the left click while the flashlight is selected
        public static Vector3 FlashDir = new Vector3(-0.12f, 0.20f, 0.97f);   // where the lens points in the hand (Lethal Company: forward, a little up)
        public static float FlashLength = 0.25f;
        public static Vector3 GunDir = new Vector3(-0.10f, 0.06f, 0.99f);   // where the barrel points in the hand: forward, a little to the left and up (the revolver and the sawn-off)
        public static float GunScale = 1.25f;                                // a little bigger than real life so it reads in the hand
        float lastFlashToggle;
        float damageCarry;                                               // host: fractional damage left over from earlier swings
        bool charging, resolvePending;                                   // heavy swing: winding up (click held) / released, waiting for the impact moment
        const float StrikeSeconds = 0.13f, RecoverSeconds = 0.30f;       // heavy swing: release to impact, impact to ready
        GearKind gripKind = (GearKind)255;
        readonly Dictionary<GearKind, Vector3> heldGripEuler = new Dictionary<GearKind, Vector3>();
        readonly Dictionary<GearKind, Transform> leftGrips = new Dictionary<GearKind, Transform>();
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
        public static Vector3 ModelOffset = new Vector3(-0.092f, 0.222f, 0.112f), ModelEuler = new Vector3(337.59f, 54.22f, 242.88f);
        public static float ArmArc = 0.55f, ArmArcDown = 0.3f;   // share of the swing angle that moves the arm (the rest is the wrist)
        public static Vector3 HeldBasePos = new Vector3(0.33f, -0.17f, 0.50f);
        public static float HeldLeanDeg = 25f;   // how far the new weapons lean forward from upright in the hand (read when the models are built)
        public static bool DebugIgnoreCursorLock;   // test hook: swing without a locked mouse cursor (editor automation)
        public static float ModelScale = 0.4f;
        public static Vector3 GripPos = new Vector3(0f, 0f, 0f), GripEuler = Vector3.zero;   // where the right hand sits on the pickaxe visual
        float lastLocalSwing = -99f;
        float lastServerSwing = -99f;
        float swingTime = 1f;
        const float SwingWindup = 0.26f, SwingImpact = 0.46f;
        float SwingSeconds => Mathf.Min(0.38f, weapon.Cooldown * 0.85f);   // a fast weapon swings fast too
        float WindupAngle => weapon.WindupAngle;
        float StrikeAngle => weapon.StrikeAngle;
        bool hitPending;
        float hitPower = 1f;          // 1 = crystal/crab, more for a spider
        float impactFreeze;
        Vector3 pickaxeBasePos, camBasePos;
        float gunKick;                // recoil of the held gun model (1 = a revolver shot), decays fast
        float camKick, camShake;      // impact kick (degrees, look-down) and positional shake, both decay fast

        void Awake()
        {
            cam = GetComponentInChildren<Camera>(true);
            health = GetComponent<PlayerHealth>();
            hallucination = GetComponent<PlayerHallucination>();
            energy = GetComponent<PlayerEnergy>();
            hotbar = GetComponent<PlayerHotbar>();
            pickaxeVisual = transform.Find("CameraPivot/Pickaxe");
            if (pickaxeVisual != null) pickaxeVisual.localPosition = HeldBasePos;
            // Blockbench model (Resources/HeldModels/Pickaxe): the head lies in the swing plane, pick end forward (yaw 180).
            var pkModel = ModelVisual.AttachBare(pickaxeVisual, "HeldModels/PickaxePainted", ModelOffset, 0f, ModelScale);
            if (pkModel != null) pkModel.transform.parent.localRotation = Quaternion.Euler(ModelEuler);
            pickaxeBox = pkModel != null ? pkModel.transform.parent.gameObject : null;
            if (pickaxeVisual != null) pickaxeBasePos = pickaxeVisual.localPosition;
            bodyHook = true;
            if (cam != null) camBasePos = cam.transform.localPosition;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) { enabled = false; if (GetComponent<RemoteHoldDriver>() == null) gameObject.AddComponent<RemoteHoldDriver>(); return; } // other players' hands: RemoteHoldDriver + RemoteArmIK
            BuildWeaponModels();
        }

        /// <summary>Owner only: put the models of the other weapons, the flashlight and the walkie-talkie in the hand (hidden until their slot is selected).
        /// The shapes and poses come from HeldItemBuilder, which other players' avatars use too.</summary>
        void BuildWeaponModels()
        {
            if (pickaxeVisual == null) return;
            foreach (var kind in new[] { GearKind.Bat, GearKind.Shovel, GearKind.Mop, GearKind.Vacuum, GearKind.Flashlight, GearKind.Walkie, GearKind.Revolver, GearKind.Sawnoff })
            {
                var built = HeldItemBuilder.Build(kind, pickaxeVisual);
                if (built.box == null) continue;
                heldGripEuler[kind] = built.gripEuler;
                heldModels[kind] = built.box;
                if (kind == GearKind.Flashlight) { flashBox = built.box; flashLight = built.light; }
            }
        }

        /// <summary>Flashlight in hand: the left click switches the light on or off. No swing, no energy cost.</summary>
        void UpdateFlashlight()
        {
            bool canAct = !(health != null && health.IsDown) && !RockBottom.World.PartItem.BlocksToolsFor(OwnerClientId)
                          && (Cursor.lockState == CursorLockMode.Locked || DebugIgnoreCursorLock);
            if (canAct && PlayerControls.Of(this).PrimaryPressed && Time.time - lastFlashToggle > 0.2f) { lastFlashToggle = Time.time; flashOn = !flashOn; if (hotbar != null && hotbar.FlashOn.Value != flashOn) hotbar.FlashOn.Value = flashOn; }
            // the hotel has its own lighting (same rule as the helmet lamp)
            if (flashLight != null) flashLight.enabled = flashOn && transform.position.x < Hotel.Origin.x - 100f;
            // the beam goes where you look (the hand only sets where it starts), with a little lag like the helmet lamp
            if (flashLight != null && cam != null)
                flashLight.transform.rotation = Quaternion.Slerp(flashLight.transform.rotation, cam.transform.rotation, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        void ShowHeldModel(GearKind kind)
        {
            if (pickaxeBox != null && pickaxeBox.activeSelf != (kind == GearKind.Pickaxe)) pickaxeBox.SetActive(kind == GearKind.Pickaxe);
            foreach (var kv in heldModels)
            {
                bool on = kv.Key == kind;
                if (kv.Value.activeSelf != on) kv.Value.SetActive(on);
            }
        }

        /// <summary>Host: turn a weapon's (possibly fractional) damage into whole hit points; the remainder carries to the next swing.</summary>
        int RollDamage(float d)
        {
            damageCarry += d;
            int whole = Mathf.FloorToInt(damageCarry + 0.0001f);
            damageCarry -= whole;
            return whole;
        }

        bool bodyHook;
        FirstPersonBody fpBody;

        /// <summary>A transform on the shaft where the left hand holds (two-handed weapons). Its Y axis runs along the shaft, its X axis points to the right.</summary>
        Transform MakeLeftGrip(string name, Vector3 shaftDir, float along)
        {
            var go = new GameObject(name);
            go.transform.SetParent(pickaxeVisual, false);
            Vector3 shaft = shaftDir.normalized;
            Vector3 right = Vector3.ProjectOnPlane(Vector3.right, shaft).normalized;
            go.transform.localPosition = shaft * along;   // measured from the right hand along the shaft towards the head (negative = towards the handle end)
            go.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(right, shaft), shaft);
            return go.transform;
        }

        /// <summary>Tell the arms where to hold the tool in hand: the right hand along the shaft, the left hand too for two-handed weapons.</summary>
        void ApplyGrips(GearKind kind)
        {
            if (fpBody == null || pickaxeVisual == null || gripKind == kind) return;
            gripKind = kind;
            Vector3 euler = GripEuler;
            if (kind != GearKind.Pickaxe && heldGripEuler.TryGetValue(kind, out var e)) euler = e;
            fpBody.SetGrip(pickaxeVisual, GripPos, euler);
            Transform left = null;
            if (MeleeWeapons.Of(kind).TwoHanded) leftGrips.TryGetValue(kind, out left);
            fpBody.SetGripLeft(left, Vector3.zero, Vector3.zero);
        }

        /// <summary>Other players see this player's avatar play its melee swing (the held item is parented to the hand bone, so it swings along).</summary>
        [Rpc(SendTo.NotMe)]
        void SwingFxRpc() { var d = GetComponentInChildren<HazmatAnimDriver>(true); if (d != null) d.PlaySwing(); }

        void CancelSwing() { charging = false; resolvePending = false; hitPending = false; swingTime = 1f; }

        /// <summary>Moves the swing along its timeline. Light weapons run it straight through; a heavy weapon winds up for at least ChargeMin seconds,
        /// holds the pose while the click is held, then strikes fast and recovers.</summary>
        void AdvanceSwing(float dt)
        {
            if (swingTime >= 1f) return;
            if (!weapon.Charged) { swingTime += dt / SwingSeconds; return; }
            if (swingTime < SwingWindup)
            {
                swingTime += dt * SwingWindup / weapon.ChargeMin;
                if (charging && swingTime > SwingWindup) swingTime = SwingWindup;
            }
            else if (swingTime == SwingWindup && charging) { }   // holding the wound-up pose
            else if (swingTime < SwingImpact) swingTime += dt * (SwingImpact - SwingWindup) / StrikeSeconds;
            else swingTime += dt * (1f - SwingImpact) / RecoverSeconds;
        }

        void Update()
        {
            if (bodyHook && fpBody == null) fpBody = GetComponentInChildren<FirstPersonBody>(true);
            var kind = HeldKind;
            bool holding = MeleeWeapons.IsMelee(kind) || kind == GearKind.Flashlight || kind == GearKind.Walkie || Gear.IsGun(kind);   // fists, pickaxe, the other melee weapons, the flashlight or the walkie-talkie (the same hand rig)
            ShowHeldModel(kind);
            ApplyGrips(kind);
            if ((charging || resolvePending) && (!holding || !weapon.Charged)) CancelSwing();   // the weapon was swapped away mid-swing
            float dt = Time.deltaTime;
            pickaxeBasePos = Vector3.Lerp(pickaxeBasePos, holding && weapon.TwoHanded ? weapon.TwoHandBase : HeldBasePos, 1f - Mathf.Exp(-12f * dt));
            // Swing animation (owner only; others see the tool at rest). Wind up (tool pulls back), chop forward and down with a lunge,
            // freeze on impact when something was hit (plus a camera kick and shake), then recover.
            if (pickaxeVisual != null)
            {
                if (pickaxeVisual.gameObject.activeSelf != holding) pickaxeVisual.gameObject.SetActive(holding);
                if (resolvePending && swingTime >= SwingImpact) { resolvePending = false; ResolveSwing(); }   // heavy swing: the hit is decided at the impact moment
                if (hitPending && swingTime >= SwingImpact)
                {
                    hitPending = false;
                    impactFreeze = 0.09f;
                    camKick = 2.6f * hitPower * weapon.Kick;
                    camShake = 1f * hitPower * weapon.Kick;
                }
                if (impactFreeze > 0f) impactFreeze -= dt;
                else AdvanceSwing(dt);
                float angle = 0f;
                if (swingTime < 1f)
                {
                    if (swingTime < SwingWindup) angle = Mathf.Lerp(0f, WindupAngle, Mathf.SmoothStep(0f, 1f, swingTime / SwingWindup));
                    else if (swingTime < SwingImpact) { float k = (swingTime - SwingWindup) / (SwingImpact - SwingWindup); angle = Mathf.Lerp(WindupAngle, StrikeAngle, k * k); }
                    else angle = Mathf.Lerp(StrikeAngle, 0f, Mathf.SmoothStep(0f, 1f, (swingTime - SwingImpact) / (1f - SwingImpact)));
                }
                float lunge = Mathf.Max(0f, angle) / StrikeAngle * weapon.Lunge, pull = Mathf.Max(0f, -angle) / -WindupAngle;
                pickaxeVisual.localPosition = pickaxeBasePos + new Vector3(0f, -0.10f * lunge + 0.06f * pull, 0.30f * lunge - 0.12f * pull);
                pickaxeVisual.localRotation = Quaternion.Euler(angle, 0f, 0f);
                if (gunKick > 0.001f)
                {
                    gunKick = Mathf.MoveTowards(gunKick, 0f, dt * 7f);
                    pickaxeVisual.localPosition += new Vector3(0f, 0.012f * gunKick, -0.07f * gunKick);
                    pickaxeVisual.localRotation = Quaternion.Euler(angle - 10f * gunKick, 0f, 0f);
                }
            }

            ApplyCameraKick();

            if (!holding) return;
            if (kind == GearKind.Flashlight) { UpdateFlashlight(); return; }
            if (kind == GearKind.Walkie || Gear.IsGun(kind)) return;   // nothing to swing; the guns fire from PlayerGun
            bool canAct = !(health != null && health.IsDown) && !(energy != null && energy.Exhausted)   // no energy, no swinging
                          && !RockBottom.World.PartItem.BlocksToolsFor(OwnerClientId)                    // both hands on a heavy part
                          && (Cursor.lockState == CursorLockMode.Locked || DebugIgnoreCursorLock);
            if (!canAct) { if (charging || resolvePending) CancelSwing(); return; }
            var controls = PlayerControls.Of(this);
            if (weapon.Charged)
            {
                if (!charging)
                {
                    if (controls.PrimaryPressed && swingTime >= 1f && Time.time - lastLocalSwing >= swingCooldown)
                    { charging = true; swingTime = 0f; hitPending = false; impactFreeze = 0f; SwingFxRpc(); }
                }
                else if (!controls.PrimaryHeld)
                { charging = false; lastLocalSwing = Time.time; resolvePending = true; }   // released: strike (AdvanceSwing still honours the minimum wind-up)
                return;
            }
            if (!controls.PrimaryPressed) return;
            if (Time.time - lastLocalSwing < swingCooldown) return;
            lastLocalSwing = Time.time;
            swingTime = 0f;
            hitPending = false;
            impactFreeze = 0f;
            SwingFxRpc();
            ResolveSwing();
        }

        /// <summary>Anything a swing can land on (so it does not count as a wall).</summary>
        static bool IsSwingTarget(Collider c)
            => c.GetComponentInParent<SpiderAI>() != null || c.GetComponentInParent<BellboyAI>() != null || c.GetComponentInParent<CrabAI>() != null
            || c.GetComponentInParent<IMeleeTarget>() != null || c.GetComponentInParent<CrystalCluster>() != null;

        /// <summary>How far along the view a sweep hit lies. A collider that already overlapped the start of the sweep reports a zero point; use its centre then.</summary>
        static float Along(Transform ct, RaycastHit h)
        {
            Vector3 p = h.point;
            if (h.distance <= 0.0001f && p == Vector3.zero) p = h.collider.bounds.center;
            return Mathf.Max(0f, Vector3.Dot(p - ct.position, ct.forward));
        }

        /// <summary>Owner: find what the swing hits and tell the host. The hit volume is a fat sphere along the view, so a target near the aim line still gets hit;
        /// the first solid thing dead ahead still blocks the swing (nothing is hit through a wall).</summary>
        void ResolveSwing()
        {
            if (hallucination != null && hallucination.TryHitFakeSpider()) return; // hit a hallucinated spider: it dissolves
            var ct = cam.transform;
            Vector3 fwd = ct.forward;
            float wallDist = reach + 1f;
            var rays = Physics.RaycastAll(new Ray(ct.position, fwd), reach, ~0, QueryTriggerInteraction.Ignore);
            Array.Sort(rays, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var rh in rays)
            {
                if (IsSwingTarget(rh.collider)) continue;
                wallDist = rh.distance; break;
            }
            float radius = weapon.HitRadius, back = radius * 0.9f;   // start a little behind the eye so a target right in front is not inside the sphere
            var hits = Physics.SphereCastAll(ct.position - fwd * back, radius, fwd, reach + back, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (Along(ct, hit) > wallDist + 0.05f) break;   // behind a wall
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
                    if (!weapon.Mines) break; // too blunt for crystal: it just blocks the swing
                    hitPending = true; hitPower = 1f;
                    SwingHitRpc(new NetworkObjectReference(cluster.NetworkObject));
                    return;
                }
            }
            SwingMissRpc();
        }

        /// <summary>Host: make this player's tool swing on their own screen (a Neural Tick is swinging them at a teammate).</summary>
        [Rpc(SendTo.Owner)]
        public void ForceSwingRpc()
        {
            swingTime = 0f; hitPending = true; hitPower = 1f; impactFreeze = 0f;
        }

        /// <summary>A shot was fired from this player's gun (owner screen): the gun jumps back and the camera kicks up.</summary>
        public void GunRecoil(float cameraDegrees, float modelKick)
        {
            float feel = Balance.P.gunFeel;
            gunKick = Mathf.Max(gunKick, modelKick * feel);
            if (Mathf.Abs(camKick) < cameraDegrees * feel) camKick = -cameraDegrees * feel;   // negative = the view jumps UP (springs back by itself)
            camShake = Mathf.Max(camShake, 0.9f * modelKick * feel);
            var fp = GetComponent<FirstPersonPlayer>();
            if (fp != null) fp.AddRecoilPitch(cameraDegrees * Balance.P.recoilAimClimb);       // and the aim really climbs: pull it back down
        }

        void ApplyCameraKick()
        {
            if (cam == null || (Mathf.Abs(camKick) <= 0.001f && camShake <= 0.001f)) return;
            float dt = Time.deltaTime;
            camKick = Mathf.MoveTowards(camKick, 0f, dt * 14f);
            camShake = Mathf.MoveTowards(camShake, 0f, dt * 6f);
            var t = cam.transform;
            if (Mathf.Abs(camKick) <= 0.001f && camShake <= 0.001f) { t.localRotation = Quaternion.identity; t.localPosition = camBasePos; return; }
            t.localRotation = Quaternion.Euler(camKick, UnityEngine.Random.Range(-1f, 1f) * camShake * 0.8f, UnityEngine.Random.Range(-1f, 1f) * camShake * 0.6f);
            t.localPosition = camBasePos + UnityEngine.Random.insideUnitSphere * (0.012f * camShake);
        }

        [Rpc(SendTo.Server)]
        void SwingHitRpc(NetworkObjectReference target)
        {
            if (!weapon.Mines) return;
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

        /// <summary>Host: everyone hears this tool land on a monster (pickaxe, shovel, mop, vacuum; the bat and fists keep the monster's own sound).</summary>
        void WeaponHitSound(Vector3 at)
        {
            int k = weapon.Id == "pickaxe" ? 1 : weapon.Id == "shovel" ? 2 : weapon.Id == "mop" ? 3 : weapon.Id == "vacuum" ? 4 : 0;
            if (k != 0) WeaponHitSfxRpc((byte)k, at);
        }

        [Rpc(SendTo.Everyone)]
        void WeaponHitSfxRpc(byte kind, Vector3 at) { CueAudio.PlayWeaponHit(kind, at); }

        [Rpc(SendTo.Server)]
        void SwingSpiderRpc(NetworkObjectReference target)
        {
            if (!AcceptSwing()) return;
            if (!target.TryGet(out NetworkObject no) || !no.IsSpawned) return;
            if (Vector3.Distance(transform.position, no.transform.position) > reach + 2f) return;
            var spider = no.GetComponent<SpiderAI>();
            if (spider == null) return;
            WeaponHitSound(no.transform.position);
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
            WeaponHitSound(no.transform.position);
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
            WeaponHitSound(no.transform.position);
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
            WeaponHitSound(no.transform.position);
            NoiseEvents.Emit(transform.position, noiseRadius, OwnerClientId);
            var stats = GetComponent<PlayerStats>();
            if (stats != null) stats.ServerAddNoise(noiseRadius);
            int dmg = RollDamage(weapon.Damage);
            if (dmg > 0) t.ServerMeleeHit(new MeleeHit(OwnerClientId, transform.position, dmg, weapon.Id));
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
