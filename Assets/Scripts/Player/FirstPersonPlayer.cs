using RockBottom.Core;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>
    /// First-person movement + look for the owning player only.
    /// Non-owners get their camera, listener and controller switched off.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonPlayer : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] Transform cameraPivot;
        [SerializeField] Camera playerCamera;
        [SerializeField] AudioListener audioListener;
        [SerializeField] Renderer bodyRenderer;

        [Header("Movement")]
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float sprintSpeed = 6.5f;
        [SerializeField] float jumpHeight = 1.1f;
        [SerializeField] float gravity = -20f;

        [Header("Look")]
        [SerializeField] float lookSensitivity = 0.1f;
        [SerializeField] float maxPitch = 85f;

        CharacterController controller;
        PlayerHealth health;
        PlayerLedger ledger;
        PlayerSupplement supplement;
        PlayerEnergy energy;
        float runTimer, stepTimer, deepTimer, bridgeTimer;
        bool crackSent;
        float sweepT = -1f, sweepDuration;
        Vector3 sweepFrom, sweepTo;
        PlayerControls controls;
        float pitch, frozenRoll;
        /// <summary>Look pitch in degrees (positive = down). The first-person body leans its spine with it.</summary>
        public float Pitch => pitch;
        /// <summary>Gun recoil (GDD 3.33): the aim itself climbs by this many degrees; the player has to pull it back down.</summary>
        public void AddRecoilPitch(float degrees) { pitch = Mathf.Clamp(pitch - degrees, -maxPitch, maxPitch); }

        /// <summary>Degrees added to the field of view while running (a little speed feel).</summary>
        public static float SprintFovBoost = 3f;
        public bool IsRunning { get; private set; }
        Camera povCam; PlayerHallucination hallu; float fovBase = -1f;

        void UpdateFov()
        {
            if (povCam == null) { povCam = cameraPivot.GetComponentInChildren<Camera>(true); hallu = GetComponent<PlayerHallucination>(); fovBase = -1f; }
            if (povCam == null) return;
            if (fovBase < 0f) fovBase = povCam.fieldOfView;
            if (hallu != null && hallu.Active) return;   // the hallucination drives the field of view itself
            float target = fovBase + (IsRunning ? SprintFovBoost : 0f);
            povCam.fieldOfView = Mathf.Lerp(povCam.fieldOfView, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }
        float flip;              // 0 upright .. 1 upside down (Anti-Gravity Foam): camera rolls 180 and the eye moves to the other end of the capsule
        bool wasFlipped, ceilingContact;
        float verticalVelocity;
        bool wasGrounded = true;
        bool onRope;
        const float RopeClimbSpeed = 2.6f;

        // Crouch (hold C or Left Ctrl): lower capsule and eye, slower, no sprint or jump, only stands up where there is headroom.
        const float CrouchHeight = 1.1f, CrouchSpeedMult = 0.5f, CrouchBlend = 8f;
        float standHeight; Vector3 standCenter, pivotStand;
        bool crouching; float crouchT;
        /// <summary>True while this player is crouched (other systems can read it, e.g. the Animatör's low bar).</summary>
        public bool IsCrouching => crouching;
        /// <summary>HUD hint shown when a rope is within reach but cannot be used (null otherwise).</summary>
        public static string RopeNotice;
        /// <summary>Test hook (editor automation): when set, replaces the WASD move input.</summary>
        public static Vector2? DebugMoveInput;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            standHeight = controller.height; standCenter = controller.center;
            if (cameraPivot != null) pivotStand = cameraPivot.localPosition;
            health = GetComponent<PlayerHealth>();
            ledger = GetComponent<PlayerLedger>();
            supplement = GetComponent<PlayerSupplement>();
            energy = GetComponent<PlayerEnergy>();
        }

        public override void OnNetworkSpawn()
        {
            if (GetComponent<GravityFlipVisual>() == null) gameObject.AddComponent<GravityFlipVisual>();   // every peer sees the flipped body
            if (!IsOwner)
            {
                controller.enabled = false;
                if (playerCamera != null) playerCamera.enabled = false;
                if (audioListener != null) audioListener.enabled = false;
                enabled = false;
                return;
            }

            // Spread players out at spawn so they do not overlap.
            controller.enabled = false;
            transform.position = GameRules.SpawnPosition(OwnerClientId);
            controller.enabled = true;

            if (bodyRenderer != null) bodyRenderer.enabled = false; // own body hidden in first person

            controls = PlayerControls.Of(this); // keyboard and mouse are read there (monsters can take them over)

            SetCursorLocked(true);
        }

        void UpdateCrouch()
        {
            bool want = controls != null && controls.CrouchHeld && !onRope;
            if (want) crouching = true;
            else if (crouching && HasHeadroom()) crouching = false;
            float target = crouching ? 1f : 0f;
            if (Mathf.Approximately(crouchT, target)) return;
            crouchT = Mathf.MoveTowards(crouchT, target, CrouchBlend * Time.deltaTime);
            float h = Mathf.Lerp(standHeight, CrouchHeight, crouchT), drop = standHeight - h;
            controller.height = h;
            controller.center = standCenter - Vector3.up * (drop * 0.5f); // feet stay where they are
            if (cameraPivot != null) cameraPivot.localPosition = pivotStand - Vector3.up * drop;
        }

        bool HasHeadroom()
        {
            float r = controller.radius * 0.9f;
            Vector3 feet = transform.position + standCenter - Vector3.up * (standHeight * 0.5f);
            Vector3 from = feet + Vector3.up * (CrouchHeight - r);
            return !Physics.SphereCast(from, r, Vector3.up, out _, standHeight - CrouchHeight + 0.05f, ~0, QueryTriggerInteraction.Ignore);
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) SetCursorLocked(false);
        }

        void Update()
        {
            if (!IsOwner) return;
            RockBottom.UI.HudSway.Tick(Time.deltaTime);

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !RockBottom.UI.DevPanel.Open && !RockBottom.UI.MonsterTestPanel.Open && !RockBottom.UI.AnimTestPanel.Open
                && !RockBottom.UI.PauseMenu.Open && !SessionFlow.PlayerBlocked && !CaveWrapUp.Active)
                SetCursorLocked(true);
            if (RockBottom.UI.DevPanel.Open) return; // the developer panel is open: no movement while typing
            if (RockBottom.UI.PauseMenu.Open || SessionFlow.PlayerBlocked || CaveWrapUp.Active) return; // pause menu, still on the boat, or in the cave wrap-up

            if (health != null && health.IsDown) return; // down: no movement or looking
            if (ledger != null && ledger.Asleep.Value) return; // asleep in bed

            bool inverted = health != null && health.GravityMult.Value < 0f;
            flip = Mathf.MoveTowards(flip, inverted ? 1f : 0f, 1.6f * Time.deltaTime);
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                // upside down the screen is mirrored: mouse right/up must still move the view right/up on the screen
                float fs = flip > 0.5f ? -1f : 1f;
                Vector2 look = controls.Look * lookSensitivity;
                RockBottom.UI.HudSway.Push(controls.Look);
                transform.Rotate(0f, look.x * fs, 0f);
                pitch = Mathf.Clamp(pitch - look.y * fs, -maxPitch, maxPitch);
                frozenRoll = Mathf.MoveTowards(frozenRoll, health != null && health.Frozen.Value ? 28f : 0f, 90f * Time.deltaTime);
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, frozenRoll + 180f * Mathf.SmoothStep(0f, 1f, flip));
            }

            // Carried by the current (GDD floor 3): after wading into deep water the river sweeps you to the shore ramp. No collisions, no damage.
            if (sweepT >= 0f)
            {
                sweepT += Time.deltaTime / sweepDuration;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sweepT));
                Vector3 pos = Vector3.Lerp(sweepFrom, sweepTo, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.5f);
                controller.enabled = false;
                GetComponent<ClientNetworkTransform>().Teleport(pos, transform.rotation, transform.localScale);
                controller.enabled = true;
                if (sweepT >= 1f) { sweepT = -1f; verticalVelocity = 0f; wasGrounded = true; }
                return;
            }

            // Dragged by a Bellboy: follow it every frame (it walks backwards, facing us). Looking around still works.
            if (dragHolder != null)
            {
                if (Time.time > dragUntil) dragHolder = null;
                else
                {
                    Vector3 pos = dragHolder.position + dragHolder.forward * 0.95f;
                    controller.enabled = false;
                    GetComponent<ClientNetworkTransform>().Teleport(pos, transform.rotation, transform.localScale);
                    controller.enabled = true;
                    verticalVelocity = 0f; wasGrounded = true;
                    return;
                }
            }

            UpdateCrouch();

            Vector2 input = DebugMoveInput ?? controls.Move;
            Vector3 dir = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);
            bool running = !crouching && controls.SprintHeld && input.sqrMagnitude > 0.01f && (energy == null || !energy.Exhausted) && !RockBottom.World.PartItem.BlocksRunFor(OwnerClientId);
            float speed = (running ? sprintSpeed : walkSpeed) * RockBottom.World.PartItem.SpeedMultiplierFor(OwnerClientId)
                          * (supplement != null && running ? supplement.RunSpeedMult : 1f) * (crouching ? CrouchSpeedMult : 1f);
            // Water (GDD floor 3): knee-deep water slows and is noisy; deep water cannot be walked, the current carries you to the shore ramp.
            Vector3 feet = transform.position;
            float waterDepth = RockBottom.World.WaterZone.DepthAt(feet, out var waterZone);
            bool deepWater = waterDepth > RockBottom.World.WaterZone.DeepDepth;
            bool wading = waterDepth > RockBottom.World.WaterZone.WadeDepth && !deepWater;
            if (deepWater) running = false;
            IsRunning = running;
            if (wading) speed *= Balance.P.wadeSpeedMult;
            if (deepWater)
            {
                deepTimer += Time.deltaTime;
                if (deepTimer >= 0.35f && waterZone != null && waterZone.hasExit)
                {
                    sweepFrom = transform.position; sweepTo = waterZone.exit;
                    sweepDuration = Mathf.Clamp(Vector3.Distance(sweepFrom, sweepTo) / Balance.P.deepDriftSpeed, 0.8f, 3f);
                    sweepT = 0f; deepTimer = 0f;
                    DeepWaterRpc();   // the current takes whatever you carried
                    return;
                }
                speed = walkSpeed * 0.4f; // no ramp known: just flounder
            }
            else deepTimer = 0f;

            if (running && energy != null && controller.isGrounded)
            {
                runTimer += Time.deltaTime;
                if (runTimer >= Balance.P.runNoiseInterval) { runTimer = 0f; energy.RunTickRpc(); }
            }
            else runTimer = 0f;

            // Weak bridge (GDD floor 4): running or carrying a medium/large part cracks the boards (warning noise first), then the deck falls.
            var weakDeck = RockBottom.World.CollapseZone.At(feet, out int weakIndex);
            bool tooHeavy = weakDeck != null && controller.isGrounded && (running || RockBottom.World.PartItem.BlocksRopeFor(OwnerClientId));
            if (tooHeavy)
            {
                if (!crackSent && energy != null) { crackSent = true; energy.StepNoiseRpc(Balance.P.bridgeCrackRadius); }
                bridgeTimer += Time.deltaTime;
                if (bridgeTimer >= Balance.P.bridgeCollapseDelay) { bridgeTimer = 0f; crackSent = false; CollapseBridgeRpc(weakIndex); }
            }
            else { bridgeTimer = 0f; crackSent = false; }

            // Quiet footsteps that still make noise: wading (as loud as running) and bridge boards.
            float stepRadius = 0f, stepInterval = 0f;
            if (!running && controller.isGrounded && input.sqrMagnitude > 0.01f)
            {
                if (wading) { stepRadius = Balance.P.wadeNoiseRadius; stepInterval = Balance.P.wadeNoiseInterval; }
                else if (RockBottom.World.CreakZone.OnBridge(feet)) { stepRadius = Balance.P.bridgeCreakRadius; stepInterval = Balance.P.bridgeCreakInterval; }
            }
            if (stepRadius > 0f && energy != null)
            {
                stepTimer += Time.deltaTime;
                if (stepTimer >= stepInterval) { stepTimer = 0f; energy.StepNoiseRpc(stepRadius); }
            }
            else stepTimer = 0f;

            // Rope (GDD floor 2): W/S climb while near a rope; blocked while carrying a medium or large part.
            var rope = RockBottom.World.RopeZone.Near(transform.position);
            bool ropeBlocked = rope != null && RockBottom.World.PartItem.BlocksRopeFor(OwnerClientId);
            RopeNotice = ropeBlocked ? "The rope needs both hands. Put the part down to climb." : null;
            if (rope != null && !ropeBlocked && (onRope || Mathf.Abs(input.y) > 0.1f && !(controller.isGrounded && input.y > 0f && transform.position.y > rope.top.y - 0.4f)))
            {
                onRope = true;
                verticalVelocity = Mathf.Clamp(input.y, -1f, 1f) * RopeClimbSpeed;
                dir = Vector3.zero;
                if (controls.JumpPressed) { onRope = false; verticalVelocity = 4f; }
                else if (transform.position.y >= rope.top.y - 0.15f && input.y > 0f) { onRope = false; verticalVelocity = 6f; } // over the lip
                else if (controller.isGrounded && input.y < 0f) onRope = false;
            }
            else
            {
                onRope = false;
                bool inv = health != null && health.GravityMult.Value < 0f;
                if (!inv && controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                if (inv && ceilingContact && verticalVelocity > 0f) verticalVelocity = 2f;   // walking on the ceiling
                bool onSurface = inv ? ceilingContact : controller.isGrounded;
                if (controls.JumpPressed && onSurface && !deepWater && !crouching)
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity) * (inv ? -1f : 1f);
                verticalVelocity += gravity * RunModifiers.Gravity * (health != null ? health.GravityMult.Value : 1f) * Time.deltaTime; // Float Therapy lowers gravity (the jump launch speed stays, so jumps get higher)
            }

            float impactSpeed = -verticalVelocity;
            controller.Move((dir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
            ceilingContact = (controller.collisionFlags & CollisionFlags.Above) != 0;

            // Anti-Gravity Foam: the ceiling stops the upward float. A hard hit hurts (never lethal), then the player presses against it.
            if (health != null && health.GravityMult.Value < 0f && verticalVelocity > 0f && (controller.collisionFlags & CollisionFlags.Above) != 0)
            {
                if (verticalVelocity > PlayerHealth.FallSafeSpeed * 0.6f) health.FallDamageRpc(verticalVelocity + PlayerHealth.FallSafeSpeed * 0.4f);
                verticalVelocity = 0.5f;
            }

            // Fall damage (GDD floor 2): landing faster than FallSafeSpeed hurts, never lethal.
            bool grounded = controller.isGrounded;
            if (onRope) wasGrounded = true;
            else if (grounded && !wasGrounded && impactSpeed > PlayerHealth.FallSafeSpeed && health != null
                     && RockBottom.World.WaterZone.DepthAt(transform.position) < 0.5f) // landing in water is soft
                health.FallDamageRpc(impactSpeed);
            if (!onRope) wasGrounded = grounded;
        }

        void LateUpdate()
        {
            if (!IsOwner || cameraPivot == null || controller == null) return;
            UpdateFov();
            if (flip <= 0f && !wasFlipped) return;
            wasFlipped = flip > 0f;
            // eye height mirrored about the capsule centre: upside down the head is at the bottom end
            float yNormal = pivotStand.y - (standHeight - controller.height);
            float yFlipped = 2f * controller.center.y - yNormal;
            cameraPivot.localPosition = new Vector3(pivotStand.x, Mathf.Lerp(yNormal, yFlipped, Mathf.SmoothStep(0f, 1f, flip)), pivotStand.z);
        }

        /// <summary>Owner broke a weak bridge: the host checks and tells everyone to drop the deck.</summary>
        [Rpc(SendTo.Server)]
        void CollapseBridgeRpc(int index)
        {
            if (index < 0 || index >= RockBottom.World.CollapseZone.All.Count || RockBottom.World.CollapseZone.All[index].Collapsed) return;
            NoiseEvents.Emit(RockBottom.World.CollapseZone.All[index].Center, 14f, OwnerClientId);   // the crash carries
            BridgeCollapsedRpc(index);
        }

        [Rpc(SendTo.Everyone)]
        void BridgeCollapsedRpc(int index)
        {
            if (index >= 0 && index < RockBottom.World.CollapseZone.All.Count) RockBottom.World.CollapseZone.All[index].Collapse(Balance.P.bridgeRebuildSeconds);
        }

        /// <summary>Owner swept into deep water: the host takes the carried parts (they float back to where they started).</summary>
        [Rpc(SendTo.Server)]
        void DeepWaterRpc()
        {
            RockBottom.World.PartItem.ServerFloatAwayFor(OwnerClientId);
        }

        Transform dragHolder; float dragUntil;

        /// <summary>Host: a Bellboy starts / stops dragging this player (the owner follows its transform smoothly).</summary>
        [Rpc(SendTo.Owner)]
        public void SetDraggedRpc(NetworkObjectReference holder, bool on)
        {
            if (on && holder.TryGet(out NetworkObject no)) { dragHolder = no.transform; dragUntil = Time.time + 60f; }
            else dragHolder = null;
        }

        /// <summary>Host asks the owning client to return to the lobby spawn (start of a new day).</summary>
        [Rpc(SendTo.Owner)]
        public void TeleportToSpawnRpc(Vector3 position)
        {
            controller.enabled = false;
            GetComponent<ClientNetworkTransform>().Teleport(position, transform.rotation, transform.localScale);
            controller.enabled = true;
            verticalVelocity = 0f;
            wasGrounded = true;
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
