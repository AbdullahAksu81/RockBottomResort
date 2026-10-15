#if UNITY_EDITOR
using RockBottom.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>Creates Assets/Scenes/CharacterTest.unity: an empty stage with the <see cref="CharacterSandbox"/> viewer.</summary>
    public static class CharacterTestSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/CharacterTest.unity";

        [MenuItem("Rock Bottom/Create Character Test Scene")]
        public static string Create()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 30f;
            camGo.AddComponent<AudioListener>();

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);

            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = 0.35f; fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(20f, -30f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

            var sandbox = new GameObject("CharacterSandbox").AddComponent<CharacterSandbox>();
            sandbox.sun = sun;

            EditorSceneManager.SaveScene(scene, ScenePath);
            return ScenePath;
        }
    }
}
#endif
