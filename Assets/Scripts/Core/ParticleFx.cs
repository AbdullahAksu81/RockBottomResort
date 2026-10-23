using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>Shared particle material: a soft round dot instead of the default hard square.</summary>
    public static class ParticleFx
    {
        static Material mat;
        static Texture2D dot;

        public static Material Soft()
        {
            if (mat != null) return mat;
            const int n = 32;
            dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float a = Mathf.Clamp01(1f - d); a = Mathf.SmoothStep(0f, 1f, a * 1.6f);
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            dot.Apply();
            mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = dot };
            return mat;
        }
    }
}
