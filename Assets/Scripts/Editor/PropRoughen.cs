using UnityEditor;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Breaks the "too regular" look of Blockbench models: on import, displaces the vertices with smooth noise
    /// (coincident vertices move together, so no cracks) and optionally smooths the normals.
    /// Source files are untouched; switch off and reimport to get the originals back.
    /// Scope: Resources/NatureModels (mushrooms, crystals). The spider is deliberately not listed (animated, next step).
    /// Tune the numbers in <see cref="Rules"/>.
    /// </summary>
    public class PropRoughen : AssetPostprocessor
    {
        struct Rule
        {
            public string match;      // substring of the asset path
            public float amount;      // displacement as a fraction of the model's largest dimension
            public float frequency;   // noise features per model size (higher = bumpier)
            public float smoothAngle; // > 0: smooth normals below this angle; 0 keeps flat facets
            public float pinBase;     // 0..1: how much of the model's height (from the bottom) stays anchored to the ground
        }

        static readonly Rule[] Rules =
        {
            new Rule { match = "NatureModels/Mushroom", amount = 0.07f, frequency = 2.3f, smoothAngle = 75f, pinBase = 0.25f },
            new Rule { match = "NatureModels/Crystal",  amount = 0.03f, frequency = 3.0f, smoothAngle = 0f,  pinBase = 0.15f },
        };

        const string OffKey = "RB.PropRoughen.Off";
        static bool On => !EditorPrefs.GetBool(OffKey, false);

        public override uint GetVersion() => On ? 3u : 2u;   // changing the switch (or the code version) reimports the models

        static bool Find(string path, out Rule rule)
        {
            foreach (var r in Rules) if (path.Contains(r.match)) { rule = r; return true; }
            rule = default; return false;
        }

        void OnPreprocessModel()
        {
            if (!On || !Find(assetPath, out var r) || r.smoothAngle <= 0f) return;
            var mi = (ModelImporter)assetImporter;
            mi.importNormals = ModelImporterNormals.Calculate;
            mi.normalSmoothingAngle = r.smoothAngle;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!On || !Find(assetPath, out var r)) return;
            int seed = Animator.StringToHash(System.IO.Path.GetFileNameWithoutExtension(assetPath));
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) Displace(mf.sharedMesh, r, seed);
            foreach (var sk in root.GetComponentsInChildren<SkinnedMeshRenderer>()) Displace(sk.sharedMesh, r, seed);
        }

        static void Displace(Mesh mesh, Rule r, int seed)
        {
            if (mesh == null) return;
            var v = mesh.vertices;
            var b = mesh.bounds;
            float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (size < 1e-5f) return;
            float amp = r.amount * size, f = r.frequency / size;
            var off = new Vector3(Frac(seed * 0.137f), Frac(seed * 0.291f), Frac(seed * 0.533f)) * 97f;
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i] * f + off;
                float pin = r.pinBase <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, (v[i].y - b.min.y) / (r.pinBase * b.size.y + 1e-6f));
                v[i] += new Vector3(Noise(p), Noise(p + new Vector3(31.7f, 11.3f, 5.1f)), Noise(p + new Vector3(7.9f, 53.2f, 19.4f))) * (amp * pin);
            }
            mesh.vertices = v;
            if (r.smoothAngle <= 0f) mesh.RecalculateNormals();   // flat facets: vertices are split per face, so this stays faceted
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        // Smooth 3D value noise in -1..1
        static float Noise(Vector3 p)
        {
            var i = new Vector3(Mathf.Floor(p.x), Mathf.Floor(p.y), Mathf.Floor(p.z));
            var f = p - i;
            f = new Vector3(f.x * f.x * (3f - 2f * f.x), f.y * f.y * (3f - 2f * f.y), f.z * f.z * (3f - 2f * f.z));
            float Lerp3(int dx, int dy, int dz) => H(i.x + dx, i.y + dy, i.z + dz);
            float x00 = Mathf.Lerp(Lerp3(0, 0, 0), Lerp3(1, 0, 0), f.x), x10 = Mathf.Lerp(Lerp3(0, 1, 0), Lerp3(1, 1, 0), f.x);
            float x01 = Mathf.Lerp(Lerp3(0, 0, 1), Lerp3(1, 0, 1), f.x), x11 = Mathf.Lerp(Lerp3(0, 1, 1), Lerp3(1, 1, 1), f.x);
            return Mathf.Lerp(Mathf.Lerp(x00, x10, f.y), Mathf.Lerp(x01, x11, f.y), f.z) * 2f - 1f;
        }

        static float H(float x, float y, float z)
        {
            float h = Mathf.Sin(x * 127.1f + y * 311.7f + z * 74.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        // ---------------------------------------------------------------- menu

        [MenuItem("Rock Bottom/Props/Roughen organic models (on) + reimport")]
        static void TurnOn() { EditorPrefs.SetBool(OffKey, false); Reimport(); }

        [MenuItem("Rock Bottom/Props/Roughen organic models (off) + reimport")]
        static void TurnOff() { EditorPrefs.SetBool(OffKey, true); Reimport(); }

        static void Reimport()
        {
            int n = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/NatureModels" }))
                { AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate); n++; }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[PropRoughen] {(On ? "on" : "off")}, {n} models reimported");
        }
    }
}
