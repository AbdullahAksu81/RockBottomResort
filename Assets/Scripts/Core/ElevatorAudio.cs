using System.Collections.Generic;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Local-only elevator sound (GDD 3.27): the muzak that plays while the local player stands inside either cabin (fades in and
    /// out and resumes where it left off, so a whole day of short visits adds up to one track) and the 3D door sounds. The door
    /// sounds are triggered from <see cref="Cabin"/> by the networked door state, so everyone nearby hears the same thing.
    /// Builds itself at runtime; numbers live in CaveAmbienceProfile (Elevator section, F1 panel Audio tab).
    /// </summary>
    public class ElevatorAudio : MonoBehaviour
    {
        const string MusicPath = "Audio/Elevator/music_local_elevator";
        const string OpenPath = "Audio/Elevator/door_open";
        const string ClosePath = "Audio/Elevator/door_close";

        static ElevatorAudio instance;

        /// <summary>True while the local player is inside a cabin (also used to turn the cave soundscape down in there).</summary>
        public static bool LocalInCabin { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; LocalInCabin = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("ElevatorAudio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ElevatorAudio>();
        }

        AudioSource music;
        float env;
        bool started;
        AudioClip openClip, closeClip;
        readonly List<AudioSource> doors = new List<AudioSource>();

        /// <summary>Called by a cabin when its doors start to open or close.</summary>
        public static void PlayDoor(Vector3 position, bool closing)
        {
            if (instance != null) instance.Door(position, closing);
        }

        void Door(Vector3 position, bool closing)
        {
            var P = CaveAmbience.Profile;
            if (openClip == null) openClip = Resources.Load<AudioClip>(OpenPath);
            if (closeClip == null) closeClip = Resources.Load<AudioClip>(ClosePath);
            var clip = closing ? closeClip : openClip;
            if (clip == null || P.doorVolume <= 0.001f) return;

            AudioSource s = null;
            foreach (var d in doors) if (!d.isPlaying) { s = d; break; }
            if (s == null && doors.Count < 4)
            {
                var go = new GameObject("Door" + doors.Count);
                go.transform.SetParent(transform, false);
                s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 4f;
                s.maxDistance = 40f;
                s.dopplerLevel = 0f;
                doors.Add(s);
            }
            if (s == null) return;
            s.transform.position = position;
            s.clip = clip;
            s.volume = P.doorVolume;
            s.pitch = Random.Range(0.97f, 1.03f);
            float delay = closing ? P.doorCloseDelay : P.doorOpenDelay;
            if (delay > 0.01f) s.PlayDelayed(delay); else s.Play();
        }

        static bool ComputeInCabin()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.LocalClient == null || nm.LocalClient.PlayerObject == null) return false;
            Vector3 p = nm.LocalClient.PlayerObject.transform.position;
            return (Cabin.Hotel != null && Cabin.Hotel.Contains(p, 0.2f)) || (Cabin.Cave != null && Cabin.Cave.Contains(p, 0.2f));
        }

        void Update()
        {
            var P = CaveAmbience.Profile;
            LocalInCabin = P.forceCabin || ComputeInCabin();

            float target = LocalInCabin && P.musicVolume > 0.001f ? 1f : 0f;
            env = Mathf.MoveTowards(env, target, Time.unscaledDeltaTime / Mathf.Max(0.2f, P.musicFadeSeconds));

            if (env > 0f)
            {
                if (music == null)
                {
                    var clip = Resources.Load<AudioClip>(MusicPath);
                    if (clip == null) { env = 0f; return; }
                    var go = new GameObject("Music");
                    go.transform.SetParent(transform, false);
                    music = go.AddComponent<AudioSource>();
                    music.playOnAwake = false;
                    music.loop = true;
                    music.spatialBlend = 0f;
                    music.priority = 80;
                    music.clip = clip;
                }
                if (!music.isPlaying)
                {
                    if (started) music.UnPause(); else { music.Play(); started = true; }
                }
                music.volume = env * P.musicVolume;
            }
            else if (music != null && music.isPlaying)
            {
                music.Pause();      // resumes from here the next time the player steps into a cabin
            }
        }
    }
}
