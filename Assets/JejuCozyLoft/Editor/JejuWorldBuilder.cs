using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.Udon;

namespace JejuCozyLoft.Editor
{
    public static class JejuWorldBuilder
    {
        private const string BasePath = "Assets/JejuCozyLoft";
        private const string ArtifactDir = @"C:\Users\yskim\.gemini\antigravity\brain\adad649f-dfca-4039-b7c5-b2b9fe672d6b";
        private const string ScenePath = BasePath + "/Scenes/JejuCozyLoft.unity";

        [MenuItem("JejuCozyLoft/Build Complete World Scene")]
        public static void BuildWorldScene()
        {
            Debug.Log("[JejuWorldBuilder] Starting full scene build...");
            EditorSettings.serializationMode = SerializationMode.ForceText;

            ConfigureAssetImporters();
            Dictionary<string, Material> mats = CreateAllMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject worldRoot = new GameObject("WorldRoot");
            GameObject arch = InstantiateModel("Architecture", worldRoot.transform);
            GameObject f1 = InstantiateModel("Furniture_1F", worldRoot.transform);
            GameObject f2 = InstantiateModel("Furniture_2F_Loft", worldRoot.transform);
            GameObject vr = InstantiateModel("VRSetup_Desk", worldRoot.transform);
            GameObject terrace = InstantiateModel("Jeju_Terrace_Props", worldRoot.transform);
            GameObject vista = InstantiateModel("Jeju_Neighborhood_Vista", worldRoot.transform);

            ApplyMaterialDictionary(worldRoot, mats);
            ConfigureStaticAndColliders(worldRoot, terrace);

            // Locate key landmarks by MeshRenderer bounds (orientation-independent)
            Bounds entryBounds = GetLandmarkBounds(worldRoot, "Floor_Entryway_Tile");
            Bounds loungeBounds = GetLandmarkBounds(worldRoot, "Lounge_WovenRug");
            Bounds spawnPanelBounds = GetLandmarkBounds(worldRoot, "SpawnPanel_Backplate");
            Bounds mirrorBounds = GetLandmarkBounds(worldRoot, "Mirror_Surface_Placeholder");
            Bounds projBounds = GetLandmarkBounds(worldRoot, "ProjectorScreen_Surface");
            Bounds tableBounds = GetLandmarkBounds(worldRoot, "LowTable_Top");
            Bounds deckBounds = GetLandmarkBounds(worldRoot, "Veranda_WoodDeck");
            Bounds hanjiLampBounds = GetLandmarkBounds(worldRoot, "HanjiFloorLamp_Shade");
            Bounds loftLampBounds = GetLandmarkBounds(worldRoot, "Loft_Bedside_Lamp");
            Bounds eavesLanternBounds = GetLandmarkBounds(worldRoot, "Eaves_Lantern_Body");
            Bounds deskBounds = GetLandmarkBounds(worldRoot, "Desk_Tabletop");

            Vector3 loungeCenter = loungeBounds.center;

            // VRChat VRCWorld + Spawn + Reference Camera + PostProcessing
            GameObject vrcWorld = SetupVrcWorld(entryBounds, loungeCenter, out Camera mainCam, out GameObject pcPostProcessObj);

            // Lighting, Probes, Reflection Probes
            Light sunComfort, sunHighSpec;
            Light[] interiorLights = CreateLights(
                worldRoot.transform, loungeCenter, hanjiLampBounds, loftLampBounds,
                eavesLanternBounds, deskBounds, out sunComfort, out sunHighSpec);
            CreateProbes(loungeCenter, entryBounds.center, deckBounds.center);

            // Weather Particles & Rain Overlay
            ParticleSystem rainPs = CreateRainParticles(deckBounds, mats["ParticleRain"]);
            GameObject rainOverlay = CreateRainWindowOverlay(worldRoot.transform, deckBounds, loungeCenter, mats["JejuWindowRain"]);
            GameObject dustPsObj = CreateDustParticles(loungeCenter, mats["ParticleDust"]);

            // Ambient Audio
            AudioSource rainSrc, cricketsSrc, breezeSrc, bgmSrc;
            CreateAudioRig(loungeCenter, deckBounds.center, out rainSrc, out cricketsSrc, out breezeSrc, out bgmSrc);

            // Controllers Holder
            GameObject systemsRoot = new GameObject("JejuSystems");
            JejuTimeWeatherController timeCtrl = systemsRoot.AddUdonSharpComponent<JejuTimeWeatherController>();
            JejuComfortPanelController comfortCtrl = systemsRoot.AddUdonSharpComponent<JejuComfortPanelController>();
            JejuMirrorController mirrorCtrl = systemsRoot.AddUdonSharpComponent<JejuMirrorController>();
            JejuPickupRespawn respawnCtrl = systemsRoot.AddUdonSharpComponent<JejuPickupRespawn>();

            // Mirrors (LQ / HQ / Cutout)
            SetupMirrors(worldRoot, mirrorBounds, loungeCenter, mirrorCtrl);

            // Seats (VRCStations)
            Collider[] seatCols = SetupSeats(worldRoot);

            // Pickups (VRCPickup + VRCObjectSync)
            Transform[] pickups = SetupPickups(terrace);

            // Video Player (ProTV or built-in UdonSyncPlayer fallback) & QvPen
            SetupVideoPlayer(projBounds, loungeCenter);
            SetupQvPen(tableBounds);

            // Load bundled OFL Korean font for PC & Quest UI
            Font uiFont = AssetDatabase.LoadAssetAtPath<Font>(BasePath + "/Fonts/NanumGothic-Regular.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // World-Space Spawn Control Panel + Mini Mirror Side Panel
            BuildSpawnControlPanel(
                spawnPanelBounds, loungeCenter, uiFont,
                timeCtrl, comfortCtrl, mirrorCtrl, respawnCtrl,
                out Text weatherStatusTxt, out Text clockTxt,
                out Text comfortStatusTxt, out Text highSpecBtnTxt,
                out Text lampsBtnTxt, out Text seatsBtnTxt, out Text audioBtnTxt,
                out Text spawnMirrorStatusTxt);

            Text sideMirrorStatusTxt = BuildMiniMirrorPanel(mirrorBounds, loungeCenter, uiFont, mirrorCtrl);

            // Wire Controller Fields & Flush Proxy Serialization
            timeCtrl.skyboxMaterial = mats["JejuProceduralSky"];
            timeCtrl.sunLightComfort = sunComfort;
            timeCtrl.sunLightHighSpec = sunHighSpec;
            timeCtrl.rainParticles = rainPs;
            timeCtrl.rainWindowOverlay = rainOverlay;
            timeCtrl.villageWindowMaterial = mats["Mat_VillageWindows"];
            timeCtrl.interiorLights = interiorLights;
            timeCtrl.hanjiGlowMaterials = new Material[] { mats["Mat_HanjiGlow"], mats["Mat_HanjiPaper"] };
            timeCtrl.fairyLightsRoot = FindDescendantStartingWith(f2, "FairyBulb_") != null ? CreateFairyGroup(f2) : null;
            timeCtrl.rainAudio = rainSrc;
            timeCtrl.cricketsAudio = cricketsSrc;
            timeCtrl.breezeAudio = breezeSrc;
            timeCtrl.statusLabel = weatherStatusTxt;
            timeCtrl.clockLabel = clockTxt;
            timeCtrl.autoKstMode = true;
            timeCtrl.currentMode = 1;
            UdonSharpEditorUtility.CopyProxyToUdon(timeCtrl);

            comfortCtrl.timeWeatherController = timeCtrl;
            comfortCtrl.pcPostProcessObject = pcPostProcessObj;
            comfortCtrl.sunLightComfortObject = sunComfort.gameObject;
            comfortCtrl.sunLightHighSpecObject = sunHighSpec.gameObject;
            comfortCtrl.pcPhotoAccentObjects = new GameObject[] { dustPsObj };
            comfortCtrl.bgmSource = bgmSrc;
            comfortCtrl.seatColliders = seatCols;
            comfortCtrl.comfortStatusLabel = comfortStatusTxt;
            comfortCtrl.highSpecButtonLabel = highSpecBtnTxt;
            comfortCtrl.lampsButtonLabel = lampsBtnTxt;
            comfortCtrl.seatsButtonLabel = seatsBtnTxt;
            comfortCtrl.audioButtonLabel = audioBtnTxt;
            UdonSharpEditorUtility.CopyProxyToUdon(comfortCtrl);

            mirrorCtrl.mirrorStatusLabels = new Text[] { spawnMirrorStatusTxt, sideMirrorStatusTxt };
            UdonSharpEditorUtility.CopyProxyToUdon(mirrorCtrl);

            respawnCtrl.pickupObjects = pickups;
            UdonSharpEditorUtility.CopyProxyToUdon(respawnCtrl);

            // Apply initial Sunset visual mood in Editor before baking & screenshots
            RenderSettings.skybox = mats["JejuProceduralSky"];
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.24f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.50f, 0.38f);
            RenderSettings.fogDensity = 0.0045f;

            // Bake Lightmaps & Occlusion Culling
            BakeLightingAndOcclusion();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(ScenePath, true) };

