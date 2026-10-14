using System.Collections.Generic;
#if UNITY_EDITOR
using RockBottom.Core;
using RockBottom.Monsters;
using RockBottom.Player;
using RockBottom.UI;
using RockBottom.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RockBottom.EditorTools
{
    /// <summary>
    /// Menu: Rock Bottom > Build Prototype 0 Bootstrap.
    /// Creates the Player prefab and the Bootstrap scene (NetworkManager, day clock, test room, samples).
    /// Re-running rebuilds both from scratch.
    /// </summary>
    public static class Prototype0SceneBuilder
    {
        const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        const string ScenePath = "Assets/Scenes/Bootstrap.unity";

        [MenuItem("Rock Bottom/Build Prototype 0 Bootstrap")]
        public static void Build()
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Materials");

            var playerPrefab = BuildPlayerPrefab();
            BuildScene(playerPrefab);

            AssetDatabase.SaveAssets();
            Debug.Log("Rock Bottom: Bootstrap scene and Player prefab created. Press Play.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        static Material GetMaterial(string name, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameBalanceProfile GetBalanceProfile()
        {
            EnsureFolder("Assets/Settings");
            var p = AssetDatabase.LoadAssetAtPath<GameBalanceProfile>("Assets/Settings/GameBalanceProfile.asset");
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<GameBalanceProfile>();
                AssetDatabase.CreateAsset(p, "Assets/Settings/GameBalanceProfile.asset");
            }
            return p;
        }

        static DirectorProfile GetDirectorProfile()
        {
            EnsureFolder("Assets/Settings");
            var p = AssetDatabase.LoadAssetAtPath<DirectorProfile>("Assets/Settings/DirectorProfile.asset");
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<DirectorProfile>();
                AssetDatabase.CreateAsset(p, "Assets/Settings/DirectorProfile.asset");
            }
            return p;
        }

        static ModifierProfile GetModifierProfile()
        {
            EnsureFolder("Assets/Settings");
            var p = AssetDatabase.LoadAssetAtPath<ModifierProfile>("Assets/Settings/ModifierProfile.asset");
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<ModifierProfile>();
                AssetDatabase.CreateAsset(p, "Assets/Settings/ModifierProfile.asset");
            }
            return p;
        }

        static SupplementProfile GetSupplementProfile()
        {
            EnsureFolder("Assets/Settings");
            var p = AssetDatabase.LoadAssetAtPath<SupplementProfile>("Assets/Settings/SupplementProfile.asset");
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<SupplementProfile>();
                AssetDatabase.CreateAsset(p, "Assets/Settings/SupplementProfile.asset");
            }
            return p;
        }

        static CaveLightingProfile GetLightingProfile()
        {
            EnsureFolder("Assets/Settings");
            var p = AssetDatabase.LoadAssetAtPath<CaveLightingProfile>("Assets/Settings/CaveLightingProfile.asset");
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<CaveLightingProfile>();
                AssetDatabase.CreateAsset(p, "Assets/Settings/CaveLightingProfile.asset");
            }
            return p;
        }

        static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("Player");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            root.AddComponent<NetworkObject>();
            root.AddComponent<ClientNetworkTransform>();
            root.AddComponent<PlayerInventory>();
            root.AddComponent<PlayerLedger>();
            root.AddComponent<PlayerStats>();
            var appSo = new SerializedObject(root.AddComponent<PlayerAppearance>());
            appSo.FindProperty("baseMat").objectReferenceValue = GetMaterial("AvatarBase", Color.white);
            appSo.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<PlayerHealth>();
            var hallu = root.AddComponent<PlayerHallucination>();
            var halluSo = new SerializedObject(hallu); // fakes use the real materials so they look identical
            halluSo.FindProperty("spiderBodyMat").objectReferenceValue = GetMaterial("SpiderBody", new Color(0.35f, 0.2f, 0.45f));
            halluSo.FindProperty("spiderEyeMat").objectReferenceValue = GetMaterial("SpiderEye", new Color(1f, 0.15f, 0.15f));
            halluSo.FindProperty("mossMat").objectReferenceValue = GetMaterial("Moss", new Color(0.35f, 0.85f, 0.3f));
            halluSo.FindProperty("crystalMat").objectReferenceValue = GetMaterial("Crystal", new Color(0.4f, 0.9f, 1f));
            halluSo.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<PlayerInteractor>();
            root.AddComponent<PlayerPickaxe>();
            var hotbar = root.AddComponent<PlayerHotbar>();
            var hotbarSo = new SerializedObject(hotbar);
            hotbarSo.FindProperty("glowHeldMat").objectReferenceValue = GetMaterial("GlowStickMat", new Color(0.4f, 1f, 0.5f));
            hotbarSo.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<PlayerEnergy>();
            var thrower = root.AddComponent<PlayerThrower>();
            root.AddComponent<PlayerBallPlay>();
            var supSo = new SerializedObject(root.AddComponent<PlayerSupplement>());
            supSo.FindProperty("profile").objectReferenceValue = GetSupplementProfile();
            supSo.ApplyModifiedPropertiesWithoutUndo();
            var fp = root.AddComponent<FirstPersonPlayer>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.5f, 0.6f);
            var lampGo = new GameObject("Lamp");
            lampGo.transform.SetParent(pivot.transform, false);
            lampGo.transform.localPosition = new Vector3(0f, 0.1f, 0.2f);
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Spot;               // miner's helmet lamp; HeadLamp drives the numbers from the CaveLightingProfile
            lamp.range = 24f;
            lamp.spotAngle = 60f;
            lamp.intensity = 8f;
            lamp.color = new Color(1f, 0.92f, 0.75f);
            lamp.shadows = LightShadows.None;
            var headLamp = root.AddComponent<HeadLamp>();
            var headLampSo = new SerializedObject(headLamp);
            headLampSo.FindProperty("pivot").objectReferenceValue = pivot.transform;
            headLampSo.FindProperty("lamp").objectReferenceValue = lamp;
            headLampSo.FindProperty("profile").objectReferenceValue = GetLightingProfile();
            headLampSo.ApplyModifiedPropertiesWithoutUndo();
            var listener = camGo.AddComponent<AudioListener>();

            // Pickaxe (placeholder shapes): handle + head, held low right in front of the camera.
            var pickaxe = new GameObject("Pickaxe");
            pickaxe.transform.SetParent(pivot.transform, false);
            pickaxe.transform.localPosition = new Vector3(0.3f, -0.3f, 0.7f);
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.transform.SetParent(pickaxe.transform, false);
            handle.transform.localScale = new Vector3(0.03f, 0.2f, 0.03f);
            handle.GetComponent<Renderer>().sharedMaterial = GetMaterial("PickaxeHandle", new Color(0.32f, 0.2f, 0.12f));
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Head";
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(pickaxe.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            head.transform.localScale = new Vector3(0.22f, 0.05f, 0.05f);
            head.GetComponent<Renderer>().sharedMaterial = GetMaterial("PickaxeHead", new Color(0.4f, 0.42f, 0.48f));

            var so = new SerializedObject(fp);
            so.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
            so.FindProperty("playerCamera").objectReferenceValue = cam;
            so.FindProperty("audioListener").objectReferenceValue = listener;
            so.FindProperty("bodyRenderer").objectReferenceValue = body.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var throwerSo = new SerializedObject(thrower);
            throwerSo.FindProperty("rockPrefab").objectReferenceValue = BuildThrowablePrefab(ThrowKind.Rock);
            throwerSo.FindProperty("glowPrefab").objectReferenceValue = BuildThrowablePrefab(ThrowKind.GlowStick);
            throwerSo.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildMushroomPrefab()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Mushroom";
            go.transform.position = new Vector3(0f, 0.12f, 0f);
            go.transform.localScale = new Vector3(0.35f, 0.22f, 0.35f);
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("MushroomCap", Color.white);
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<NetworkObject>();
            go.AddComponent<Mushroom>();
            var lg = new GameObject("GlowLight");
            lg.transform.SetParent(go.transform, false);
            lg.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.range = 6f; l.intensity = 1.5f; l.color = new Color(0.4f, 0.7f, 1f);
            l.shadows = LightShadows.None; l.enabled = false;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/Mushroom.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildBeachBallPrefab()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BeachBall";
            go.transform.localScale = Vector3.one * 0.7f;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("BeachBall", new Color(1f, 0.55f, 0.25f));
            string pmPath = "Assets/Materials/BeachBall.physicsMaterial";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
            if (pm == null) { pm = new PhysicsMaterial("BeachBall"); AssetDatabase.CreateAsset(pm, pmPath); }
            pm.bounciness = 0.75f; pm.dynamicFriction = 0.3f; pm.staticFriction = 0.3f;
            pm.bounceCombine = PhysicsMaterialCombine.Maximum;
            EditorUtility.SetDirty(pm);
            go.GetComponent<Collider>().sharedMaterial = pm;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.25f; rb.linearDamping = 0.15f; rb.angularDamping = 0.3f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            go.AddComponent<NetworkObject>();
            go.AddComponent<Unity.Netcode.Components.NetworkTransform>(); // host-authoritative
            go.AddComponent<BeachBall>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/BeachBall.prefab");
            Object.DestroyImmediate(go);
            var defaults = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (defaults != null && !defaults.Contains(prefab)) { defaults.Add(new NetworkPrefab { Prefab = prefab }); EditorUtility.SetDirty(defaults); }
            return prefab;
        }

        static GameObject BuildThrowablePrefab(ThrowKind kind)
        {
            bool rock = kind == ThrowKind.Rock;
            var go = GameObject.CreatePrimitive(rock ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
            go.name = rock ? "Rock" : "GlowStick";
            go.transform.localScale = rock ? Vector3.one * 0.22f : new Vector3(0.06f, 0.18f, 0.06f);
            go.GetComponent<Renderer>().sharedMaterial = rock
                ? GetMaterial("RockThrown", new Color(0.35f, 0.33f, 0.36f))
                : GetMaterial("GlowStickMat", new Color(0.4f, 1f, 0.5f));
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = rock ? 0.8f : 0.2f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            go.AddComponent<NetworkObject>();
            go.AddComponent<Unity.Netcode.Components.NetworkTransform>(); // host-authoritative
            var t = go.AddComponent<Throwable>();
            t.kind = kind;
            if (!rock)
            {
                var lg = new GameObject("GlowLight");
                lg.transform.SetParent(go.transform, false);
                lg.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 9f; l.intensity = 4f; l.color = new Color(0.4f, 1f, 0.55f);
                l.shadows = LightShadows.None;
            }
            string path = $"Assets/Prefabs/{go.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            // registered with the default network prefab list so clients can spawn it
            var defaults = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (defaults != null && !defaults.Contains(prefab)) { defaults.Add(new NetworkPrefab { Prefab = prefab }); EditorUtility.SetDirty(defaults); }
            return prefab;
        }

        static void BuildCabin(string name, Vector3 position, bool inHotel)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var so = new SerializedObject(go.AddComponent<Cabin>());
            so.FindProperty("inHotel").boolValue = inHotel;
            so.FindProperty("wallMat").objectReferenceValue = GetMaterial("CabinWall", new Color(0.78f, 0.72f, 0.66f));
            so.FindProperty("floorMat").objectReferenceValue = GetMaterial("CabinFloor", new Color(0.35f, 0.31f, 0.3f));
            so.FindProperty("doorMat").objectReferenceValue = GetMaterial("CabinDoor", new Color(0.7f, 0.73f, 0.77f));
            so.FindProperty("trimMat").objectReferenceValue = GetMaterial("CabinTrim", new Color(0.82f, 0.66f, 0.28f));
            so.FindProperty("leverMat").objectReferenceValue = GetMaterial("CabinLever", new Color(0.9f, 0.22f, 0.2f));
            so.FindProperty("buttonMat").objectReferenceValue = GetMaterial("CabinButton", new Color(0.3f, 0.85f, 0.35f));
            so.FindProperty("panelMat").objectReferenceValue = GetMaterial("CabinPanel", new Color(0.05f, 0.07f, 0.08f));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Layer 1 look: bright brochure pastels, soft fog, dim ambient (GDD 8.4); lamps do the local lighting.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.42f, 0.5f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.55f, 0.5f, 0.6f);
            RenderSettings.fogDensity = 0.022f;

            var lightingGo = new GameObject("CaveLighting");
            var lightingSo = new SerializedObject(lightingGo.AddComponent<CaveLighting>());
            lightingSo.FindProperty("profile").objectReferenceValue = GetLightingProfile();
            lightingSo.ApplyModifiedPropertiesWithoutUndo();

            // Seeded cave (in-scene network object; geometry is generated at runtime from the synced seed).
            var caveGo = new GameObject("Cave");
            RefreshNetworkObject(caveGo.AddComponent<NetworkObject>());
            var cave = caveGo.AddComponent<CaveGenerator>();
            var caveSo = new SerializedObject(cave);
            caveSo.FindProperty("floorMaterialA").objectReferenceValue = GetMaterial("CaveFloorA", new Color(0.86f, 0.78f, 0.88f));
            caveSo.FindProperty("floorMaterialB").objectReferenceValue = GetMaterial("CaveFloorB", new Color(0.74f, 0.7f, 0.86f));
            caveSo.FindProperty("wallMaterial").objectReferenceValue = GetMaterial("CaveWall", new Color(0.62f, 0.82f, 0.82f));
            caveSo.FindProperty("ceilingMaterial").objectReferenceValue = GetMaterial("CaveCeiling", new Color(0.52f, 0.58f, 0.72f));
            caveSo.FindProperty("pillarMaterial").objectReferenceValue = GetMaterial("CavePillar", new Color(0.96f, 0.76f, 0.66f));
            caveSo.FindProperty("waterMaterial").objectReferenceValue = GetMaterial("CaveWater", new Color(0.25f, 0.62f, 0.72f));
            BuildDecorPrefabs(caveSo);
            caveSo.ApplyModifiedPropertiesWithoutUndo();

            // Sample prefabs (spawned by the host at runtime) + day clock/manager (in-scene network object).
            var mossPrefab = BuildSamplePrefab(ItemType.Moss, GetMaterial("Moss", new Color(0.35f, 0.85f, 0.3f)));
            var crystalPrefab = BuildSamplePrefab(ItemType.Crystal, GetMaterial("Crystal", new Color(0.4f, 0.9f, 1f)));
            var spiderPrefab = BuildSpiderPrefab();
            var crabPrefab = BuildCrabPrefab();
            var mushroomPrefab = BuildMushroomPrefab();
            var bagPrefab = BuildBagPrefab();
            var partPrefab = BuildPartPrefab();
            var ballPrefab = BuildBeachBallPrefab();
            var clusterPrefab = BuildClusterPrefab(crystalPrefab, GetMaterial("Crystal", new Color(0.4f, 0.9f, 1f)));

            var clockGo = new GameObject("DayClock");
            RefreshNetworkObject(clockGo.AddComponent<NetworkObject>());
            clockGo.AddComponent<DayClock>();
            var spawner = clockGo.AddComponent<SampleSpawner>();
            clockGo.AddComponent<DayManager>();
            var director = clockGo.AddComponent<Director>();
            clockGo.AddComponent<Elevator>();
            clockGo.AddComponent<CaveProgress>();
            clockGo.AddComponent<CabinController>();
            var wrapSo = new SerializedObject(clockGo.AddComponent<CaveWrapUp>());
            wrapSo.FindProperty("baseMat").objectReferenceValue = GetMaterial("WrapBase", new Color(0.5f, 0.5f, 0.55f));
            wrapSo.FindProperty("glowMat").objectReferenceValue = GetMaterial("WrapGlow", new Color(0.3f, 1f, 0.7f));
            wrapSo.ApplyModifiedPropertiesWithoutUndo();
            clockGo.AddComponent<SessionFlow>();
            var modSo = new SerializedObject(clockGo.AddComponent<DayModifierState>());
            modSo.FindProperty("profile").objectReferenceValue = GetModifierProfile();
            modSo.ApplyModifiedPropertiesWithoutUndo();

            // The hotel and the two elevator cabins are built at runtime from these components (greybox).
            var hotelGo = new GameObject("Hotel");
            var hotelSo = new SerializedObject(hotelGo.AddComponent<Hotel>());
            hotelSo.FindProperty("floorMat").objectReferenceValue = GetMaterial("HotelFloor", new Color(0.86f, 0.8f, 0.7f));
            hotelSo.FindProperty("wallMat").objectReferenceValue = GetMaterial("HotelWall", new Color(0.96f, 0.9f, 0.78f));
            hotelSo.FindProperty("ceilingMat").objectReferenceValue = GetMaterial("HotelCeiling", new Color(0.96f, 0.95f, 0.9f));
            hotelSo.FindProperty("accentMat").objectReferenceValue = GetMaterial("HotelAccent", new Color(0.85f, 0.35f, 0.35f));
            hotelSo.FindProperty("deskMat").objectReferenceValue = GetMaterial("HotelDesk", new Color(0.5f, 0.34f, 0.24f));
            hotelSo.FindProperty("bedMat").objectReferenceValue = GetMaterial("HotelBed", new Color(0.55f, 0.35f, 0.3f));
            hotelSo.FindProperty("boardMat").objectReferenceValue = GetMaterial("HotelBoard", new Color(0.18f, 0.24f, 0.3f));
            hotelSo.FindProperty("ballPrefab").objectReferenceValue = ballPrefab;
            hotelSo.FindProperty("supplementProfile").objectReferenceValue = GetSupplementProfile();
            hotelSo.ApplyModifiedPropertiesWithoutUndo();
            BuildCabin("CabinHotel", Hotel.CabinCenter, true);
            BuildCabin("CabinCave", Vector3.zero, false);
            EnsureFolder("Assets/Settings");
            var dirProfile = AssetDatabase.LoadAssetAtPath<DirectorProfile>("Assets/Settings/DirectorProfile.asset");
            if (dirProfile == null)
            {
                dirProfile = ScriptableObject.CreateInstance<DirectorProfile>();
                AssetDatabase.CreateAsset(dirProfile, "Assets/Settings/DirectorProfile.asset");
            }
            var directorSo = new SerializedObject(director);
            directorSo.FindProperty("profile").objectReferenceValue = dirProfile;
            directorSo.ApplyModifiedPropertiesWithoutUndo();
            var spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("mossPrefab").objectReferenceValue = mossPrefab;
            spawnerSo.FindProperty("crystalClusterPrefab").objectReferenceValue = clusterPrefab;
            spawnerSo.FindProperty("spiderPrefab").objectReferenceValue = spiderPrefab;
            spawnerSo.FindProperty("crabPrefab").objectReferenceValue = crabPrefab;
            spawnerSo.FindProperty("mushroomPrefab").objectReferenceValue = mushroomPrefab;
            spawnerSo.FindProperty("bagPrefab").objectReferenceValue = bagPrefab;
            spawnerSo.FindProperty("partPrefab").objectReferenceValue = partPrefab;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            new GameObject("HUD").AddComponent<HudBasic>();
            var balanceGo = new GameObject("Balance");
            var balanceSo = new SerializedObject(balanceGo.AddComponent<BalanceHolder>());
            balanceSo.FindProperty("profile").objectReferenceValue = GetBalanceProfile();
            balanceSo.ApplyModifiedPropertiesWithoutUndo();
            var devGo = new GameObject("DevPanel");
            var devSo = new SerializedObject(devGo.AddComponent<DevPanel>());
            devSo.FindProperty("balanceProfile").objectReferenceValue = GetBalanceProfile();
            devSo.FindProperty("directorProfile").objectReferenceValue = GetDirectorProfile();
            devSo.FindProperty("lightingProfile").objectReferenceValue = GetLightingProfile();
            devSo.FindProperty("supplementProfile").objectReferenceValue = GetSupplementProfile();
            devSo.FindProperty("modifierProfile").objectReferenceValue = GetModifierProfile();
            devSo.ApplyModifiedPropertiesWithoutUndo();

            var nmGo = new GameObject("NetworkManager");
            var nm = nmGo.AddComponent<NetworkManager>();
            var utp = nmGo.AddComponent<UnityTransport>();
            if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = utp;
            nm.NetworkConfig.PlayerPrefab = playerPrefab;
            var defaults = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            if (defaults != null)
            {
                foreach (var prefab in new[] { mossPrefab, crystalPrefab, clusterPrefab, spiderPrefab, crabPrefab, mushroomPrefab, bagPrefab, partPrefab })
                {
                    if (!defaults.Contains(prefab)) defaults.Add(new NetworkPrefab { Prefab = prefab });
                }
                EditorUtility.SetDirty(defaults);
                if (!nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Contains(defaults))
                    nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(defaults);
            }
            var bootSo = new SerializedObject(nmGo.AddComponent<GameBootstrap>());
            bootSo.FindProperty("boatBaseMat").objectReferenceValue = GetMaterial("WrapBase", new Color(0.5f, 0.5f, 0.55f));
            bootSo.FindProperty("boatGlowMat").objectReferenceValue = GetMaterial("WrapGlow", new Color(0.3f, 1f, 0.7f));
            bootSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Scene-object hashes need an asset-backed scene, so refresh them after the first save, then save again.
            foreach (var no in Object.FindObjectsByType<NetworkObject>(FindObjectsSortMode.None)) RefreshNetworkObject(no);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>
        /// NetworkObjects added from script have no GlobalObjectIdHash / in-scene flag until the
        /// component's editor validation runs; without it the host never spawns them.
        /// </summary>
        static void RefreshNetworkObject(NetworkObject no)
        {
            var validate = typeof(NetworkObject).GetMethod("OnValidate",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            validate?.Invoke(no, null);
            EditorUtility.SetDirty(no);
        }

        /// <summary>Welcome Crab (floor 3): a friendly-looking orange crab with a welcome-mat grin. Greybox primitives.</summary>
        static GameObject BuildCrabPrefab()
        {
            var root = new GameObject("WelcomeCrab");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 0.7f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0f, 0.35f, 0f);
            cc.stepOffset = 0.1f;
            root.AddComponent<NetworkObject>();
            root.AddComponent<Unity.Netcode.Components.NetworkTransform>(); // host-authoritative by default
            root.AddComponent<CrabAI>();

            var shellMat = GetMaterial("CrabShell", new Color(0.95f, 0.45f, 0.25f));
            var clawMat = GetMaterial("CrabClaw", new Color(1f, 0.6f, 0.3f));
            var eyeMat = GetMaterial("CrabEye", new Color(0.05f, 0.05f, 0.08f));

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            body.transform.localScale = new Vector3(0.95f, 0.45f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = shellMat;

            for (int side = -1; side <= 1; side += 2)
            {
                var claw = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                claw.name = "Claw";
                Object.DestroyImmediate(claw.GetComponent<Collider>());
                claw.transform.SetParent(root.transform, false);
                claw.transform.localPosition = new Vector3(0.62f * side, 0.38f, 0.38f);
                claw.transform.localScale = new Vector3(0.34f, 0.26f, 0.4f);
                claw.GetComponent<Renderer>().sharedMaterial = clawMat;

                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Eye";
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(root.transform, false);
                eye.transform.localPosition = new Vector3(0.16f * side, 0.62f, 0.25f);
                eye.transform.localScale = Vector3.one * 0.13f;
                eye.GetComponent<Renderer>().sharedMaterial = eyeMat;

                for (int i = 0; i < 3; i++)
                {
                    var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    leg.name = "Leg";
                    Object.DestroyImmediate(leg.GetComponent<Collider>());
                    leg.transform.SetParent(root.transform, false);
                    leg.transform.localPosition = new Vector3(0.5f * side, 0.14f, -0.22f + i * 0.2f);
                    leg.transform.localRotation = Quaternion.Euler(0f, 0f, -35f * side);
                    leg.transform.localScale = new Vector3(0.34f, 0.07f, 0.07f);
                    leg.GetComponent<Renderer>().sharedMaterial = shellMat;
                }
            }

            // Hit box for the pickaxe (a trigger like the spider's), a little larger than the model.
            var hit = root.AddComponent<SphereCollider>();
            hit.isTrigger = true;
            hit.center = new Vector3(0f, 0.35f, 0f);
            hit.radius = 0.7f;

            EnsureFolder("Assets/Prefabs");
            string path = "Assets/Prefabs/WelcomeCrab.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildSpiderPrefab()
        {
            var root = new GameObject("Spider");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 0.9f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.45f, 0f);
            cc.stepOffset = 0.1f;
            root.AddComponent<NetworkObject>();
            root.AddComponent<Unity.Netcode.Components.NetworkTransform>(); // host-authoritative by default
            root.AddComponent<SpiderAI>();

            var bodyMat = GetMaterial("SpiderBody", new Color(0.35f, 0.2f, 0.45f));
            var eyeMat = GetMaterial("SpiderEye", new Color(1f, 0.15f, 0.15f));

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            body.transform.localScale = new Vector3(0.9f, 0.5f, 1.1f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            for (int side = -1; side <= 1; side += 2)
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Eye";
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(root.transform, false);
                eye.transform.localPosition = new Vector3(0.17f * side, 0.58f, 0.48f);
                eye.transform.localScale = Vector3.one * 0.14f;
                eye.GetComponent<Renderer>().sharedMaterial = eyeMat;

                for (int i = 0; i < 4; i++)
                {
                    var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    leg.name = "Leg";
                    Object.DestroyImmediate(leg.GetComponent<Collider>());
                    leg.transform.SetParent(root.transform, false);
                    leg.transform.localPosition = new Vector3(0.55f * side, 0.3f, -0.4f + i * 0.28f);
                    leg.transform.localRotation = Quaternion.Euler(0f, 0f, -28f * side);
                    leg.transform.localScale = new Vector3(0.7f, 0.06f, 0.06f);
                    leg.GetComponent<Renderer>().sharedMaterial = bodyMat;
                }
            }

            // Hit box for pickaxe swings (a trigger, so it never blocks anyone; the host uses the CharacterController).
            var hitBox = new GameObject("HitBox");
            hitBox.transform.SetParent(root.transform, false);
            var box = hitBox.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.4f, 0f);
            box.size = new Vector3(1.4f, 0.8f, 1.5f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Spider.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Mesh ConeMesh()
        {
            const string path = "Assets/Prefabs/Decor/DecorCone.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            int sides = 8;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                int s = v.Count;
                v.Add(new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f));
                v.Add(new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f));
                v.Add(new Vector3(0f, 1f, 0f));
                t.Add(s); t.Add(s + 2); t.Add(s + 1);
            }
            var m = new Mesh { name = "DecorCone" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static GameObject DecorPrefab(string name, System.Action<Transform> fill)
        {
            var root = new GameObject(name);
            fill(root.transform);
            foreach (var c in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Prefabs/Decor/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject DecorPart(Transform parent, PrimitiveType type, Material mat, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var g = GameObject.CreatePrimitive(type);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        static GameObject DecorCone(Transform parent, Material mat, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var g = new GameObject("Cone");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.AddComponent<MeshFilter>().sharedMesh = ConeMesh();
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        /// <summary>Placeholder decor (rocks, stalagmites, plants). Visual only; swap the prefabs in the CaveGenerator lists for real art.</summary>
        static void BuildDecorPrefabs(SerializedObject caveSo)
        {
            EnsureFolder("Assets/Prefabs/Decor");
            var rock = GetMaterial("CaveWall", new Color(0.62f, 0.82f, 0.82f));
            var plant = GetMaterial("DecorPlant", new Color(0.3f, 0.7f, 0.4f));
            ConeMesh();
            var rockA = DecorPrefab("DecorRockA", t => DecorPart(t, PrimitiveType.Sphere, rock, new Vector3(0, 0.15f, 0), new Vector3(0.6f, 0.4f, 0.5f), new Vector3(0, 20, 8)));
            var rockB = DecorPrefab("DecorRockB", t => { DecorPart(t, PrimitiveType.Sphere, rock, new Vector3(0, 0.2f, 0), new Vector3(0.8f, 0.55f, 0.7f), new Vector3(5, 70, 0)); DecorPart(t, PrimitiveType.Sphere, rock, new Vector3(0.45f, 0.1f, 0.2f), new Vector3(0.35f, 0.25f, 0.3f), new Vector3(0, 10, 0)); });
            var spike = DecorPrefab("DecorStalagmite", t => { DecorCone(t, rock, Vector3.zero, new Vector3(0.7f, 1.8f, 0.7f), Vector3.zero); DecorCone(t, rock, new Vector3(0.45f, 0, 0.1f), new Vector3(0.35f, 0.8f, 0.35f), new Vector3(0, 0, 6)); });
            var hang = DecorPrefab("DecorStalactite", t => { DecorCone(t, rock, Vector3.zero, new Vector3(0.6f, 2.2f, 0.6f), Vector3.zero); DecorCone(t, rock, new Vector3(-0.4f, 0, 0.2f), new Vector3(0.3f, 1.0f, 0.3f), new Vector3(0, 0, -5)); });
            var tuft = DecorPrefab("DecorPlant", t => { for (int i = 0; i < 5; i++) DecorCone(t, plant, new Vector3(Mathf.Cos(i * 1.3f) * 0.15f, 0, Mathf.Sin(i * 1.3f) * 0.15f), new Vector3(0.12f, 0.5f + 0.1f * i, 0.12f), new Vector3(Mathf.Sin(i * 2f) * 18f, 0, Mathf.Cos(i * 2f) * 18f)); });
            var wallRock = DecorPrefab("DecorWallRock", t => DecorPart(t, PrimitiveType.Sphere, rock, new Vector3(0, 0.05f, 0), new Vector3(1.0f, 0.35f, 0.8f), new Vector3(0, 35, 0)));

            void Set(string field, GameObject[] arr)
            {
                var prop = caveSo.FindProperty(field);
                prop.arraySize = arr.Length;
                for (int i = 0; i < arr.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = arr[i];
            }
            // Tripo decor models (stumps, bones, plates / roots, pipes / wall crystals) replace the placeholder cones
            RockBottom.EditorTools.DecorPrefabBuilder.Apply(caveSo, rockA, rockB, tuft, wallRock);
        }

        static GameObject BuildClusterPrefab(GameObject crystalPickupPrefab, Material mat)
        {
            var root = new GameObject("CrystalCluster");
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(1.1f, 1f, 1.1f);
            box.center = new Vector3(0f, 0.5f, 0f);

            var glowGo = new GameObject("CrystalGlow");   // crystals glow a little so they read in the dark cave
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point; glow.range = 5f; glow.intensity = 1.2f; glow.color = new Color(0.4f, 0.9f, 1f);
            glow.shadows = LightShadows.None;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var tilts = new[] { new Vector3(0f, 10f, 8f), new Vector3(0f, 55f, -12f), new Vector3(0f, 100f, 6f) };
            var offsets = new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.28f, 0.4f, 0.1f), new Vector3(-0.25f, 0.35f, -0.12f) };
            for (int i = 0; i < 3; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = $"Shard {i}";
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.transform.SetParent(visual.transform, false);
                c.transform.localPosition = offsets[i];
                c.transform.localRotation = Quaternion.Euler(tilts[i]);
                c.transform.localScale = new Vector3(0.35f, 0.9f - i * 0.15f, 0.35f);
                c.GetComponent<Renderer>().sharedMaterial = mat;
            }

            root.AddComponent<NetworkObject>(); // prefab hash is generated when the prefab is saved
            var cluster = root.AddComponent<CrystalCluster>();
            var so = new SerializedObject(cluster);
            so.FindProperty("crystalPickupPrefab").objectReferenceValue = crystalPickupPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/CrystalCluster.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildPartPrefab()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "MechanicalPart";
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("PartMat", new Color(0.7f, 0.7f, 0.75f));
            go.GetComponent<Collider>().isTrigger = true; // walk through; still hit by the interact raycast
            go.AddComponent<NetworkObject>();
            go.AddComponent<PartItem>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/MechanicalPart.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildBagPrefab()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "LostBag";
            go.transform.localScale = new Vector3(0.6f, 0.45f, 0.4f);
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("LostBagMat", new Color(0.55f, 0.35f, 0.15f));
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<NetworkObject>();
            go.AddComponent<LostBag>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/LostBag.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildSamplePrefab(ItemType type, Material mat)
        {
            var go = GameObject.CreatePrimitive(type == ItemType.Moss ? PrimitiveType.Sphere : PrimitiveType.Cube);
            go.name = type.ToString();
            go.transform.position = new Vector3(0f, type == ItemType.Moss ? 0.2f : 0.3f, 0f); // spawn height
            go.transform.localScale = type == ItemType.Moss ? Vector3.one * 0.4f : new Vector3(0.4f, 0.6f, 0.4f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Collider>().isTrigger = true; // walk through; still hit by the interact raycast
            go.AddComponent<NetworkObject>();
            go.AddComponent<Pickup>().type = type;
            string path = $"Assets/Prefabs/{type}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
#endif
