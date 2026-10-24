using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Player
{
    /// <summary>
    /// The one place that reads this player's keyboard and mouse (owner only).
    /// Movement, look, jump, run, crouch, hit (left click), throw (right click), interact (E) and drop (F) all come from here,
    /// so a monster can hand them to someone else: Ruh Değiştirici feeds the partner's input, Neural Tick feeds scripted input.
    /// NOT routed through here (always the player's own keys): hotbar selection, menus (Esc, F1), the give-item keys G/H/J/K.
    ///
    /// Use <see cref="Of"/> from owner-side code; it adds this component on first use.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class PlayerControls : MonoBehaviour
    {
        /// <summary>One frame of control values. Pressed flags are true only in the frame they happened.</summary>
        public struct Frame
        {
            public Vector2 move;      // WASD, -1..1
            public Vector2 look;      // raw mouse delta (pixels); FirstPersonPlayer multiplies by sensitivity
            public bool jumpPressed, sprintHeld, crouchHeld;
            public bool primaryPressed;   // left click: swing the pickaxe, use item, throw glow stick, hit the ball
            public bool primaryHeld;      // left button is down (charged swings: hold to wind up, release to strike)
            public bool secondaryPressed; // right click: throw a rock
            public bool interactPressed, interactHeld; // E
            public bool dropPressed;      // F: put a carried part down

            public bool IsIdle => move.sqrMagnitude < 1e-4f && look.sqrMagnitude < 1e-4f && !jumpPressed && !sprintHeld && !crouchHeld
                                  && !primaryPressed && !primaryHeld && !secondaryPressed && !interactPressed && !interactHeld && !dropPressed;
        }

        /// <summary>While another player's input drives this body, the look speed is limited so a stranger's mouse cannot make you sick (raw pixels per second).</summary>
        public static float OverrideLookMaxPerSecond = 700f;

        InputAction moveAction, lookAction, jumpAction, sprintAction, interactAction;
        PlayerHealth health;
        Frame local, current, pending;
        bool overridden;
        float lastOverridePush = -999f;

        /// <summary>Time after the last pushed override frame before an override source counts as gone (the body then stands still).</summary>
        public const float OverrideStaleSeconds = 0.5f;

        public static PlayerControls Of(Component c)
        {
            if (c == null) return null;
            var pc = c.GetComponent<PlayerControls>();
            return pc != null ? pc : c.gameObject.AddComponent<PlayerControls>();
        }

        // ---- what the game reads ----
        public Vector2 Move => current.move;
        public Vector2 Look => current.look;
        public bool JumpPressed => current.jumpPressed;
        public bool SprintHeld => current.sprintHeld;
        public bool CrouchHeld => current.crouchHeld;
        public bool PrimaryPressed => current.primaryPressed;
        public bool PrimaryHeld => current.primaryHeld;
        public bool SecondaryPressed => current.secondaryPressed;
        public bool InteractPressed => current.interactPressed;
        public bool InteractHeld => current.interactHeld;
        public bool DropPressed => current.dropPressed;

        /// <summary>True while an outside source (not this player's own devices) drives this body.</summary>
        public bool Overridden => overridden;

        float pullUntil, pullSpeed = 1f; Vector3 pullTarget;
        /// <summary>Owner side: walk this player toward a world point for the next half second (renew it to keep pulling).</summary>
        public void SetPull(Vector3 target, float speed = 1f) { pullTarget = target; pullSpeed = speed; pullUntil = Time.unscaledTime + 0.5f; }
        public bool Pulled => pullUntil > Time.unscaledTime;

        /// <summary>This player's own devices this frame, even while overridden (what a partner or the host should be sent).</summary>
        public Frame Local => local;

        /// <summary>Own devices, but all zero while a menu is open or the cursor is free: nothing leaks to whoever is steering from this player's keys.</summary>
        public Frame LocalGated => InputAllowed ? local : default;

        public static bool InputAllowed =>
            Cursor.lockState == CursorLockMode.Locked && !RockBottom.UI.PauseMenu.Open && !RockBottom.UI.DevPanel.Open && !RockBottom.UI.MonsterTestPanel.Open && !RockBottom.UI.AnimTestPanel.Open;

        void Awake()
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            health = GetComponent<PlayerHealth>();
            moveAction.Enable(); lookAction.Enable(); jumpAction.Enable(); sprintAction.Enable(); interactAction.Enable();
        }

        void OnDestroy()
        {
            moveAction?.Dispose(); lookAction?.Dispose(); jumpAction?.Dispose(); sprintAction?.Dispose(); interactAction?.Dispose();
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            local = new Frame
            {
                move = moveAction.ReadValue<Vector2>(),
                look = lookAction.ReadValue<Vector2>(),
                jumpPressed = jumpAction.WasPressedThisFrame(),
                sprintHeld = sprintAction.IsPressed(),
                crouchHeld = kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed),
                primaryPressed = mouse != null && mouse.leftButton.wasPressedThisFrame,
                primaryHeld = mouse != null && mouse.leftButton.isPressed,
                secondaryPressed = mouse != null && mouse.rightButton.wasPressedThisFrame,
                interactPressed = interactAction.WasPressedThisFrame(),
                interactHeld = interactAction.IsPressed(),
                dropPressed = kb != null && kb.fKey.wasPressedThisFrame,
            };

            // Disco Eye: a monster walks the player toward a point (the player keeps full control of the camera).
            if (pullUntil > Time.unscaledTime)
            {
                var d = pullTarget - transform.position; d.y = 0f;
                if (d.magnitude > 1.2f)
                {
                    d.Normalize();
                    local.move = new Vector2(Vector3.Dot(d, transform.right), Vector3.Dot(d, transform.forward)) * Mathf.Clamp01(pullSpeed);
                    local.sprintHeld = false;
                }
                else local.move = Vector2.zero;
            }

            // Hypnotised (Disco Eye): the walk comes from the pull only; no jumping, hitting, throwing or dropping while in the trance.
            if (health != null && health.Hypnotized.Value)
            {
                local.jumpPressed = local.primaryPressed = local.secondaryPressed = local.dropPressed = false;
                local.primaryHeld = false;
                local.crouchHeld = false; local.sprintHeld = false;
                if (pullUntil <= Time.unscaledTime) local.move = Vector2.zero;
            }

            if (health != null && health.Frozen.Value) { var lookOnly = default(Frame); lookOnly.look = local.look; current = lookOnly; pending = default; return; } // frozen solid: only looking around gets through

            if (!overridden) { current = local; return; }

            // Overridden: the pushed frames drive the body. One-shot flags are consumed here, held values stay until the source stops.
            bool stale = Time.unscaledTime - lastOverridePush > OverrideStaleSeconds;
            current = stale ? default : pending;
            current.look = Vector2.ClampMagnitude(current.look, OverrideLookMaxPerSecond * Time.unscaledDeltaTime);
            pending.look = Vector2.zero;
            pending.jumpPressed = pending.primaryPressed = pending.secondaryPressed = pending.interactPressed = pending.dropPressed = false;
        }

        /// <summary>Start or stop letting outside frames drive this body. Stopping hands control back to the player's own devices.</summary>
        public void SetOverride(bool on)
        {
            if (overridden == on) return;
            overridden = on;
            pending = default;
            if (!on) current = local;
        }

        /// <summary>Feed one frame of someone else's input. Look deltas add up, pressed flags latch until the next Update, held values replace the last ones.</summary>
        public void PushOverride(in Frame f)
        {
            if (!overridden) return;
            lastOverridePush = Time.unscaledTime;
            pending.move = f.move;
            pending.look += f.look;
            pending.sprintHeld = f.sprintHeld; pending.crouchHeld = f.crouchHeld; pending.interactHeld = f.interactHeld; pending.primaryHeld = f.primaryHeld;
            pending.jumpPressed |= f.jumpPressed; pending.primaryPressed |= f.primaryPressed; pending.secondaryPressed |= f.secondaryPressed;
            pending.interactPressed |= f.interactPressed; pending.dropPressed |= f.dropPressed;
        }
    }
}
