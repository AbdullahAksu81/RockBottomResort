using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Rock Bottom Resort: Blender -> Unity otel aktarımı. Manifest'ten URP malzemeleri kurar,
// Assets/Hotel/Models altındaki FBX'lerin malzemelerini ada göre bu malzemelere bağlar.
[System.Serializable] public class HMat { public string name; public float[] base_color; public float metallic; public float roughness; public float[] emission; public float emission_strength; public float alpha; public bool blend; public string image; public bool emission_map; public float[] tiling; public float[] offset; }
[System.Serializable] public class HLight { public string name; public string type; public float[] pos; public float[] color; public float energy; public float[] size; public float intensity; public float range; public float[] dir; public float angle; }
[System.Serializable] public class HSpawn { public string name; public float[] pos; }
[System.Serializable] public class HManifest { public List<HMat> material_list; public List<HLight> lights; public List<HSpawn> spawns; }

public class HotelImporter : AssetPostprocessor
{
    const string Root = "Assets/Hotel";
    static string Safe(string n) { return System.Text.RegularExpressions.Regex.Replace(n, "[^A-Za-z0-9_.-]", "_"); }

    Material OnAssignMaterialModel(Material material, Renderer renderer)
    {
        if (!assetPath.StartsWith(Root + "/Models")) return null;
        return AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + Safe(material.name) + ".mat");
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root + "/Models")) return;
        var mi = (ModelImporter)assetImporter;
        string n = Path.GetFileNameWithoutExtension(assetPath);
        mi.importCameras = false; mi.importLights = false; mi.importAnimation = false;
        mi.addCollider = false;   // collider'lar sahne kurulumunda (BuildScene) kurala göre eklenir
        mi.generateSecondaryUV = false;
    }

    [MenuItem("Hotel/Rebuild Materials From Manifest")]
    public static void RebuildMaterials()
    {
        AssetDatabase.Refresh();
        string mp = Root + "/hotel_manifest.json";
        var man = JsonUtility.FromJson<HManifest>(File.ReadAllText(mp));
        Directory.CreateDirectory(Root + "/Materials");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        int n = 0;
        foreach (var d in man.material_list)
        {
            string path = Root + "/Materials/" + Safe(d.name) + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            Texture2D tex = string.IsNullOrEmpty(d.image) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + d.image);
            var c = new Color(d.base_color[0], d.base_color[1], d.base_color[2], 1f).gamma;
            c.a = Mathf.Clamp01(d.alpha);
            if (tex != null) { c = new Color(1, 1, 1, c.a); m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", new Vector2(d.tiling[0], d.tiling[1])); m.SetTextureOffset("_BaseMap", new Vector2(d.offset[0], d.offset[1])); }
            else m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Cull", 0f);   // çift taraflı: Blender önizlemesi ters yüzleri gizlemez, Unity gizler
            m.SetFloat("_Metallic", Mathf.Clamp01(d.metallic));
            m.SetFloat("_Smoothness", Mathf.Clamp01(1f - d.roughness));
            if (d.emission_strength > 0.01f)
            {
                m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                var e = d.emission_map && tex != null ? Color.white : new Color(d.emission[0], d.emission[1], d.emission[2]).gamma;
                if (d.emission_map && tex != null) m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", e * Mathf.Min(d.emission_strength, 4f));
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            if (d.blend)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
            }
            EditorUtility.SetDirty(m); n++;
        }
        AssetDatabase.SaveAssets();
        // modelleri yeniden içe aktar: malzemeler ada göre bağlanır
        foreach (var f in Directory.GetFiles(Root + "/Models", "*.fbx"))
            AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
        Debug.Log("[Hotel] " + n + " malzeme kuruldu, modeller yeniden içe aktarıldı.");
    }
    // Blender (x,y,z) -> Unity (-x, z, -y)  (FBX ekseni: ileri -Z, yukarı Y)
    static Vector3 B2U(float[] p) { return new Vector3(-p[0], p[2], -p[1]); }


    static readonly string[] SkipPrefix = { "RDoor_", "Arch", "BathTrim_", "BathSill_", "Sign_", "Plate_", "Num_", "Pic_", "Cor_", "CorLight", "Corridor_", "Note_", "Elev_Lbl_", "Elev_Btn", "Elevator_Handrail", "Elevator_ButtonPlate", "Elevator_Ceiling", "Elev_Door", "Elev_Frame", "PoolFixture", "Casino_NeonSign", "Cage_Sides" };
    static readonly string[] SkipContains = { "OutOfOrder", "Paper", "Chandelier", "Sconce", "Frame", "NoticeBoard", "WallChalkboard", "Tape", "Handrail" };
    static readonly string[] MeshPrefix = { "Hotel_", "Bath_", "Pool_Deck", "Pool_Basin", "Pool_Coping", "Elevator_Walls", "Elevator_Floor", "Casino_Bar", "Casino_Cage", "CaveFrame", "cave_frame" };   // cave_frame: mesh collider (kapı deliği açık kalsın; kutu collider kapıyı kapatıyordu)

    static bool StartsAny(string n, string[] a) { foreach (var s in a) if (n.StartsWith(s)) return true; return false; }
    static bool ContainsAny(string n, string[] a) { foreach (var s in a) if (n.Contains(s)) return true; return false; }

    // Yapı: MeshCollider; eşyalar: BoxCollider; oda/asansör kapıları ve küçük süsler: collider yok (geçilebilir)
    static int AddColliders(GameObject root)
    {
        int n = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            string nm = r.gameObject.name; var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (StartsAny(nm, SkipPrefix) || ContainsAny(nm, SkipContains)) continue;
            var sz = r.bounds.size; if (Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z)) < 0.12f) continue;
            if (StartsAny(nm, MeshPrefix)) { var mc = r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
            else { var bc = r.gameObject.AddComponent<BoxCollider>(); bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size; }
            n++;
        }
        return n;
    }

    [MenuItem("Hotel/Build Hotel Scene")]
    public static void BuildScene()
    {
        const string sp = "Assets/Scenes/Hotel.unity";
        Scene scene = File.Exists(sp) ? EditorSceneManager.OpenScene(sp, OpenSceneMode.Additive)
                                      : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        foreach (var r in scene.GetRootGameObjects()) if (r.name == "Hotel_Generated") Object.DestroyImmediate(r);
        var root = new GameObject("Hotel_Generated"); SceneManager.MoveGameObjectToScene(root, scene);
        var man = JsonUtility.FromJson<HManifest>(File.ReadAllText(Root + "/hotel_manifest.json"));
        var models = new GameObject("Models"); models.transform.SetParent(root.transform);
        int nm = 0;
        foreach (var f in Directory.GetFiles(Root + "/Models", "*.fbx"))
        {
            if (Path.GetFileNameWithoutExtension(f) == "cave_frame") continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\', '/'));
            if (prefab == null) continue;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            inst.name = Path.GetFileNameWithoutExtension(f); inst.transform.SetParent(models.transform); nm++;
            if (inst.name == "shell") foreach (var t in inst.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }
        int nc = AddColliders(models);
        RenderSettings.skybox = null; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.10f, 0.09f, 0.09f);
        RenderSettings.fog = false; RenderSettings.reflectionIntensity = 0.3f;
        var lights = new GameObject("Lights"); lights.transform.SetParent(root.transform);
        foreach (var d in man.lights)
        {
            var g = new GameObject(d.name); g.transform.SetParent(lights.transform); g.transform.position = B2U(d.pos);
            var l = g.AddComponent<Light>(); l.type = d.type == "SPOT" ? LightType.Spot : LightType.Point; l.shadows = LightShadows.None;
            if (d.type == "SPOT") { var fwd = B2U(d.dir == null || d.dir.Length < 3 ? new float[]{0,0,-1} : d.dir).normalized; g.transform.rotation = Quaternion.LookRotation(fwd, Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up); l.spotAngle = d.angle > 0 ? d.angle : 90f; l.innerSpotAngle = l.spotAngle * 0.6f; }
            l.color = new Color(d.color[0], d.color[1], d.color[2]);
            l.intensity = d.intensity > 0 ? d.intensity : Mathf.Clamp(d.energy / 60f, 0.3f, 4f);
            l.range = d.range > 0 ? d.range : (d.name.StartsWith("Elevator") ? 4.5f : d.name.StartsWith("Pool") ? 9f : 8f);
            if (d.name == "Elevator_Light") g.AddComponent<FlickerLight>();
        }
        var spawns = new GameObject("SpawnPoints"); spawns.transform.SetParent(root.transform);
        foreach (var d in man.spawns) { var g = new GameObject(d.name); g.transform.SetParent(spawns.transform); g.transform.position = B2U(d.pos); }
        EditorSceneManager.SaveScene(scene, sp);
        Debug.Log("[Hotel] sahne kuruldu: " + nm + " model, " + nc + " collider, " + man.lights.Count + " ışık, " + man.spawns.Count + " yer işaretçisi.");
    }

    // Oyun için prefab'lar (Resources/Hotel): HotelImported (otel, asansör kabini hariç), CabinImported (kabin; otelde ve mağarada Cabin.cs
    // örnekler), CaveFrameImported (mağarada kabinin önündeki çelik duvar plakası). Collider ve ışıklar içlerinde.
    [MenuItem("Hotel/Build Game Prefab")]
    public static void BuildGamePrefab()
    {
        var man = JsonUtility.FromJson<HManifest>(File.ReadAllText(Root + "/hotel_manifest.json"));
        BuildOnePrefab("HotelImported", man, n => n != "elevator" && n != "cave_frame", l => l != "Elevator_Light");
        BuildOnePrefab("CabinImported", man, n => n == "elevator", l => l == "Elevator_Light");
        BuildOnePrefab("CaveFrameImported", man, n => n == "cave_frame", l => false);
    }

    static void BuildOnePrefab(string prefabName, HManifest man, System.Func<string, bool> useModel, System.Func<string, bool> useLight)
    {
        var scene = SceneManager.GetActiveScene();
        var rootGo = new GameObject(prefabName);
        try
        {
            var models = new GameObject("Models"); models.transform.SetParent(rootGo.transform, false);
            int nm = 0;
            foreach (var f in Directory.GetFiles(Root + "/Models", "*.fbx"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (!useModel(name)) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\', '/'));
                if (prefab == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                inst.name = name; inst.transform.SetParent(models.transform, false); nm++;
            }
            int nc = AddColliders(models);
            var lights = new GameObject("Lights"); lights.transform.SetParent(rootGo.transform, false);
            foreach (var d in man.lights)
            {
                if (!useLight(d.name)) continue;
                var g = new GameObject(d.name); g.transform.SetParent(lights.transform, false); g.transform.localPosition = B2U(d.pos);
                var l = g.AddComponent<Light>(); l.type = d.type == "SPOT" ? LightType.Spot : LightType.Point; l.shadows = LightShadows.None;
                l.color = new Color(d.color[0], d.color[1], d.color[2]);
                l.intensity = d.intensity > 0 ? d.intensity : Mathf.Clamp(d.energy / 60f, 0.3f, 4f);
                l.range = d.range > 0 ? d.range : (d.name.StartsWith("Elevator") ? 4.5f : d.name.StartsWith("Pool") ? 9f : 8f);
                if (d.name == "Elevator_Light") g.AddComponent<FlickerLight>();
                if (d.type == "SPOT") { var fwd = B2U(d.dir == null || d.dir.Length < 3 ? new float[]{0,0,-1} : d.dir).normalized; g.transform.localRotation = Quaternion.LookRotation(fwd, Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up); l.spotAngle = d.angle > 0 ? d.angle : 90f; l.innerSpotAngle = l.spotAngle * 0.6f; }
            }
            Directory.CreateDirectory("Assets/Resources/Hotel");
            PrefabUtility.SaveAsPrefabAsset(rootGo, "Assets/Resources/Hotel/" + prefabName + ".prefab");
            AssetDatabase.SaveAssets();
            Debug.Log("[Hotel] oyun prefab'ı kuruldu: " + prefabName + " (" + nm + " model, " + nc + " collider).");
        }
        finally { Object.DestroyImmediate(rootGo); }
    }

    [MenuItem("Hotel/Add Walkthrough Player")]
    public static void AddWalkthrough()
    {
        const string sp = "Assets/Scenes/Hotel.unity";
        var scene = EditorSceneManager.OpenScene(sp, OpenSceneMode.Single);   // yalnızca otel sahnesi
        foreach (var r in scene.GetRootGameObjects()) if (r.name == "Hotel_Walkthrough") Object.DestroyImmediate(r);
        var go = new GameObject("Hotel_Walkthrough");
        // Lobi ana girişi (Blender 4, 31) -> kuzeye (Blender +y = Unity -z) bakar
        go.transform.position = new Vector3(-4f, 0.1f, -31f); go.transform.rotation = Quaternion.Euler(0, 180f, 0);
        var cc = go.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.3f;
        var camGo = new GameObject("Camera"); camGo.transform.SetParent(go.transform, false); camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
        var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f; cam.fieldOfView = 70f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; camGo.tag = "MainCamera";
        camGo.AddComponent<AudioListener>();
        var torchGo = new GameObject("Torch"); torchGo.transform.SetParent(camGo.transform, false);
        var l = torchGo.AddComponent<Light>(); l.type = LightType.Spot; l.range = 18f; l.spotAngle = 70f; l.intensity = 2.2f; l.shadows = LightShadows.None;
        var w = go.AddComponent<HotelWalkthrough>(); w.cam = camGo.transform; w.torch = l;
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, sp);
        Debug.Log("[Hotel] gezinme oyuncusu eklendi (yalnızca Hotel sahnesi açık).");
    }
}