            // Capture 4 Unity verification screenshots
            CaptureVerificationRenders(
                entryBounds, loungeCenter, deckBounds, deskBounds,
                mirrorBounds, spawnPanelBounds, mats["JejuProceduralSky"],
                sunComfort, rainOverlay, rainPs);

            // Ensure default scene state is Eye-Comfort (HighSpec OFF, Mirror LQ, Sunset preview)
            pcPostProcessObj.SetActive(false);
            sunComfort.gameObject.SetActive(true);
            sunHighSpec.gameObject.SetActive(false);
            dustPsObj.SetActive(false);
            rainOverlay.SetActive(false);
            ApplyPresetToMaterialForCapture(mats["JejuProceduralSky"], sunComfort, 1);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[JejuWorldBuilder] BUILD COMPLETE");
        }

        // =================================================================
        // 1. IMPORTER SETTINGS & MATERIALS
        // =================================================================
        private static void ConfigureAssetImporters()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { BasePath + "/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp != null)
                {
                    bool changed = false;
                    if (!imp.generateSecondaryUV) { imp.generateSecondaryUV = true; changed = true; }
                    if (!imp.isReadable) { imp.isReadable = true; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { BasePath + "/Textures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null)
                {
                    bool changed = false;
                    if (imp.maxTextureSize > 1024) { imp.maxTextureSize = 1024; changed = true; }
                    if (path.EndsWith("_norm.jpg", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith("_norm.png", StringComparison.OrdinalIgnoreCase))
                    {
                        if (imp.textureType != TextureImporterType.NormalMap)
                        {
                            imp.textureType = TextureImporterType.NormalMap;
                            changed = true;
                        }
                    }
                    if (changed) imp.SaveAndReimport();
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { BasePath + "/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp != null)
                {
                    AudioImporterSampleSettings s = imp.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.CompressedInMemory;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.6f;
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
        }

        private static Dictionary<string, Material> CreateAllMaterials()
        {
            Directory.CreateDirectory(BasePath + "/Materials");
            Shader mobileStd = Shader.Find("VRChat/Mobile/Standard Lite") ?? Shader.Find("Standard");
            Shader transShader = Shader.Find("Legacy Shaders/Transparent/Diffuse") ?? Shader.Find("Sprites/Default");
            Shader skyShader = Shader.Find("Custom/JejuProceduralSky") ?? Shader.Find("Skybox/Procedural");
            Shader rainShader = Shader.Find("Custom/JejuWindowRain") ?? transShader;
            Shader particleAdd = Shader.Find("VRChat/Mobile/Particles/Additive") ?? Shader.Find("Particles/Standard Unlit");

            Dictionary<string, Material> dict = new Dictionary<string, Material>();

            Material MakeOpaque(
                string name, Color col, float smoothness = 0.25f, float metallic = 0.0f,
                string diffTex = null, string normTex = null,
                Color? emission = null, float tile = 1.0f)
            {
                string matPath = $"{BasePath}/Materials/{name}.mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null)
                {
                    m = new Material(mobileStd);
                    AssetDatabase.CreateAsset(m, matPath);
                }
                else
                {
                    m.shader = mobileStd;
                }
                m.SetColor("_Color", col);
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Glossiness", smoothness);
                if (!string.IsNullOrEmpty(diffTex))
                {
                    Texture2D dt = LoadTex(diffTex);
                    m.SetTexture("_MainTex", dt);
                    m.mainTextureScale = new Vector2(tile, tile);
                }
                if (!string.IsNullOrEmpty(normTex))
                {
                    Texture2D nt = LoadTex(normTex);
                    m.SetTexture("_BumpMap", nt);
                    m.SetFloat("_BumpScale", 0.5f);
                }
                if (emission.HasValue)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                    if (!string.IsNullOrEmpty(diffTex))
                        m.SetTexture("_EmissionMap", LoadTex(diffTex));
                }
                EditorUtility.SetDirty(m);
                dict[name] = m;
                return m;
            }

            MakeOpaque("Mat_WoodFloor", new Color(0.95f, 0.84f, 0.72f), 0.35f, 0f, "floor_wood_diff.jpg", "floor_wood_norm.jpg");
            MakeOpaque("Mat_WoodDark", new Color(0.68f, 0.50f, 0.38f), 0.32f, 0f, "deck_wood_diff.jpg", "deck_wood_norm.jpg");
            MakeOpaque("Mat_WoodDeck", new Color(0.84f, 0.70f, 0.56f), 0.24f, 0f, "deck_wood_diff.jpg", "deck_wood_norm.jpg");
            MakeOpaque("Mat_PlasterWall", new Color(0.94f, 0.90f, 0.84f), 0.10f);
            MakeOpaque("Mat_HanjiPaper", new Color(0.98f, 0.94f, 0.85f), 0.10f, 0f, "hanji_paper_diff.png", null, new Color(0.32f, 0.26f, 0.18f));
            MakeOpaque("Mat_HanjiGlow", new Color(1.0f, 0.92f, 0.78f), 0.15f, 0f, "hanji_paper_diff.png", null, new Color(1.15f, 0.84f, 0.45f));
            MakeOpaque("Mat_JejuBasalt", new Color(0.32f, 0.34f, 0.38f), 0.12f, 0f, "jeju_basalt_diff.jpg", "jeju_basalt_norm.jpg");
            MakeOpaque("Mat_WovenRug", new Color(0.92f, 0.85f, 0.74f), 0.08f, 0f, "woven_fabric_diff.jpg", "woven_fabric_norm.jpg");
            MakeOpaque("Mat_CushionA", new Color(0.86f, 0.56f, 0.38f), 0.12f, 0f, "woven_fabric_diff.jpg", "woven_fabric_norm.jpg");
            MakeOpaque("Mat_CushionB", new Color(0.55f, 0.64f, 0.59f), 0.12f, 0f, "woven_fabric_diff.jpg", "woven_fabric_norm.jpg");
            MakeOpaque("Mat_CushionCream", new Color(0.92f, 0.88f, 0.81f), 0.12f);
            MakeOpaque("Mat_RoofTile_Dark", new Color(0.38f, 0.41f, 0.46f), 0.25f, 0f, "roof_tiles_diff.jpg", "roof_tiles_norm.jpg");
            MakeOpaque("Mat_RoofTile_Blue", new Color(0.38f, 0.60f, 0.84f), 0.25f, 0f, "roof_tiles_diff.jpg");
            MakeOpaque("Mat_RoofTile_Orange", new Color(0.90f, 0.52f, 0.34f), 0.25f, 0f, "roof_tiles_diff.jpg");
            MakeOpaque("Mat_RoofTile_Green", new Color(0.36f, 0.64f, 0.48f), 0.25f, 0f, "roof_tiles_diff.jpg");
            MakeOpaque("Mat_MirrorGlass", new Color(0.75f, 0.80f, 0.84f), 0.85f, 0.85f);
            MakeOpaque("Mat_MetalDark", new Color(0.20f, 0.21f, 0.24f), 0.55f, 0.65f);
            MakeOpaque("Mat_CeramicWhite", new Color(0.93f, 0.90f, 0.86f), 0.65f);
            MakeOpaque("Mat_VRGear_Dark", new Color(0.18f, 0.19f, 0.22f), 0.48f, 0.2f);
            MakeOpaque("Mat_VRGear_LED", new Color(0.30f, 0.95f, 0.50f), 0.8f, 0f, null, null, new Color(0.40f, 1.50f, 0.65f));
            MakeOpaque("Mat_MonitorMain", Color.white, 0.45f, 0f, "monitor_main_screen.png", null, new Color(0.75f, 0.75f, 0.75f));
            MakeOpaque("Mat_MonitorSide", Color.white, 0.45f, 0f, "monitor_side_screen.png", null, new Color(0.70f, 0.70f, 0.70f));
            MakeOpaque("Mat_PCGlow", new Color(1.0f, 0.72f, 0.42f), 0.6f, 0f, null, null, new Color(1.30f, 0.78f, 0.38f));
            MakeOpaque("Mat_ProjectorScreen", new Color(0.92f, 0.91f, 0.89f), 0.15f, 0f, null, null, new Color(0.08f, 0.08f, 0.09f));
            MakeOpaque("Mat_PosterJeju", Color.white, 0.22f, 0f, "jeju_poster_art.png");
            MakeOpaque("Mat_FoliageGreen", new Color(0.24f, 0.48f, 0.24f), 0.18f);
            MakeOpaque("Mat_TangerineOrange", new Color(0.96f, 0.48f, 0.10f), 0.45f);
            MakeOpaque("Mat_Terracotta", new Color(0.68f, 0.36f, 0.24f), 0.20f);
            MakeOpaque("Mat_VillageWindows", new Color(1.0f, 0.82f, 0.45f), 0.3f, 0f, null, null, new Color(1.35f, 1.05f, 0.50f));
            MakeOpaque("Mat_HillsideGrass", new Color(0.26f, 0.38f, 0.22f), 0.08f);
            MakeOpaque("Mat_OreumFar", new Color(0.26f, 0.30f, 0.37f), 0.05f);
            MakeOpaque("Mat_SeaFar", new Color(0.24f, 0.36f, 0.48f), 0.65f);
            MakeOpaque("Mat_FairyGlow", new Color(1.0f, 0.88f, 0.58f), 0.5f, 0f, null, null, new Color(1.65f, 1.25f, 0.60f));

            // Transparent glass
            string glassPath = BasePath + "/Materials/Mat_GlassClear.mat";
            Material glassMat = AssetDatabase.LoadAssetAtPath<Material>(glassPath) ?? new Material(transShader);
            glassMat.shader = transShader;
            glassMat.SetColor("_Color", new Color(0.76f, 0.88f, 0.96f, 0.18f));
            if (AssetDatabase.GetAssetPath(glassMat) == "") AssetDatabase.CreateAsset(glassMat, glassPath);
            dict["Mat_GlassClear"] = glassMat;

            // Skybox material
            string skyPath = BasePath + "/Materials/JejuProceduralSky.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath) ?? new Material(skyShader);
            skyMat.shader = skyShader;
            if (AssetDatabase.GetAssetPath(skyMat) == "") AssetDatabase.CreateAsset(skyMat, skyPath);
            dict["JejuProceduralSky"] = skyMat;

            // Rain window overlay material
            string rainOvPath = BasePath + "/Materials/JejuWindowRain.mat";
            Material rainOvMat = AssetDatabase.LoadAssetAtPath<Material>(rainOvPath) ?? new Material(rainShader);
            rainOvMat.shader = rainShader;
            rainOvMat.SetColor("_TintColor", new Color(0.75f, 0.88f, 1.0f, 0.40f));
            if (AssetDatabase.GetAssetPath(rainOvMat) == "") AssetDatabase.CreateAsset(rainOvMat, rainOvPath);
            dict["JejuWindowRain"] = rainOvMat;

            // Particle materials
            foreach (var pspec in new[] {
                ("ParticleRain", new Color(0.65f, 0.80f, 0.95f, 0.45f)),
                ("ParticleDust", new Color(1.0f, 0.85f, 0.60f, 0.25f))
            })
            {
                string pp = $"{BasePath}/Materials/{pspec.Item1}.mat";
                Material pm = AssetDatabase.LoadAssetAtPath<Material>(pp) ?? new Material(particleAdd);
                pm.shader = particleAdd;
                pm.SetColor("_TintColor", pspec.Item2);
                if (AssetDatabase.GetAssetPath(pm) == "") AssetDatabase.CreateAsset(pm, pp);
                dict[pspec.Item1] = pm;
            }

            AssetDatabase.SaveAssets();
            return dict;
        }

        private static Texture2D LoadTex(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/{filename}");
        }

        private static GameObject InstantiateModel(string modelName, Transform parent)
        {
            string path = $"{BasePath}/Models/{modelName}.fbx";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new FileNotFoundException("Missing FBX: " + path);
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = modelName;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            return inst;
        }

        private static void ApplyMaterialDictionary(GameObject root, Dictionary<string, Material> mats)
        {
            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] shared = mr.sharedMaterials;
                bool modified = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string key = shared[i].name.Replace(" (Instance)", "");
                    if (mats.TryGetValue(key, out Material mapped))
                    {
                        shared[i] = mapped;
                        modified = true;
                    }
                }
                if (modified) mr.sharedMaterials = shared;
            }
        }

        // =================================================================
        // 2. STATIC FLAGS & COLLIDERS
        // =================================================================
        private static void ConfigureStaticAndColliders(GameObject worldRoot, GameObject terraceRoot)
        {
            StaticEditorFlags staticFlags =
                StaticEditorFlags.ContributeGI |
                StaticEditorFlags.BatchingStatic |
                StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic |
                StaticEditorFlags.ReflectionProbeStatic;

            foreach (MeshRenderer mr in worldRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = mr.gameObject.name;
                if (n.StartsWith("Prop_")) continue;
                if (n == "Stairs_Ramp_Collider")
                {
                    mr.enabled = false;
                    MeshCollider mc = mr.gameObject.GetComponent<MeshCollider>() ?? mr.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mr.GetComponent<MeshFilter>()?.sharedMesh;
                    continue;
                }

                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, staticFlags);

                // Avoid step colliders on Stair_Tread_* so avatar glides smoothly on Stairs_Ramp_Collider
                if (n.StartsWith("Stair_Tread_")) continue;

                bool needsCollider =
                    n.StartsWith("Floor_") ||
                    n.StartsWith("Wall_") ||
                    n.StartsWith("Loft_Floor") ||
                    n.StartsWith("Loft_Rail") ||
                    n.StartsWith("Veranda_WoodDeck") ||
                    n.StartsWith("Veranda_Bench") ||
                    n.StartsWith("LowTable_Top") ||
                    n.StartsWith("Desk_Tabletop") ||
                    n.StartsWith("Kitchen_Counter") ||
                    n.StartsWith("Kitchen_MiniFridge") ||
                    n.StartsWith("SlidingDoor_") ||
                    n.StartsWith("Entry_Door") ||
                    n.StartsWith("MediaConsole_Body") ||
                    n.StartsWith("UnderStair_Cabinet");

                if (needsCollider && mr.GetComponent<Collider>() == null)
                {
                    mr.gameObject.AddComponent<BoxCollider>();
                }
            }

            // Invisible terrace boundary barrier box over basalt wall so players can't climb/fall outside
            Bounds deckB = GetLandmarkBounds(terraceRoot, "Veranda_WoodDeck");
            GameObject barrierRoot = new GameObject("Terrace_Safety_Barriers");
            barrierRoot.transform.SetParent(worldRoot.transform);
            Bounds basaltRef = GetAggregateBounds(terraceRoot, "BasaltStone_");
            if (basaltRef.size.sqrMagnitude > 0.1f)
            {
                BoxCollider bcol = barrierRoot.AddComponent<BoxCollider>();
                Vector3 outDir = (basaltRef.center - deckB.center);
                outDir.y = 0f;
                outDir = outDir.sqrMagnitude > 0.001f ? outDir.normalized : Vector3.forward;
                Vector3 wallCenter = deckB.center + outDir * (Mathf.Min(deckB.extents.x, deckB.extents.z) + 0.18f);
                bcol.center = new Vector3(wallCenter.x, deckB.max.y + 1.2f, wallCenter.z);
                bool zAlong = Mathf.Abs(outDir.z) >= Mathf.Abs(outDir.x);
                bcol.size = zAlong
                    ? new Vector3(deckB.size.x + 0.8f, 2.5f, 0.35f)
                    : new Vector3(0.35f, 2.5f, deckB.size.z + 0.8f);
            }
        }

        // =================================================================
        // 3. VRCHAT CORE, LIGHTS, PROBES, PARTICLES & AUDIO
        // =================================================================
        private static GameObject SetupVrcWorld(
            Bounds entryBounds, Vector3 loungeCenter,
            out Camera mainCam, out GameObject pcPostProcessObj)
        {
            GameObject vrcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCWorld.prefab");
            GameObject vrcWorld = vrcPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(vrcPrefab)
                : new GameObject("VRCWorld");
            vrcWorld.name = "VRCWorld";

            GameObject spawnObj = new GameObject("SpawnPoint");
            spawnObj.transform.SetParent(vrcWorld.transform);
            Vector3 spawnPos = new Vector3(entryBounds.center.x, entryBounds.max.y + 0.05f, entryBounds.center.z);
            Vector3 lookDir = loungeCenter - spawnPos;
            lookDir.y = 0f;
            spawnObj.transform.position = spawnPos;
            if (lookDir.sqrMagnitude > 0.001f)
                spawnObj.transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            mainCam.nearClipPlane = 0.03f;
            mainCam.farClipPlane = 450f;
            mainCam.clearFlags = CameraClearFlags.Skybox;
            camObj.AddComponent<AudioListener>();
            camObj.transform.position = spawnPos + new Vector3(0f, 1.55f, 0f);
            camObj.transform.rotation = spawnObj.transform.rotation;

            PostProcessLayer ppl = camObj.AddComponent<PostProcessLayer>();
            ppl.volumeTrigger = camObj.transform;
            ppl.volumeLayer = ~0;
            ppl.antialiasingMode = PostProcessLayer.Antialiasing.None;

            VRCSceneDescriptor desc = vrcWorld.GetComponent<VRCSceneDescriptor>() ?? vrcWorld.AddComponent<VRCSceneDescriptor>();
            desc.spawns = new Transform[] { spawnObj.transform };
            desc.ReferenceCamera = camObj;
            desc.RespawnHeightY = -12f;

            // Disabled-by-default PC High-Spec Post-Processing Volume
            pcPostProcessObj = new GameObject("PC_HighSpec_PostProcess");
            PostProcessProfile profile = ScriptableObject.CreateInstance<PostProcessProfile>();
            string profilePath = BasePath + "/Materials/JejuHighSpecProfile.asset";
            if (File.Exists(profilePath)) AssetDatabase.DeleteAsset(profilePath);
            AssetDatabase.CreateAsset(profile, profilePath);

            Bloom bloom = profile.AddSettings<Bloom>();
            bloom.enabled.Override(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.1f);
            bloom.softKnee.Override(0.65f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            ColorGrading cg = profile.AddSettings<ColorGrading>();
            cg.enabled.Override(true);
            cg.tonemapper.Override(Tonemapper.ACES);
            cg.temperature.Override(6f);
            cg.saturation.Override(8f);
            AssetDatabase.AddObjectToAsset(cg, profile);

            Vignette vig = profile.AddSettings<Vignette>();
            vig.enabled.Override(true);
            vig.intensity.Override(0.14f);
            vig.smoothness.Override(0.35f);
            AssetDatabase.AddObjectToAsset(vig, profile);

            AssetDatabase.SaveAssets();

            PostProcessVolume vol = pcPostProcessObj.AddComponent<PostProcessVolume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
            pcPostProcessObj.SetActive(false);

            return vrcWorld;
        }

        private static Light[] CreateLights(
            Transform parent, Vector3 loungeCenter,
            Bounds hanjiLampB, Bounds loftLampB, Bounds eavesLanternB, Bounds deskB,
            out Light sunComfort, out Light sunHighSpec)
        {
            GameObject lightRoot = new GameObject("JejuLighting");

            GameObject scObj = new GameObject("SunLight_Comfort");
            scObj.transform.SetParent(lightRoot.transform);
            sunComfort = scObj.AddComponent<Light>();
            sunComfort.type = LightType.Directional;
            sunComfort.lightmapBakeType = LightmapBakeType.Realtime;
            sunComfort.shadows = LightShadows.None;
            sunComfort.color = new Color(1.0f, 0.78f, 0.44f);
            sunComfort.intensity = 0.95f;
            scObj.transform.rotation = Quaternion.Euler(17f, 162f, 0f);

            GameObject shObj = new GameObject("SunLight_HighSpec");
            shObj.transform.SetParent(lightRoot.transform);
            sunHighSpec = shObj.AddComponent<Light>();
            sunHighSpec.type = LightType.Directional;
            sunHighSpec.lightmapBakeType = LightmapBakeType.Realtime;
            sunHighSpec.shadows = LightShadows.Soft;
            sunHighSpec.shadowStrength = 0.72f;
            sunHighSpec.color = sunComfort.color;
            sunHighSpec.intensity = sunComfort.intensity;
            shObj.transform.rotation = scObj.transform.rotation;
            shObj.SetActive(false);

            Light MakePoint(string name, Vector3 pos, float range, float intensity, Color col, LightmapBakeType bake)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(lightRoot.transform);
                go.transform.position = pos;
                Light l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = range;
                l.intensity = intensity;
                l.color = col;
                l.lightmapBakeType = bake;
                l.shadows = LightShadows.None;
                return l;
            }

            // Runtime-controllable warm lamps (Realtime without shadows -> super cheap on Quest)
            Light lHanji = MakePoint("Lamp_HanjiFloor", hanjiLampB.center + Vector3.up * 0.1f, 5.2f, 1.35f, new Color(1.0f, 0.78f, 0.46f), LightmapBakeType.Realtime);
            Light lLoft = MakePoint("Lamp_LoftBedside", loftLampB.center + Vector3.up * 0.12f, 4.5f, 1.25f, new Color(1.0f, 0.76f, 0.44f), LightmapBakeType.Realtime);
            Light lEaves = MakePoint("Lamp_VerandaLantern", eavesLanternB.center - Vector3.up * 0.05f, 5.5f, 1.45f, new Color(1.0f, 0.75f, 0.42f), LightmapBakeType.Realtime);

            // Baked warm fill bounce lights for crisp GI
            MakePoint("BakedFill_Lounge", loungeCenter + Vector3.up * 2.4f, 7.5f, 1.25f, new Color(1.0f, 0.88f, 0.74f), LightmapBakeType.Baked);
            MakePoint("BakedFill_VRDesk", deskB.center + Vector3.up * 1.1f, 4.5f, 1.0f, new Color(1.0f, 0.84f, 0.68f), LightmapBakeType.Baked);

            return new Light[] { lHanji, lLoft, lEaves };
        }

        private static void CreateProbes(Vector3 loungeCenter, Vector3 entryCenter, Vector3 deckCenter)
        {
            GameObject lpObj = new GameObject("Jeju_LightProbeGroup");
            LightProbeGroup lpg = lpObj.AddComponent<LightProbeGroup>();
            List<Vector3> pts = new List<Vector3>();
            Vector3[] anchors = { entryCenter, loungeCenter, deckCenter, loungeCenter + Vector3.up * 2.6f };
            for (int a = 0; a < anchors.Length; a++)
            {
                for (float dx = -1.8f; dx <= 1.8f; dx += 1.8f)
                {
                    for (float dz = -1.5f; dz <= 1.5f; dz += 1.5f)
                    {
                        pts.Add(anchors[a] + new Vector3(dx, 0.5f, dz));
                        pts.Add(anchors[a] + new Vector3(dx, 1.8f, dz));
                    }
                }
            }
            lpg.probePositions = pts.ToArray();

            void MakeRefProbe(string name, Vector3 pos, Vector3 size)
            {
                GameObject rp = new GameObject(name);
                rp.transform.position = pos;
                ReflectionProbe p = rp.AddComponent<ReflectionProbe>();
                p.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
                p.boxProjection = true;
                p.size = size;
                p.resolution = 128;
            }
            MakeRefProbe("RefProbe_Interior", loungeCenter + Vector3.up * 1.6f, new Vector3(8.5f, 5.2f, 7.2f));
            MakeRefProbe("RefProbe_Terrace", deckCenter + Vector3.up * 1.5f, new Vector3(7.0f, 4.5f, 5.0f));
        }

        private static ParticleSystem CreateRainParticles(Bounds deckBounds, Material rainMat)
        {
            GameObject go = new GameObject("Rain_Particles");
            go.transform.position = deckBounds.center + new Vector3(0f, 4.6f, 2.0f);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1.15f;
            main.startSpeed = 9.5f;
            main.startSize = 0.055f;
            main.maxParticles = 320;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 240f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(12f, 0.5f, 9f);
            shape.rotation = new Vector3(95f, 0f, 0f);
            var ren = ps.GetComponent<ParticleSystemRenderer>();
            ren.renderMode = ParticleSystemRenderMode.Stretch;
            ren.lengthScale = 6.5f;
            ren.material = rainMat;
            ps.Stop();
            return ps;
        }

        private static GameObject CreateRainWindowOverlay(Transform parent, Bounds deckBounds, Vector3 loungeCenter, Material rainOvMat)
        {
            Vector3 outDir = (deckBounds.center - loungeCenter);
            outDir.y = 0f;
            outDir = outDir.sqrMagnitude > 0.001f ? outDir.normalized : Vector3.forward;

            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Rain_Window_Overlay";
            q.transform.SetParent(parent);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.position = Vector3.Lerp(loungeCenter, deckBounds.center, 0.52f) + Vector3.up * 1.15f;
            q.transform.rotation = Quaternion.LookRotation(outDir, Vector3.up);
            q.transform.localScale = new Vector3(2.8f, 2.0f, 1f);
            q.GetComponent<MeshRenderer>().sharedMaterial = rainOvMat;
            q.SetActive(false);
            return q;
        }

        private static GameObject CreateDustParticles(Vector3 loungeCenter, Material dustMat)
        {
            GameObject go = new GameObject("PC_DustMotes_Particles");
            go.transform.position = loungeCenter + Vector3.up * 1.5f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6.5f;
            main.startSpeed = 0.06f;
            main.startSize = 0.03f;
            main.maxParticles = 60;
            var em = ps.emission;
            em.rateOverTime = 8f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(4.5f, 2.4f, 4.0f);
            ps.GetComponent<ParticleSystemRenderer>().material = dustMat;
            go.SetActive(false);
            return go;
        }

        private static void CreateAudioRig(
            Vector3 loungeCenter, Vector3 deckCenter,
            out AudioSource rainSrc, out AudioSource cricketsSrc,
            out AudioSource breezeSrc, out AudioSource bgmSrc)
        {
            GameObject audRoot = new GameObject("JejuAudio");
            AudioSource MakeLoop(string name, string file, Vector3 pos, float spatial, float vol)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(audRoot.transform);
                go.transform.position = pos;
                AudioSource s = go.AddComponent<AudioSource>();
                s.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/{file}");
                s.loop = true;
                s.playOnAwake = true;
                s.spatialBlend = spatial;
                s.maxDistance = 18f;
                s.volume = vol;
                return s;
            }
            rainSrc = MakeLoop("Audio_Rain", "ambient_rain.wav", deckCenter + Vector3.up * 1.4f, 0.35f, 0.0f);
            cricketsSrc = MakeLoop("Audio_Crickets", "ambient_night_crickets.wav", deckCenter + Vector3.up * 1.0f, 0.45f, 0.1f);
            breezeSrc = MakeLoop("Audio_JejuBreeze", "ambient_jeju_breeze.wav", deckCenter + Vector3.up * 1.6f, 0.25f, 0.22f);
            bgmSrc = MakeLoop("Audio_CozyLofiBGM", "bgm_cozy_lofi.wav", loungeCenter + Vector3.up * 1.2f, 0.0f, 0.16f);
        }

        // =================================================================
        // 4. MIRRORS, SEATS, PICKUPS, VIDEO PLAYER, QVPEN
        // =================================================================
        private static void SetupMirrors(GameObject worldRoot, Bounds mirrorBounds, Vector3 loungeCenter, JejuMirrorController ctrl)
        {
            GameObject placeholder = FindDescendantExact(worldRoot, "Mirror_Surface_Placeholder");
            if (placeholder != null)
            {
                MeshRenderer pmr = placeholder.GetComponent<MeshRenderer>();
                if (pmr != null) pmr.enabled = false;
            }

            Vector3 inward = loungeCenter - mirrorBounds.center;
            inward.y = 0f;
            inward = inward.sqrMagnitude > 0.001f ? inward.normalized : Vector3.right;
            // VRCMirror Quad faces -Z in its local space, so LookRotation(-inward) faces inward toward room
            Quaternion mirrorRot = Quaternion.LookRotation(-inward, Vector3.up);
            float w = Mathf.Max(mirrorBounds.size.x, mirrorBounds.size.z);
            float h = mirrorBounds.size.y;

            GameObject mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab");

            GameObject SpawnMirror(string name, int reflectMask, int resEnum, bool active)
            {
                GameObject mObj = mirrorPrefab != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(mirrorPrefab)
                    : GameObject.CreatePrimitive(PrimitiveType.Quad);
                mObj.name = name;
                mObj.transform.position = mirrorBounds.center + inward * 0.015f;
                mObj.transform.rotation = mirrorRot;
                mObj.transform.localScale = new Vector3(w, h, 1f);

                Component mrComp = mObj.GetComponent("VRCMirrorReflection") ?? mObj.GetComponent("VRC_MirrorReflection");
                if (mrComp != null)
                {
                    SerializedObject so = new SerializedObject(mrComp);
                    SerializedProperty lp = so.FindProperty("m_ReflectLayers");
                    if (lp != null) lp.intValue = reflectMask;
                    SerializedProperty rp = so.FindProperty("mirrorResolution");
                    if (rp != null) rp.enumValueIndex = resEnum;
                    SerializedProperty op = so.FindProperty("TurnOffMirrorOcclusion");
                    if (op != null) op.boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                mObj.SetActive(active);
                return mObj;
            }

            const int LQ_MASK = (1 << 0) | (1 << 9) | (1 << 10) | (1 << 18);
            const int HQ_MASK = (1 << 0) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 18);
            const int CUTOUT_MASK = (1 << 9) | (1 << 10) | (1 << 18);

            ctrl.mirrorLQ = SpawnMirror("VRCMirror_LQ", LQ_MASK, 2, true);
            ctrl.mirrorHQ = SpawnMirror("VRCMirror_HQ", HQ_MASK, 0, false);
            ctrl.mirrorCutout = SpawnMirror("VRCMirror_Cutout", CUTOUT_MASK, 0, false);
        }

        private static Collider[] SetupSeats(GameObject worldRoot)
        {
            List<Collider> cols = new List<Collider>();
            Bounds loungeB = GetLandmarkBounds(worldRoot, "Lounge_WovenRug");
            Bounds tableB = GetLandmarkBounds(worldRoot, "LowTable_Top");
            Bounds deskB = GetLandmarkBounds(worldRoot, "Desk_Tabletop");
            Bounds deckB = GetLandmarkBounds(worldRoot, "Veranda_WoodDeck");

            string[] seatNames = {
                "Lounge_Cushion_01", "Lounge_Cushion_02", "Lounge_Cushion_03", "Lounge_Cushion_04",
                "Mirror_Cushion_01", "Mirror_Cushion_02", "Chair_Seat",
                "Veranda_Bench_CushionA", "Veranda_Bench_CushionB", "Loft_Futon_Mattress"
            };

            foreach (string sname in seatNames)
            {
                GameObject seatMesh = FindDescendantExact(worldRoot, sname);
                if (seatMesh == null) continue;
                MeshRenderer mr = seatMesh.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                Bounds b = mr.bounds;

                GameObject stObj = new GameObject("Seat_" + sname);
                stObj.transform.position = new Vector3(b.center.x, b.max.y + 0.01f, b.center.z);

                Vector3 lookTarget = tableB.center;
                if (sname.StartsWith("Mirror_")) lookTarget = GetLandmarkBounds(worldRoot, "Mirror_Surface_Placeholder").center;
                else if (sname == "Chair_Seat") lookTarget = deskB.center;
                else if (sname.StartsWith("Veranda_")) lookTarget = deckB.center + (deckB.center - loungeB.center);
                else if (sname == "Loft_Futon_Mattress") lookTarget = loungeB.center;

                Vector3 dir = lookTarget - stObj.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    stObj.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

                BoxCollider bc = stObj.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = sname == "Loft_Futon_Mattress" ? new Vector3(1.1f, 0.35f, 1.4f) : new Vector3(0.48f, 0.25f, 0.48f);

                VRCStation st = stObj.AddComponent<VRCStation>();
                GameObject enterPt = new GameObject("SitEnter");
                enterPt.transform.SetParent(stObj.transform, false);
                enterPt.transform.localPosition = Vector3.zero;
                enterPt.transform.localRotation = Quaternion.identity;
                GameObject exitPt = new GameObject("SitExit");
                exitPt.transform.SetParent(stObj.transform, false);
                exitPt.transform.localPosition = new Vector3(0f, 0.08f, 0.55f);

                st.stationEnterPlayerLocation = enterPt.transform;
                st.stationExitPlayerLocation = exitPt.transform;
                st.canUseStationFromStation = true;

                JejuLocalSitStation sitProxy = stObj.AddUdonSharpComponent<JejuLocalSitStation>();
                sitProxy.station = st;
                sitProxy.InteractionText = sname == "Loft_Futon_Mattress" ? "눕기 / 휴식" : "앉기";
                UdonSharpEditorUtility.CopyProxyToUdon(sitProxy);

                cols.Add(bc);
            }
            return cols.ToArray();
        }

        private static Transform[] SetupPickups(GameObject terraceRoot)
        {
            List<Transform> list = new List<Transform>();
            string[] pickupNames = {
                "Prop_Teapot", "Prop_TeaMug_A", "Prop_TeaMug_B",
                "Prop_Tangerine_Bowl", "Prop_Tangerine_1", "Prop_Tangerine_2", "Prop_Tangerine_3",
                "Prop_HandLantern", "Prop_ThrowPillow"
            };
            foreach (string pName in pickupNames)
            {
                GameObject go = FindDescendantExact(terraceRoot, pName);
                if (go == null) continue;
                BoxCollider bc = go.GetComponent<BoxCollider>() ?? go.AddComponent<BoxCollider>();
                Rigidbody rb = go.GetComponent<Rigidbody>() ?? go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                VRCPickup pickup = go.GetComponent<VRCPickup>() ?? go.AddComponent<VRCPickup>();
                pickup.InteractionText = "집기";
                pickup.AutoHold = VRCPickup.AutoHoldMode.Yes;
                if (go.GetComponent<VRCObjectSync>() == null) go.AddComponent<VRCObjectSync>();
                list.Add(go.transform);
            }
            return list.ToArray();
        }

        private static void SetupVideoPlayer(Bounds projBounds, Vector3 loungeCenter)
        {
            Vector3 inward = loungeCenter - projBounds.center;
            inward.y = 0f;
            inward = inward.sqrMagnitude > 0.001f ? inward.normalized : Vector3.forward;

            GameObject protvPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/dev.architech.protv/Simple (ProTV).prefab");
            GameObject fallbackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VideoPlayers/UdonSyncPlayer (Unity).prefab");
            GameObject chosen = protvPrefab != null ? protvPrefab : fallbackPrefab;
            if (chosen == null) return;

            GameObject tv = (GameObject)PrefabUtility.InstantiatePrefab(chosen);
            tv.name = protvPrefab != null ? "ProTV_Projector" : "VideoPlayer_Projector";
            tv.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);
            if (protvPrefab != null)
            {
                tv.transform.localScale = Vector3.one * 0.74f;
                tv.transform.position = projBounds.center + inward * 0.03f - Vector3.up * (1.05f * 0.74f);
            }
            else
            {
                tv.transform.localScale = Vector3.one * 0.65f;
                tv.transform.position = projBounds.center + inward * 0.03f - Vector3.up * 0.65f;
            }
        }

