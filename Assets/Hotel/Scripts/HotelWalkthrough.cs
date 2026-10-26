using UnityEngine;
using UnityEngine.InputSystem;

// Otelde gezinme testi: bağımsız (ağsız) birinci şahıs kontrolcü.
// WASD yürü, fare bak, Shift koş, F el feneri, Esc imleci serbest bırak.
[RequireComponent(typeof(CharacterController))]
public class HotelWalkthrough : MonoBehaviour
{
    public float walkSpeed = 3.5f, runSpeed = 6.5f, mouseSensitivity = 0.12f, gravity = -18f;
    public Transform cam; public Light torch;
    CharacterController cc; float pitch, vy;

    void Start() { cc = GetComponent<CharacterController>(); Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }

    void Update()
    {
        var kb = Keyboard.current; var ms = Mouse.current; if (kb == null || ms == null) return;
        if (kb.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (ms.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            var d = ms.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0, d.x, 0);
            pitch = Mathf.Clamp(pitch - d.y, -85f, 85f); cam.localEulerAngles = new Vector3(pitch, 0, 0);
        }
        float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
        var move = (transform.right * x + transform.forward * z); if (move.sqrMagnitude > 1) move.Normalize();
        float sp = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
        vy = cc.isGrounded ? -1f : vy + gravity * Time.deltaTime;
        cc.Move((move * sp + Vector3.up * vy) * Time.deltaTime);
        if (kb.fKey.wasPressedThisFrame && torch != null) torch.enabled = !torch.enabled;
    }
}
