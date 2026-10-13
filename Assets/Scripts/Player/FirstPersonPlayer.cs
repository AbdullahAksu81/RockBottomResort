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
        float runTimer;
        InputAction moveAction, lookAction, jumpAction, sprintAction;
        float pitch;
        float verticalVelocity;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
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

            Vector2 input = moveAction.ReadValue<Vector2>();
            Vector3 dir = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);
            bool running = sprintAction.IsPressed() && input.sqrMagnitude > 0.01f && (energy == null || !energy.Exhausted) && !RockBottom.World.PartItem.BlocksRunFor(OwnerClientId);
            float speed = (running ? sprintSpeed : walkSpeed) * RockBottom.World.PartItem.SpeedMultiplierFor(OwnerClientId)
                          * (supplement != null && running ? supplement.RunSpeedMult : 1f);
            if (running && energy != null && controller.isGrounded)
            {
                runTimer += Time.deltaTime;
                if (runTimer >= Balance.P.runNoiseInterval) { runTimer = 0f; energy.RunTickRpc(); }
            }
            else runTimer = 0f;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (jumpAction.WasPressedThisFrame() && controller.isGrounded)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            verticalVelocity += gravity * RunModifiers.Gravity * Time.deltaTime; // Float Therapy lowers gravity (the jump launch speed stays, so jumps get higher)

            controller.Move((dir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        /// <summary>Host asks the owning client to return to the lobby spawn (start of a new day).</summary>
        [Rpc(SendTo.Owner)]
        public void TeleportToSpawnRpc(Vector3 position)
        {
            controller.enabled = false;
            GetComponent<ClientNetworkTransform>().Teleport(position, transform.rotation, transform.localScale);
            controller.enabled = true;
            verticalVelocity = 0f;
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
