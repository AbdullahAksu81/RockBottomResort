using RockBottom.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RockBottom.Dev
{
    /// <summary>
    /// Dev-only character viewer (scene Assets/Scenes/CharacterTest.unity): pick suit and hat colour live and look at the hazmat guest up close.
    /// RMB orbit, wheel zoom, Space turntable, R reload the model (after rebuilding the prefab).
    /// </summary>
    public class CharacterSandbox : MonoBehaviour
    {
        public AvatarLook look = new AvatarLook { name = "Tester", suit = 1, hat = 1 };
        public Light sun;

        Camera cam;
        GameObject avatar;
        bool turntable;
        float yaw = 180f, pitch = 8f, dist = 3.2f, spin;
        Vector3 target = new Vector3(0f, 0.95f, 0f);
        Rect panel = new Rect(10, 10, 280, 10);

        void Start() { cam = Camera.main; Rebuild(); }

        void Rebuild()
        {
            if (avatar != null) Destroy(avatar);
            avatar = RockBottom.Player.AvatarBuilder.Build(look.Copy(), null, transform);
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame) Rebuild();
                if (kb.spaceKey.wasPressedThisFrame) turntable = !turntable;
            }
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed) { var d = mouse.delta.ReadValue(); yaw += d.x * 0.3f; pitch = Mathf.Clamp(pitch - d.y * 0.3f, -30f, 70f); }
                dist = Mathf.Clamp(dist - mouse.scroll.ReadValue().y * 0.002f, 1f, 8f);
            }
            if (turntable) spin += Time.deltaTime * 30f;
            if (avatar != null) avatar.transform.localRotation = Quaternion.Euler(0f, spin, 0f);
            if (cam != null)
            {
                cam.transform.position = target + Quaternion.Euler(pitch, yaw, 0f) * new Vector3(0f, 0f, -dist);
                cam.transform.LookAt(target);
            }
        }

        void OnGUI()
        {
            panel = GUILayout.Window(77, panel, _ =>
            {
                GUILayout.Label("Suit  (" + AvatarLook.SuitNames[look.suit] + ")");
                GUILayout.BeginHorizontal();
                for (int i = 0; i < AvatarLook.Suits.Length; i++)
                {
                    var old = GUI.backgroundColor; GUI.backgroundColor = AvatarLook.Suits[i];
                    if (GUILayout.Button(look.suit == i ? "●" : " ", GUILayout.Height(26))) { look.suit = i; Rebuild(); }
                    GUI.backgroundColor = old;
                }
                GUILayout.EndHorizontal();
                GUILayout.Label("Hard hat  (" + AvatarLook.HatNames[look.hat] + ")");
                GUILayout.BeginHorizontal();
                for (int i = 0; i < AvatarLook.Hats.Length; i++)
                {
                    var old = GUI.backgroundColor; GUI.backgroundColor = AvatarLook.Hats[i];
                    if (GUILayout.Button(look.hat == i ? "●" : " ", GUILayout.Height(26))) { look.hat = i; Rebuild(); }
                    GUI.backgroundColor = old;
                }
                GUILayout.EndHorizontal();
                turntable = GUILayout.Toggle(turntable, " Turntable (Space)");
                GUILayout.Label("RMB orbit, wheel zoom, R reload");
                GUI.DragWindow();
            }, "Hazmat viewer");
        }
    }
}
