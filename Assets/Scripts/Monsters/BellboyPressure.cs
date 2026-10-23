using UnityEngine;

namespace RockBottom.Monsters
{
    /// <summary>
    /// Local pressure effect for the player a Bellboy is hunting: dark red vignette and a heartbeat that speeds up with the level (0..1).
    /// The host sends the level to the target's owner a few times a second (BellboyAI.PressureRpc); it fades on its own when updates stop.
    /// Builds itself at runtime; nothing to place in a scene.
    /// </summary>
    public class BellboyPressure : MonoBehaviour
    {
        static BellboyPressure instance;
        static float target, lastSet = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; target = 0f; lastSet = -99f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("BellboyPressure");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BellboyPressure>();
        }

        public static void Set(float level) { target = Mathf.Clamp01(level); lastSet = Time.time; }

        float level, beatTimer, pulse;
        Texture2D vignette;
        AudioClip beat;
        AudioSource src;

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0f; src.playOnAwake = false;
            vignette = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float dx = (x - 63.5f) / 64f, dy = (y - 63.5f) / 64f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0.35f, 1.1f, r);
                    vignette.SetPixel(x, y, new Color(0.18f, 0f, 0f, a));
                }
            vignette.Apply();
        }

        void Update()
        {
            float want = Time.time - lastSet > 1.5f ? 0f : target;   // updates stopped: fade out
            level = Mathf.MoveTowards(level, want, Time.deltaTime * (want > level ? 0.8f : 0.5f));
            pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 3f);
            if (level < 0.02f) { beatTimer = 0f; return; }

            beatTimer -= Time.deltaTime;
            if (beatTimer <= 0f)
            {
                if (beat == null) beat = RockBottom.Core.Sfx.Load("Monsters/Bellboy/bellboy_heartbeat");
                beatTimer = Mathf.Lerp(1.15f, 0.5f, level);
                pulse = 1f;
                if (beat != null) src.PlayOneShot(beat, 0.25f + 0.6f * level);
            }
        }

        void OnGUI()
        {
            if (level < 0.02f || vignette == null) return;
            GUI.depth = -1000;
            float a = Mathf.Clamp01(level * 0.85f + pulse * 0.12f * level);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), vignette, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }
    }
}
