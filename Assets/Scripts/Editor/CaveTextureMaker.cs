using System.IO;
using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Generates tileable placeholder rock textures (albedo + normal) and applies them to the cave materials.
    /// Replace the PNGs in Assets/Textures/Cave with real art any time; the material links stay.
    /// </summary>
    public static class CaveTextureMaker
    {
        const int Size = 512;

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        // periodic value noise: (fx, fy) lattice cells across the tile
        static float Noise(float u, float v, int fx, int fy, int seed)
        {
            float x = u * fx, y = v * fy;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float tx = x - ix, ty = y - iy;
            tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
            int x0 = ((ix % fx) + fx) % fx, x1 = (x0 + 1) % fx, y0 = ((iy % fy) + fy) % fy, y1 = (y0 + 1) % fy;
            float a = Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), tx);
            float b = Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        static float Fbm(float u, float v, int fx, int fy, int octaves, int seed)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            for (int o = 0; o < octaves; o++)
            {
                sum += Noise(u, v, fx, fy, seed + o * 17) * amp;
                norm += amp; amp *= 0.5f; fx *= 2; fy *= 2;
            }
            return sum / norm;
        }

        // kind 0 = floor (pebbly dust), 1 = wall (vertical strata), 2 = ceiling (rough dark)
        static void Make(int kind, out float[] height, out Color[] albedo)
        {
            height = new float[Size * Size];
            albedo = new Color[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float u = i / (float)Size, v = j / (float)Size;
                    float h, shade;
                    if (kind == 0)
                    {
                        float big = Fbm(u, v, 4, 4, 4, 11);
                        float pebbles = Mathf.SmoothStep(0.55f, 0.75f, Fbm(u, v, 24, 24, 2, 31));
                        h = big * 0.5f + pebbles * 0.6f;
                        shade = 0.5f + big * 0.4f + pebbles * 0.3f;
                    }
                    else if (kind == 1)
                    {
                        float warp = Fbm(u, v, 3, 3, 3, 5) * 0.08f;
                        float strata = Fbm(u + warp, v, 2, 14, 4, 41);
                        float cracks = Mathf.SmoothStep(0.5f, 0.2f, Mathf.Abs(Fbm(u, v, 8, 5, 3, 53) - 0.5f) * 2f);
                        h = strata * 0.8f - cracks * 0.35f;
                        shade = 0.45f + strata * 0.6f - cracks * 0.4f;
                    }
                    else
                    {
                        float big = Fbm(u, v, 5, 5, 5, 71);
                        float grit = Fbm(u, v, 40, 40, 2, 83);
                        h = big * 0.7f + grit * 0.3f;
                        shade = 0.45f + big * 0.45f + grit * 0.2f;
                    }
                    height[j * Size + i] = h;
                    float warm = 1f + (Fbm(u, v, 3, 3, 2, 97) - 0.5f) * 0.12f;
                    albedo[j * Size + i] = new Color(Mathf.Clamp01(shade * warm), Mathf.Clamp01(shade), Mathf.Clamp01(shade / warm), 1f);
                }
        }

        static Color[] Normals(float[] h, float strength)
        {
            var n = new Color[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float l = h[j * Size + (i + Size - 1) % Size], r = h[j * Size + (i + 1) % Size];
                    float d = h[((j + Size - 1) % Size) * Size + i], u = h[((j + 1) % Size) * Size + i];
                    Vector3 v = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    n[j * Size + i] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1f);
                }
            return n;
        }

        static string Save(string name, Color[] px, bool normal)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false, normal);
            tex.SetPixels(px);
            tex.Apply();
            string path = $"Assets/Textures/Cave/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !normal;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 8;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
            return path;
        }

        static void Apply(string matName, string albedoPath, string normalPath, float bump)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{matName}.mat");
            if (mat == null) { Debug.LogWarning("[CaveTextures] missing material " + matName); return; }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            mat.SetFloat("_BumpScale", bump);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
        }

        [MenuItem("Rock Bottom/Generate Placeholder Cave Textures")]
        public static void Generate()
        {
            Directory.CreateDirectory("Assets/Textures/Cave");
            string[] names = { "CaveFloor", "CaveWall", "CaveCeiling" };
            float[] strength = { 9f, 11f, 9f };
            string[] a = new string[3], n = new string[3];
            for (int k = 0; k < 3; k++)
            {
                Make(k, out var h, out var alb);
                a[k] = Save(names[k] + "_Albedo", alb, false);
                n[k] = Save(names[k] + "_Normal", Normals(h, strength[k]), true);
            }
            Apply("CaveFloorA", a[0], n[0], 1f);
            Apply("CaveFloorB", a[0], n[0], 1f);
            Apply("CaveWall", a[1], n[1], 1.2f);
            Apply("CavePillar", a[1], n[1], 1.2f);
            Apply("CaveCeiling", a[2], n[2], 1f);
            AssetDatabase.SaveAssets();
            Debug.Log("[CaveTextures] generated and applied");
        }
    }
}
