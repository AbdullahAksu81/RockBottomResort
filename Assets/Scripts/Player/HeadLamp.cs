using RockBottom.Core;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Player
{
    /// <summary>
    /// Miner's helmet lamp (GDD 3.3): a spot light that lights where you look, not the surroundings. It follows the view with a
    /// slight lag (helmet sway), narrows and dims as the battery drains and flickers when nearly empty.
    /// Everyone sees every lamp as a cone: the owner syncs the head pitch so remote beams point where that player looks.
    /// </summary>
    public class HeadLamp : NetworkBehaviour
    {
        [SerializeField] Transform pivot;
        [SerializeField] Light lamp;
        [SerializeField] CaveLightingProfile profile;

        public NetworkVariable<float> Pitch = new NetworkVariable<float>(0f,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerEnergy energy;
        PlayerSupplement supplement;
        Quaternion smooth;
        bool init;
        float seed, darkT;

        void Awake() { energy = GetComponent<PlayerEnergy>(); supplement = GetComponent<PlayerSupplement>(); seed = Random.value * 100f; }

        void LateUpdate()
        {
            if (lamp == null || pivot == null) return;
            if (IsSpawned)
            {
                if (IsOwner)
                {
                    float p = pivot.localEulerAngles.x;
                    if (p > 180f) p -= 360f;
                    if (Mathf.Abs(p - Pitch.Value) > 0.5f) Pitch.Value = p;
                }
                else pivot.localRotation = Quaternion.Euler(Pitch.Value, 0f, 0f);
            }

            Quaternion target = pivot.rotation;
            if (!init) { smooth = target; init = true; }
            float follow = profile != null ? profile.lampFollowSpeed : 14f;
            smooth = Quaternion.Slerp(smooth, target, 1f - Mathf.Exp(-follow * Time.deltaTime));
            lamp.transform.rotation = smooth;

            float battery = energy != null ? energy.Lamp.Value : PlayerEnergy.Max;
            float frac = Mathf.Clamp01(battery / 40f);
            float flicker = 1f;
            float flickerBelow = profile != null ? profile.lampFlickerBelow : 10f;
            if (battery < flickerBelow && battery > 0f)
                flicker = Mathf.Lerp(0.35f, 1f, Mathf.PerlinNoise(Time.time * 14f, seed));
            lamp.type = LightType.Spot;
            lamp.intensity = (profile != null ? profile.lampIntensity : 8f) * Mathf.Lerp(0.1f, 1f, frac) * flicker;
            lamp.range = (profile != null ? profile.lampRange : 24f) * Mathf.Lerp(0.6f, 1f, frac);
            float outer = (profile != null ? profile.lampOuterAngle : 60f) * Mathf.Lerp(0.65f, 1f, frac) * (supplement != null ? supplement.LampAngleMult : 1f);
            lamp.spotAngle = outer;
            lamp.innerSpotAngle = Mathf.Min((profile != null ? profile.lampInnerAngle : 28f) * Mathf.Lerp(0.65f, 1f, frac) * (supplement != null ? supplement.LampAngleMult : 1f), outer - 1f);
            // Pitch-dark zones (floor 4): the beam falls short.
            darkT = Mathf.MoveTowards(darkT, DarkZone.At(transform.position + Vector3.up) ? 1f : 0f, Time.deltaTime * 1.5f);
            lamp.range *= Mathf.Lerp(1f, Balance.P.darkLampRangeMult, darkT);
            // The hotel has its own lighting; the lamp stays off there.
            lamp.enabled = transform.position.x < Hotel.Origin.x - 100f;
        }
    }
}