        private static void SetupQvPen(Bounds tableBounds)
        {
            GameObject qvPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/net.ureishi.qvpen/QvPen.prefab");
            if (qvPrefab == null) return;
            GameObject qv = (GameObject)PrefabUtility.InstantiatePrefab(qvPrefab);
            qv.name = "QvPen";
            qv.transform.position = new Vector3(tableBounds.max.x - 0.15f, tableBounds.max.y + 0.02f, tableBounds.center.z);
        }

        // =================================================================
        // 5. KOREAN WORLD-SPACE UI PANELS
        // =================================================================
        private static void BuildSpawnControlPanel(
            Bounds panelBounds, Vector3 loungeCenter, Font font,
            JejuTimeWeatherController timeCtrl, JejuComfortPanelController comfortCtrl,
            JejuMirrorController mirrorCtrl, JejuPickupRespawn respawnCtrl,
            out Text weatherStatusTxt, out Text clockTxt,
            out Text comfortStatusTxt, out Text highSpecBtnTxt,
            out Text lampsBtnTxt, out Text seatsBtnTxt, out Text audioBtnTxt,
            out Text mirrorStatusTxt)
        {
            Vector3 inward = loungeCenter - panelBounds.center;
            inward.y = 0f;
            inward = inward.sqrMagnitude > 0.001f ? inward.normalized : Vector3.right;

            GameObject canvasObj = new GameObject("Spawn_ControlPanel_Canvas");
            canvasObj.transform.position = panelBounds.center + inward * 0.025f;
            canvasObj.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            // VRCUiShape makes WorldSpace Canvas clickable by VRChat laser & ClientSim
            Type vrcUiShapeType = FindTypeInAssemblies("VRC.SDK3.Components.VRCUiShape");
            if (vrcUiShapeType != null) canvasObj.AddComponent(vrcUiShapeType);

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1100f, 650f);
            rt.localScale = Vector3.one * 0.001f;

