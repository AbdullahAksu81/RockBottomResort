using System.Collections.Generic;
using RockBottom.World;
using Unity.Netcode;
using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Footstep sounds for every player, local to each machine: a step plays every stride of ground covered, so remote players are
    /// heard from their synced movement. Decorative only: the gameplay noise (running, wading, bridge) is emitted separately and
    /// networked by the player scripts. Surface: water while wading, otherwise gravel (bridge boards included for now).
    /// Builds itself at runtime; numbers live in CaveAmbienceProfile (Footsteps section, F1 panel Audio tab).
    /// </summary>
    public class FootstepAudio : MonoBehaviour
    {
        sealed class Walker
        {
            public Vector3 last;
            public float distance;
            public bool init;
        }

        static FootstepAudio instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("FootstepAudio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FootstepAudio>();
        }

        readonly Dictionary<ulong, Walker> walkers = new Dictionary<ulong, Walker>();
        AudioClip gravel, mud, water;
        AudioClip[] lobby;   // three variants of one lobby step (Resources/Audio/Footsteps/step_lobby_*)

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) { walkers.Clear(); return; }
            var P = CaveAmbience.Profile;
            if (gravel == null)
            {
                gravel = Sfx.Load("Footsteps/step_gravel"); mud = Sfx.Load("Footsteps/step_mud"); water = Sfx.Load("Footsteps/step_water");
                lobby = new[] { Sfx.Load("Footsteps/step_lobby_1"), Sfx.Load("Footsteps/step_lobby_2"), Sfx.Load("Footsteps/step_lobby_3") };
            }

            foreach (var kv in nm.ConnectedClients)
            {
                var po = kv.Value.PlayerObject;
                if (po == null) continue;
                if (!walkers.TryGetValue(kv.Key, out var w)) { w = new Walker(); walkers[kv.Key] = w; }
                Vector3 p = po.transform.position;
                if (!w.init) { w.init = true; w.last = p; continue; }

                Vector3 d = p - w.last;
                w.last = p;
                float dt = Mathf.Max(Time.deltaTime, 0.0001f);
                d.y = 0f;
                float speed = d.magnitude / dt;
                var cc = po.GetComponent<CharacterController>();
                bool grounded = cc == null || cc.isGrounded;
                if (!grounded || speed < 0.4f || speed > 20f) { if (speed > 20f) w.distance = 0f; continue; }   // standing, airborne, or teleported (elevator)

                bool running = speed > P.runSpeedThreshold;
                w.distance += d.magnitude;
                float stride = running ? P.runStride : P.walkStride;
                if (w.distance < stride) continue;
                w.distance = 0f;
                Step(p, running, P);
            }
        }

        void Step(Vector3 feet, bool running, CaveAmbienceProfile P)
        {
            bool inHotel = feet.x > Hotel.Origin.x - 100f;
            AudioClip clip;
            float vol = inHotel ? P.hotelFootstepVolume : P.footstepVolume;
            if (WaterZone.DepthAt(feet) > WaterZone.WadeDepth) { clip = water; vol *= 1f; }
            else if (inHotel && lobby != null && lobby[0] != null) clip = lobby[Random.Range(0, lobby.Length)];   // hotel floor: the lobby step
            else clip = gravel;   // stone steps were dropped (did not sound right); bridge boards share the gravel step for now
            if (clip == null) return;
            if (running) vol *= 1.25f;
            vol *= Random.Range(0.85f, 1f);
            Sfx.PlayAt(clip, feet, vol, Random.Range(0.92f, 1.08f), 2.5f, 25f);
        }
    }
}
