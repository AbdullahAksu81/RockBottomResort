using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Menu: Rock Bottom ▸ Apply PS1 Look.
    /// Idempotently adds both the Edge Detection and PS1 Look full-screen renderer
    /// features to every URP renderer listed in <see cref="Renderers"/>.
    /// </summary>
    public static class PS1LookSetup
    {
        const string PS1MatPath  = "Assets/Materials/PS1Post.mat";
        const string EdgeMatPath = "Assets/Materials/EdgeDetection.mat";
        static readonly string[] Renderers =
        {
            "Assets/Settings/PC_Renderer.asset",
            "Assets/Settings/Mobile_Renderer.asset"
        };

        [MenuItem("Rock Bottom/Apply PS1 Look")]
        public static void Apply()
        {
            // ── Materials ──
            var ps1Mat = GetOrCreateMat(PS1MatPath, "RockBottom/PS1Post");
            if (ps1Mat == null) return;

            var edgeMat = GetOrCreateMat(EdgeMatPath, "RockBottom/EdgeDetection");
            if (edgeMat == null) return;

            foreach (var path in Renderers)
            {
                var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                if (rd == null) continue;

                // ── Edge Detection (BeforeRenderingPostProcessing) ──
                EnsureFeature(rd, edgeMat, "Edge Detection",
                    FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing,
                    ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);

                // ── PS1 Look (AfterRenderingPostProcessing) ──
                EnsureFeature(rd, ps1Mat, "PS1 Look",
                    FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing,
                    ScriptableRenderPassInput.Depth);

                EditorUtility.SetDirty(rd);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[PS1] Setup complete — Edge Detection + PS1 Look features are ready.");
        }

        // ─────────────────────────────────────────────────────────────
        //  Helpers
        // ─────────────────────────────────────────────────────────────

        static Material GetOrCreateMat(string matPath, string shaderName)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat != null) return mat;

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError($"[PS1] Shader '{shaderName}' not found. Ensure the .shader file exists.");
                return null;
            }

            // Ensure folder exists
            var folder = System.IO.Path.GetDirectoryName(matPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(folder) && !AssetDatabase.IsValidFolder(folder))
            {
                var parts = folder.Split('/');
                var cur = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    var next = cur + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(cur, parts[i]);
                    cur = next;
                }
            }

            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
            Debug.Log($"[PS1] Created material at {matPath}");
            return mat;
        }

        static void EnsureFeature(UniversalRendererData rd, Material mat, string featureName,
            FullScreenPassRendererFeature.InjectionPoint injection, ScriptableRenderPassInput reqs)
        {
            // Find existing feature with matching material.
            var existing = rd.rendererFeatures
                .OfType<FullScreenPassRendererFeature>()
                .FirstOrDefault(f => f != null && f.passMaterial == mat);

            if (existing != null)
            {
                // Update requirements in case they changed.
                existing.requirements = reqs;
                EditorUtility.SetDirty(existing);
                return;
            }

            // Create new feature.
            var feat = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            feat.name             = featureName;
            feat.passMaterial     = mat;
            feat.injectionPoint   = injection;
            feat.fetchColorBuffer = true;
            feat.requirements     = reqs;

            AssetDatabase.AddObjectToAsset(feat, rd);
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out _, out long id))
            {
                var so   = new SerializedObject(rd);
                var list = so.FindProperty("m_RendererFeatures");
                var map  = so.FindProperty("m_RendererFeatureMap");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feat;
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Debug.Log($"[PS1] '{featureName}' feature added to {AssetDatabase.GetAssetPath(rd)}");
        }
    }
}
