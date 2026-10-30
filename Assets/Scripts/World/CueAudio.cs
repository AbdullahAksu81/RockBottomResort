using UnityEngine;

namespace RockBottom.World
{
    /// <summary>Procedural placeholder tones for readable mining cues (real audio comes later).</summary>
    public static class CueAudio
    {
        static AudioClip[] clean;
        static AudioClip dull;

        public static void PlayHit(Vector3 position, int hitNumber, bool dullHit)
        {
            // Real hit sounds (Resources/Audio/Combat); a dull hit is the softest one, lower and slower. Falls back to the procedural tones.
            var real = RockBottom.Core.Sfx.Load("Combat/hit_0" + (dullHit ? 5 : Mathf.Clamp(hitNumber, 1, 4)));
            if (real != null)
            {
                float v = RockBottom.Core.CaveAmbience.Profile.pickaxeHitVolume;
                RockBottom.Core.Sfx.PlayAt(real, position, v * (dullHit ? 0.8f : 1f), (dullHit ? 0.85f : 1f) * Random.Range(0.96f, 1.04f), 4f, 40f);
                return;
            }
            Ensure();
            var clip = dullHit ? dull : clean[Mathf.Clamp(hitNumber - 1, 0, clean.Length - 1)];
            AudioSource.PlayClipAtPoint(clip, position, 1f);
        }

        /// <summary>Front desk bell (Resources/Audio/Hotel): 0 = rent paid, 1 = resort credit claimed.</summary>
        public static void PlayDeskBell(int which, Vector3 at)
        {
            var clip = RockBottom.Core.Sfx.Load(which == 0 ? "Hotel/bell_rent" : "Hotel/bell_credit");
            if (clip != null) RockBottom.Core.Sfx.PlayAt(clip, at, RockBottom.Core.CaveAmbience.Profile.deskBellVolume, Random.Range(0.98f, 1.02f), 4f, 35f);
        }

        /// <summary>A tool landing on a monster: 1 pickaxe, 2 shovel, 3 mop, 4 vacuum (Resources/Audio/Weapons).</summary>
        /// <summary>A gun sound from Resources/Audio/Weapons (shots, reloads, dry click), 3D at the gun.</summary>
        public static void PlayGunSfx(string name, Vector3 at, float volume)
        {
            var clip = RockBottom.Core.Sfx.Load("Weapons/" + name);
            if (clip != null) RockBottom.Core.Sfx.PlayAt(clip, at, volume, Random.Range(0.96f, 1.04f), 5f, 90f);
        }

        public static void PlayWeaponHit(int kind, Vector3 at)
        {
            string name = kind == 1 ? "hit_pickaxe" : kind == 2 ? "hit_shovel" : kind == 3 ? "hit_mop" : kind == 4 ? "hit_vacuum" : null;
            if (name == null) return;
            var clip = RockBottom.Core.Sfx.Load("Weapons/" + name);
            if (clip != null) RockBottom.Core.Sfx.PlayAt(clip, at, RockBottom.Core.CaveAmbience.Profile.weaponHitVolume, Random.Range(0.95f, 1.05f), 4f, 40f);
        }

        static AudioClip alarm;

        /// <summary>Two-tone hotel bell/siren for the 16:00+ alarms (placeholder).</summary>
        public static void PlayAlarm(Vector3 position)
        {
            if (alarm == null)
            {
                const int rate = 44100;
                int count = rate * 2;
                var data = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    float f = (Mathf.FloorToInt(t * 3f) % 2 == 0) ? 740f : 554f;
                    data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * 0.35f * Mathf.Clamp01((2f - t) / 0.4f);
                }
                alarm = AudioClip.Create("alarm", count, 1, rate, false);
                alarm.SetData(data, 0);
            }
            AudioSource.PlayClipAtPoint(alarm, position, 1f);
        }

        static AudioClip rumble, ding;

        /// <summary>Low cabin rumble while the elevator travels (placeholder).</summary>
        public static void PlayRumble(Vector3 position)
        {
            if (rumble == null)
            {
                const int rate = 22050;
                int count = (int)(rate * 3.5f);
                var data = new float[count];
                var r = new System.Random(5);
                float lp = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    lp = lp * 0.97f + ((float)r.NextDouble() * 2f - 1f) * 0.03f;
                    float env = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((3.5f - t) / 0.5f);
                    data[i] = (lp * 5f + Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.25f) * env * 0.6f;
                }
                rumble = AudioClip.Create("rumble", count, 1, rate, false);
                rumble.SetData(data, 0);
            }
            AudioSource.PlayClipAtPoint(rumble, position, 1f);
        }

        /// <summary>Elevator "ding" on arrival (placeholder).</summary>
        public static void PlayDing(Vector3 position)
        {
            if (ding == null)
            {
                const int rate = 44100;
                int count = rate;
                var data = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    data[i] = Mathf.Sin(2f * Mathf.PI * 1046f * t) * Mathf.Exp(-t * 5f) * 0.4f;
                }
                ding = AudioClip.Create("ding", count, 1, rate, false);
                ding.SetData(data, 0);
            }
            AudioSource.PlayClipAtPoint(ding, position, 1f);
        }

        static AudioClip scratch;

        /// <summary>Three dry claw scratches: the readable warning before an ambush (placeholder).</summary>
        public static void PlayScratch(Vector3 position)
        {
            if (scratch == null)
            {
                const int rate = 44100;
                int count = rate;
                var data = new float[count];
                var r = new System.Random(11);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    float local = t % 0.3f;
                    float env = t < 0.9f ? Mathf.Exp(-local * 14f) : 0f;
                    float n = (float)r.NextDouble() * 2f - 1f;
                    data[i] = n * env * 0.5f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 90f * t));
                }
                scratch = AudioClip.Create("scratch", count, 1, rate, false);
                scratch.SetData(data, 0);
            }
            AudioSource.PlayClipAtPoint(scratch, position, 1f);
        }

        static void Ensure()
        {
            if (clean != null) return;
            clean = new[] { Tone(520f, 0.22f, false), Tone(660f, 0.22f, false), Tone(880f, 0.3f, false) }; // pitch climbs with each hit
            dull = Tone(140f, 0.2f, true);                                                                    // rushed hit: dull crack
        }

        static AudioClip Tone(float frequency, float duration, bool noisy)
        {
            const int rate = 44100;
            int count = (int)(rate * duration);
            var data = new float[count];
            var rng = new System.Random(7);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t * (noisy ? 22f : 14f));
                float s = Mathf.Sin(2f * Mathf.PI * frequency * t);
                if (noisy) s = s * 0.5f + ((float)rng.NextDouble() * 2f - 1f) * 0.5f;
                data[i] = s * env * 0.6f;
            }
            var clip = AudioClip.Create("cue", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
