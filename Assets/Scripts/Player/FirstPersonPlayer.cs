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
        InputAction moveAction, lookAction, jumpAction, sprintAction;
        float pitch;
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

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            moveAction.Enable();
            lookAction.Enable();
            jumpAction.Enable();
            sprintAction.Enable();

            SetCursorLocked(true);
        }

        void UpdateCrouch()
        {
            var kb = Keyboard.current;
            bool want = kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed) && !onRope;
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
            moveAction?.Dispose();
            lookAction?.Dispose();
            jumpAction?.Dispose();
            sprintAction?.Dispose();
            if (IsOwner) SetCursorLocked(false);
        }

        void Update()
        {
            if (!IsOwner) return;

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !RockBottom.UI.DevPanel.Open
                && !RockBottom.UI.PauseMenu.Open && !SessionFlow.PlayerBlocked && !CaveWrapUp.Active)
                SetCursorLocked(true);
            if (RockBottom.UI.DevPanel.Open) return; // the developer panel is open: no movement while typing
            if (RockBottom.UI.PauseMenu.Open || SessionFlow.PlayerBlocked || CaveWrapUp.Active) return; // pause menu, still on the boat, or in the cave wrap-up

            if (health != null && health.IsDown) return; // down: no movement or looking
            if (ledger != null && ledger.Asleep.Value) return; // asleep in bed

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = lookAction.ReadValue<Vector2>() * lookSensitivity;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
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

            Vector2 input = DebugMoveInput ?? moveAction.ReadValue<Vector2>();
            Vector3 dir = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);
            bool running = !crouching && sprintAction.IsPressed() && input.sqrMagnitude > 0.01f && (energy == null || !energy.Exhausted) && !RockBottom.World.PartItem.BlocksRunFor(OwnerClientId);
            float speed = (running ? sprintSpeed : walkSpeed) * RockBottom.World.PartItem.SpeedMultiplierFor(OwnerClientId)
                          * (supplement != null && running ? supplement.RunSpeedMult : 1f) * (crouching ? CrouchSpeedMult : 1f);
            // Water (GDD floor 3): knee-deep water slows and is noisy; deep water cannot be walked, the current carries you to the shore ramp.
            Vector3 feet = transform.position;
            float waterDepth = RockBottom.World.WaterZone.DepthAt(feet, out var waterZone);
            bool deepWater = waterDepth > RockBottom.World.WaterZone.DeepDepth;
            bool wading = waterDepth > RockBottom.World.WaterZone.WadeDepth && !deepWater;
            if (deepWater) running = false;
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
                if (jumpAction.WasPressedThisFrame()) { onRope = false; verticalVelocity = 4f; }
                else if (transform.position.y >= rope.top.y - 0.15f && input.y > 0f) { onRope = false; verticalVelocity = 6f; } // over the lip
                else if (controller.isGrounded && input.y < 0f) onRope = false;
            }
            else
            {
                onRope = false;
                if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                if (jumpAction.WasPressedThisFrame() && controller.isGrounded && !deepWater && !crouching)
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                verticalVelocity += gravity * RunModifiers.Gravity * Time.deltaTime; // Float Therapy lowers gravity (the jump launch speed stays, so jumps get higher)
            }

            float impactSpeed = -verticalVelocity;
            controller.Move((dir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

            // Fall damage (GDD floor 2): landing faster than FallSafeSpeed hurts, never lethal.
            bool grounded = controller.isGrounded;
            if (onRope) wasGrounded = true;
            else if (grounded && !wasGrounded && impactSpeed > PlayerHealth.FallSafeSpeed && health != null
                     && RockBottom.World.WaterZone.DepthAt(transform.position) < 0.5f) // landing in water is soft
                health.FallDamageRpc(impactSpeed);
            if (!onRope) wasGrounded = grounded;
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
