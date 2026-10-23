using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Lethal Company style low-res world textures: caps the import size of the cave/world textures (source files untouched).
    /// Menu: Rock Bottom/Textures/... Re-run with another size any time; "Restore" puts the cap back to 2048.
    /// </summary>
    public static class LowResTextures
    {
        static readonly string[] Folders = { "Assets/Textures/CaveRock", "Assets/Textures/Cave", "Assets/Textures/Detail" };

        [MenuItem("Rock Bottom/Textures/Low-Res 256 (Lethal Company)")] static void L256() => Apply(256);
        [MenuItem("Rock Bottom/Textures/Low-Res 128 (harsher)")] static void L128() => Apply(128);
        [MenuItem("Rock Bottom/Textures/Low-Res 512 (milder)")] static void L512() => Apply(512);
        [MenuItem("Rock Bottom/Textures/Restore original (2048)")] static void Restore() => Apply(2048);

        static void Apply(int size)
        {
            int n = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", Folders))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                    if (ti.maxTextureSize == size && ti.filterMode == FilterMode.Bilinear) continue;
                    ti.maxTextureSize = size;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.SaveAndReimport();
                    n++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            Debug.Log($"[LowRes] {n} textures set to max {size}px");
        }
    }
}
