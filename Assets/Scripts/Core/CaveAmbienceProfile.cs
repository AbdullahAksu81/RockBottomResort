using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Numbers for the cave soundscape (GDD 3.26). Lives in Assets/Resources/Audio/CaveAmbienceProfile.asset so it can be tuned in the
    /// Inspector or live in the F1 panel's Audio tab (this window only). All volumes are relative; the clips are pre-normalised to about -24 dB RMS.
    /// </summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Cave Ambience Profile")]
    public class CaveAmbienceProfile : ScriptableObject
    {
        [Header("Master")]
        [Range(0f, 1.5f)] public float masterVolume = 1f;
        [Tooltip("Seconds to fade the whole soundscape in on the way down (and out on the way up).")]
        [Range(0.5f, 15f)] public float zoneFadeSeconds = 4f;
        [Tooltip("Play the cave soundscape everywhere (hotel, main menu) so it can be auditioned without riding the elevator.")]
        public bool forceCave = false;

        [Header("Mute layers (to hear one at a time)")]
        public bool muteBeds = false;
        public bool muteTextures = false;
        public bool muteVoices = false;
        public bool muteEvents = false;
        [Tooltip("Also let the very long clips (Long folder) into the texture rotation, to audition them.")]
        public bool includeLongClips = false;

        [Header("Beds (always-on loops)")]
        [Range(0f, 1.5f)] public float subVolume = 0.7f;
        [Range(0f, 1.5f)] public float lowDroneAVolume = 0.7f;
        [Range(0f, 1.5f)] public float lowDroneBVolume = 0.5f;
        [Range(0f, 1.5f)] public float longBedVolume = 0.5f;
        [Tooltip("0 = every bed stays at its volume, 1 = beds swell and sink between silence and full.")]
        [Range(0f, 1f)] public float driftDepth = 0.5f;
        [Tooltip("Rough seconds for one swell of a bed (each bed uses its own multiple of this).")]
        [Range(10f, 180f)] public float driftSeconds = 55f;

        [Header("Textures (one at a time, slowly in and out)")]
        [Range(0f, 1.5f)] public float textureVolume = 0.4f;
        [Range(1f, 20f)] public float textureFadeSeconds = 7f;
        public float textureOnMin = 25f;
        public float textureOnMax = 70f;
        public float textureOffMin = 8f;
        public float textureOffMax = 30f;

        [Header("Voices (rare, quiet, uneasy)")]
        [Range(0f, 1.5f)] public float voiceVolume = 0.25f;
        [Range(1f, 20f)] public float voiceFadeSeconds = 5f;
        public float voiceOnMin = 8f;
        public float voiceOnMax = 22f;
        public float voiceOffMin = 45f;
        public float voiceOffMax = 130f;

        [Header("Events: drips (near, in small bursts)")]
        [Range(0f, 1.5f)] public float dripVolume = 0.7f;
        public float dripEveryMin = 3f;
        public float dripEveryMax = 11f;
        [Range(0f, 1f)] public float dripBurstChance = 0.35f;

        [Header("Events: metal (chains, a gate; far)")]
        [Range(0f, 1.5f)] public float metalVolume = 0.6f;
        public float metalEveryMin = 25f;
        public float metalEveryMax = 70f;

        [Header("Events: growls (very far, muffled)")]
        [Range(0f, 1.5f)] public float growlVolume = 0.5f;
        public float growlEveryMin = 90f;
        public float growlEveryMax = 220f;

        [Header("Silence beats (the soundscape drops out; drips stay)")]
        public bool silenceEnabled = true;
        public float silenceEveryMin = 100f;
        public float silenceEveryMax = 240f;
        public float silenceHoldMin = 3f;
        public float silenceHoldMax = 7f;
        [Range(0f, 1f)] public float growlAfterSilenceChance = 0.5f;

        [Header("Elevator (muzak inside the cabin, door sounds)")]
        [Range(0f, 1.5f)] public float musicVolume = 0.6f;
        [Range(0.2f, 5f)] public float musicFadeSeconds = 1.2f;
        [Tooltip("Cave soundscape level while the player stands inside a cabin (1 = no change).")]
        [Range(0f, 1f)] public float cabinDuck = 0.25f;
        [Tooltip("Play the cabin music everywhere, to audition it.")]
        public bool forceCabin = false;
        [Range(0f, 1.5f)] public float doorVolume = 0.8f;
        [Tooltip("Seconds to hold the door sound back after the doors start to open (the open clip builds up before its thud).")]
        public float doorOpenDelay = 0f;
        [Tooltip("Seconds to hold the door sound back after the doors start to close.")]
        public float doorCloseDelay = 0f;

        [Header("Footsteps and combat sounds")]
        [Range(0f, 1.5f)] public float footstepVolume = 0.7f;
        [Range(0f, 1.5f)] public float hotelFootstepVolume = 0.35f;
        [Tooltip("Metres of ground covered per step while walking / running.")]
        [Range(0.8f, 3f)] public float walkStride = 1.9f;
        [Range(0.8f, 3f)] public float runStride = 1.6f;
        [Tooltip("Horizontal speed (m/s) above which steps count as running.")]
        [Range(2f, 12f)] public float runSpeedThreshold = 5.2f;
        [Range(0f, 1.5f)] public float pickaxeHitVolume = 1f;
        [Tooltip("The dull thump the local player hears when losing health (bites, falls).")]
        [Range(0f, 1.5f)] public float hurtThudVolume = 0.8f;
        [Range(0f, 1.5f)] public float rockLandVolume = 1f;
        [Range(0f, 1.5f)] public float spiderChatterVolume = 0.9f;
        [Tooltip("Seconds before the same spider may chatter again.")]
        [Range(2f, 60f)] public float spiderChatterCooldown = 15f;

        [Header("Hotel sounds (lobby music, desk bell, tool hits)")]
        [Tooltip("Lobby music while the local player is in the hotel (not in the elevator cabin).")]
        [Range(0f, 1f)] public float lobbyMusicVolume = 0.35f;
        [Range(0.2f, 10f)] public float lobbyMusicFadeSeconds = 2.5f;
        [Range(0f, 1.5f)] public float deskBellVolume = 0.8f;
        [Tooltip("Mop, shovel, pickaxe and vacuum landing on a monster (Resources/Audio/Weapons).")]
        [Range(0f, 1.5f)] public float weaponHitVolume = 0.9f;
    }
}
