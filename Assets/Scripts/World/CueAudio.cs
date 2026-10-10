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
            Ensure();
            var clip = dullHit ? dull : clean[Mathf.Clamp(hitNumber - 1, 0, clean.Length - 1)];
            AudioSource.PlayClipAtPoint(clip, position, 1f);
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
