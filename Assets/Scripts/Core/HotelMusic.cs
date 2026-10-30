using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Lobby music (Resources/Audio/Hotel/lobby_music, a seamless loop): plays 2D on this machine while the local player is in the hotel and not
    /// in the elevator cabin (ElevatorAudio's muzak has the cabin). Fades in and out and resumes where it left off. Volume and fade live in
    /// CaveAmbienceProfile (Hotel sounds section, F1 panel Audio tab). Builds itself at runtime.
    /// </summary>
    public class HotelMusic : MonoBehaviour
    {
        static HotelMusic instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("HotelMusic");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HotelMusic>();
        }

        AudioSource music;
        float env;
        bool started;

        void Update()
        {
            var P = CaveAmbience.Profile;
            bool inHotel = false;
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening && nm.LocalClient != null && nm.LocalClient.PlayerObject != null)
                inHotel = nm.LocalClient.PlayerObject.transform.position.x > Hotel.Origin.x - 100f;

            float target = inHotel && !ElevatorAudio.LocalInCabin && P.lobbyMusicVolume > 0.001f ? 1f : 0f;
            env = Mathf.MoveTowards(env, target, Time.unscaledDeltaTime / Mathf.Max(0.2f, P.lobbyMusicFadeSeconds));

            if (env > 0f)
            {
                if (music == null)
                {
                    var clip = Sfx.Load("Hotel/lobby_music");
                    if (clip == null) { env = 0f; return; }
                    var go = new GameObject("Music");
                    go.transform.SetParent(transform, false);
                    music = go.AddComponent<AudioSource>();
                    music.playOnAwake = false;
                    music.loop = true;
                    music.spatialBlend = 0f;
                    music.priority = 90;
                    music.clip = clip;
                }
                if (!music.isPlaying)
                {
                    if (started) music.UnPause(); else { music.Play(); started = true; }
                }
                music.volume = env * P.lobbyMusicVolume;
            }
            else if (music != null && music.isPlaying)
            {
                music.Pause();   // resumes from here the next time the player is in the lobby
            }
        }
    }
}
