using System.Collections.Generic;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Local-only cave soundscape (GDD 3.26). The hotel is quiet; below ground a few layers fade in:
    /// beds (always-on low loops that swell and sink), one slow texture and a rare uneasy voice at a time, 3D one-shots around the
    /// player (drips in small bursts, far chains, very far muffled growls) and now and then a short silence where everything but the
    /// drips drops out. It builds itself at runtime, so no scene setup is needed; numbers live in CaveAmbienceProfile.
    /// </summary>
    public class CaveAmbience : MonoBehaviour
    {
        const string ProfilePath = "Audio/CaveAmbienceProfile";

        static CaveAmbience instance;
        static CaveAmbienceProfile profile;

        /// <summary>One line of live state for the F1 panel's Audio tab.</summary>
        public static string DebugLine = "";

        public static CaveAmbienceProfile Profile
        {
            get
            {
                if (profile == null)
                {
                    profile = Resources.Load<CaveAmbienceProfile>(ProfilePath);
                    if (profile == null) profile = ScriptableObject.CreateInstance<CaveAmbienceProfile>();
                }
                return profile;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; profile = null; DebugLine = ""; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("CaveAmbience");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CaveAmbience>();
        }

        // ------------------------------------------------------------------ state

        sealed class Bed
        {
            public AudioSource src;
            public string key;
            public float seed, periodMul, env;
        }

        sealed class Slot
        {
            public AudioSource src;
            public string clipName = "";
            public int phase;               // 0 idle, 1 fading in, 2 holding, 3 fading out
            public float env, next, holdUntil;
        }

        sealed class Pending { public float at; public AudioClip clip; public Vector3 pos; public float vol, pitch; }

        readonly List<Bed> beds = new List<Bed>();
        readonly List<AudioClip> textureClips = new List<AudioClip>();
        readonly List<AudioClip> longClips = new List<AudioClip>();
        readonly List<AudioClip> voiceClips = new List<AudioClip>();
        readonly List<AudioClip> drips = new List<AudioClip>();
        readonly List<AudioClip> metalMoves = new List<AudioClip>();
        readonly List<AudioClip> metalSpecials = new List<AudioClip>();
        readonly List<AudioClip> growls = new List<AudioClip>();
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly List<Pending> pending = new List<Pending>();
        readonly Slot texture = new Slot();
        readonly Slot voice = new Slot();

        bool loaded, inside;
        float cave, silenceGain = 1f, cabinDuck = 1f;
        int silencePhase;                   // 0 none, 1 dropping, 2 holding, 3 returning
        float silenceHoldUntil, nextSilence;
        float nextDrip, nextMetal, nextGrowl;
        float nextListenerSearch, nextDebug;
        AudioListener listener;
        Vector3 listenerPos;
        AudioClip lastDrip, lastMetal, lastGrowl;

        // ------------------------------------------------------------------ setup

        AudioSource MakeSource(string objName, bool loop, bool spatial, int priority)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = spatial ? 1f : 0f;
            s.priority = priority;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.maxDistance = 90f;
            return s;
        }

        void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            foreach (var c in Resources.LoadAll<AudioClip>("Audio/Ambience/Bed"))
            {
                var src = MakeSource("Bed_" + c.name, true, false, 90);
                src.clip = c;
                beds.Add(new Bed { src = src, key = c.name, seed = Random.value * 100f, periodMul = Random.Range(0.7f, 1.5f) });
            }
            textureClips.AddRange(Resources.LoadAll<AudioClip>("Audio/Ambience/Texture"));
            longClips.AddRange(Resources.LoadAll<AudioClip>("Audio/Ambience/Long"));
            voiceClips.AddRange(Resources.LoadAll<AudioClip>("Audio/Ambience/Voice"));
            texture.src = MakeSource("Texture", true, false, 95);
            voice.src = MakeSource("Voice", true, false, 95);

            drips.AddRange(Resources.LoadAll<AudioClip>("Audio/Events/Drip"));
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/Events/Metal"))
                (c.name.StartsWith("chain_move") ? metalMoves : metalSpecials).Add(c);
            growls.AddRange(Resources.LoadAll<AudioClip>("Audio/Events/Growl"));

            for (int i = 0; i < 10; i++)
            {
                var s = MakeSource("Event" + i, false, true, 100);
                var lp = s.gameObject.AddComponent<AudioLowPassFilter>();
                lp.enabled = false;
                pool.Add(s);
            }
        }

        void OnEnterCave(CaveAmbienceProfile P)
        {
            float t = Time.time;
            nextDrip = t + Random.Range(2f, 6f);
            nextMetal = t + Random.Range(P.metalEveryMin * 0.5f, P.metalEveryMax);
            nextGrowl = t + Random.Range(P.growlEveryMin * 0.6f, P.growlEveryMax);
            nextSilence = t + Random.Range(P.silenceEveryMin * 0.6f, P.silenceEveryMax);
            texture.next = t + Random.Range(4f, 12f);
            voice.next = t + Random.Range(P.voiceOffMin * 0.5f, P.voiceOffMax);
            foreach (var b in beds) if (!b.src.isPlaying) StartBed(b);
        }

        void StartBed(Bed b)
        {
            b.src.time = Random.value * Mathf.Max(0f, b.src.clip.length - 1f);
            b.src.volume = 0f;
            b.src.Play();
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            var P = Profile;
            float dt = Time.deltaTime;
            UpdateZone(P, dt);
            if (cave <= 0.001f) { StopAll(); BuildDebug(P); return; }

            EnsureLoaded();
            if (!inside && cave >= 0.5f) { inside = true; OnEnterCave(P); }
            UpdateSilence(P, dt);
            UpdateBeds(P, dt);
            UpdateSlot(P, texture, BuildTexturePool(P), !P.muteTextures, P.textureVolume, P.textureFadeSeconds, P.textureOnMin, P.textureOnMax, P.textureOffMin, P.textureOffMax, dt);
            UpdateSlot(P, voice, voiceClips, !P.muteVoices, P.voiceVolume, P.voiceFadeSeconds, P.voiceOnMin, P.voiceOnMax, P.voiceOffMin, P.voiceOffMax, dt);
            if (inside && cave >= 0.5f) UpdateEvents(P);     // timers are only valid after OnEnterCave
            BuildDebug(P);
        }

        void UpdateZone(CaveAmbienceProfile P, float dt)
        {
            bool inCave = false;
            Transform refT = null;
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsClient && nm.LocalClient != null && nm.LocalClient.PlayerObject != null)
            {
                refT = nm.LocalClient.PlayerObject.transform;
                inCave = refT.position.x <= Hotel.Origin.x - 100f;     // same test as CaveLighting
            }
            if (P.forceCave) inCave = true;

            if (listener == null || !listener.isActiveAndEnabled)
            {
                listener = null;
                if (Time.unscaledTime >= nextListenerSearch)
                {
                    listener = FindFirstObjectByType<AudioListener>();
                    nextListenerSearch = Time.unscaledTime + 1f;
                }
            }
            bool haveRef = listener != null || refT != null;
            listenerPos = listener != null ? listener.transform.position : (refT != null ? refT.position + Vector3.up * 1.6f : Vector3.zero);

            float target = inCave && haveRef ? 1f : 0f;
            cave = Mathf.MoveTowards(cave, target, dt / Mathf.Max(0.5f, P.zoneFadeSeconds));
            if (cave < 0.05f) inside = false;
            cabinDuck = Mathf.MoveTowards(cabinDuck, ElevatorAudio.LocalInCabin ? P.cabinDuck : 1f, dt);   // safe-room feel in the cabin
        }

        void StopAll()
        {
            if (!loaded) return;
            foreach (var b in beds) { if (b.src.isPlaying) b.src.Stop(); b.env = 0f; }
            foreach (var s in new[] { texture, voice })
            {
                if (s.src != null && s.src.isPlaying) s.src.Stop();
                s.phase = 0; s.env = 0f;
            }
            foreach (var s in pool) if (s.isPlaying) s.Stop();
            pending.Clear();
            silencePhase = 0; silenceGain = 1f;
        }

        void UpdateSilence(CaveAmbienceProfile P, float dt)
        {
            switch (silencePhase)
            {
                case 0:
                    silenceGain = Mathf.MoveTowards(silenceGain, 1f, dt);
                    if (P.silenceEnabled && cave >= 0.99f && Time.time >= nextSilence) silencePhase = 1;
                    break;
                case 1:
                    silenceGain = Mathf.MoveTowards(silenceGain, 0f, dt / 1.2f);
                    if (silenceGain <= 0f)
                    {
                        silencePhase = 2;
                        silenceHoldUntil = Time.time + Random.Range(P.silenceHoldMin, Mathf.Max(P.silenceHoldMin, P.silenceHoldMax));
                    }
                    break;
                case 2:
                    if (Time.time >= silenceHoldUntil)
                    {
                        silencePhase = 3;
                        if (Random.value < P.growlAfterSilenceChance) nextGrowl = Time.time + Random.Range(0.8f, 2.2f);
                    }
                    break;
                default:
                    silenceGain = Mathf.MoveTowards(silenceGain, 1f, dt / 3f);
                    if (silenceGain >= 1f)
                    {
                        silencePhase = 0;
                        nextSilence = Time.time + Random.Range(P.silenceEveryMin, Mathf.Max(P.silenceEveryMin, P.silenceEveryMax));
                    }
                    break;
            }
        }

        float BedVolume(CaveAmbienceProfile P, string key)
        {
            switch (key)
            {
                case "sub_44hz": return P.subVolume;
                case "low_drone_a": return P.lowDroneAVolume;
                case "low_drone_b": return P.lowDroneBVolume;
                case "long_bed": return P.longBedVolume;
                default: return 0.4f;
            }
        }

        void UpdateBeds(CaveAmbienceProfile P, float dt)
        {
            float master = cave * P.masterVolume * silenceGain * cabinDuck;
            foreach (var b in beds)
            {
                b.env = Mathf.MoveTowards(b.env, P.muteBeds ? 0f : 1f, dt / 1.5f);
                if (b.env <= 0.001f && b.src.isPlaying) { b.src.Stop(); continue; }
                if (b.env > 0.001f && !b.src.isPlaying) StartBed(b);
                float noise = Mathf.PerlinNoise(Time.time / Mathf.Max(5f, P.driftSeconds * b.periodMul), b.seed);
                float drift = Mathf.Lerp(1f - P.driftDepth, 1f, noise);
                b.src.volume = BedVolume(P, b.key) * drift * b.env * master;
            }
        }

        List<AudioClip> texturePoolCache;

        List<AudioClip> BuildTexturePool(CaveAmbienceProfile P)
        {
            if (texturePoolCache == null) texturePoolCache = new List<AudioClip>();
            texturePoolCache.Clear();
            texturePoolCache.AddRange(textureClips);
            if (P.includeLongClips) texturePoolCache.AddRange(longClips);
            return texturePoolCache;
        }

        static float Weight(string clipName)
        {
            switch (clipName)
            {
                case "whistling": return 0.3f;
                case "underground": return 0.7f;
                default: return 1f;
            }
        }

        static AudioClip PickWeighted(List<AudioClip> list, string avoid)
        {
            float total = 0f;
            foreach (var c in list) if (c.name != avoid) total += Weight(c.name);
            float r = Random.value * total;
            foreach (var c in list)
            {
                if (c.name == avoid) continue;
                r -= Weight(c.name);
                if (r <= 0f) return c;
            }
            return list[0];
        }

        void UpdateSlot(CaveAmbienceProfile P, Slot s, List<AudioClip> clips, bool enabled, float baseVol, float fade,
            float onMin, float onMax, float offMin, float offMax, float dt)
        {
            fade = Mathf.Max(0.5f, fade);
            switch (s.phase)
            {
                case 0:
                    if (enabled && clips.Count > 0 && cave >= 0.5f && Time.time >= s.next)
                    {
                        var c = PickWeighted(clips, s.clipName);
                        s.clipName = c.name;
                        s.src.clip = c;
                        s.src.time = Random.value * Mathf.Max(0f, c.length - 1f);
                        s.src.volume = 0f;
                        s.src.Play();
                        s.env = 0f;
                        s.phase = 1;
                    }
                    break;
                case 1:
                    s.env = Mathf.MoveTowards(s.env, 1f, dt / fade);
                    if (s.env >= 1f) { s.phase = 2; s.holdUntil = Time.time + Random.Range(onMin, Mathf.Max(onMin, onMax)); }
                    break;
                case 2:
                    if (!enabled || Time.time >= s.holdUntil) s.phase = 3;
                    break;
                default:
                    s.env = Mathf.MoveTowards(s.env, 0f, dt / fade);
                    if (s.env <= 0f)
                    {
                        s.src.Stop();
                        s.phase = 0;
                        s.next = Time.time + Random.Range(offMin, Mathf.Max(offMin, offMax));
                    }
                    break;
            }
            if (s.phase != 0) s.src.volume = s.env * baseVol * cave * P.masterVolume * silenceGain * cabinDuck;
        }

        // ------------------------------------------------------------------ 3D one-shots

        void UpdateEvents(CaveAmbienceProfile P)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var p = pending[i];
                if (Time.time < p.at) continue;
                PlayAt(p.clip, p.pos, p.vol, p.pitch, 2.5f, false);
                pending.RemoveAt(i);
            }
            if (P.muteEvents) return;

            float t = Time.time;
            if (t >= nextDrip && drips.Count > 0)
            {
                FireDrip(P);
                nextDrip = t + Random.Range(P.dripEveryMin, Mathf.Max(P.dripEveryMin, P.dripEveryMax));
            }
            bool silent = silencePhase == 1 || silencePhase == 2;
            if (silent) return;
            if (t >= nextMetal && (metalMoves.Count > 0 || metalSpecials.Count > 0))
            {
                FireMetal(P);
                nextMetal = t + Random.Range(P.metalEveryMin, Mathf.Max(P.metalEveryMin, P.metalEveryMax));
            }
            if (t >= nextGrowl && growls.Count > 0)
            {
                FireGrowl(P);
                nextGrowl = t + Random.Range(P.growlEveryMin, Mathf.Max(P.growlEveryMin, P.growlEveryMax));
            }
        }

        Vector3 RandomAround(float minDist, float maxDist)
        {
            float a = Random.value * Mathf.PI * 2f;
            float d = Random.Range(minDist, maxDist);
            return listenerPos + new Vector3(Mathf.Cos(a) * d, Random.Range(-0.8f, 2.2f), Mathf.Sin(a) * d);
        }

        static AudioClip PickRandom(List<AudioClip> list, ref AudioClip last)
        {
            if (list.Count == 1) return list[0];
            AudioClip c;
            int guard = 0;
            do { c = list[Random.Range(0, list.Count)]; } while (c == last && guard++ < 8);
            last = c;
            return c;
        }

        void FireDrip(CaveAmbienceProfile P)
        {
            var clip = PickRandom(drips, ref lastDrip);
            var pos = RandomAround(3f, 14f);
            PlayAt(clip, pos, P.dripVolume * Random.Range(0.6f, 1f), Random.Range(0.92f, 1.08f), 2.5f, false);
            if (Random.value < P.dripBurstChance)
            {
                int n = Random.Range(1, 4);
                float at = Time.time;
                for (int i = 0; i < n; i++)
                {
                    at += Random.Range(0.25f, 1.1f);
                    pending.Add(new Pending
                    {
                        at = at,
                        clip = PickRandom(drips, ref lastDrip),
                        pos = pos + Random.insideUnitSphere * 0.4f,
                        vol = P.dripVolume * Random.Range(0.5f, 0.9f),
                        pitch = Random.Range(0.92f, 1.08f)
                    });
                }
            }
        }

        void FireMetal(CaveAmbienceProfile P)
        {
            var list = (metalSpecials.Count == 0 || (metalMoves.Count > 0 && Random.value < 0.85f)) ? metalMoves : metalSpecials;
            var clip = PickRandom(list, ref lastMetal);
            PlayAt(clip, RandomAround(10f, 30f), P.metalVolume * Random.Range(0.7f, 1f), Random.Range(0.9f, 1.05f), 6f, false);
        }

        void FireGrowl(CaveAmbienceProfile P)
        {
            var clip = PickRandom(growls, ref lastGrowl);
            PlayAt(clip, RandomAround(22f, 45f), P.growlVolume * Random.Range(0.7f, 1f), Random.Range(0.85f, 1.05f), 10f, true);
        }

        void PlayAt(AudioClip clip, Vector3 pos, float vol, float pitch, float minDist, bool muffled)
        {
            if (clip == null) return;
            AudioSource s = null;
            foreach (var e in pool) if (!e.isPlaying) { s = e; break; }
            if (s == null) return;
            s.transform.position = pos;
            s.clip = clip;
            s.volume = vol * cave * Profile.masterVolume * cabinDuck;
            s.pitch = pitch;
            s.minDistance = minDist;
            var lp = s.GetComponent<AudioLowPassFilter>();
            lp.enabled = muffled;
            if (muffled) lp.cutoffFrequency = 1200f;
            s.Play();
        }

        // ------------------------------------------------------------------ debug

        void BuildDebug(CaveAmbienceProfile P)
        {
            if (Time.unscaledTime < nextDebug) return;
            nextDebug = Time.unscaledTime + 0.25f;
            int bedsOn = 0, events = 0;
            foreach (var b in beds) if (b.src != null && b.src.isPlaying) bedsOn++;
            foreach (var e in pool) if (e.isPlaying) events++;
            string silence = silencePhase == 0 ? "-" : (silencePhase == 1 ? "dropping" : (silencePhase == 2 ? "holding" : "returning"));
            DebugLine = "cave " + cave.ToString("0.00") + "  beds " + bedsOn + "/" + beds.Count
                + "  texture " + (texture.phase == 0 ? "-" : texture.clipName) + "  voice " + (voice.phase == 0 ? "-" : voice.clipName)
                + "  events " + events + "  silence " + silence;
        }
    }
}
