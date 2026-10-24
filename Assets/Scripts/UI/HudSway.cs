using UnityEngine;

namespace RockBottom.UI
{
    /// <summary>
    /// The HUD lags behind the head: turning the mouse pushes the interface the opposite way (and tilts it a hair), then it springs back.
    /// FirstPersonPlayer feeds the mouse movement in; HudBasic draws through <see cref="Matrix"/>.
    /// </summary>
    public static class HudSway
    {
        public static float Gain = 0.10f, MaxPixels = 4f, RollPerPixel = 0.0025f, MaxRoll = 0.3f, Spring = 10f;   // a faint drift, not a wobble
        static Vector2 offset;
        static float roll;

        /// <summary>Raw mouse movement of this frame (pixels).</summary>
        public static void Push(Vector2 look)
        {
            offset = Vector2.ClampMagnitude(offset + new Vector2(-look.x, look.y) * Gain, MaxPixels);   // screen y grows downwards: looking up drags the HUD down
            roll = Mathf.Clamp(roll - look.x * RollPerPixel, -MaxRoll, MaxRoll);
        }

        public static void Tick(float dt)
        {
            float k = 1f - Mathf.Exp(-Spring * dt);
            offset = Vector2.Lerp(offset, Vector2.zero, k);
            roll = Mathf.Lerp(roll, 0f, k);
        }

        /// <summary>GUI matrix that shifts and tilts the whole HUD around the screen centre.</summary>
        public static Matrix4x4 Matrix()
        {
            var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            return Matrix4x4.TRS(c + offset, Quaternion.Euler(0f, 0f, roll), Vector3.one) * Matrix4x4.TRS(-c, Quaternion.identity, Vector3.one);
        }
    }
}
