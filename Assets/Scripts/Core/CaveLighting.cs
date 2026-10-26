using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Local-only: sets ambient light, fog and the camera background from the CaveLightingProfile.
    /// The hotel always uses the bright look; the cave uses the profile's darkness (smoothly blended on the way down).
    /// </summary>
    public class CaveLighting : MonoBehaviour
    {
        [SerializeField] CaveLightingProfile profile;
        float current = -1f;
        /// <summary>True while the local player is below the hotel (read by PS1LookController).</summary>
        public static bool InCave { get; private set; }
        /// <summary>Dev panel: multiplies the scene fog density (the post-process depth fog is separate).</summary>
        public static float FogScale = 1f;

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (profile == null || nm == null || !nm.IsClient || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return;
            var po = nm.LocalClient.PlayerObject;
            bool inHotel = po.transform.position.x > Hotel.Origin.x - 100f;
            InCave = !inHotel;
            float target = inHotel ? 0f : (DarkZone.At(po.transform.position + Vector3.up) ? 1f : profile.caveDarkness);
            current = current < 0f ? target : Mathf.MoveTowards(current, target, Time.deltaTime * 1.5f);

            // Brightness is perceived roughly cubically: a cubic ramp makes the darkness slider feel even across its range.
            float lit = Mathf.Pow(1f - current, 3f);
            // the imported hotel is lit by its own lamps: dim ambient and reflections (see Hotel.ImportedAmbient)
            var hotelAmbient = Hotel.UseImported ? Hotel.ImportedAmbient * Hotel.LightScale : profile.brightAmbient;
            RenderSettings.ambientLight = Color.Lerp(profile.darkAmbient, hotelAmbient, lit);
            RenderSettings.reflectionIntensity = lit * (Hotel.UseImported ? Hotel.ImportedReflection : 1f);   // the skybox would otherwise still light every surface through reflections
            var fog = Color.Lerp(profile.darkFog, profile.brightFog, lit);
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = Mathf.Lerp(profile.brightFogDensity, profile.darkFogDensity, current) * FogScale;
            var cam = po.GetComponentInChildren<Camera>(true);
            if (cam != null) cam.backgroundColor = fog;
        }
    }
}
