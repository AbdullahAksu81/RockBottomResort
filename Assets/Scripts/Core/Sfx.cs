using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>One-shot 3D sound helper (like PlayClipAtPoint, but with pitch, distance range and an optional follow target).</summary>
    public static class Sfx
    {
        public static AudioClip Load(string path) => Resources.Load<AudioClip>("Audio/" + path);

        public static void PlayAt(AudioClip clip, Vector3 position, float volume, float pitch = 1f, float minDistance = 3f, float maxDistance = 35f, Transform follow = null)
        {
            if (clip == null || volume <= 0.001f) return;
            var go = new GameObject("Sfx_" + clip.name);
            go.transform.position = position;
            if (follow != null) go.transform.SetParent(follow, true);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = minDistance;
            s.maxDistance = maxDistance;
            s.dopplerLevel = 0f;
            s.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }
    }
}