            Image bg = canvasObj.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.10f, 0.13f, 0.94f);

            MakeLabel(canvasObj.transform, font, "Title", "제주 코지 로프트  ·  환경 & 시야 설정", new Vector2(0f, 275f), new Vector2(1020f, 54f), 32, FontStyle.Bold, new Color(1.0f, 0.86f, 0.66f));
            clockTxt = MakeLabel(canvasObj.transform, font, "Clock", "제주 시간 (KST) --:--", new Vector2(-240f, 224f), new Vector2(520f, 36f), 22, FontStyle.Normal, new Color(0.78f, 0.86f, 0.96f));
            weatherStatusTxt = MakeLabel(canvasObj.transform, font, "WeatherStatus", "[자동 KST] 해 질 녘 노을", new Vector2(260f, 224f), new Vector2(520f, 36f), 22, FontStyle.Bold, new Color(1.0f, 0.78f, 0.48f));

            // Row 1: Time / Weather
            MakeLabel(canvasObj.transform, font, "Sec1", "시간대 · 날씨", new Vector2(-415f, 155f), new Vector2(190f, 44f), 22, FontStyle.Bold, Color.white);
            MakeUdonButton(canvasObj.transform, font, "자동 (KST)", new Vector2(-210f, 155f), new Vector2(165f, 54f), new Color(0.24f, 0.42f, 0.56f), timeCtrl, "SetAutoKst");
            MakeUdonButton(canvasObj.transform, font, "맑은 오후", new Vector2(-35f, 155f), new Vector2(165f, 54f), new Color(0.32f, 0.44f, 0.36f), timeCtrl, "SetPresetAfternoon");
            MakeUdonButton(canvasObj.transform, font, "노을", new Vector2(140f, 155f), new Vector2(165f, 54f), new Color(0.62f, 0.36f, 0.24f), timeCtrl, "SetPresetSunset");
            MakeUdonButton(canvasObj.transform, font, "별밤", new Vector2(315f, 155f), new Vector2(165f, 54f), new Color(0.20f, 0.26f, 0.48f), timeCtrl, "SetPresetClearNight");
            MakeUdonButton(canvasObj.transform, font, "비오는 밤", new Vector2(465f, 155f), new Vector2(120f, 54f), new Color(0.18f, 0.34f, 0.40f), timeCtrl, "SetPresetRainyNight");

            // Row 2: Eye Comfort Brightness & High-Spec Toggle
            comfortStatusTxt = MakeLabel(canvasObj.transform, font, "ComfortStatus", "밝기: 눈편안함  |  화질: VR 눈보호", new Vector2(0f, 88f), new Vector2(1020f, 36f), 22, FontStyle.Normal, new Color(0.72f, 0.94f, 0.78f));
            MakeLabel(canvasObj.transform, font, "Sec2", "밝기 · 화질", new Vector2(-415f, 25f), new Vector2(190f, 44f), 22, FontStyle.Bold, Color.white);
            MakeUdonButton(canvasObj.transform, font, "어둡게", new Vector2(-220f, 25f), new Vector2(150f, 56f), new Color(0.22f, 0.24f, 0.28f), comfortCtrl, "SetBrightnessDark");
            MakeUdonButton(canvasObj.transform, font, "눈편안함(기본)", new Vector2(-35f, 25f), new Vector2(195f, 56f), new Color(0.26f, 0.46f, 0.34f), comfortCtrl, "SetBrightnessComfort");
            MakeUdonButton(canvasObj.transform, font, "밝게", new Vector2(150f, 25f), new Vector2(145f, 56f), new Color(0.46f, 0.40f, 0.26f), comfortCtrl, "SetBrightnessBright");
            highSpecBtnTxt = MakeUdonButton(canvasObj.transform, font, "PC 최고사양: OFF", new Vector2(375f, 25f), new Vector2(275f, 56f), new Color(0.44f, 0.30f, 0.52f), comfortCtrl, "ToggleHighSpec");

            // Row 3: Lamps, Audio, Seats, Respawn
            MakeLabel(canvasObj.transform, font, "Sec3", "공간 · 소리", new Vector2(-415f, -72f), new Vector2(190f, 44f), 22, FontStyle.Bold, Color.white);
            lampsBtnTxt = MakeUdonButton(canvasObj.transform, font, "실내 무드등: ON", new Vector2(-190f, -72f), new Vector2(220f, 56f), new Color(0.46f, 0.38f, 0.24f), comfortCtrl, "ToggleInteriorLamps");
            audioBtnTxt = MakeUdonButton(canvasObj.transform, font, "환경음: 은은함", new Vector2(45f, -72f), new Vector2(220f, 56f), new Color(0.24f, 0.38f, 0.42f), comfortCtrl, "CycleAudioLevel");
            seatsBtnTxt = MakeUdonButton(canvasObj.transform, font, "의자·방석 착석: ON", new Vector2(280f, -72f), new Vector2(220f, 56f), new Color(0.28f, 0.34f, 0.40f), comfortCtrl, "ToggleSeats");
            MakeUdonButton(canvasObj.transform, font, "소품 정리", new Vector2(460f, -72f), new Vector2(120f, 56f), new Color(0.42f, 0.28f, 0.28f), respawnCtrl, "ResetPickups");

            // Row 4: Mirror Controls
            mirrorStatusTxt = MakeLabel(canvasObj.transform, font, "MirrorStatus", "거울: 저화질(LQ)", new Vector2(0f, -145f), new Vector2(1020f, 36f), 22, FontStyle.Normal, new Color(0.84f, 0.88f, 0.96f));
            MakeLabel(canvasObj.transform, font, "Sec4", "전신 거울", new Vector2(-415f, -210f), new Vector2(190f, 44f), 22, FontStyle.Bold, Color.white);
            MakeUdonButton(canvasObj.transform, font, "거울 OFF", new Vector2(-195f, -210f), new Vector2(180f, 56f), new Color(0.28f, 0.22f, 0.24f), mirrorCtrl, "SetMirrorOff");
            MakeUdonButton(canvasObj.transform, font, "저화질 (LQ)", new Vector2(0f, -210f), new Vector2(185f, 56f), new Color(0.26f, 0.42f, 0.38f), mirrorCtrl, "SetMirrorLQ");
            MakeUdonButton(canvasObj.transform, font, "고화질 (HQ)", new Vector2(195f, -210f), new Vector2(185f, 56f), new Color(0.26f, 0.36f, 0.52f), mirrorCtrl, "SetMirrorHQ");
            MakeUdonButton(canvasObj.transform, font, "아바타 투명", new Vector2(390f, -210f), new Vector2(185f, 56f), new Color(0.36f, 0.30f, 0.46f), mirrorCtrl, "SetMirrorCutout");
        }

        private static Text BuildMiniMirrorPanel(Bounds mirrorBounds, Vector3 loungeCenter, Font font, JejuMirrorController mirrorCtrl)
        {
            Vector3 inward = loungeCenter - mirrorBounds.center;
            inward.y = 0f;
            inward = inward.sqrMagnitude > 0.001f ? inward.normalized : Vector3.right;
            Vector3 rightSide = Vector3.Cross(Vector3.up, inward).normalized;

            GameObject canvasObj = new GameObject("Mirror_SidePanel_Canvas");
            canvasObj.transform.position = mirrorBounds.center + rightSide * 0.66f + inward * 0.03f + Vector3.up * 0.15f;
            canvasObj.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<GraphicRaycaster>();
            Type vrcUiShapeType = FindTypeInAssemblies("VRC.SDK3.Components.VRCUiShape");
            if (vrcUiShapeType != null) canvasObj.AddComponent(vrcUiShapeType);

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(220f, 360f);
            rt.localScale = Vector3.one * 0.001f;

            Image bg = canvasObj.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.11f, 0.14f, 0.92f);

            Text st = MakeLabel(canvasObj.transform, font, "MirrorSideLabel", "거울: 저화질(LQ)", new Vector2(0f, 138f), new Vector2(200f, 44f), 20, FontStyle.Bold, new Color(1f, 0.86f, 0.64f));
            MakeUdonButton(canvasObj.transform, font, "OFF", new Vector2(0f, 68f), new Vector2(180f, 54f), new Color(0.30f, 0.22f, 0.24f), mirrorCtrl, "SetMirrorOff");
            MakeUdonButton(canvasObj.transform, font, "LQ (추천)", new Vector2(0f, 0f), new Vector2(180f, 54f), new Color(0.26f, 0.44f, 0.36f), mirrorCtrl, "SetMirrorLQ");
            MakeUdonButton(canvasObj.transform, font, "HQ (고화질)", new Vector2(0f, -68f), new Vector2(180f, 54f), new Color(0.26f, 0.36f, 0.52f), mirrorCtrl, "SetMirrorHQ");
            MakeUdonButton(canvasObj.transform, font, "투명 (Cutout)", new Vector2(0f, -136f), new Vector2(180f, 54f), new Color(0.38f, 0.30f, 0.48f), mirrorCtrl, "SetMirrorCutout");
            return st;
        }

        private static Text MakeLabel(Transform parent, Font font, string name, string text, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static Text MakeUdonButton(
            Transform parent, Font font, string label, Vector2 pos, Vector2 size,
            Color bgCol, UdonSharpBehaviour targetProxy, string methodName)
        {
            GameObject go = new GameObject("Btn_" + methodName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();

            UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(targetProxy);
            if (backing != null)
            {
                UnityEventTools.AddStringPersistentListener(btn.onClick, new UnityAction<string>(backing.SendCustomEvent), methodName);
            }

            return MakeLabel(go.transform, font, "Label", label, Vector2.zero, size - new Vector2(12f, 8f), 21, FontStyle.Bold, Color.white);
        }

        // =================================================================
        // 6. LIGHTMAPPING, OCCLUSION & VERIFICATION SCREENSHOTS
        // =================================================================
        private static void BakeLightingAndOcclusion()
        {
            LightmapEditorSettings.lightmapper = LightmapEditorSettings.Lightmapper.ProgressiveGPU;
            LightmapEditorSettings.bounces = 2;
            LightmapEditorSettings.bakeResolution = 16f;
            LightmapEditorSettings.maxAtlasSize = 1024;
            LightmapEditorSettings.enableAmbientOcclusion = true;
            LightmapEditorSettings.aoMaxDistance = 0.85f;
            LightmapEditorSettings.directSampleCount = 16;
            LightmapEditorSettings.indirectSampleCount = 64;

            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            Debug.Log("[JejuWorldBuilder] Baking Progressive GPU Lightmaps...");
            Lightmapping.Bake();

            Debug.Log("[JejuWorldBuilder] Computing Static Occlusion Culling...");
            StaticOcclusionCulling.Compute();
        }

        private static void CaptureVerificationRenders(
            Bounds entryBounds, Vector3 loungeCenter, Bounds deckBounds,
            Bounds deskBounds, Bounds mirrorBounds, Bounds spawnPanelBounds,
            Material skyMat, Light sunComfort, GameObject rainOverlay, ParticleSystem rainPs)
        {
            Directory.CreateDirectory(ArtifactDir);
            GameObject capCamObj = new GameObject("Temp_VerifyCamera");
            Camera capCam = capCamObj.AddComponent<Camera>();
            capCam.fieldOfView = 58f;
            capCam.nearClipPlane = 0.05f;
            capCam.farClipPlane = 400f;
            capCam.clearFlags = CameraClearFlags.Skybox;

            void Snap(Vector3 pos, Vector3 lookAt, string filename)
            {
                capCam.transform.position = pos;
                capCam.transform.LookAt(lookAt, Vector3.up);
                RenderTexture rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                capCam.targetTexture = rt;
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                capCam.Render();
                Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ArtifactDir, filename), tex.EncodeToPNG());
                RenderTexture.active = prev;
                capCam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("[JejuWorldBuilder] Captured " + filename);
            }

            // 1. Sunset Interior Hero
            ApplyPresetToMaterialForCapture(skyMat, sunComfort, 1);
            Vector3 heroPos = new Vector3(entryBounds.center.x + 0.15f, entryBounds.max.y + 1.48f, entryBounds.center.z + 0.15f);
            Snap(heroPos, new Vector3(deckBounds.center.x, loungeCenter.y + 1.35f, deckBounds.center.z), "unity_01_sunset_interior.png");

            // 2. Rainy Night Veranda Terrace
            ApplyPresetToMaterialForCapture(skyMat, sunComfort, 3);
            rainOverlay.SetActive(true);
            Vector3 terrCamPos = new Vector3(deckBounds.max.x - 0.55f, deckBounds.max.y + 1.55f, deckBounds.min.z + 0.55f);
            Snap(terrCamPos, new Vector3(deckBounds.min.x + 0.6f, deckBounds.max.y + 0.85f, deckBounds.max.z + 2.5f), "unity_02_rainy_night_terrace.png");
            rainOverlay.SetActive(false);

            // 3. VR Desk + Mirror Nook (Sunset)
            ApplyPresetToMaterialForCapture(skyMat, sunComfort, 1);
            Vector3 deskInward = loungeCenter - deskBounds.center;
            deskInward.y = 0f;
            deskInward = deskInward.normalized;
            Vector3 vrCamPos = deskBounds.center + deskInward * 2.15f - Vector3.Cross(Vector3.up, deskInward).normalized * 0.55f + Vector3.up * 0.72f;
            Snap(vrCamPos, deskBounds.center + Vector3.up * 0.28f, "unity_03_vr_desk_mirror.png");

            // 4. Spawn Control Panel Close-Up
            Vector3 spInward = loungeCenter - spawnPanelBounds.center;
            spInward.y = 0f;
            spInward = spInward.normalized;
            Snap(spawnPanelBounds.center + spInward * 1.45f, spawnPanelBounds.center, "unity_04_spawn_panel.png");

            UnityEngine.Object.DestroyImmediate(capCamObj);
        }

        private static void ApplyPresetToMaterialForCapture(Material skyMat, Light sun, int mode)
        {
            if (mode == 3)
            {
                skyMat.SetColor("_ZenithColor", new Color(0.04f, 0.08f, 0.15f));
                skyMat.SetColor("_HorizonColor", new Color(0.09f, 0.18f, 0.24f));
                skyMat.SetColor("_GroundColor", new Color(0.04f, 0.06f, 0.09f));
                skyMat.SetColor("_SunColor", new Color(0.55f, 0.70f, 0.80f));
                skyMat.SetFloat("_StarIntensity", 0f);
                skyMat.SetFloat("_CloudCoverage", 0.85f);
                RenderSettings.ambientLight = new Color(0.10f, 0.14f, 0.19f);
                RenderSettings.fogColor = new Color(0.08f, 0.14f, 0.20f);
                RenderSettings.fogDensity = 0.011f;
                sun.intensity = 0.20f;
            }
            else
            {
                skyMat.SetColor("_ZenithColor", new Color(0.18f, 0.22f, 0.44f));
                skyMat.SetColor("_HorizonColor", new Color(0.96f, 0.54f, 0.32f));
                skyMat.SetColor("_GroundColor", new Color(0.16f, 0.13f, 0.18f));
                skyMat.SetColor("_SunColor", new Color(1.0f, 0.78f, 0.44f));
                skyMat.SetVector("_SunDir", new Vector4(-0.22f, 0.19f, 0.95f, 0f));
                skyMat.SetFloat("_StarIntensity", 0.12f);
                skyMat.SetFloat("_CloudCoverage", 0.45f);
                RenderSettings.ambientLight = new Color(0.32f, 0.24f, 0.22f);
                RenderSettings.fogColor = new Color(0.76f, 0.50f, 0.38f);
                RenderSettings.fogDensity = 0.0045f;
                sun.intensity = 0.95f;
            }
            RenderSettings.skybox = skyMat;
        }

        // =================================================================
        // HELPERS
        // =================================================================
        private static GameObject FindDescendantExact(GameObject root, string exactName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == exactName) return t.gameObject;
            }
            return null;
        }

        private static GameObject FindDescendantStartingWith(GameObject root, string prefix)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(prefix)) return t.gameObject;
            }
            return null;
        }

        private static GameObject CreateFairyGroup(GameObject f2Root)
        {
            GameObject group = new GameObject("FairyLights_Group");
            group.transform.SetParent(f2Root.transform, false);
            List<Transform> bulbs = new List<Transform>();
            foreach (Transform t in f2Root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("FairyBulb_")) bulbs.Add(t);
            }
            foreach (Transform b in bulbs) b.SetParent(group.transform, true);
            return group;
        }

        private static Bounds GetLandmarkBounds(GameObject root, string exactName)
        {
            GameObject go = FindDescendantExact(root, exactName);
            if (go != null)
            {
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null) return mr.bounds;
            }
            return new Bounds(Vector3.zero, Vector3.one);
        }

        private static Bounds GetAggregateBounds(GameObject root, string prefix)
        {
            Bounds acc = new Bounds();
            bool hasAny = false;
            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!mr.gameObject.name.StartsWith(prefix)) continue;
                if (!hasAny) { acc = mr.bounds; hasAny = true; }
                else acc.Encapsulate(mr.bounds);
            }
            return acc;
        }

        private static Type FindTypeInAssemblies(string fullTypeName)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType(fullTypeName, false);
                if (t != null) return t;
            }
            return null;
        }
    }
}
