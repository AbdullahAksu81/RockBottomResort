using RockBottom.Core;
using RockBottom.Monsters;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Screen feedback for the local player's damage (no body needed in first person): camera shake, a ringing ear that fades,
    /// and a darkening vignette with a heartbeat when health is low. <see cref="Bonk"/> adds the cartoon hit (Animatör's slap):
    /// a "BONK!" pop and stars circling the view. Builds itself at runtime; HP loss is detected by watching the local player's health.
    /// </summary>
    public class HurtFx : MonoBehaviour
    {
        static HurtFx instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("HurtFx");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HurtFx>();
        }

        /// <summary>Cartoon hit on the local player: shake, ringing, BONK text and stars.</summary>
        public static void Bonk() { if (instance != null) instance.bonkT = 1f; if (instance != null) instance.Shake(1.4f); instance?.Ring(1f); }

        PlayerHealth health;
        int lastHp = -1;
        float shake, bonkT, ring;
        AudioSource src, ringSrc;
        AudioClip ringClip;
        Texture2D star;
        GUIStyle bonkStyle;
        const int LowHp = 35;

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.playOnAwake = false;
            ringSrc = gameObject.AddComponent<AudioSource>(); ringSrc.spatialBlend = 0f; ringSrc.loop = true; ringSrc.volume = 0f;
            const int rate = 22050;
            var data = new float[rate]; // 1 s loop of a high thin tone (whole cycles so it loops cleanly)
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Sin(i * 2f * Mathf.PI * 3960f / rate) * 0.6f + Mathf.Sin(i * 2f * Mathf.PI * 5400f / rate) * 0.25f;
            ringClip = AudioClip.Create("hurt_ring", data.Length, 1, rate, false);
            ringClip.SetData(data, 0);
            ringSrc.clip = ringClip; ringSrc.Play();

            star = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f;
                    float ang = Mathf.Atan2(dy, dx), r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = 0.55f + 0.45f * Mathf.Cos(5f * (ang - Mathf.PI / 2f)); // 5-point star outline
                    edge = Mathf.Lerp(0.38f, 1f, Mathf.Pow(Mathf.Clamp01((edge - 0.1f) / 0.9f), 2f));
                    star.SetPixel(x, y, r < edge * 0.95f ? new Color(1f, 0.9f, 0.2f, 1f) : new Color(0, 0, 0, 0));
                }
            star.Apply();
        }

        void Shake(float s) { shake = Mathf.Max(shake, s); }

        void Thud(float k)
        {
            var clip = RockBottom.Core.Sfx.Load("Combat/hurt_thud_" + Random.Range(1, 4));
            if (clip == null) return;
            src.pitch = Random.Range(0.94f, 1.06f);
            src.PlayOneShot(clip, RockBottom.Core.CaveAmbience.Profile.hurtThudVolume * Mathf.Lerp(0.6f, 1f, k));
        }
        void Ring(float s) { ring = Mathf.Max(ring, s); }

        PlayerHealth Local()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) { health = null; lastHp = -1; return null; }
            var h = nm.LocalClient.PlayerObject.GetComponent<PlayerHealth>();
            if (h != health) { health = h; lastHp = -1; }
            return health;
        }

        void Update()
        {
            var h = Local();
            float dt = Time.deltaTime;
            if (h != null)
            {
                int hp = h.Health.Value;
                if (lastHp >= 0 && hp < lastHp)
                {
                    float k = Mathf.Clamp01((lastHp - hp) / 30f);
                    Shake(0.5f + 0.7f * k); Thud(k);   // a dull thump instead of the old high ringing (the Animatör's BONK still rings)
                }
                lastHp = hp;
                if (hp > 0 && hp < LowHp) BellboyPressure.Set(0.7f * (1f - hp / (float)LowHp)); // dark edges + heartbeat when nearly dead
            }
            ring = Mathf.MoveTowards(ring, 0f, dt * 0.45f);
            ringSrc.volume = ring * 0.22f;
            bonkT = Mathf.MoveTowards(bonkT, 0f, dt / 1.3f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 3f);
        }

        void LateUpdate()
        {
            if (health == null) return;
            var cam = health.GetComponentInChildren<Camera>(true);
            if (cam == null) return;
            if (shake > 0.001f)
                cam.transform.localRotation = Quaternion.Euler(Random.Range(-1f, 1f) * shake * 2.2f, Random.Range(-1f, 1f) * shake * 1.6f, Random.Range(-1f, 1f) * shake * 3f);
            else if (shake > -1f) { cam.transform.localRotation = Quaternion.identity; shake = -2f; }
            if (shake <= 0f && shake > -2f) shake = -2f;
            if (shake == -2f && bonkT <= 0f) shake = 0f;
        }

        void OnGUI()
        {
            if (bonkT <= 0f) return;
            GUI.depth = -900;
            float w = Screen.width, h = Screen.height;
            float age = 1f - bonkT;                       // 0..1
            float pop = age < 0.12f ? Mathf.SmoothStep(0.3f, 1.25f, age / 0.12f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((age - 0.12f) / 0.15f));
            float fade = Mathf.Clamp01(bonkT / 0.35f);
            if (bonkStyle == null) bonkStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            bonkStyle.fontSize = Mathf.RoundToInt(h * 0.14f * pop);
            var old = GUI.color; var oldMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-9f, new Vector2(w * 0.5f, h * 0.3f));
            string t = L.T("BONK!");
            GUI.color = new Color(0, 0, 0, fade); GUI.Label(new Rect(4, h * 0.2f + 4, w, h * 0.2f), t, bonkStyle);
            GUI.color = new Color(1f, 0.85f, 0.2f, fade); GUI.Label(new Rect(0, h * 0.2f, w, h * 0.2f), t, bonkStyle);
            GUI.matrix = oldMat;
            // stars circling above the view centre
            for (int i = 0; i < 5; i++)
            {
                float a = age * 7f + i * Mathf.PI * 2f / 5f;
                float s = h * 0.07f * (0.8f + 0.3f * Mathf.Sin(age * 20f + i));
                Vector2 c = new Vector2(w * 0.5f + Mathf.Cos(a) * w * 0.17f, h * 0.5f - h * 0.05f + Mathf.Sin(a) * h * 0.06f);
                GUI.color = new Color(1, 1, 1, fade);
                GUIUtility.RotateAroundPivot(age * 360f + i * 40f, c);
                GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), star);
                GUI.matrix = oldMat;
            }
            GUI.color = old;
        }
    }
}
