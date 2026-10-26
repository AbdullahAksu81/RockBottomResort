using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RockBottom.Core
{
    /// <summary>
    /// Drives the PS1 + Lethal-Company full-screen look.  Two presets:
    /// Hotel = clean, bright, light PS1 (Machine Party style);
    /// Cave  = low-res, posterised, foggy, dark (Lethal Company style).
    /// Blends by <see cref="CaveLighting.InCave"/>.
    /// Auto-spawns at startup, no scene setup needed. F3 toggles the effect.
    /// </summary>
    public class PS1LookController : MonoBehaviour
    {
        // ────────────────────────────────────────────────────────────────────
        //  Look preset
        // ────────────────────────────────────────────────────────────────────
        [System.Serializable]
        public struct Look
        {
            [Header("Resolution")]
            [Range(120f, 1080f)] public float pixelHeight;
            [Range(0f, 1f)] public float smooth;

            [Header("Colour")]
            [Range(0f, 256f)] public float levels;
            [Range(0f, 2f)] public float dither;
            [Range(0f, 0.3f)] public float grain;
            [Range(0f, 1f)] public float vignette;
            [Range(0f, 2f)] public float saturation;
            public Color tint;

            [Header("Lethal Company - Visor + Fog")]
            [Range(0f, 0.6f)] public float barrel;
            [Range(0f, 32f)] public float lightLevels;
            [Range(0.5f, 4f)] public float exposure;
            [Range(0f, 0.4f)] public float visor;
            [Range(0f, 0.2f)] public float fogDensity;
            public Color fogColor;

            [Header("Edge Detection")]
            [Range(0f, 1f)] public float edgeOn;
            [Range(0f, 1f)] public float edgeDepthThreshold;
            [Range(0f, 2f)] public float edgeNormalThreshold;
            [Range(0.2f, 3f)] public float edgeThickness;   // in low-res pixels
            [Range(5f, 100f)] public float edgeFade;        // metres: lines fade out by this distance
            public Color edgeColor;

            [Header("Bloom")]
            [Range(0f, 2f)] public float bloomIntensity;
            [Range(0f, 3f)] public float bloomThreshold;
            [Range(0f, 1f)] public float bloomScatter;
        }

        // ── Presets ──
        public Look hotel = new Look
        {
            pixelHeight = 720, smooth = 1f, levels = 64, dither = 0.3f,
            grain = 0.0f, vignette = 0.10f, saturation = 1.15f,
            tint = new Color(1.04f, 1.0f, 0.95f),
            barrel = 0f, lightLevels = 0, exposure = 1f, visor = 0f, fogDensity = 0f,
            fogColor = new Color(0.15f, 0.15f, 0.18f),
            edgeOn = 0f, edgeDepthThreshold = 0.1f, edgeNormalThreshold = 0.5f,
            edgeThickness = 0.5f, edgeFade = 30f, edgeColor = new Color(0, 0, 0, 0.6f),
            bloomIntensity = 0.15f, bloomThreshold = 1.2f, bloomScatter = 0.5f
        };

        public Look cave = new Look
        {
            pixelHeight = 520, smooth = 0f, levels = 0, dither = 0f,
            grain = 0f, vignette = 0.25f, saturation = 0.85f,
            tint = new Color(0.92f, 1.0f, 0.95f),
            barrel = 0.25f, lightLevels = 16, exposure = 1.4f, visor = 0.10f, fogDensity = 0.015f,
            fogColor = new Color(0.02f, 0.03f, 0.04f),
            edgeOn = 1f, edgeDepthThreshold = 0.08f, edgeNormalThreshold = 0.4f,
            edgeThickness = 0.5f, edgeFade = 30f, edgeColor = new Color(0, 0, 0, 0.85f),
            bloomIntensity = 0.40f, bloomThreshold = 0.8f, bloomScatter = 0.65f
        };

        public float blendSpeed = 1.5f;

        public enum ForceLook { Auto, Hotel, Cave }
        /// <summary>Dev panel preview: lock the look to one preset regardless of where the player is.</summary>
        public ForceLook force = ForceLook.Auto;

        public static PS1LookController Instance { get; private set; }
        public static bool Enabled { get => enabledFx; set => enabledFx = value; }
        /// <summary>F1 panel: use the cave look (Lethal Company style) in the hotel as well. Saved between sessions.</summary>
        public static bool CaveLookInHotel
        {
            get => PlayerPrefs.GetInt("ps1.caveLookInHotel", 0) == 1;
            set => PlayerPrefs.SetInt("ps1.caveLookInHotel", value ? 1 : 0);
        }
        Look hotel0, cave0;

        public void ResetToDefaults() { hotel = hotel0; cave = cave0; }

        /// <summary>Both presets as C# source, to paste back into this file once a look is tuned in the dev panel.</summary>
        public string ToCode()
        {
            var sb = new System.Text.StringBuilder();
            AppendLook(sb, "hotel", hotel); AppendLook(sb, "cave", cave);
            return sb.ToString();
        }

        static void AppendLook(System.Text.StringBuilder sb, string name, Look l)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            sb.Append("public Look ").Append(name).Append(" = new Look\n{\n");
            foreach (var f in typeof(Look).GetFields())
            {
                object v = f.GetValue(l);
                string txt = v is Color c ? $"new Color({c.r.ToString("0.###", ci)}f, {c.g.ToString("0.###", ci)}f, {c.b.ToString("0.###", ci)}f, {c.a.ToString("0.###", ci)}f)"
                                          : ((float)v).ToString("0.####", ci) + "f";
                sb.Append("    ").Append(f.Name).Append(" = ").Append(txt).Append(",\n");
            }
            sb.Append("};\n");
        }

        // ────────────────────────────────────────────────────────────────────
        //  Internals
        // ────────────────────────────────────────────────────────────────────
        static bool enabledFx = true;
        float t = -1f;

        // Shader property IDs — existing
        static readonly int On = Shader.PropertyToID("_PS1_On"),
            Px = Shader.PropertyToID("_PS1_PixelHeight"),
            Sm = Shader.PropertyToID("_PS1_Smooth"),
            Lv = Shader.PropertyToID("_PS1_Levels"),
            Di = Shader.PropertyToID("_PS1_Dither"),
            Gr = Shader.PropertyToID("_PS1_Grain"),
            Vi = Shader.PropertyToID("_PS1_Vignette"),
            Sa = Shader.PropertyToID("_PS1_Saturation"),
            Ti = Shader.PropertyToID("_PS1_Tint");

        // Shader property IDs — Lethal Company enhancements
        static readonly int Ba = Shader.PropertyToID("_PS1_Barrel"),
            LL = Shader.PropertyToID("_PS1_LightLevels"),
            FD = Shader.PropertyToID("_PS1_FogDensity"),
            FC = Shader.PropertyToID("_PS1_FogColor"),
            Ex = Shader.PropertyToID("_PS1_Exposure"),
            Vs = Shader.PropertyToID("_PS1_Visor"),
            EF = Shader.PropertyToID("_Edge_Fade");

        // Shader property IDs — edge detection
        static readonly int EOn = Shader.PropertyToID("_Edge_On"),
            EDT = Shader.PropertyToID("_Edge_DepthThreshold"),
            ENT = Shader.PropertyToID("_Edge_NormalThreshold"),
            ETh = Shader.PropertyToID("_Edge_Thickness"),
            EC  = Shader.PropertyToID("_Edge_Color");

        // Volume references
        Bloom _bloom;

        // ────────────────────────────────────────────────────────────────────
        //  Lifecycle
        // ────────────────────────────────────────────────────────────────────

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (FindFirstObjectByType<PS1LookController>() != null) return;
            var go = new GameObject("PS1LookController");
            DontDestroyOnLoad(go);
            go.AddComponent<PS1LookController>();
        }

        void Awake()
        {
            Instance = this;
            hotel0 = hotel; cave0 = cave;
            var vol = GetComponent<Volume>();
            if (vol == null)
                SetupVolume();
            else if (vol.profile != null)
                vol.profile.TryGet(out _bloom);
        }

        void OnDestroy()
        {
            var vol = GetComponent<Volume>();
            if (vol != null && vol.profile != null)
                Destroy(vol.profile);
        }

        void SetupVolume()
        {
            var vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 50;   // lower than scene volumes so they can still override
            vol.profile  = ScriptableObject.CreateInstance<VolumeProfile>();

            _bloom = vol.profile.Add<Bloom>();
            _bloom.active = true;
            _bloom.intensity.Override(hotel.bloomIntensity);
            _bloom.threshold.Override(hotel.bloomThreshold);
            _bloom.scatter.Override(hotel.bloomScatter);
        }

        // ────────────────────────────────────────────────────────────────────
        //  Update — push globals every frame
        // ────────────────────────────────────────────────────────────────────

        void Update()
        {
            // F3 debug toggle
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) enabledFx = !enabledFx;

            Shader.SetGlobalFloat(On, enabledFx ? 1f : 0f);
            Shader.SetGlobalFloat(EOn, 0f);
            if (!enabledFx) return;

            float target = force == ForceLook.Hotel ? 0f : force == ForceLook.Cave ? 1f : (CaveLighting.InCave || CaveLookInHotel ? 1f : 0f);
            t = t < 0f ? target : Mathf.MoveTowards(t, target, Time.unscaledDeltaTime * blendSpeed);

            // ── Resolution (snaps) ──
            Shader.SetGlobalFloat(Px, t > 0.5f ? cave.pixelHeight : hotel.pixelHeight);
            Shader.SetGlobalFloat(Sm, t > 0.5f ? cave.smooth     : hotel.smooth);

            // ── Colour (blends) ──
            Shader.SetGlobalFloat(Lv, t > 0.5f ? cave.levels : hotel.levels);   // 0 means off: never lerp through 2..10 (heavy banding flash)
            Shader.SetGlobalFloat(Di, Mathf.Lerp(hotel.dither,     cave.dither,     t));
            Shader.SetGlobalFloat(Gr, Mathf.Lerp(hotel.grain,      cave.grain,      t));
            Shader.SetGlobalFloat(Vi, Mathf.Lerp(hotel.vignette,   cave.vignette,   t));
            Shader.SetGlobalFloat(Sa, Mathf.Lerp(hotel.saturation, cave.saturation, t));
            Shader.SetGlobalColor(Ti, Color.Lerp(hotel.tint,       cave.tint,       t));

            // ── Lethal Company enhancements (blends) ──
            Shader.SetGlobalFloat(Ba, Mathf.Lerp(hotel.barrel,      cave.barrel,      t));
            Shader.SetGlobalFloat(LL, t > 0.5f ? cave.lightLevels : hotel.lightLevels);
            Shader.SetGlobalFloat(FD, Mathf.Lerp(hotel.fogDensity,  cave.fogDensity,  t));
            Shader.SetGlobalFloat(Ex, Mathf.Lerp(hotel.exposure,    cave.exposure,    t));
            Shader.SetGlobalFloat(Vs, Mathf.Lerp(hotel.visor,       cave.visor,       t));
            Shader.SetGlobalFloat(EF, Mathf.Lerp(hotel.edgeFade,    cave.edgeFade,    t));
            Shader.SetGlobalColor(FC, Color.Lerp(hotel.fogColor,    cave.fogColor,    t));

            // ── Edge detection (blends) ──
            Shader.SetGlobalFloat(EOn, Mathf.Lerp(hotel.edgeOn,              cave.edgeOn,              t));
            Shader.SetGlobalFloat(EDT, Mathf.Lerp(hotel.edgeDepthThreshold,  cave.edgeDepthThreshold,  t));
            Shader.SetGlobalFloat(ENT, Mathf.Lerp(hotel.edgeNormalThreshold, cave.edgeNormalThreshold, t));
            Shader.SetGlobalFloat(ETh, Mathf.Lerp(hotel.edgeThickness,       cave.edgeThickness,       t));
            Shader.SetGlobalColor(EC,  Color.Lerp(hotel.edgeColor,           cave.edgeColor,           t));

            // ── Volume — Bloom (blends) ──
            if (_bloom != null)
            {
                _bloom.intensity.Override(Mathf.Lerp(hotel.bloomIntensity, cave.bloomIntensity, t));
                _bloom.threshold.Override(Mathf.Lerp(hotel.bloomThreshold, cave.bloomThreshold, t));
                _bloom.scatter.Override(  Mathf.Lerp(hotel.bloomScatter,   cave.bloomScatter,   t));
            }
        }
    }
}
