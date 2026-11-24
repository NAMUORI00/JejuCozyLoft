using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UdonSharp;
using UdonSharp.Compiler;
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
        private const string ManifestPath = "BlenderSource/cc0_material_manifest.json";
        private const string ArtifactDir = @"C:\Users\yskim\.gemini\antigravity\brain\adad649f-dfca-4039-b7c5-b2b9fe672d6b";
        private const string ScenePath = BasePath + "/Scenes/JejuCozyLoft.unity";

        [MenuItem("JejuCozyLoft/Compile And Import Only")]
        public static void CompileAndImportOnly()
        {
            Debug.Log("[JejuWorldBuilder] Starting Pass 1 (Importers + U# Compile Only)...");
            EditorSettings.serializationMode = SerializationMode.ForceText;
            ConfigureAssetImporters();
            EnsureAndCompileUdonSharpAssets();
            AssetDatabase.SaveAssets();
            Debug.Log("[JejuWorldBuilder] PASS 1 COMPILE COMPLETE");
        }

        [MenuItem("JejuCozyLoft/Build Complete World Scene")]
        public static void BuildWorldScene()
        {
            Debug.Log("[JejuWorldBuilder] Starting PC High-Detail lilToon scene build...");
            EditorSettings.serializationMode = SerializationMode.ForceText;

            ConfigureAssetImporters();
            EnsureAndCompileUdonSharpAssets();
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
            Dictionary<string, Material> outdoorBasaltMap = new Dictionary<string, Material> { { "Mat_JejuBasalt", mats["Mat_JejuBasalt_Outdoor"] } };
            ApplyMaterialDictionary(terrace, outdoorBasaltMap);
            ApplyMaterialDictionary(vista, outdoorBasaltMap);
            ConfigureStaticAndColliders(worldRoot, terrace);

            // Locate key landmarks by MeshRenderer bounds (orientation-independent)
            Bounds entryBounds = GetLandmarkBounds(worldRoot, "Floor_Entryway_Tile");
            Bounds loungeBounds = GetLandmarkBounds(worldRoot, "Lounge_WovenRug");
            Bounds spawnPanelBounds = GetLandmarkBounds(worldRoot, "SpawnPanel_Backplate");
            Bounds rosterPanelBounds = GetLandmarkBounds(worldRoot, "RosterPanel_Backplate");
            Bounds mirrorBounds = GetLandmarkBounds(worldRoot, "Mirror_Surface_Placeholder");
            Bounds mirrorPanelBounds = GetLandmarkBounds(worldRoot, "MirrorPanel_Backplate");
            Bounds projBounds = GetLandmarkBounds(worldRoot, "ProjectorScreen_Surface");
            Bounds deckBounds = GetLandmarkBounds(worldRoot, "Veranda_WoodDeck");
            Bounds hanjiLampBounds = GetLandmarkBounds(worldRoot, "HanjiFloorLamp_Shade");
            Bounds loftLampBounds = GetLandmarkBounds(worldRoot, "Loft_Bedside_Lamp");
            Bounds eavesLanternBounds = GetLandmarkBounds(worldRoot, "Eaves_Lantern_Body");
            Bounds deskBounds = GetLandmarkBounds(worldRoot, "Desk_Tabletop");
            Bounds workbenchBounds = GetLandmarkBounds(worldRoot, "Workbench_Return_Top");
            Bounds bathBounds = GetLandmarkBounds(worldRoot, "Bath_Floor_Tile");
            Bounds pcTowerBounds = GetLandmarkBounds(worldRoot, "PC_Chassis_Back");

            Vector3 loungeCenter = loungeBounds.center;

            // VRChat VRCWorld + Entryway Spawn + Reference Camera + 3 Multi-Mood Filter Volumes
            GameObject vrcWorld = SetupVrcWorld(entryBounds, loungeCenter, out Camera mainCam, out GameObject[] filterVolumes);

            // Lighting, Probes, Reflection Probes
            Light sunComfort, sunHighSpec;
            Light[] interiorLights = CreateLights(
                worldRoot.transform, loungeCenter, hanjiLampBounds, loftLampBounds,
                eavesLanternBounds, deskBounds, bathBounds, out sunComfort, out sunHighSpec);
            CreateProbes(loungeCenter, entryBounds.center, deckBounds.center);

            // Interior Kill-Zone Collider ensuring Rain/Snow/Petals/Fireflies appear strictly OUTDOORS
            BoxCollider interiorKillBox = BuildInteriorParticleKillCollider(worldRoot);

            // Weather-Reactive Outdoor Atmospheric Particle Layers + Rain Overlay + Distant Coastal Wave Mist (Zero indoor clutter!)
            ParticleSystem rainPs = CreateRainParticles(deckBounds, loungeCenter, mats["ParticleRain"], interiorKillBox);
            ParticleSystem rainMistPs = CreateRainSplashMist(deckBounds, loungeCenter, mats["ParticleMist"], interiorKillBox);
            ParticleSystem snowPs = CreateSnowParticles(deckBounds, loungeCenter, mats["ParticleSnow"], interiorKillBox);
            GameObject rainOverlay = CreateRainWindowOverlay(worldRoot.transform, deckBounds, loungeCenter, mats["JejuWindowRain"]);
            ParticleSystem fireflyPs = CreateFirefliesParticles(deckBounds, loungeCenter, mats["ParticleFirefly"], interiorKillBox);
            ParticleSystem petalPs = CreateBreezePetalsParticles(deckBounds, loungeCenter, mats["ParticlePetal"], interiorKillBox);
            ParticleSystem coastalSurfPs, breakwaterSprayPs;
            CreateCoastalWaveParticles(worldRoot, deckBounds, loungeCenter, mats["ParticleCoastalMist"], out coastalSurfPs, out breakwaterSprayPs);
            ParticleSystem eavesRainDripPs, eavesRainSplashPs, eavesSnowDriftPs;
            CreateVerandaEavesWeatherParticles(deckBounds, loungeCenter, mats["ParticleRain"], mats["ParticleMist"], mats["ParticleSnow"], out eavesRainDripPs, out eavesRainSplashPs, out eavesSnowDriftPs);

            // Distant Spatial Coastal & Outdoor Ambient Audio
            AudioSource rainSrc, cricketsSrc, breezeSrc, oceanWavesSrc, bgmSrc;
            CreateAudioRig(loungeCenter, deckBounds, out rainSrc, out cricketsSrc, out breezeSrc, out oceanWavesSrc, out bgmSrc);

            // Controllers Holder
            GameObject systemsRoot = new GameObject("JejuSystems");
            JejuTimeWeatherController timeCtrl = systemsRoot.AddUdonSharpComponent<JejuTimeWeatherController>();
            JejuComfortPanelController comfortCtrl = systemsRoot.AddUdonSharpComponent<JejuComfortPanelController>();
            JejuMirrorController mirrorCtrl = systemsRoot.AddUdonSharpComponent<JejuMirrorController>();
            JejuPickupRespawn respawnCtrl = systemsRoot.AddUdonSharpComponent<JejuPickupRespawn>();
            JejuPlayerRosterController rosterCtrl = systemsRoot.AddUdonSharpComponent<JejuPlayerRosterController>();

            GameObject terraceMirrorCtrlObj = new GameObject("JejuTerraceMirrorSystem");
            terraceMirrorCtrlObj.transform.SetParent(systemsRoot.transform);
            JejuMirrorController terraceMirrorCtrl = terraceMirrorCtrlObj.AddUdonSharpComponent<JejuMirrorController>();

            // Mirrors (Main 1F LQ default ON + Frameless Floating VRChat Veranda Mirror OFF by default -> ZERO ocean obstruction!)
            SetupMirrors(worldRoot, "Mirror_Surface_Placeholder", "VRCMirror_", loungeCenter, mirrorCtrl, true);
            SetupFramelessVerandaMirror(deckBounds, loungeCenter, "VRCTerraceMirror_", terraceMirrorCtrl);

            // Seats (VRCStations)
            Collider[] seatCols = SetupSeats(worldRoot);

            // Pickups (VRCPickup + VRCObjectSync)
            Transform[] pickups = SetupPickups(terrace);

            // Built-in VRChat Video Player & QvPen
            SetupVideoPlayer(projBounds, loungeCenter);
            SetupQvPen(projBounds, mirrorBounds, loungeCenter);

            // Interactive Korean Entry/Bath/Jungmun/Cafe Terrace Doors, Pleated Curtains, Bath Tub/Rain Shower + Steam, & LG WashTower + SFX
            Transform bathDoorPivot, entryDoorPivot, bathWaterTf;
            MeshRenderer bathWaterMr;
            ParticleSystem showerSprayPs, showerMistPs, bathFaucetPs, bathSteamPs;
            SetupInteractiveDoorsAndAppliances(
                worldRoot, mats,
                out bathDoorPivot, out entryDoorPivot, out bathWaterTf, out bathWaterMr,
                out showerSprayPs, out showerMistPs, out bathFaucetPs, out bathSteamPs);

            // Bundled OFL Korean font
            Font uiFont = AssetDatabase.LoadAssetAtPath<Font>(BasePath + "/Fonts/NanumGothic-Regular.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Cozy Hanji/Walnut/Brass World-Matched Spawn MENU + Entryway Roster/Profile Board + Indoor & Terrace Mirror Menus
            BuildSpawnControlPanel(
                spawnPanelBounds, loungeCenter, uiFont,
                timeCtrl, comfortCtrl, respawnCtrl,
                out Text weatherStatusTxt, out Text clockTxt, out Text weatherBtnTxt,
                out Text comfortStatusTxt, out Text highSpecBtnTxt,
                out Text lampsBtnTxt, out Text seatsBtnTxt, out Text audioBtnTxt);

            BuildEntryRosterPanel(rosterPanelBounds, entryBounds.center, uiFont, rosterCtrl);

            Vector3 deckOutDir = GetDeckOutward(deckBounds, loungeCenter);
            Text sideMirrorStatusTxt = BuildMiniMirrorPanel(worldRoot, "MirrorPanel_Backplate", "Mirror_SidePanel_Canvas", loungeCenter, uiFont, mirrorCtrl, "거실 거울 · LQ");
            Text winMirrorStatusTxt = BuildMiniMirrorPanel(worldRoot, "VerandaWindow_MirrorUI_Backplate", "VerandaWindow_MirrorUI_Canvas", loungeCenter, uiFont, terraceMirrorCtrl, "베란다 거울 · OFF");
            Text terraceMirrorStatusTxt = BuildMiniMirrorPanel(worldRoot, "VerandaOutside_MirrorUI_Backplate", "VerandaOutside_MirrorUI_Canvas", deckBounds.center + deckOutDir * 2.5f, uiFont, terraceMirrorCtrl, "베란다 거울 · OFF");
            if (terraceMirrorStatusTxt == null) terraceMirrorStatusTxt = winMirrorStatusTxt;

            Material[] outdoorMats = new Material[] {
                mats["Mat_WoodDeck"], mats["Mat_JejuBasalt_Outdoor"],
                mats["Mat_RoofTile_Dark"], mats["Mat_RoofTile_Blue"],
                mats["Mat_RoofTile_Orange"], mats["Mat_RoofTile_Green"],
                mats["Mat_HillsideGrass"], mats["Mat_OreumFar"],
                mats["Mat_CobbleLane"], mats["Mat_SeaFar"],
                mats["Mat_ConcreteTTP"], mats["Mat_RoofStraw"]
            };

            // Dynamic 24h Jeju Night Fishing Fleet (non-static so Udon can drift boats smoothly at runtime)
            List<Transform> fleetBoats = new List<Transform>();
            List<Vector3> fleetBasePos = new List<Vector3>();
            for (int fi = 0; fi < 8; fi++)
            {
                GameObject fleetGo = FindDescendantExact(vista, $"Jeju_NightFleet_{fi}");
                if (fleetGo == null) continue;
                foreach (Transform ft in fleetGo.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(ft.gameObject, 0);
                fleetBoats.Add(fleetGo.transform);
                fleetBasePos.Add(fleetGo.transform.position);
            }

            // Dynamic Offshore Jeju Wind Turbine Rotors (non-static for autonomous wind-gust + curtailment spin physics!)
            List<Transform> windRotors = new List<Transform>();
            for (int wi = 0; wi < 7; wi++)
            {
                GameObject rotorGo = FindDescendantExact(vista, $"Jeju_WindRotor_{wi}");
                if (rotorGo == null) continue;
                GameObjectUtility.SetStaticEditorFlags(rotorGo, 0);
                windRotors.Add(rotorGo.transform);
            }

            // Veranda Eaves Winter Icicles (non-static, hidden in Clear/Rain, shown automatically during Snow!)
            GameObject eavesIciclesGo = FindDescendantExact(terrace, "Veranda_Eaves_Icicles");
            if (eavesIciclesGo != null)
            {
                GameObjectUtility.SetStaticEditorFlags(eavesIciclesGo, 0);
                eavesIciclesGo.SetActive(false);
            }

            // Wire Controller Fields & Flush Proxy Serialization
            timeCtrl.skyboxMaterial = mats["JejuProceduralSky"];
            timeCtrl.sunLightComfort = sunComfort;
            timeCtrl.sunLightHighSpec = sunHighSpec;
            timeCtrl.rainParticles = rainPs;
            timeCtrl.rainSplashParticles = rainMistPs;
            timeCtrl.snowParticles = snowPs;
            timeCtrl.dustMotesParticles = null;
            timeCtrl.firefliesParticles = fireflyPs;
            timeCtrl.breezePetalsParticles = petalPs;
            timeCtrl.coastalSurfMistParticles = coastalSurfPs;
            timeCtrl.breakwaterSprayParticles = breakwaterSprayPs;
            timeCtrl.eavesRainDripParticles = eavesRainDripPs;
            timeCtrl.eavesRainSplashParticles = eavesRainSplashPs;
            timeCtrl.eavesSnowDriftParticles = eavesSnowDriftPs;
            timeCtrl.eavesSnowIciclesObj = eavesIciclesGo;
            timeCtrl.coastalSprayMaterial = mats["ParticleCoastalMist"];
            timeCtrl.rainWindowOverlay = rainOverlay;
            timeCtrl.villageWindowMaterial = mats["Mat_VillageWindows"];
            timeCtrl.fishingLampWarmMaterial = mats["Mat_FishingLampWarm"];
            timeCtrl.fishingLampCoolMaterial = mats["Mat_FishingLampCool"];
            timeCtrl.boatReflectMaterial = mats["Mat_BoatWaterReflect"];
            timeCtrl.nightFleetBoats = fleetBoats.ToArray();
            timeCtrl.nightFleetBasePositions = fleetBasePos.ToArray();
            timeCtrl.windTurbineRotors = windRotors.ToArray();
            timeCtrl.outdoorWeatherMaterials = outdoorMats;
            timeCtrl.interiorLights = interiorLights;
            timeCtrl.hanjiGlowMaterials = new Material[] { mats["Mat_HanjiGlow"], mats["Mat_HanjiPaper"] };
            timeCtrl.fairyLightsRoot = FindDescendantStartingWith(f2, "FairyBulb_") != null ? CreateFairyGroup(f2) : null;
            timeCtrl.rainAudio = rainSrc;
            timeCtrl.cricketsAudio = cricketsSrc;
            timeCtrl.breezeAudio = breezeSrc;
            timeCtrl.oceanWavesAudio = oceanWavesSrc;
            timeCtrl.statusLabel = weatherStatusTxt;
            timeCtrl.clockLabel = clockTxt;
            timeCtrl.weatherButtonLabel = weatherBtnTxt;
            timeCtrl.globalTimeMode = true;
            timeCtrl.dayLengthSeconds = 1800f;
            timeCtrl.manualGameHour = 17.8f;
            timeCtrl.weatherOverride = 0;
            UdonSharpEditorUtility.CopyProxyToUdon(timeCtrl);

            comfortCtrl.timeWeatherController = timeCtrl;
            comfortCtrl.filterVolumes = filterVolumes;
            comfortCtrl.pcPostProcessObject = filterVolumes.Length > 0 ? filterVolumes[0] : null;
            comfortCtrl.sunLightComfortObject = sunComfort.gameObject;
            comfortCtrl.sunLightHighSpecObject = sunHighSpec.gameObject;
            comfortCtrl.pcPhotoAccentObjects = new GameObject[0];
            comfortCtrl.bgmSource = bgmSrc;
            comfortCtrl.seatColliders = seatCols;
            comfortCtrl.comfortStatusLabel = comfortStatusTxt;
            comfortCtrl.highSpecButtonLabel = highSpecBtnTxt;
            comfortCtrl.lampsButtonLabel = lampsBtnTxt;
            comfortCtrl.seatsButtonLabel = seatsBtnTxt;
            comfortCtrl.audioButtonLabel = audioBtnTxt;
            UdonSharpEditorUtility.CopyProxyToUdon(comfortCtrl);

            mirrorCtrl.startEnabledLQ = true;
            mirrorCtrl.mirrorStatusLabels = new Text[] { sideMirrorStatusTxt };
            UdonSharpEditorUtility.CopyProxyToUdon(mirrorCtrl);

            terraceMirrorCtrl.startEnabledLQ = false;
            terraceMirrorCtrl.mirrorStatusLabels = terraceMirrorStatusTxt != null ? new Text[] { terraceMirrorStatusTxt } : new Text[0];
            UdonSharpEditorUtility.CopyProxyToUdon(terraceMirrorCtrl);

            respawnCtrl.pickupObjects = pickups;
            UdonSharpEditorUtility.CopyProxyToUdon(respawnCtrl);

            UdonSharpEditorUtility.CopyProxyToUdon(rosterCtrl);

            // Initial Sunset atmosphere for baking & preview
            ApplyPresetToMaterialForCapture(
                mats["JejuProceduralSky"], outdoorMats, mats["Mat_VillageWindows"],
                sunComfort, sunHighSpec, 17.8f, 0f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(ScenePath, true) };

            BakeLightingAndOcclusion();
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Capture 12 Unity verification screenshots covering every zone, detail, appliance & outdoor weather state
            CaptureVerificationRenders(
                worldRoot, entryBounds, loungeCenter, deckBounds, deskBounds, workbenchBounds,
                mirrorBounds, spawnPanelBounds, rosterPanelBounds, projBounds, bathBounds, pcTowerBounds,
                mats["JejuProceduralSky"], outdoorMats, mats["Mat_VillageWindows"],
                sunComfort, sunHighSpec, filterVolumes,
                rainPs, rainMistPs, snowPs, fireflyPs, petalPs, rainOverlay,
                bathDoorPivot, bathWaterTf, bathWaterMr, showerSprayPs, showerMistPs, bathFaucetPs, bathSteamPs);

            // Restore Eye-Comfort default scene state
            foreach (GameObject fv in filterVolumes) if (fv != null) fv.SetActive(false);
            sunComfort.gameObject.SetActive(true);
            sunHighSpec.gameObject.SetActive(false);
            rainOverlay.SetActive(false);
            ApplyPresetToMaterialForCapture(
                mats["JejuProceduralSky"], outdoorMats, mats["Mat_VillageWindows"],
                sunComfort, sunHighSpec, 17.8f, 0f, 0f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[JejuWorldBuilder] BUILD COMPLETE");
        }

        // =================================================================
        // 1. UDONSHARP ASSETS, 2K IMPORTER SETTINGS & LILTOON MATERIALS
        // =================================================================
        private static void EnsureAndCompileUdonSharpAssets()
        {
            string[] scriptNames = {
                "JejuTimeWeatherController",
                "JejuComfortPanelController",
                "JejuMirrorController",
                "JejuPickupRespawn",
                "JejuLocalSitStation",
                "JejuDoorController",
                "JejuBathFixtureController",
                "JejuWashTowerController",
                "JejuPlayerRosterController"
            };

            bool changed = false;
            foreach (string sName in scriptNames)
            {
                string csPath = $"{BasePath}/Scripts/{sName}.cs";
                string assetPath = $"{BasePath}/Scripts/{sName}.asset";
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(csPath);
                if (script == null)
                {
                    Debug.LogError("[JejuWorldBuilder] Missing U# script: " + csPath);
                    continue;
                }
                UdonSharpProgramAsset prog = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(assetPath);
                if (prog == null)
                {
                    prog = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
                    prog.sourceCsScript = script;
                    prog.ScriptVersion = UdonSharpProgramVersion.CurrentVersion;
                    AssetDatabase.CreateAsset(prog, assetPath);
                    changed = true;
                    Debug.Log("[JejuWorldBuilder] Created U# ProgramAsset: " + assetPath);
                }
                else
                {
                    if (prog.sourceCsScript != script) { prog.sourceCsScript = script; changed = true; }
                    if (prog.ScriptVersion < UdonSharpProgramVersion.CurrentVersion)
                    {
                        prog.ScriptVersion = UdonSharpProgramVersion.CurrentVersion;
                        changed = true;
                    }
                    if (changed) EditorUtility.SetDirty(prog);
                }
            }

            if (changed)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            MethodInfo clearCache = typeof(UdonSharpProgramAsset).GetMethod(
                "ClearProgramAssetCache", BindingFlags.Static | BindingFlags.NonPublic);
            clearCache?.Invoke(null, null);

            Debug.Log("[JejuWorldBuilder] Compiling UdonSharp programs synchronously...");
            UdonSharpCompilerV1.CompileSync(new UdonSharpCompileOptions { IsEditorBuild = true });
            AssetDatabase.SaveAssets();
            clearCache?.Invoke(null, null);
        }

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
                    if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; changed = true; }
                    if (path.EndsWith("skybox_rainy_concept2.png", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith("skybox_sunset_anime.png", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith("skybox_starry_night.png", StringComparison.OrdinalIgnoreCase))
                    {
                        if (imp.wrapModeU != TextureWrapMode.Repeat) { imp.wrapModeU = TextureWrapMode.Repeat; changed = true; }
                        if (imp.wrapModeV != TextureWrapMode.Clamp) { imp.wrapModeV = TextureWrapMode.Clamp; changed = true; }
                        if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; changed = true; }
                        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    }
                    if (path.EndsWith("ui_panel_hanji_bg.png", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith("ui_mirror_panel_bg.png", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith("ui_roster_bg.png", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith("ui_pill_btn.png", StringComparison.OrdinalIgnoreCase))
                    {
                        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
                        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    }
                    if (path.EndsWith("_norm.jpg", StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith("_norm.png", StringComparison.OrdinalIgnoreCase) ||
                        path.IndexOf("_nor_gl", StringComparison.OrdinalIgnoreCase) >= 0)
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
                    s.quality = 0.65f;
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
        }

        private static Shader FindShaderOr(string primary, string fallback)
        {
            Shader s = Shader.Find(primary);
            return s != null ? s : Shader.Find(fallback);
        }

        private static Material LoadOrCreateMat(string assetPath, Shader shader)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, assetPath);
            }
            return m;
        }

        private static Dictionary<string, Material> CreateAllMaterials()
        {
            Directory.CreateDirectory(BasePath + "/Materials");
            Shader lilOpaque = FindShaderOr("lilToon", "Standard");
            Shader lilOutline = FindShaderOr("Hidden/lilToonOutline", "lilToon");
            Shader lilCutout = FindShaderOr("Hidden/lilToonCutout", "lilToon");
            Shader lilTrans = FindShaderOr("Hidden/lilToonTransparent", "Legacy Shaders/Transparent/Diffuse");
            Shader skyShader = FindShaderOr("Custom/JejuProceduralSky", "Skybox/Procedural");
            Shader weatherShader = FindShaderOr("Custom/JejuOutdoorWeather", "Standard");
            Shader rainShader = FindShaderOr("Custom/JejuWindowRain", "Sprites/Default");
            Shader particleAdd = FindShaderOr("VRChat/Mobile/Particles/Additive", "Particles/Standard Unlit");
            Shader particleAlpha = FindShaderOr("VRChat/Mobile/Particles/Alpha Blended", "Legacy Shaders/Particles/Alpha Blended");

            Dictionary<string, Material> dict = new Dictionary<string, Material>();

            Material MakeLil(
                string name, Shader sh, Color col,
                string diffRel = null, string normRel = null,
                float shadowStr = 0.24f, bool rim = false,
                float smoothness = 0.22f, float metallic = 0.0f, bool reflect = false,
                bool backlight = false, Color? emission = null,
                bool outline = false, bool doubleSided = false, bool cutout = false,
                float outlineWidth = 0.012f, float shadowBlur = 0.85f, float shadowNorm = 0.14f,
                float bumpScale = 0.32f)
            {
                string matPath = $"{BasePath}/Materials/{name}.mat";
                Material m = LoadOrCreateMat(matPath, sh);
                m.shader = sh;
                m.renderQueue = -1;

                if (sh == lilTrans)
                {
                    m.SetInt("_SrcBlend", 1);
                    m.SetInt("_DstBlend", 10);
                    m.SetInt("_ZWrite", 0);
                    m.renderQueue = 3000;
                }
                else
                {
                    m.SetInt("_SrcBlend", 1);
                    m.SetInt("_DstBlend", 0);
                    m.SetInt("_ZWrite", 1);
                }

                m.SetColor("_Color", col);
                if (!string.IsNullOrEmpty(diffRel))
                {
                    Texture2D dt = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/{diffRel}");
                    if (dt != null) m.SetTexture("_MainTex", dt);
                }
                if (!string.IsNullOrEmpty(normRel))
                {
                    Texture2D nt = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/{normRel}");
                    if (nt != null)
                    {
                        m.SetInt("_UseBumpMap", 1);
                        m.SetTexture("_BumpMap", nt);
                        m.SetFloat("_BumpScale", bumpScale);
                    }
                }
                else
                {
                    m.SetInt("_UseBumpMap", 0);
                }

                // Smooth painterly anime shading tuned for VR eye comfort (low glare, zero stippling)
                m.SetFloat("_LightMinLimit", 0.18f);
                m.SetFloat("_LightMaxLimit", 0.88f);
                m.SetFloat("_AsUnlit", 0.12f);

                m.SetInt("_UseShadow", shadowStr > 0.01f ? 1 : 0);
                m.SetFloat("_ShadowStrength", shadowStr);
                m.SetColor("_ShadowColor", new Color(0.80f, 0.74f, 0.73f, 1f));
                m.SetFloat("_ShadowBorder", 0.44f);
                m.SetFloat("_ShadowBlur", shadowBlur);
                m.SetFloat("_ShadowNormalStrength", shadowNorm);
                m.SetFloat("_ShadowReceive", 0.50f);

                m.SetInt("_UseRim", rim ? 1 : 0);
                if (rim)
                {
                    m.SetColor("_RimColor", new Color(1.0f, 0.90f, 0.78f, 0.22f));
                    m.SetFloat("_RimBorder", 0.62f);
                    m.SetFloat("_RimBlur", 0.70f);
                    m.SetFloat("_RimFresnelPower", 4.2f);
                }

                m.SetInt("_UseReflection", reflect ? 1 : 0);
                if (reflect)
                {
                    m.SetInt("_ApplySpecular", 1);
                    m.SetInt("_ApplySpecularFA", 0);
                    m.SetInt("_SpecularToon", 0);
                    m.SetFloat("_SpecularBlur", 0.45f);
                    m.SetInt("_ApplyReflection", 1);
                    m.SetColor("_ReflectionColor", new Color(0.30f, 0.32f, 0.34f, 0.35f));
                }
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);

                m.SetInt("_UseBacklight", backlight ? 1 : 0);
                if (backlight)
                {
                    m.SetColor("_BacklightColor", new Color(1.0f, 0.86f, 0.60f, 1f));
                }

                if (emission.HasValue)
                {
                    m.SetInt("_UseEmission", 1);
                    m.SetColor("_EmissionColor", emission.Value);
                    m.SetFloat("_EmissionBlend", 1f);
                    if (!string.IsNullOrEmpty(diffRel))
                    {
                        Texture2D dt = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/{diffRel}");
                        if (dt != null) m.SetTexture("_EmissionMap", dt);
                    }
                }
                else
                {
                    m.SetInt("_UseEmission", 0);
                }

                if (outline)
                {
                    m.SetColor("_OutlineColor", new Color(0.24f, 0.19f, 0.17f, 1f));
                    m.SetFloat("_OutlineWidth", outlineWidth);
                    m.SetInt("_OutlineEnableLighting", 1);
                }

                if (cutout) m.SetFloat("_Cutoff", 0.34f);
                m.SetInt("_Cull", doubleSided ? 0 : 2);

                EditorUtility.SetDirty(m);
                dict[name] = m;
                return m;
            }

            Material MakeOutdoor(
                string name, Color col, string diffRel = null, string normRel = null,
                float baseSmooth = 0.18f, float shadowFloor = 0.20f, float patchScale = 0.72f, float eavesDry = 0f, float bumpScale = 0.35f)
            {
                string matPath = $"{BasePath}/Materials/{name}.mat";
                Material m = LoadOrCreateMat(matPath, weatherShader);
                m.shader = weatherShader;
                m.SetColor("_Color", col);
                Texture2D dt = !string.IsNullOrEmpty(diffRel) ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/{diffRel}") : null;
                Texture2D nt = !string.IsNullOrEmpty(normRel) ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/{normRel}") : null;
                m.SetTexture("_MainTex", dt);
                m.SetTexture("_BumpMap", nt);
                m.SetFloat("_BumpScale", nt != null ? bumpScale : 0f);
                m.SetFloat("_BaseSmoothness", baseSmooth);
                m.SetFloat("_ShadowFloor", shadowFloor);
                m.SetFloat("_SnowScale", patchScale);
                m.SetFloat("_EavesDryMask", eavesDry);
                m.SetFloat("_Wetness", 0f);
                m.SetFloat("_SnowAmount", 0f);
                m.SetFloat("_RainIntensity", 0f);
                m.SetColor("_SkyTint", new Color(0.36f, 0.32f, 0.34f, 1f));
                EditorUtility.SetDirty(m);
                dict[name] = m;
                return m;
            }

            // Core Architecture & Natural Materials (Rich Lived-In Warm Aged Wood Tones + Dynamic Wet/Snow Exterior!)
            MakeLil("Mat_WoodFloor", lilOpaque, new Color(0.68f, 0.56f, 0.45f), "floor_wood_diff.jpg", "floor_wood_norm.jpg", 0.22f, false, 0.24f, 0f, false);
            MakeLil("Mat_WoodDark", lilOpaque, new Color(0.45f, 0.34f, 0.25f), "deck_wood_diff.jpg", "deck_wood_norm.jpg", 0.24f, false, 0.18f, 0f, false);
            MakeOutdoor("Mat_WoodDeck", new Color(0.58f, 0.46f, 0.36f), "deck_wood_diff.jpg", "deck_wood_norm.jpg", 0.20f, 0.22f, 0.85f, 1.0f, 0.36f);
            MakeLil("Mat_PlasterWall", lilOpaque, new Color(0.88f, 0.85f, 0.80f), "plaster_wall_diff.png", null, 0.12f, false, 0.05f, 0f, false);
            MakeLil("Mat_HanjiPaper", lilOpaque, new Color(0.96f, 0.93f, 0.86f), "hanji_paper_diff.png", null, 0.12f, false, 0.08f, 0f, false, true, new Color(0.28f, 0.24f, 0.18f));
            MakeLil("Mat_HanjiGlow", lilOpaque, new Color(0.98f, 0.92f, 0.80f), "hanji_paper_diff.png", null, 0.05f, false, 0.12f, 0f, false, true, new Color(0.90f, 0.72f, 0.44f));
            MakeLil("Mat_JejuBasalt", lilOpaque, new Color(0.26f, 0.27f, 0.29f), "jeju_basalt_diff.jpg", "jeju_basalt_norm.jpg", 0.26f, false, 0.12f, 0f, false);
            MakeOutdoor("Mat_JejuBasalt_Outdoor", new Color(0.26f, 0.27f, 0.29f), "jeju_basalt_diff.jpg", "jeju_basalt_norm.jpg", 0.14f, 0.20f, 0.88f, 0f, 0.42f);
            MakeLil("Mat_WovenRug", lilOpaque, new Color(0.90f, 0.86f, 0.80f), "woven_rug_diff.png", "woven_fabric_norm.jpg", 0.16f, false, 0.06f, 0f, false);
            MakeOutdoor("Mat_RoofTile_Dark", new Color(0.42f, 0.45f, 0.50f), "roof_tiles_diff.jpg", "roof_tiles_norm.jpg", 0.24f, 0.18f, 0.48f, 0f, 0.35f);
            MakeOutdoor("Mat_RoofTile_Blue", new Color(0.40f, 0.62f, 0.86f), "roof_tiles_diff.jpg", null, 0.20f, 0.18f, 0.45f);
            MakeOutdoor("Mat_RoofTile_Orange", new Color(0.90f, 0.54f, 0.36f), "roof_tiles_diff.jpg", null, 0.20f, 0.18f, 0.45f);
            MakeOutdoor("Mat_RoofTile_Green", new Color(0.38f, 0.66f, 0.50f), "roof_tiles_diff.jpg", null, 0.20f, 0.18f, 0.45f);
            MakeOutdoor("Mat_HillsideGrass", new Color(0.76f, 0.86f, 0.72f), "jeju_hillside_grass_diff.png", null, 0.10f, 0.18f, 0.24f);
            MakeOutdoor("Mat_OreumFar", new Color(0.68f, 0.76f, 0.84f), "jeju_oreum_mountain_diff.png", null, 0.08f, 0.22f, 0.12f);
            MakeOutdoor("Mat_CobbleLane", new Color(0.72f, 0.74f, 0.78f), "jeju_cobble_lane_diff.png", null, 0.28f, 0.18f, 0.55f);

            Shader seaShader = FindShaderOr("JejuCozyLoft/JejuCinemaSea", "Standard");
            Material seaMat = LoadOrCreateMat($"{BasePath}/Materials/Mat_SeaFar.mat", seaShader);
            seaMat.shader = seaShader;
            seaMat.SetColor("_DeepColor", new Color(0.06f, 0.15f, 0.26f, 1f));
            seaMat.SetColor("_ShallowColor", new Color(0.18f, 0.38f, 0.52f, 1f));
            seaMat.SetColor("_SkyTint", new Color(0.76f, 0.54f, 0.40f, 1f));
            seaMat.SetFloat("_Wetness", 0f);
            seaMat.SetFloat("_SnowAmount", 0f);
            seaMat.SetFloat("_RainIntensity", 0f);
            EditorUtility.SetDirty(seaMat);
            dict["Mat_SeaFar"] = seaMat;

            // Natural desaturated coastal olive / pine botanical hues + subtle clay-plaster micro-normal variation
            MakeLil("Mat_FoliageGreen", lilOpaque, new Color(0.30f, 0.40f, 0.24f), null, "wall_plaster_norm.jpg", 0.25f, true, 0.16f, 0f, false, true, null, false, true, false, 0.012f, 0.85f, 0.14f, 0.18f);
            MakeLil("Mat_FoliageDark", lilOpaque, new Color(0.19f, 0.28f, 0.19f), null, "wall_plaster_norm.jpg", 0.26f, true, 0.14f, 0f, false, true, null, false, true, false, 0.012f, 0.85f, 0.14f, 0.18f);
            MakeLil("Mat_FoliageLight", lilOpaque, new Color(0.42f, 0.50f, 0.31f), null, "wall_plaster_norm.jpg", 0.22f, true, 0.18f, 0f, false, true, null, false, true, false, 0.012f, 0.85f, 0.14f, 0.18f);
            MakeLil("Mat_CamelliaRed", lilOpaque, new Color(0.84f, 0.18f, 0.22f), null, null, 0.18f, true, 0.28f, 0f, false, true);
            MakeLil("Mat_PampasGold", lilOpaque, new Color(0.88f, 0.80f, 0.62f), null, null, 0.16f, true, 0.14f, 0f, false, true, null, false, true);
            MakeLil("Mat_BuckwheatWhite", lilOpaque, new Color(0.88f, 0.89f, 0.85f), null, null, 0.16f, true, 0.14f, 0f, false, true);
            dict["Mat_BuckwheatWhite"].SetFloat("_LightMinLimit", 0.06f);
            EditorUtility.SetDirty(dict["Mat_BuckwheatWhite"]);
            MakeLil("Mat_FilamentPLA", lilOpaque, new Color(0.32f, 0.34f, 0.38f), null, null, 0.20f, true, 0.34f, 0.05f, false);
            MakeLil("Mat_ChargeAmberLED", lilOpaque, new Color(1.0f, 0.60f, 0.14f), null, null, 0f, false, 0.5f, 0f, false, false, new Color(1.45f, 0.72f, 0.14f));
            MakeLil("Mat_StreetLampGlow", lilOpaque, new Color(1.0f, 0.88f, 0.58f), null, null, 0f, false, 0.4f, 0f, false, false, new Color(1.55f, 1.12f, 0.52f));
            // Night Fishing Fleet (갈치잡이 집어등), Coastal Diorama & Vehicles Materials
            MakeLil("Mat_FishingLampWarm", lilOpaque, new Color(1.0f, 0.92f, 0.72f), null, null, 0f, false, 0.2f, 0f, false, false, new Color(1.0f, 0.88f, 0.60f) * 2.8f);
            MakeLil("Mat_FishingLampCool", lilOpaque, new Color(0.86f, 0.96f, 1.0f), null, null, 0f, false, 0.2f, 0f, false, false, new Color(0.82f, 0.95f, 1.0f) * 3.0f);
            Shader boatRefShader = FindShaderOr("JejuCozyLoft/JejuBoatReflect", "Particles/Additive");
            Material boatRefMat = LoadOrCreateMat($"{BasePath}/Materials/Mat_BoatWaterReflect.mat", boatRefShader);
            boatRefMat.shader = boatRefShader;
            boatRefMat.SetColor("_Color", new Color(1.0f, 0.92f, 0.74f, 1f));
            boatRefMat.SetFloat("_Intensity", 1.85f);
            EditorUtility.SetDirty(boatRefMat);
            dict["Mat_BoatWaterReflect"] = boatRefMat;
            MakeLil("Mat_BuckwheatStem", lilOpaque, new Color(0.56f, 0.30f, 0.34f), null, null, 0.22f, true, 0.12f, 0f, false, true);
            // Weathered coastal concrete / Tetrapods: damp in rain, snow-dusted in winter (JejuOutdoorWeather, falls back to Standard)
            MakeOutdoor("Mat_ConcreteTTP", new Color(0.90f, 0.90f, 0.87f), "coastal_ttp_concrete.png", "jeju_basalt_norm.jpg", 0.12f, 0.20f, 0.70f, 0f, 0.38f);
            MakeLil("Mat_OrangeAccent", lilOpaque, new Color(0.92f, 0.44f, 0.10f), null, null, 0.18f, true, 0.36f, 0.02f, false);
            MakeLil("Mat_SolarBlue", lilOpaque, new Color(0.07f, 0.14f, 0.28f), null, null, 0.14f, true, 0.78f, 0.55f, false);
            MakeLil("Mat_TruckBlue", lilOpaque, new Color(0.11f, 0.32f, 0.68f), null, null, 0.18f, true, 0.62f, 0.32f, false);
            MakeLil("Mat_ChromeMirror", lilOpaque, new Color(0.88f, 0.90f, 0.93f), null, null, 0.08f, true, 0.94f, 0.95f, false);
            MakeLil("Mat_OnggiClay", lilOpaque, new Color(0.30f, 0.17f, 0.11f), null, null, 0.18f, true, 0.68f, 0.06f, false);
            MakeOutdoor("Mat_RoofStraw", new Color(0.90f, 0.84f, 0.70f), "jeju_straw_thatch.png", "deck_wood_norm.jpg", 0.10f, 0.20f, 0.60f, 0f, 0.34f);

            // Modern Korean Designer Furniture (silky matte cashmere / smoked walnut veneer / sage-greige / cream terrazzo quartz)
            MakeLil("Mat_CabinetCashmere", lilOpaque, new Color(0.94f, 0.92f, 0.89f), "furn_cashmere_matte.png", null, 0.16f, false, 0.42f, 0f, false);
            MakeLil("Mat_WalnutVeneer", lilOpaque, new Color(0.95f, 0.92f, 0.90f), "furn_smoked_walnut.png", "floor_wood_norm.jpg", 0.18f, false, 0.45f, 0f, false, false, null, false, false, false, 0.012f, 0.85f, 0.14f, 0.25f);
            MakeLil("Mat_CabinetSage", lilOpaque, new Color(0.96f, 0.98f, 0.95f), "furn_sage_matte.png", null, 0.16f, false, 0.40f, 0f, false);
            MakeLil("Mat_TerrazzoStone", lilOpaque, new Color(0.98f, 0.97f, 0.95f), "furn_terrazzo_top.png", null, 0.14f, false, 0.62f, 0f, false);
            MakeLil("Mat_BlackStarCurtain", lilOpaque, Color.white, "curtain_black_stars.png", null, 0.12f, false, 0.08f, 0f, false, true);

            // Stylized Hero Props & Soft Textiles (delicate lilToonOutline)
            MakeLil("Mat_CushionA", lilOutline, new Color(0.86f, 0.56f, 0.38f), "woven_fabric_diff.jpg", "woven_fabric_norm.jpg", 0.22f, true, 0.12f, 0f, false, false, null, true);
            MakeLil("Mat_CushionB", lilOutline, new Color(0.55f, 0.64f, 0.59f), "woven_fabric_diff.jpg", "woven_fabric_norm.jpg", 0.22f, true, 0.12f, 0f, false, false, null, true);
            MakeLil("Mat_CushionCream", lilOutline, new Color(0.90f, 0.86f, 0.79f), null, null, 0.20f, true, 0.12f, 0f, false, false, null, true);
            MakeLil("Mat_CeramicWhite", lilOutline, new Color(0.91f, 0.88f, 0.84f), null, null, 0.20f, true, 0.42f, 0f, true, false, null, true);
            MakeLil("Mat_TangerineOrange", lilOutline, new Color(0.96f, 0.48f, 0.10f), null, null, 0.22f, true, 0.48f, 0f, true, false, null, true);
            MakeLil("Mat_Terracotta", lilOutline, new Color(0.72f, 0.40f, 0.28f), null, null, 0.24f, true, 0.18f, 0f, false, false, null, true);
            MakeLil("Mat_VRGear_Dark", lilOutline, new Color(0.18f, 0.20f, 0.24f), null, null, 0.20f, false, 0.18f, 0.05f, false, false, null, true);

            // Metals, Kitchen/Bathroom Tiles, Real-World VR/PC Hardware, Displays & Artwork
            MakeLil("Mat_MetalDark", lilOpaque, new Color(0.24f, 0.26f, 0.30f), null, null, 0.24f, true, 0.62f, 0.65f, true);
            MakeLil("Mat_MetalBrass", lilOpaque, new Color(0.82f, 0.67f, 0.40f), null, null, 0.22f, true, 0.72f, 0.82f, true);
            // True metallic PBR glass mirror backing (shows realistic ReflectionProbe reflection whenever VRCMirror is OFF or in Edit Mode!)
            Material mirrorGlassMat = LoadOrCreateMat($"{BasePath}/Materials/Mat_MirrorGlass.mat", Shader.Find("Standard") ?? lilOpaque);
            mirrorGlassMat.shader = Shader.Find("Standard") ?? lilOpaque;
            mirrorGlassMat.SetColor("_Color", new Color(0.62f, 0.66f, 0.70f, 1f));
            mirrorGlassMat.SetFloat("_Metallic", 0.96f);
            mirrorGlassMat.SetFloat("_Glossiness", 0.96f);
            EditorUtility.SetDirty(mirrorGlassMat);
            dict["Mat_MirrorGlass"] = mirrorGlassMat;
            MakeLil("Mat_StainlessSteel", lilOpaque, new Color(0.74f, 0.76f, 0.78f), null, null, 0.20f, true, 0.72f, 0.85f, true);
            MakeLil("Mat_TileBacksplash", lilOpaque, new Color(0.92f, 0.91f, 0.88f), "tile_subway_diff.png", null, 0.14f, false, 0.28f, 0f, false);
            MakeLil("Mat_BathTile", lilOpaque, new Color(0.88f, 0.87f, 0.84f), "bath_tile_diff.png", null, 0.16f, false, 0.30f, 0f, false);
            MakeLil("Mat_ParcelKraft", lilOpaque, new Color(0.94f, 0.90f, 0.84f), "parcel_kraft_side.png", null, 0.18f, false, 0.08f, 0f, false);
            MakeLil("Mat_ParcelCoupangTop", lilOpaque, Color.white, "parcel_coupang_top.png", null, 0.14f, false, 0.18f, 0f, false);
            MakeLil("Mat_ParcelAmazonTop", lilOpaque, Color.white, "parcel_amazon_top.png", null, 0.14f, false, 0.16f, 0f, false);
            MakeLil("Mat_QuestWhite", lilOutline, new Color(0.89f, 0.88f, 0.85f), null, null, 0.22f, true, 0.35f, 0f, false, false, null, true);
            MakeLil("Mat_LensGloss", lilOpaque, new Color(0.06f, 0.07f, 0.09f), null, null, 0.14f, true, 0.88f, 0.20f, true);
            MakeLil("Mat_IRLedRed", lilOpaque, new Color(0.82f, 0.14f, 0.12f), null, null, 0f, false, 0.3f, 0f, false, false, new Color(0.70f, 0.10f, 0.10f));
            MakeLil("Mat_RTXShroud", lilOpaque, new Color(0.32f, 0.31f, 0.30f), null, null, 0.22f, true, 0.58f, 0.72f, true);
            MakeLil("Mat_CopperPipe", lilOpaque, new Color(0.78f, 0.44f, 0.28f), null, null, 0.20f, true, 0.68f, 0.88f, true);
            MakeLil("Mat_RTXBadge", lilOpaque, Color.white, "rtx4090_badge.png", null, 0.08f, false, 0.30f, 0.2f, false, false, new Color(0.50f, 0.55f, 0.58f));
            MakeLil("Mat_LGChin", lilOpaque, Color.white, "lg_ultragear_chin.png", null, 0.12f, false, 0.30f);
            MakeLil("Mat_AIOLcd", lilOpaque, Color.white, "aio_lcd_temp.png", null, 0.06f, false, 0.30f, 0f, false, false, new Color(0.55f, 0.48f, 0.40f));
            MakeLil("Mat_UltraGearRGB", lilOpaque, new Color(0.52f, 0.34f, 0.74f), null, null, 0f, false, 0.4f, 0f, false, false, new Color(0.55f, 0.36f, 0.78f));
            MakeLil("Mat_PosterJeju", lilOpaque, Color.white, "jeju_poster_art.png", null, 0.14f, false, 0.12f);
            MakeLil("Mat_WallArtBotanical", lilOpaque, Color.white, "wall_art_botanical.png", null, 0.14f, false, 0.12f);
            MakeLil("Mat_ProjectorScreen", lilOpaque, Color.white, "tv_idle_screen.png", null, 0.10f, false, 0.22f, 0f, false, false, new Color(0.18f, 0.18f, 0.20f));
            MakeLil("Mat_MonitorMain", lilOpaque, Color.white, "monitor_main_screen.png", null, 0.05f, false, 0.28f, 0f, false, false, new Color(0.58f, 0.58f, 0.58f));
            MakeLil("Mat_MonitorSide", lilOpaque, Color.white, "monitor_side_screen.png", null, 0.05f, false, 0.28f, 0f, false, false, new Color(0.56f, 0.56f, 0.56f));
            MakeLil("Mat_PCGlow", lilOpaque, new Color(0.96f, 0.70f, 0.42f), null, null, 0f, false, 0.45f, 0f, false, false, new Color(0.95f, 0.60f, 0.30f));
            MakeLil("Mat_VRGear_LED", lilOpaque, new Color(0.30f, 0.90f, 0.50f), null, null, 0f, false, 0.5f, 0f, false, false, new Color(0.42f, 1.35f, 0.65f));
            MakeLil("Mat_VillageWindows", lilOpaque, new Color(1.0f, 0.64f, 0.22f), null, null, 0f, false, 0.2f, 0f, false, false, new Color(1.00f, 0.52f, 0.14f) * 0.90f);
            MakeLil("Mat_FairyGlow", lilOpaque, new Color(1.0f, 0.88f, 0.58f), null, null, 0f, false, 0.4f, 0f, false, false, new Color(1.35f, 1.02f, 0.52f));

            // Maker Workbench, SlimeVR, Multimeter, Soldering Station, Bambu Lab X1C/AMS & Keycaps
            MakeLil("Mat_ESDMat", lilOpaque, new Color(0.22f, 0.34f, 0.42f), null, null, 0.16f, false, 0.18f);
            MakeLil("Mat_PCBGreen", lilOpaque, new Color(0.10f, 0.32f, 0.18f), null, null, 0.18f, true, 0.46f);
            MakeLil("Mat_SlimePurple", lilOutline, new Color(0.46f, 0.36f, 0.64f), null, null, 0.20f, true, 0.38f, 0f, false, false, null, true);
            MakeLil("Mat_MultimeterYellow", lilOutline, new Color(0.80f, 0.60f, 0.14f), null, null, 0.22f, true, 0.32f, 0f, false, false, null, true);
            MakeLil("Mat_WireRed", lilOpaque, new Color(0.68f, 0.16f, 0.14f), null, null, 0.20f, true, 0.35f);
            MakeLil("Mat_BambuAluminum", lilOpaque, new Color(0.66f, 0.68f, 0.70f), null, null, 0.18f, true, 0.62f, 0.65f, true);
            MakeLil("Mat_KeycapAlpha", lilOutline, new Color(0.76f, 0.75f, 0.72f), null, null, 0.16f, true, 0.24f, 0f, false, false, null, true);
            MakeLil("Mat_BambuUI", lilOpaque, Color.white, "bambu_ui.png", null, 0.05f, false, 0.28f, 0f, false, false, new Color(0.55f, 0.58f, 0.60f));
            MakeLil("Mat_LGGramScreen", lilOpaque, Color.white, "lg_gram_screen.png", null, 0.04f, false, 0.30f, 0f, false, false, new Color(0.76f, 0.82f, 0.92f));
            MakeLil("Mat_LGGramLid", lilOpaque, new Color(0.95f, 0.96f, 0.97f), "lg_gram_lid.png", null, 0.14f, true, 0.36f, 0.16f, false);
            MakeLil("Mat_MultimeterLCD", lilOpaque, Color.white, "multimeter_lcd.png", null, 0.05f, false, 0.25f, 0f, false, false, new Color(0.35f, 0.38f, 0.32f));
            MakeLil("Mat_SolderLCD", lilOpaque, Color.white, "solder_lcd.png", null, 0.05f, false, 0.28f, 0f, false, false, new Color(0.58f, 0.44f, 0.28f));
            MakeLil("Mat_SlimeTop", lilOpaque, Color.white, "slimevr_top.png", null, 0.14f, false, 0.30f);
            MakeLil("Mat_PaperOLED", lilOpaque, Color.white, "paper_oled.png", null, 0.04f, false, 0.28f, 0f, false, false, new Color(0.45f, 0.58f, 0.64f));
            MakeLil("Mat_AeronMesh", lilOpaque, new Color(0.95f, 0.96f, 0.98f), "pellicle_mesh_diff.png", null, 0.14f, false, 0.10f, 0f, false, false, null, false, true);
            MakeLil("Mat_PSULabel", lilOpaque, Color.white, "psu_label.png", null, 0.08f, false, 0.25f, 0f, false, false, new Color(0.32f, 0.32f, 0.32f));
            MakeLil("Mat_ObsidianBlack", lilOpaque, new Color(0.145f, 0.150f, 0.165f), null, null, 0.18f, true, 0.42f, 0.30f, true);
            MakeLil("Mat_SteelAnthracite", lilOpaque, new Color(0.18f, 0.19f, 0.22f), null, null, 0.20f, true, 0.45f, 0.55f, true);
            MakeLil("Mat_WashTowerBeige", lilOpaque, new Color(0.83f, 0.79f, 0.73f), null, null, 0.18f, true, 0.36f);
            MakeLil("Mat_WashTowerSage", lilOpaque, new Color(0.62f, 0.67f, 0.62f), null, null, 0.18f, true, 0.36f);
            MakeLil("Mat_WashTowerUI", lilOpaque, Color.white, "washtower_ui.png", null, 0.05f, false, 0.30f, 0f, false, false, new Color(0.62f, 0.68f, 0.72f));
            MakeLil("Mat_ACLedDisplay", lilOpaque, Color.white, "ac_led_display.png", null, 0.05f, false, 0.28f, 0f, false, false, new Color(0.52f, 0.60f, 0.62f));

            // Dark Charcoal-Taupe Living Room Curtains, Clear Glass, WashTower Tinted Glass, Bath Hot Water, Homelab & Jeju Shop Signs!
            MakeLil("Mat_SheerCurtain", lilTrans, new Color(0.22f, 0.21f, 0.24f, 0.94f), null, null, 0.20f, true, 0.08f, 0f, false, true, null, false, true);
            MakeLil("Mat_GlassClear", lilTrans, new Color(0.82f, 0.90f, 0.95f, 0.09f), null, null, 0.04f, true, 0.94f, 0.08f, true, false, null, false, true);
            MakeLil("Mat_WashTowerGlass", lilTrans, new Color(0.08f, 0.10f, 0.13f, 0.48f), null, null, 0.04f, true, 0.92f, 0.10f, true, false, null, false, true);
            MakeLil("Mat_BathWater", lilTrans, new Color(0.60f, 0.84f, 0.88f, 0.42f), null, null, 0.04f, true, 0.96f, 0.08f, true, false, new Color(0.10f, 0.16f, 0.18f), false, true);
            MakeLil("Mat_IcicleIce", lilTrans, new Color(0.84f, 0.94f, 1.0f, 0.76f), null, null, 0.06f, true, 0.95f, 0.05f, true, false, new Color(0.12f, 0.16f, 0.22f), false, true);
            MakeLil("Mat_HomelabScreen", lilOpaque, Color.white, "homelab_server_monitor.png", null, 0.04f, false, 0.26f, 0f, false, false, new Color(0.72f, 0.80f, 0.92f));
            MakeLil("Mat_ConvStoreSign", lilOpaque, Color.white, "conv_store_sign.png", null, 0.05f, false, 0.24f, 0f, false, false, new Color(0.95f, 0.98f, 1.0f));
            MakeLil("Mat_LocalMartSign", lilOpaque, Color.white, "local_mart_sign.png", null, 0.06f, false, 0.24f, 0f, false, false, new Color(0.95f, 0.84f, 0.66f));
            MakeLil("Mat_TurbineBeaconRed", lilOpaque, new Color(1.0f, 0.16f, 0.12f), null, null, 0f, false, 0.30f, 0f, false, false, new Color(2.4f, 0.22f, 0.16f));

            // Auto-bind all Poly Haven CC0 Prop Materials from cc0_material_manifest.json!
            if (File.Exists(ManifestPath))
            {
                JObject manifest = JObject.Parse(File.ReadAllText(ManifestPath));
                foreach (var kv in manifest)
                {
                    string mName = kv.Key;
                    JObject info = (JObject)kv.Value;
                    string diff = info["diff"]?.ToString();
                    string norm = info["norm"]?.ToString();
                    bool alphaCutout = info["alphaCutout"]?.Value<bool>() ?? false;
                    bool alphaTrans = info["alphaTransparent"]?.Value<bool>() ?? false;
                    bool isFoliage = info["isFoliage"]?.Value<bool>() ?? false;
                    bool useOutline = info["outline"]?.Value<bool>() ?? false;
                    JArray colArr = info["color"] as JArray;
                    Color baseCol = colArr != null && colArr.Count >= 4
                        ? new Color(colArr[0].Value<float>(), colArr[1].Value<float>(), colArr[2].Value<float>(), 1f)
                        : Color.white;

                    if (alphaTrans) baseCol.a = 0.28f;
                    Shader sh = alphaTrans ? lilTrans : (alphaCutout ? lilCutout : (useOutline ? lilOutline : lilOpaque));
                    MakeLil(
                        mName, sh, baseCol,
                        string.IsNullOrEmpty(diff) ? null : "Props/" + diff,
                        string.IsNullOrEmpty(norm) ? null : "Props/" + norm,
                        0.24f, !isFoliage && !alphaTrans, alphaTrans ? 0.90f : (isFoliage ? 0.18f : 0.28f), 0f, alphaTrans,
                        isFoliage, null, useOutline && !alphaCutout && !alphaTrans, isFoliage || alphaCutout || alphaTrans, alphaCutout);
                }
            }

            // Unified Dynamic Skybox (Day FBM Clouds + Sunset + Starry Milky Way + Rainy/Snowy Overcast)
            string skyPath = BasePath + "/Materials/JejuProceduralSky.mat";
            Material skyMat = LoadOrCreateMat(skyPath, skyShader);
            skyMat.shader = skyShader;
            Texture2D sunsetTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/skybox_sunset_anime.png");
            Texture2D starryTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/skybox_starry_night.png");
            Texture2D rainyTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/skybox_rainy_concept2.png");
            if (sunsetTex != null) skyMat.SetTexture("_SunsetTex", sunsetTex);
            if (starryTex != null) skyMat.SetTexture("_StarryTex", starryTex);
            if (rainyTex != null) skyMat.SetTexture("_RainyTex", rainyTex);
            skyMat.SetFloat("_SkyRotation", 0.5f);
            skyMat.SetFloat("_Exposure", 0.88f);
            EditorUtility.SetDirty(skyMat);
            dict["JejuProceduralSky"] = skyMat;

            string rainOvPath = BasePath + "/Materials/JejuWindowRain.mat";
            Material rainOvMat = LoadOrCreateMat(rainOvPath, rainShader);
            rainOvMat.shader = rainShader;
            rainOvMat.SetColor("_TintColor", new Color(0.75f, 0.88f, 1.0f, 0.40f));
            dict["JejuWindowRain"] = rainOvMat;

            foreach (var pspec in new[] {
                ("ParticleRain",    particleAlpha, "fx_rain_streak.png"),
                ("ParticleMist",    particleAlpha, "fx_soft_glow.png"),
                ("ParticleSnow",    particleAlpha, "fx_snowflake.png"),
                ("ParticleDust",    particleAdd,   "fx_soft_glow.png"),
                ("ParticleFirefly", particleAdd,   "fx_soft_glow.png"),
                ("ParticlePetal",   particleAlpha, "fx_petal_leaf.png"),
                ("ParticleCoastalMist", particleAlpha, "fx_soft_glow.png")
            })
            {
                string pp = $"{BasePath}/Materials/{pspec.Item1}.mat";
                Material pm = LoadOrCreateMat(pp, pspec.Item2);
                pm.shader = pspec.Item2;
                Texture2D ptex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/{pspec.Item3}");
                if (ptex != null) pm.mainTexture = ptex;
                EditorUtility.SetDirty(pm);
                dict[pspec.Item1] = pm;
            }

            AssetDatabase.SaveAssets();
            return dict;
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
                bool isDynamicMoving =
                    n.StartsWith("Bath_Door_Panel") ||
                    n.StartsWith("Bath_Door_Frost") ||
                    n.StartsWith("Bath_Door_Handle") ||
                    (n.StartsWith("Entry_Door_") && !n.StartsWith("Entry_Door_Threshold")) ||
                    n.StartsWith("Jungmun_Leaf_Mid") ||
                    n.StartsWith("Jungmun_Leaf_Lead") ||
                    n.StartsWith("Terrace_CafeDoor_Mid") ||
                    n.StartsWith("Terrace_CafeDoor_Lead") ||
                    n == "Curtain_Left" ||
                    n == "Curtain_Right" ||
                    n == "WashTower_WashDrum" ||
                    n.StartsWith("WashTower_Laundry") ||
                    n == "Bath_Water_Surface";
                if (isDynamicMoving) continue;

                if (n == "Stairs_Ramp_Collider")
                {
                    mr.enabled = false;
                    MeshCollider mc = mr.gameObject.GetComponent<MeshCollider>();
                    if (mc == null) mc = mr.gameObject.AddComponent<MeshCollider>();
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf != null) mc.sharedMesh = mf.sharedMesh;
                    continue;
                }

                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, staticFlags);

                if (n.StartsWith("Stair_Tread_") || n.StartsWith("Stair_OakCap_") || n.StartsWith("Stair_NonSlip_") || n.StartsWith("Stair_StepLED_")) continue;

                bool needsCollider =
                    n.StartsWith("Floor_") ||
                    n.StartsWith("Wall_") ||
                    n.StartsWith("Loft_Floor") ||
                    n.StartsWith("Loft_Rail") ||
                    n.StartsWith("Loft_GuardGlass") ||
                    n.StartsWith("Loft_GuardCap") ||
                    n == "Loft_Bookshelf" ||
                    n == "Loft_Front_Post" ||
                    n.StartsWith("Veranda_WoodDeck") ||
                    n.StartsWith("Veranda_Bench") ||
                    n == "TerraceMirror_Frame" ||
                    n.StartsWith("Desk_Tabletop") ||
                    n == "Maker_Toolbox_Body" ||
                    n.StartsWith("Parcel_Box_") ||
                    n.StartsWith("Workbench_") ||
                    n.StartsWith("Bambu_Frame") ||
                    n.StartsWith("Kitchen_Counter") ||
                    n.StartsWith("Kitchen_Island_Base") ||
                    n.StartsWith("Kitchen_Island_Top") ||
                    n.StartsWith("Kitchen_Fridge") ||
                    n.StartsWith("WashTower_LowerBody") ||
                    n.StartsWith("WashTower_UpperBody") ||
                    n.StartsWith("Terrace_CafeDoor_Fixed") ||
                    n.StartsWith("Entry_Partition") ||
                    n.StartsWith("Entry_ShoeCabinet") ||
                    n == "Entry_Ext_Stoop" ||
                    n.StartsWith("Jungmun_Leaf_Fixed") ||
                    n == "MediaConsole_Body" ||
                    n.StartsWith("UnderStair_") ||
                    n.StartsWith("UnderLoft_Wardrobe") ||
                    n.StartsWith("Bath_Floor") ||
                    n.StartsWith("Bath_Wall") ||
                    n == "Bath_Threshold" ||
                    n.StartsWith("Bath_Vanity") ||
                    n == "Bath_Shower_Screen" ||
                    n == "CC0_Bath_SoakingTub";

                if (needsCollider && mr.GetComponent<Collider>() == null)
                {
                    mr.gameObject.AddComponent<BoxCollider>();
                }
            }

            Bounds deckB = GetLandmarkBounds(terraceRoot, "Veranda_WoodDeck");
            GameObject barrierRoot = new GameObject("Terrace_Safety_Barriers");
            barrierRoot.transform.SetParent(worldRoot.transform);
            Bounds basaltRef = GetAggregateBounds(terraceRoot, "BasaltStone_");
            if (basaltRef.size.sqrMagnitude > 0.1f)
            {
                Vector3 outDir = (basaltRef.center - deckB.center);
                outDir.y = 0f;
                outDir = outDir.sqrMagnitude > 0.001f ? outDir.normalized : Vector3.forward;
                Vector3 sideDir = Vector3.Cross(Vector3.up, outDir).normalized;
                bool zAlong = Mathf.Abs(outDir.z) >= Mathf.Abs(outDir.x);

                BoxCollider bcol = barrierRoot.AddComponent<BoxCollider>();
                Vector3 wallCenter = deckB.center + outDir * (Mathf.Min(deckB.extents.x, deckB.extents.z) + 0.16f);
                bcol.center = new Vector3(wallCenter.x, deckB.max.y + 1.25f, wallCenter.z);
                bcol.size = zAlong ? new Vector3(deckB.size.x + 0.6f, 2.6f, 0.35f) : new Vector3(0.35f, 2.6f, deckB.size.z + 0.6f);

                // Side enclosures along veranda edges keeping player safely inside scenic veranda deck
                foreach (float sgn in new[] { -1f, 1f })
                {
                    BoxCollider scol = barrierRoot.AddComponent<BoxCollider>();
                    Vector3 sc = deckB.center + sideDir * (sgn * (Mathf.Max(deckB.extents.x, deckB.extents.z) + 0.12f));
                    scol.center = new Vector3(sc.x, deckB.max.y + 1.25f, sc.z);
                    scol.size = zAlong ? new Vector3(0.30f, 2.6f, deckB.size.z + 0.5f) : new Vector3(deckB.size.x + 0.5f, 2.6f, 0.30f);
                }
            }
        }

        // =================================================================
        // 3. VRCHAT CORE, LIGHTS, PROBES, PARTICLES & AUDIO
        // =================================================================
        private static GameObject SetupVrcWorld(
            Bounds entryBounds, Vector3 loungeCenter,
            out Camera mainCam, out GameObject[] filterVolumes)
        {
            GameObject vrcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCWorld.prefab");
            GameObject vrcWorld = vrcPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(vrcPrefab)
                : new GameObject("VRCWorld");
            vrcWorld.name = "VRCWorld";

            GameObject spawnObj = new GameObject("SpawnPoint");
            spawnObj.transform.SetParent(vrcWorld.transform);
            Vector3 spawnPos = new Vector3(entryBounds.center.x + 0.04f, entryBounds.max.y + 0.04f, entryBounds.center.z - 0.06f);
            Vector3 lookTarget = new Vector3(loungeCenter.x - 0.85f, spawnPos.y, loungeCenter.z + 0.35f);
            Vector3 lookDir = lookTarget - spawnPos;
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
            PostProcessResources ppRes = AssetDatabase.LoadAssetAtPath<PostProcessResources>(
                "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
            if (ppRes != null) ppl.Init(ppRes);
            ppl.volumeTrigger = camObj.transform;
            ppl.volumeLayer = ~0;
            ppl.antialiasingMode = PostProcessLayer.Antialiasing.None;

            VRCSceneDescriptor desc = vrcWorld.GetComponent<VRCSceneDescriptor>();
            if (desc == null) desc = vrcWorld.AddComponent<VRCSceneDescriptor>();
            desc.spawns = new Transform[] { spawnObj.transform };
            desc.ReferenceCamera = camObj;
            desc.RespawnHeightY = -12f;

            // Disabled-by-default Multi-Mood Filter Volumes (0=Film, 1=Dreamy, 2=BlueHour)
            GameObject MakeFilterVol(
                string objName, string assetName,
                float bloomInt, float bloomThresh, float bloomKnee,
                float temp, float tint, float contrast, float sat,
                float aoInt, float vigInt, float caInt)
            {
                GameObject go = new GameObject(objName);
                PostProcessProfile prof = ScriptableObject.CreateInstance<PostProcessProfile>();
                string pPath = $"{BasePath}/Materials/{assetName}.asset";
                if (File.Exists(pPath)) AssetDatabase.DeleteAsset(pPath);
                AssetDatabase.CreateAsset(prof, pPath);

                Bloom bl = prof.AddSettings<Bloom>();
                bl.enabled.Override(true);
                bl.intensity.Override(bloomInt);
                bl.threshold.Override(bloomThresh);
                bl.softKnee.Override(bloomKnee);
                AssetDatabase.AddObjectToAsset(bl, prof);

                ColorGrading cg = prof.AddSettings<ColorGrading>();
                cg.enabled.Override(true);
                cg.tonemapper.Override(Tonemapper.ACES);
                cg.postExposure.Override(0.05f);
                cg.temperature.Override(temp);
                cg.tint.Override(tint);
                cg.contrast.Override(contrast);
                cg.saturation.Override(sat);
                AssetDatabase.AddObjectToAsset(cg, prof);

                if (aoInt > 0.01f)
                {
                    AmbientOcclusion ao = prof.AddSettings<AmbientOcclusion>();
                    ao.enabled.Override(true);
                    ao.intensity.Override(aoInt);
                    ao.radius.Override(0.24f);
                    AssetDatabase.AddObjectToAsset(ao, prof);
                }

                Vignette vig = prof.AddSettings<Vignette>();
                vig.enabled.Override(true);
                vig.intensity.Override(vigInt);
                vig.smoothness.Override(0.38f);
                AssetDatabase.AddObjectToAsset(vig, prof);

                if (caInt > 0.005f)
                {
                    ChromaticAberration ca = prof.AddSettings<ChromaticAberration>();
                    ca.enabled.Override(true);
                    ca.intensity.Override(caInt);
                    AssetDatabase.AddObjectToAsset(ca, prof);
                }

                PostProcessVolume vol = go.AddComponent<PostProcessVolume>();
                vol.isGlobal = true;
                vol.priority = 12f;
                vol.weight = 1f;
                vol.sharedProfile = prof;
                go.SetActive(false);
                return go;
            }

            filterVolumes = new GameObject[] {
                MakeFilterVol("PP_Filter_Film",     "JejuFilterFilm",     0.22f, 1.10f, 0.55f,   9f, 2f,  6f, 12f, 0.32f, 0.16f, 0.00f),
                MakeFilterVol("PP_Filter_Dreamy",   "JejuFilterDreamy",   0.36f, 0.95f, 0.70f,   4f, 6f, -4f,  8f, 0.16f, 0.18f, 0.04f),
                MakeFilterVol("PP_Filter_BlueHour", "JejuFilterBlueHour", 0.26f, 1.05f, 0.58f, -14f, 0f, 10f,  6f, 0.28f, 0.22f, 0.00f)
            };
            AssetDatabase.SaveAssets();

            return vrcWorld;
        }

        private static Light[] CreateLights(
            Transform parent, Vector3 loungeCenter,
            Bounds hanjiLampB, Bounds loftLampB, Bounds eavesLanternB, Bounds deskB, Bounds bathB,
            out Light sunComfort, out Light sunHighSpec)
        {
            GameObject lightRoot = new GameObject("JejuLighting");

            GameObject scObj = new GameObject("SunLight_Comfort");
            scObj.transform.SetParent(lightRoot.transform);
            sunComfort = scObj.AddComponent<Light>();
            sunComfort.type = LightType.Directional;
            sunComfort.lightmapBakeType = LightmapBakeType.Realtime;
            sunComfort.shadows = LightShadows.None;
            sunComfort.color = new Color(1.0f, 0.84f, 0.58f);
            sunComfort.intensity = 0.74f;
            scObj.transform.rotation = Quaternion.Euler(32f, 148f, 0f);

            GameObject shObj = new GameObject("SunLight_HighSpec");
            shObj.transform.SetParent(lightRoot.transform);
            sunHighSpec = shObj.AddComponent<Light>();
            sunHighSpec.type = LightType.Directional;
            sunHighSpec.lightmapBakeType = LightmapBakeType.Realtime;
            sunHighSpec.shadows = LightShadows.Soft;
            sunHighSpec.shadowStrength = 0.65f;
            sunHighSpec.color = sunComfort.color;
            sunHighSpec.intensity = 0.84f;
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

            Light lHanji = MakePoint("Lamp_HanjiFloor", hanjiLampB.center + Vector3.up * 0.1f, 4.6f, 0.68f, new Color(1.0f, 0.87f, 0.68f), LightmapBakeType.Realtime);
            Light lLoft = MakePoint("Lamp_LoftBedside", loftLampB.center + Vector3.up * 0.12f, 4.2f, 0.62f, new Color(1.0f, 0.86f, 0.66f), LightmapBakeType.Realtime);
            Light lEaves = MakePoint("Lamp_VerandaLantern", eavesLanternB.center - Vector3.up * 0.05f, 5.2f, 0.78f, new Color(1.0f, 0.85f, 0.64f), LightmapBakeType.Realtime);
            Light lBath = MakePoint("Lamp_Bathroom", bathB.center + Vector3.up * 2.15f, 3.5f, 0.62f, new Color(1.0f, 0.94f, 0.86f), LightmapBakeType.Realtime);

            MakePoint("BakedFill_Lounge", loungeCenter + Vector3.up * 2.5f, 9.5f, 0.62f, new Color(1.0f, 0.94f, 0.86f), LightmapBakeType.Baked);
            MakePoint("BakedFill_VRDesk", deskB.center + Vector3.up * 1.25f, 5.5f, 0.56f, new Color(1.0f, 0.92f, 0.84f), LightmapBakeType.Baked);
            MakePoint("BakedFill_Terrace", eavesLanternB.center + new Vector3(-1.2f, 0.4f, 0.2f), 7.0f, 0.50f, new Color(1.0f, 0.90f, 0.76f), LightmapBakeType.Baked);

            return new Light[] { lHanji, lLoft, lEaves, lBath };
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
                p.resolution = 256;
            }
            MakeRefProbe("RefProbe_Interior", loungeCenter + Vector3.up * 1.6f, new Vector3(8.5f, 5.2f, 7.2f));
            MakeRefProbe("RefProbe_Terrace", deckCenter + Vector3.up * 1.5f, new Vector3(7.0f, 4.5f, 5.0f));
        }

        private static Vector3 GetDeckOutward(Bounds deckBounds, Vector3 loungeCenter)
        {
            Vector3 deckOut = new Vector3(deckBounds.center.x - loungeCenter.x, 0f, deckBounds.center.z - loungeCenter.z);
            return deckOut.sqrMagnitude > 0.001f ? deckOut.normalized : Vector3.back;
        }

        private static void ApplyAlphaFadeOverLifetime(ParticleSystem ps, Color baseCol, bool pulseMid = false)
        {
            var colMod = ps.colorOverLifetime;
            colMod.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(baseCol, 0f),
                    new GradientColorKey(baseCol, 1f)
                },
                pulseMid
                    ? new GradientAlphaKey[] {
                        new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(1f, 0.25f),
                        new GradientAlphaKey(0.45f, 0.50f),
                        new GradientAlphaKey(1f, 0.75f),
                        new GradientAlphaKey(0f, 1f)
                    }
                    : new GradientAlphaKey[] {
                        new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(1f, 0.18f),
                        new GradientAlphaKey(1f, 0.80f),
                        new GradientAlphaKey(0f, 1f)
                    });
            colMod.color = new ParticleSystem.MinMaxGradient(g);
        }

        private static ParticleSystem.MinMaxCurve OrganicWaveCurve(float peakRate)
        {
            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0.00f, 0.55f),
                new Keyframe(0.18f, 0.95f),
                new Keyframe(0.37f, 0.42f),
                new Keyframe(0.61f, 1.00f),
                new Keyframe(0.83f, 0.65f),
                new Keyframe(1.00f, 0.55f));
            return new ParticleSystem.MinMaxCurve(peakRate, curve);
        }

        private static BoxCollider BuildInteriorParticleKillCollider(GameObject worldRoot)
        {
            Bounds interior = GetLandmarkBounds(worldRoot, "Floor_1F_Main");
            interior.Encapsulate(GetLandmarkBounds(worldRoot, "Floor_Entryway_Tile"));
            interior.Encapsulate(GetLandmarkBounds(worldRoot, "Bath_Floor_Tile"));

            GameObject killGo = new GameObject("Interior_ParticleKillBox");
            killGo.transform.position = new Vector3(interior.center.x, 2.40f, interior.center.z);
            BoxCollider bc = killGo.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(interior.size.x + 0.08f, 5.20f, interior.size.z + 0.08f);
            return bc;
        }

        private static void AttachOutdoorOnlyTrigger(ParticleSystem ps, BoxCollider interiorKillBox)
        {
            if (ps == null || interiorKillBox == null) return;
            var trig = ps.trigger;
            trig.enabled = true;
            trig.inside = ParticleSystemOverlapAction.Kill;
            trig.enter = ParticleSystemOverlapAction.Kill;
            trig.outside = ParticleSystemOverlapAction.Ignore;
            trig.SetCollider(0, interiorKillBox);
        }

        private static ParticleSystem CreateRainParticles(Bounds deckBounds, Vector3 loungeCenter, Material rainMat, BoxCollider killBox)
        {
            GameObject go = new GameObject("Rain_Particles");
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            go.transform.position = deckBounds.center + deckOut * 4.4f + Vector3.up * 5.0f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 23f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1.15f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(8.5f, 10.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.022f, 0.034f);
            main.startColor = new Color(0.78f, 0.88f, 0.98f, 0.44f);
            main.maxParticles = 380;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = OrganicWaveCurve(300f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 0.5f, 8.5f);
            shape.rotation = new Vector3(96f, 8f, 0f);
            var ren = ps.GetComponent<ParticleSystemRenderer>();
            ren.renderMode = ParticleSystemRenderMode.Stretch;
            ren.lengthScale = 5.5f;
            ren.material = rainMat;
            AttachOutdoorOnlyTrigger(ps, killBox);
            ps.Stop();
            return ps;
        }

        private static ParticleSystem CreateRainSplashMist(Bounds deckBounds, Vector3 loungeCenter, Material mistMat, BoxCollider killBox)
        {
            GameObject go = new GameObject("Rain_SplashMist_Particles");
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            go.transform.position = deckBounds.center + deckOut * 2.2f + Vector3.up * 0.08f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 19f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startColor = new Color(0.74f, 0.84f, 0.92f, 0.09f);
            main.maxParticles = 45;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(ps, Color.white);
            var em = ps.emission;
            em.rateOverTime = OrganicWaveCurve(14f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5.6f, 0.12f, 1.8f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.45f;
            ps.GetComponent<ParticleSystemRenderer>().material = mistMat;
            AttachOutdoorOnlyTrigger(ps, killBox);
            ps.Stop();
            return ps;
        }

        private static ParticleSystem CreateSnowParticles(Bounds deckBounds, Vector3 loungeCenter, Material snowMat, BoxCollider killBox)
        {
            GameObject go = new GameObject("Snow_Particles");
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            go.transform.position = deckBounds.center + deckOut * 4.5f + Vector3.up * 5.0f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 29f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 7.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.85f, 1.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.085f);
            main.startColor = new Color(0.95f, 0.98f, 1.0f, 0.82f);
            main.maxParticles = 460;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(ps, Color.white);
            var em = ps.emission;
            em.rateOverTime = OrganicWaveCurve(120f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 0.5f, 9f);
            shape.rotation = new Vector3(94f, 10f, 0f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 0.35f;
            ps.GetComponent<ParticleSystemRenderer>().material = snowMat;
            AttachOutdoorOnlyTrigger(ps, killBox);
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

        private static ParticleSystem CreateFirefliesParticles(Bounds deckBounds, Vector3 loungeCenter, Material fireflyMat, BoxCollider killBox)
        {
            GameObject go = new GameObject("Terrace_Fireflies_Particles");
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            go.transform.position = deckBounds.center + deckOut * 3.4f + Vector3.up * 1.15f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.095f);
            main.startColor = new Color(1.0f, 0.85f, 0.42f, 0.82f);
            main.maxParticles = 38;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(ps, Color.white, pulseMid: true);
            var em = ps.emission;
            em.rateOverTime = 6.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7.5f, 1.8f, 4.5f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.24f;
            noise.frequency = 0.42f;
            ps.GetComponent<ParticleSystemRenderer>().material = fireflyMat;
            AttachOutdoorOnlyTrigger(ps, killBox);
            ps.Stop();
            return ps;
        }

        private static ParticleSystem CreateBreezePetalsParticles(Bounds deckBounds, Vector3 loungeCenter, Material petalMat, BoxCollider killBox)
        {
            GameObject go = new GameObject("Veranda_BreezePetals_Particles");
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            go.transform.position = deckBounds.center + deckOut * 3.4f + Vector3.up * 2.30f;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.0f, 7.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.042f, 0.070f);
            main.startColor = new Color(0.96f, 0.86f, 0.72f, 0.68f);
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(ps, Color.white);
            var em = ps.emission;
            em.rateOverTime = OrganicWaveCurve(5.5f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7.5f, 1.2f, 4.0f);
            shape.rotation = new Vector3(24f, 108f, 0f);
            var rotLife = ps.rotationOverLifetime;
            rotLife.enabled = true;
            rotLife.z = new ParticleSystem.MinMaxCurve(-90f, 90f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.22f;
            noise.frequency = 0.35f;
            ps.GetComponent<ParticleSystemRenderer>().material = petalMat;
            AttachOutdoorOnlyTrigger(ps, killBox);
            ps.Stop();
            return ps;
        }

        private static void CreateCoastalWaveParticles(
            GameObject worldRoot, Bounds deckBounds, Vector3 loungeCenter, Material coastalMistMat,
            out ParticleSystem surfMistPs, out ParticleSystem breakwaterSprayPs)
        {
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);

            // Locate actual Unity world positions of the ocean shoreline & coastal breakwater
            Vector3 shorePos = deckBounds.center + deckOut * 34.0f + new Vector3(0f, -6.3f, 0f);
            GameObject seaObj = FindDescendantExact(worldRoot, "Jeju_Sea_Far");
            if (seaObj != null && seaObj.GetComponent<MeshRenderer>() != null)
            {
                Bounds sb = seaObj.GetComponent<MeshRenderer>().bounds;
                // Shoreline edge closest to our terrace along deckOut
                float nearZ = Vector3.Dot(deckOut, Vector3.forward) >= 0f ? sb.min.z + 2.2f : sb.max.z - 2.2f;
                shorePos = new Vector3(deckBounds.center.x, sb.center.y + 0.45f, nearZ);
            }

            Vector3 bwPos = shorePos + deckOut * 16.5f + new Vector3(-11.0f, 0.35f, 0f);
            GameObject bwObj = FindDescendantExact(worldRoot, "Jeju_Breakwater");
            if (bwObj != null && bwObj.GetComponent<MeshRenderer>() != null)
            {
                Bounds bwb = bwObj.GetComponent<MeshRenderer>().bounds;
                bwPos = bwb.center + new Vector3(0f, 0.55f, 0f);
            }

            // 1. Distant Shoreline Wave Surf Mist (gentle rolling spray rising along Jeju basalt coast)
            GameObject goSurf = new GameObject("Coastal_WaveSurf_Mist");
            goSurf.transform.position = shorePos;
            surfMistPs = goSurf.AddComponent<ParticleSystem>();
            var sm = surfMistPs.main;
            sm.loop = true;
            sm.playOnAwake = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(4.6f, 7.2f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            sm.startSize = new ParticleSystem.MinMaxCurve(2.8f, 5.2f);
            sm.startColor = new Color(0.92f, 0.96f, 0.99f, 0.16f);
            sm.maxParticles = 42;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(surfMistPs, Color.white);
            var sem = surfMistPs.emission;
            sem.rateOverTime = OrganicWaveCurve(6.5f);
            var ssh = surfMistPs.shape;
            ssh.shapeType = ParticleSystemShapeType.Box;
            ssh.scale = new Vector3(54.0f, 0.5f, 4.2f);
            ssh.rotation = new Vector3(-78f, 0f, 0f);
            var svol = surfMistPs.velocityOverLifetime;
            svol.enabled = true;
            svol.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.55f);
            svol.y = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            svol.z = new ParticleSystem.MinMaxCurve(-0.45f, -0.15f);
            var ssz = surfMistPs.sizeOverLifetime;
            ssz.enabled = true;
            ssz.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.45f));
            surfMistPs.GetComponent<ParticleSystemRenderer>().material = coastalMistMat;
            surfMistPs.Play();

            // 2. Distant Breakwater & Lighthouse Wave-Crash Spray (intermittent rhythmic coastal splashes!)
            GameObject goBw = new GameObject("Coastal_Breakwater_Spray");
            goBw.transform.position = bwPos;
            breakwaterSprayPs = goBw.AddComponent<ParticleSystem>();
            var bm = breakwaterSprayPs.main;
            bm.loop = true;
            bm.playOnAwake = true;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 4.4f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(0.85f, 1.85f);
            bm.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
            bm.startColor = new Color(0.95f, 0.98f, 1.0f, 0.20f);
            bm.gravityModifier = 0.08f;
            bm.maxParticles = 30;
            bm.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(breakwaterSprayPs, Color.white);
            var bem = breakwaterSprayPs.emission;
            bem.rateOverTime = OrganicWaveCurve(5.2f);
            var bsh = breakwaterSprayPs.shape;
            bsh.shapeType = ParticleSystemShapeType.Box;
            bsh.scale = new Vector3(15.5f, 0.6f, 2.8f);
            bsh.rotation = new Vector3(-84f, 0f, 0f);
            var bsz = breakwaterSprayPs.sizeOverLifetime;
            bsz.enabled = true;
            bsz.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.EaseInOut(0f, 0.42f, 1f, 1.50f));
            breakwaterSprayPs.GetComponent<ParticleSystemRenderer>().material = coastalMistMat;
            breakwaterSprayPs.Play();
        }

        private static void CreateVerandaEavesWeatherParticles(
            Bounds deckBounds, Vector3 loungeCenter,
            Material rainMat, Material mistMat, Material snowMat,
            out ParticleSystem eavesRainDripPs, out ParticleSystem eavesRainSplashPs, out ParticleSystem eavesSnowDriftPs)
        {
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            Vector3 deckSide = Vector3.Cross(Vector3.up, deckOut).normalized;
            float outerHalf = Mathf.Abs(deckOut.x) > 0.5f ? deckBounds.extents.x : deckBounds.extents.z;
            float deckWidth = Mathf.Abs(deckOut.x) > 0.5f ? deckBounds.size.z : deckBounds.size.x;
            // Exact outer wooden veranda eaves drip line (just outside deck planks, Y = 2.18m high)
            Vector3 eavesLineCenter = new Vector3(deckBounds.center.x, deckBounds.max.y + 2.18f, deckBounds.center.z)
                + deckOut * (outerHalf + 0.04f);
            Vector3 eavesGroundCenter = new Vector3(eavesLineCenter.x, deckBounds.max.y + 0.04f, eavesLineCenter.z);
            Quaternion alignAlongEaves = Quaternion.LookRotation(deckOut, Vector3.up);

            // 1. Eaves Rain Drip Curtain (shimmering falling raindrops & slender water streaks dripping directly off wooden eaves!)
            GameObject goDrip = new GameObject("Eaves_Rain_DripCurtain");
            goDrip.transform.position = eavesLineCenter;
            goDrip.transform.rotation = alignAlongEaves;
            eavesRainDripPs = goDrip.AddComponent<ParticleSystem>();
            var dm = eavesRainDripPs.main;
            dm.loop = true;
            dm.playOnAwake = false;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.78f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.068f);
            dm.startColor = new Color(0.84f, 0.92f, 1.0f, 0.58f);
            dm.gravityModifier = 0.85f;
            dm.maxParticles = 240;
            dm.simulationSpace = ParticleSystemSimulationSpace.World;
            var dem = eavesRainDripPs.emission;
            dem.rateOverTime = 135f;
            var dsh = eavesRainDripPs.shape;
            dsh.shapeType = ParticleSystemShapeType.Box;
            dsh.scale = new Vector3(deckWidth * 0.96f, 0.04f, 0.06f);
            var dr = eavesRainDripPs.GetComponent<ParticleSystemRenderer>();
            dr.renderMode = ParticleSystemRenderMode.Stretch;
            dr.velocityScale = 0.055f;
            dr.lengthScale = 2.6f;
            dr.material = rainMat;
            eavesRainDripPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // 2. Eaves Ground Rain Splash Bounce (delicate water bead bounce & mist right where eaves drips strike basalt curb!)
            GameObject goSplash = new GameObject("Eaves_Rain_SplashBounce");
            goSplash.transform.position = eavesGroundCenter;
            goSplash.transform.rotation = alignAlongEaves;
            eavesRainSplashPs = goSplash.AddComponent<ParticleSystem>();
            var sm = eavesRainSplashPs.main;
            sm.loop = true;
            sm.playOnAwake = false;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.19f);
            sm.startColor = new Color(0.86f, 0.93f, 1.0f, 0.28f);
            sm.gravityModifier = 0.35f;
            sm.maxParticles = 140;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(eavesRainSplashPs, Color.white);
            var sem = eavesRainSplashPs.emission;
            sem.rateOverTime = 85f;
            var ssh = eavesRainSplashPs.shape;
            ssh.shapeType = ParticleSystemShapeType.Box;
            ssh.scale = new Vector3(deckWidth * 0.96f, 0.04f, 0.16f);
            ssh.rotation = new Vector3(-90f, 0f, 0f);
            eavesRainSplashPs.GetComponent<ParticleSystemRenderer>().material = mistMat;
            eavesRainSplashPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // 3. Eaves Winter Snow Drift Puffs (soft powdery snow crystals curling & sifting down off the snowy roof overhang!)
            GameObject goSnow = new GameObject("Eaves_Snow_DriftFlakes");
            goSnow.transform.position = eavesLineCenter + Vector3.up * 0.06f;
            goSnow.transform.rotation = alignAlongEaves;
            eavesSnowDriftPs = goSnow.AddComponent<ParticleSystem>();
            var snm = eavesSnowDriftPs.main;
            snm.loop = true;
            snm.playOnAwake = false;
            snm.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            snm.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.52f);
            snm.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.075f);
            snm.startColor = new Color(0.95f, 0.98f, 1.0f, 0.78f);
            snm.gravityModifier = 0.06f;
            snm.maxParticles = 160;
            snm.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(eavesSnowDriftPs, Color.white);
            var snem = eavesSnowDriftPs.emission;
            snem.rateOverTime = 46f;
            var snsh = eavesSnowDriftPs.shape;
            snsh.shapeType = ParticleSystemShapeType.Box;
            snsh.scale = new Vector3(deckWidth * 0.96f, 0.08f, 0.14f);
            var snv = eavesSnowDriftPs.velocityOverLifetime;
            snv.enabled = true;
            snv.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.45f);
            snv.y = new ParticleSystem.MinMaxCurve(-0.55f, -0.18f);
            snv.z = new ParticleSystem.MinMaxCurve(0.15f, 0.65f);
            eavesSnowDriftPs.GetComponent<ParticleSystemRenderer>().material = snowMat;
            eavesSnowDriftPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static void CreateAudioRig(
            Vector3 loungeCenter, Bounds deckBounds,
            out AudioSource rainSrc, out AudioSource cricketsSrc,
            out AudioSource breezeSrc, out AudioSource oceanWavesSrc, out AudioSource bgmSrc)
        {
            GameObject audRoot = new GameObject("JejuAudio");
            Vector3 deckCenter = deckBounds.center;
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);

            AudioSource MakeLoop(string name, string file, Vector3 pos, float spatial, float vol, float minDist, float maxDist, float spread)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(audRoot.transform);
                go.transform.position = pos;
                AudioSource s = go.AddComponent<AudioSource>();
                s.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/{file}");
                s.loop = true;
                s.playOnAwake = true;
                s.spatialBlend = spatial;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = minDist;
                s.maxDistance = maxDist;
                s.spread = spread;
                s.dopplerLevel = 0f;
                s.volume = vol;
                return s;
            }
            // Outdoor weather & nature sounds placed naturally outside beyond the veranda so they sound soft indoors and open up on the terrace!
            rainSrc = MakeLoop("Audio_Rain", "ambient_rain.wav", deckCenter + deckOut * 3.8f + Vector3.up * 2.2f, 0.68f, 0.0f, 4.5f, 34f, 92f);
            cricketsSrc = MakeLoop("Audio_Crickets", "ambient_night_crickets.wav", deckCenter + deckOut * 6.5f + Vector3.up * 0.8f, 0.76f, 0.1f, 5.5f, 38f, 105f);
            breezeSrc = MakeLoop("Audio_JejuBreeze", "ambient_jeju_breeze.wav", deckCenter + deckOut * 5.2f + Vector3.up * 2.4f, 0.62f, 0.18f, 5.0f, 38f, 100f);
            // Distant Jeju Ocean Surf placed far out along the coastal slope with wide horizon stereo spread & logarithmic distance attenuation!
            oceanWavesSrc = MakeLoop("Audio_OceanWaves_Distant", "ambient_ocean_waves_distant.wav", deckCenter + deckOut * 22.0f + Vector3.up * -1.8f, 0.88f, 0.22f, 12.5f, 72f, 120f);
            bgmSrc = MakeLoop("Audio_CozyLofiBGM", "bgm_cozy_lofi.wav", loungeCenter + Vector3.up * 1.2f, 0.0f, 0.16f, 2f, 20f, 0f);
        }

        // =================================================================
        // 4. MIRRORS, SEATS, PICKUPS, VIDEO PLAYER, QVPEN
        // =================================================================
        private static void GetMeshFacePoseToward(
            GameObject meshObj, Vector3 lookToward,
            out Vector3 center, out Vector3 inwardNormal, out float width, out float height)
        {
            MeshRenderer mr = meshObj.GetComponent<MeshRenderer>();
            Bounds b = mr != null ? mr.bounds : new Bounds(meshObj.transform.position, Vector3.one);
            center = b.center;
            inwardNormal = GetWallInwardNormal(b, lookToward);
            width = Mathf.Max(b.size.x, b.size.z);
            height = b.size.y;

            MeshFilter mf = meshObj.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            Mesh m = mf.sharedMesh;
            Vector3[] verts = m.vertices;
            int[] tris = m.triangles;
            if (verts == null || tris == null || tris.Length < 3) return;

            Transform tf = meshObj.transform;
            Vector3 bestN = Vector3.zero;
            float bestArea = 0f;
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 v0 = tf.TransformPoint(verts[tris[i]]);
                Vector3 v1 = tf.TransformPoint(verts[tris[i + 1]]);
                Vector3 v2 = tf.TransformPoint(verts[tris[i + 2]]);
                Vector3 cr = Vector3.Cross(v1 - v0, v2 - v0);
                float area = cr.magnitude;
                Vector3 nHoriz = new Vector3(cr.x, 0f, cr.z);
                if (area > bestArea && nHoriz.sqrMagnitude > 1e-6f)
                {
                    bestArea = area;
                    bestN = nHoriz.normalized;
                }
            }
            if (bestArea > 1e-5f)
            {
                Vector3 toTarget = lookToward - center;
                toTarget.y = 0f;
                if (Vector3.Dot(bestN, toTarget) < 0f) bestN = -bestN;
                inwardNormal = bestN;

                Vector3 rightAxis = Vector3.Cross(Vector3.up, inwardNormal).normalized;
                float minR = float.MaxValue, maxR = float.MinValue;
                float minY = float.MaxValue, maxY = float.MinValue;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 wp = tf.TransformPoint(verts[i]);
                    float projR = Vector3.Dot(wp - center, rightAxis);
                    if (projR < minR) minR = projR;
                    if (projR > maxR) maxR = projR;
                    if (wp.y < minY) minY = wp.y;
                    if (wp.y > maxY) maxY = wp.y;
                }
                if (maxR > minR + 0.02f) width = maxR - minR;
                if (maxY > minY + 0.02f) height = maxY - minY;
            }
        }

        private static void SetupMirrors(
            GameObject worldRoot, string placeholderName, string mirrorPrefix,
            Vector3 lookToward, JejuMirrorController ctrl, bool defaultActiveLQ)
        {
            GameObject placeholder = FindDescendantExact(worldRoot, placeholderName);
            if (placeholder == null) return;
            // Keep reflective glass placeholder enabled behind VRCMirror (+0.015m in front) so Mirror-OFF mode shows sleek reflective glass instead of a blank wall!
            MeshRenderer pmr = placeholder.GetComponent<MeshRenderer>();
            if (pmr != null) pmr.enabled = true;

            GetMeshFacePoseToward(placeholder, lookToward, out Vector3 center, out Vector3 inward, out float w, out float h);
            Quaternion mirrorRot = Quaternion.LookRotation(-inward, Vector3.up);

            GameObject mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab");

            GameObject SpawnMirror(string name, int reflectMask, int resEnum, bool active)
            {
                GameObject mObj = mirrorPrefab != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(mirrorPrefab)
                    : GameObject.CreatePrimitive(PrimitiveType.Quad);
                mObj.name = name;
                mObj.transform.position = center + inward * 0.015f;
                mObj.transform.rotation = mirrorRot;
                mObj.transform.localScale = new Vector3(w, h, 1f);

                Component mrComp = mObj.GetComponent("VRCMirrorReflection");
                if (mrComp == null) mrComp = mObj.GetComponent("VRC_MirrorReflection");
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

            ctrl.mirrorLQ = SpawnMirror(mirrorPrefix + "LQ", LQ_MASK, 2, defaultActiveLQ);
            ctrl.mirrorHQ = SpawnMirror(mirrorPrefix + "HQ", HQ_MASK, 0, false);
            ctrl.mirrorCutout = SpawnMirror(mirrorPrefix + "Cutout", CUTOUT_MASK, 0, false);
        }

        /// <summary>
        /// Standard frameless floating VRChat mirror hovering cleanly on the veranda (OFF by default -> zero furniture blocking ocean view!).
        /// Toggleable from Veranda Window UI (indoors) & Veranda Outside UI (outdoors).
        /// </summary>
        private static void SetupFramelessVerandaMirror(
            Bounds deckBounds, Vector3 loungeCenter, string mirrorPrefix, JejuMirrorController ctrl)
        {
            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            Vector3 deckSide = Vector3.Cross(Vector3.up, deckOut).normalized;
            Vector3 mirrorPos = new Vector3(deckBounds.center.x, deckBounds.max.y + 1.05f, deckBounds.center.z)
                + deckOut * 0.58f + deckSide * 0.85f;
            // Face back toward veranda seating & open sliding doors (-deckOut rotated ~24 deg inward)
            Vector3 faceDir = Quaternion.AngleAxis(-24f, Vector3.up) * (-deckOut);
            Quaternion mirrorRot = Quaternion.LookRotation(-faceDir.normalized, Vector3.up);

            GameObject mirrorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCMirror.prefab");

            GameObject SpawnVerandaMirror(string name, int reflectMask, int resEnum)
            {
                GameObject mObj = mirrorPrefab != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(mirrorPrefab)
                    : GameObject.CreatePrimitive(PrimitiveType.Quad);
                mObj.name = name;
                mObj.transform.position = mirrorPos;
                mObj.transform.rotation = mirrorRot;
                mObj.transform.localScale = new Vector3(1.55f, 1.92f, 1f);

                Component mrComp = mObj.GetComponent("VRCMirrorReflection");
                if (mrComp == null) mrComp = mObj.GetComponent("VRC_MirrorReflection");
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
                mObj.SetActive(false);
                return mObj;
            }

            const int LQ_MASK = (1 << 0) | (1 << 9) | (1 << 10) | (1 << 18);
            const int HQ_MASK = (1 << 0) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 18);
            const int CUTOUT_MASK = (1 << 9) | (1 << 10) | (1 << 18);

            ctrl.mirrorLQ = SpawnVerandaMirror(mirrorPrefix + "LQ", LQ_MASK, 2);
            ctrl.mirrorHQ = SpawnVerandaMirror(mirrorPrefix + "HQ", HQ_MASK, 0);
            ctrl.mirrorCutout = SpawnVerandaMirror(mirrorPrefix + "Cutout", CUTOUT_MASK, 0);
        }

        private static Collider[] SetupSeats(GameObject worldRoot)
        {
            List<Collider> cols = new List<Collider>();
            Bounds loungeB = GetLandmarkBounds(worldRoot, "Lounge_WovenRug");
            Bounds islandB = GetLandmarkBounds(worldRoot, "Kitchen_Island_Top");
            Bounds deskB = GetLandmarkBounds(worldRoot, "Desk_Tabletop");
            Bounds deckB = GetLandmarkBounds(worldRoot, "Veranda_WoodDeck");

            string[] seatNames = {
                "Kitchen_Island_Stool_A", "Kitchen_Island_Stool_B",
                "Mirror_Cushion_01", "Mirror_Cushion_02", "Chair_Seat",
                "Veranda_Bench_CushionA", "Veranda_Bench_CushionB", "Loft_Futon_Mattress"
            };

            foreach (string sname in seatNames)
            {
                GameObject seatMesh = FindDescendantExact(worldRoot, sname);
                if (seatMesh == null) continue;
                MeshRenderer mr = seatMesh.GetComponent<MeshRenderer>();
                bool isStool = sname.StartsWith("Kitchen_Island_Stool");
                if (mr == null && !isStool) continue;
                Bounds b;
                if (mr != null) b = mr.bounds;
                else
                {
                    // CC0 bar_chair_round_01 may be a parent with child renderers: encapsulate them all
                    MeshRenderer[] kids = seatMesh.GetComponentsInChildren<MeshRenderer>(true);
                    if (kids.Length == 0) continue;
                    b = kids[0].bounds;
                    for (int ki = 1; ki < kids.Length; ki++) b.Encapsulate(kids[ki].bounds);
                }

                GameObject stObj = new GameObject("Seat_" + sname);
                // Bar stool: sit point sits just inside the top of the cushion (bounds.max.y - 0.04); chair seat uses center
                float seatY = sname == "Chair_Seat" ? (b.center.y + 0.01f) : (isStool ? (b.max.y - 0.04f) : (b.max.y + 0.01f));
                stObj.transform.position = new Vector3(b.center.x, seatY, b.center.z);

                Vector3 lookTarget = loungeB.center;
                if (sname.StartsWith("Kitchen_Island_Stool")) lookTarget = islandB.center;
                else if (sname.StartsWith("Mirror_")) lookTarget = GetLandmarkBounds(worldRoot, "Mirror_Surface_Placeholder").center;
                else if (sname == "Chair_Seat") lookTarget = deskB.center;
                else if (sname.StartsWith("Veranda_")) lookTarget = deckB.center + (deckB.center - loungeB.center);
                else if (sname == "Loft_Futon_Mattress") lookTarget = loungeB.center;

                Vector3 dir = lookTarget - stObj.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    stObj.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

                BoxCollider bc = stObj.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = sname == "Loft_Futon_Mattress" ? new Vector3(1.1f, 0.35f, 1.4f) : new Vector3(0.52f, 0.25f, 0.52f);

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
                sitProxy.InteractionText = sname == "Loft_Futon_Mattress" ? "눕기 / 복층 침대" : "앉기";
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
                BoxCollider bc = go.GetComponent<BoxCollider>();
                if (bc == null) bc = go.AddComponent<BoxCollider>();
                Rigidbody rb = go.GetComponent<Rigidbody>();
                if (rb == null) rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                VRCPickup pickup = go.GetComponent<VRCPickup>();
                if (pickup == null) pickup = go.AddComponent<VRCPickup>();
                pickup.InteractionText = "집기";
                pickup.AutoHold = VRCPickup.AutoHoldMode.Yes;
                if (go.GetComponent<VRCObjectSync>() == null) go.AddComponent<VRCObjectSync>();
                list.Add(go.transform);
            }
            return list.ToArray();
        }

        private static void SetupVideoPlayer(Bounds projBounds, Vector3 loungeCenter)
        {
            Vector3 inward = GetWallInwardNormal(projBounds, loungeCenter);

            GameObject yamaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Packages/net.kwxxw.yama-stream/YamaPlayer.prefab");
            GameObject fallbackPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VideoPlayers/UdonSyncPlayer (Unity).prefab");
            GameObject chosen = yamaPrefab != null ? yamaPrefab : fallbackPrefab;
            if (chosen == null) return;

            GameObject tv = (GameObject)PrefabUtility.InstantiatePrefab(chosen);
            tv.name = "VideoPlayer_Projector";
            tv.transform.position = Vector3.zero;
            tv.transform.rotation = Quaternion.identity;
            tv.transform.localScale = Vector3.one;

            Bounds screenBounds = new Bounds(Vector3.zero, new Vector3(4f, 2.25f, 0.1f));
            float maxArea = 0f;
            foreach (MeshRenderer mr in tv.GetComponentsInChildren<MeshRenderer>(true))
            {
                float w = Mathf.Max(mr.bounds.size.x, mr.bounds.size.z);
                float area = w * mr.bounds.size.y;
                if (area > maxArea)
                {
                    maxArea = area;
                    screenBounds = mr.bounds;
                }
            }

            float targetWidth = Mathf.Max(projBounds.size.x, projBounds.size.z);
            float rawWidth = Mathf.Max(screenBounds.size.x, screenBounds.size.z);
            float scale = targetWidth / Mathf.Max(0.1f, rawWidth);

            tv.transform.localScale = Vector3.one * scale;
            tv.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);
            tv.transform.position = projBounds.center + inward * 0.03f - (tv.transform.rotation * (screenBounds.center * scale));
        }

        private static void SetupQvPen(Bounds projBounds, Bounds mirrorBounds, Vector3 loungeCenter)
        {
            GameObject qvPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/net.ureishi.qvpen/QvPen.prefab");
            if (qvPrefab == null) return;
            Vector3 inward = GetWallInwardNormal(projBounds, loungeCenter);
            Vector3 awayFromMirror = Vector3.ProjectOnPlane(projBounds.center - mirrorBounds.center, inward);
            awayFromMirror = awayFromMirror.sqrMagnitude > 0.001f ? awayFromMirror.normalized : Vector3.Cross(Vector3.up, inward).normalized;

            GameObject qv = (GameObject)PrefabUtility.InstantiatePrefab(qvPrefab);
            qv.name = "QvPen";
            float qvScale = 0.44f;
            qv.transform.localScale = Vector3.one * qvScale;
            qv.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);
            float halfTvW = Mathf.Max(projBounds.extents.x, projBounds.extents.z);
            Vector3 bayCenter = new Vector3(
                projBounds.center.x + awayFromMirror.x * (halfTvW + 0.80f) + inward.x * 0.08f,
                0.92f,
                projBounds.center.z + awayFromMirror.z * (halfTvW + 0.80f) + inward.z * 0.08f);
            qv.transform.position = bayCenter - qv.transform.right * (0.775f * qvScale);
        }

        // =================================================================
        // 5. COZY HANJI & WALNUT WORLD-SPACE UI PANELS
        // =================================================================
        private static void BuildSpawnControlPanel(
            Bounds panelBounds, Vector3 loungeCenter, Font font,
            JejuTimeWeatherController timeCtrl, JejuComfortPanelController comfortCtrl,
            JejuPickupRespawn respawnCtrl,
            out Text weatherStatusTxt, out Text clockTxt, out Text weatherBtnTxt,
            out Text comfortStatusTxt, out Text highSpecBtnTxt,
            out Text lampsBtnTxt, out Text seatsBtnTxt, out Text audioBtnTxt)
        {
            Vector3 inward = GetWallInwardNormal(panelBounds, loungeCenter);
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Textures/ui_panel_hanji_bg.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Textures/ui_pill_btn.png");

            GameObject canvasObj = new GameObject("Spawn_ControlPanel_Canvas");
            canvasObj.transform.position = panelBounds.center + inward * 0.018f;
            canvasObj.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            Type vrcUiShapeType = FindTypeInAssemblies("VRC.SDK3.Components.VRCUiShape");
            if (vrcUiShapeType != null) canvasObj.AddComponent(vrcUiShapeType);

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1100f, 540f);
            rt.localScale = Vector3.one * 0.00095f;

            Image bg = canvasObj.AddComponent<Image>();
            if (bgSprite != null) { bg.sprite = bgSprite; bg.color = Color.white; }
            else { bg.color = new Color(0.12f, 0.10f, 0.09f, 0.95f); }

            Color creamInk = new Color(0.95f, 0.91f, 0.82f);
            Color sectionInk = new Color(0.86f, 0.78f, 0.64f);

            MakeLabel(canvasObj.transform, font, "Title", "MENU", new Vector2(0f, 218f), new Vector2(960f, 44f), 30, FontStyle.Bold, creamInk);
            clockTxt = MakeLabel(canvasObj.transform, font, "Clock", "GAME  --:--", new Vector2(-245f, 180f), new Vector2(460f, 34f), 21, FontStyle.Normal, new Color(0.80f, 0.87f, 0.94f));
            weatherStatusTxt = MakeLabel(canvasObj.transform, font, "WeatherStatus", "GLOBAL · 노을 · 맑음", new Vector2(255f, 180f), new Vector2(480f, 34f), 21, FontStyle.Bold, new Color(0.94f, 0.78f, 0.52f));

            MakeLabel(canvasObj.transform, font, "Sec1", "시간 · 날씨", new Vector2(-415f, 92f), new Vector2(180f, 44f), 22, FontStyle.Bold, sectionInk);
            MakeUdonButton(canvasObj.transform, font, "글로벌", new Vector2(-215f, 92f), new Vector2(150f, 58f), new Color(0.24f, 0.40f, 0.48f), timeCtrl, "SetGlobalTime", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "낮", new Vector2(-50f, 92f), new Vector2(140f, 58f), new Color(0.32f, 0.43f, 0.34f), timeCtrl, "SetPresetDay", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "노을", new Vector2(105f, 92f), new Vector2(140f, 58f), new Color(0.56f, 0.35f, 0.23f), timeCtrl, "SetPresetSunset", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "밤", new Vector2(260f, 92f), new Vector2(140f, 58f), new Color(0.21f, 0.26f, 0.42f), timeCtrl, "SetPresetNight", pillSprite);
            weatherBtnTxt = MakeUdonButton(canvasObj.transform, font, "날씨: 자동", new Vector2(435f, 92f), new Vector2(175f, 58f), new Color(0.22f, 0.36f, 0.40f), timeCtrl, "CycleWeatherMode", pillSprite);

            comfortStatusTxt = MakeLabel(canvasObj.transform, font, "ComfortStatus", "밝기: 보통  |  필터: OFF", new Vector2(0f, 16f), new Vector2(960f, 34f), 21, FontStyle.Normal, new Color(0.80f, 0.88f, 0.78f));
            MakeLabel(canvasObj.transform, font, "Sec2", "화면", new Vector2(-415f, -48f), new Vector2(180f, 44f), 22, FontStyle.Bold, sectionInk);
            MakeUdonButton(canvasObj.transform, font, "어둡게", new Vector2(-215f, -48f), new Vector2(160f, 58f), new Color(0.24f, 0.22f, 0.21f), comfortCtrl, "SetBrightnessDark", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "기본", new Vector2(-30f, -48f), new Vector2(180f, 58f), new Color(0.27f, 0.42f, 0.33f), comfortCtrl, "SetBrightnessComfort", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "밝게", new Vector2(155f, -48f), new Vector2(155f, 58f), new Color(0.47f, 0.39f, 0.24f), comfortCtrl, "SetBrightnessBright", pillSprite);
            highSpecBtnTxt = MakeUdonButton(canvasObj.transform, font, "필터: OFF", new Vector2(390f, -48f), new Vector2(265f, 58f), new Color(0.38f, 0.28f, 0.40f), comfortCtrl, "CycleFilterMode", pillSprite);

            MakeLabel(canvasObj.transform, font, "Sec3", "공간", new Vector2(-415f, -152f), new Vector2(180f, 44f), 22, FontStyle.Bold, sectionInk);
            lampsBtnTxt = MakeUdonButton(canvasObj.transform, font, "조명: ON", new Vector2(-190f, -152f), new Vector2(205f, 58f), new Color(0.48f, 0.37f, 0.22f), comfortCtrl, "ToggleInteriorLamps", pillSprite);
            audioBtnTxt = MakeUdonButton(canvasObj.transform, font, "사운드: 보통", new Vector2(35f, -152f), new Vector2(210f, 58f), new Color(0.23f, 0.37f, 0.38f), comfortCtrl, "CycleAudioLevel", pillSprite);
            seatsBtnTxt = MakeUdonButton(canvasObj.transform, font, "착석: ON", new Vector2(255f, -152f), new Vector2(195f, 58f), new Color(0.29f, 0.33f, 0.38f), comfortCtrl, "ToggleSeats", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "소품 정리", new Vector2(445f, -152f), new Vector2(150f, 58f), new Color(0.43f, 0.28f, 0.26f), respawnCtrl, "ResetPickups", pillSprite);
        }

        private static Text BuildMiniMirrorPanel(
            GameObject worldRoot, string backplateName, string canvasName,
            Vector3 lookToward, Font font, JejuMirrorController mirrorCtrl, string initialStatus)
        {
            GameObject bpObj = FindDescendantExact(worldRoot, backplateName);
            if (bpObj == null) return null;
            GetMeshFacePoseToward(bpObj, lookToward, out Vector3 center, out Vector3 inward, out _, out _);

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Textures/ui_mirror_panel_bg.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Textures/ui_pill_btn.png");

            GameObject canvasObj = new GameObject(canvasName);
            canvasObj.transform.position = center + inward * 0.015f;
            canvasObj.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<GraphicRaycaster>();
            Type vrcUiShapeType = FindTypeInAssemblies("VRC.SDK3.Components.VRCUiShape");
            if (vrcUiShapeType != null) canvasObj.AddComponent(vrcUiShapeType);

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(320f, 420f);
            rt.localScale = Vector3.one * 0.00095f;

            Image bg = canvasObj.AddComponent<Image>();
            if (bgSprite != null) { bg.sprite = bgSprite; bg.color = Color.white; }
            else { bg.color = new Color(0.12f, 0.10f, 0.09f, 0.95f); }

            MakeLabel(canvasObj.transform, font, "MirrorTitle", "MIRROR", new Vector2(0f, 166f), new Vector2(280f, 36f), 22, FontStyle.Bold, new Color(0.95f, 0.91f, 0.82f));
            Text st = MakeLabel(canvasObj.transform, font, "MirrorSideLabel", initialStatus, new Vector2(0f, 130f), new Vector2(280f, 30f), 19, FontStyle.Normal, new Color(0.88f, 0.78f, 0.60f));
            MakeUdonButton(canvasObj.transform, font, "OFF", new Vector2(0f, 52f), new Vector2(236f, 54f), new Color(0.38f, 0.25f, 0.25f), mirrorCtrl, "SetMirrorOff", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "LQ", new Vector2(0f, -16f), new Vector2(236f, 54f), new Color(0.27f, 0.43f, 0.34f), mirrorCtrl, "SetMirrorLQ", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "HQ", new Vector2(0f, -84f), new Vector2(236f, 54f), new Color(0.25f, 0.35f, 0.48f), mirrorCtrl, "SetMirrorHQ", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "투명", new Vector2(0f, -152f), new Vector2(236f, 54f), new Color(0.38f, 0.30f, 0.44f), mirrorCtrl, "SetMirrorCutout", pillSprite);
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
            Color bgCol, UdonSharpBehaviour targetProxy, string methodName, Sprite pillSprite = null)
        {
            GameObject go = new GameObject("Btn_" + methodName);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            if (pillSprite != null) img.sprite = pillSprite;
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();

            UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(targetProxy);
            if (backing != null)
            {
                UnityEventTools.AddStringPersistentListener(btn.onClick, new UnityAction<string>(backing.SendCustomEvent), methodName);
            }

            return MakeLabel(go.transform, font, "Label", label, Vector2.zero, size - new Vector2(12f, 8f), 21, FontStyle.Bold, new Color(0.97f, 0.95f, 0.90f));
        }

        private static ParticleSystem CreateBathWaterParticle(string name, Vector3 pos, Material mat, Color startCol, Vector2 sizeRange, float speed, float rate, Vector3 boxScale, Vector3 rotDeg, float gravity)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);
            main.startColor = startCol;
            main.gravityModifier = gravity;
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ApplyAlphaFadeOverLifetime(ps, Color.white);
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;
            shape.rotation = rotDeg;
            ps.GetComponent<ParticleSystemRenderer>().material = mat;
            ps.Stop();
            return ps;
        }

        private static void SetupInteractiveDoorsAndAppliances(
            GameObject worldRoot, Dictionary<string, Material> mats,
            out Transform bathDoorPivot, out Transform entryDoorPivot,
            out Transform bathWaterTf, out MeshRenderer bathWaterMr,
            out ParticleSystem showerSprayPs, out ParticleSystem showerMistPs,
            out ParticleSystem bathFaucetPs, out ParticleSystem bathSteamPs)
        {
            GameObject audRoot = new GameObject("JejuInteractiveAudio");
            AudioClip clipOpen = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/sfx_door_open.wav");
            AudioClip clipClose = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/sfx_door_close.wav");
            AudioClip clipSlide = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/sfx_sliding_door.wav");
            AudioClip clipShower = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/sfx_shower_loop.wav");
            AudioClip clipBath = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/sfx_bath_fill_loop.wav");
            AudioClip clipWasher = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/sfx_washer_loop.wav");
            AudioClip clipChime = AssetDatabase.LoadAssetAtPath<AudioClip>($"{BasePath}/Audio/sfx_washer_chime.wav");

            AudioSource MakeSfxSource(string sname, Vector3 pos, AudioClip loopClip, bool loop)
            {
                GameObject go = new GameObject(sname);
                go.transform.SetParent(audRoot.transform);
                go.transform.position = pos;
                AudioSource s = go.AddComponent<AudioSource>();
                s.clip = loopClip;
                s.loop = loop;
                s.playOnAwake = false;
                s.spatialBlend = 0.85f;
                s.maxDistance = 12f;
                s.volume = loop ? 0f : 0.85f;
                return s;
            }

            // 1. Hinged Swinging Bathroom Door (`Bath_Door_Pivot` swinging cleanly inside SE Bath)
            bathDoorPivot = null;
            GameObject bathPanel = FindDescendantExact(worldRoot, "Bath_Door_Panel");
            GameObject bathJambS = FindDescendantExact(worldRoot, "Bath_Door_JambS");
            Bounds bathFloorB = GetLandmarkBounds(worldRoot, "Bath_Floor_Tile");
            if (bathPanel != null && bathJambS != null)
            {
                Bounds pb = bathPanel.GetComponent<MeshRenderer>().bounds;
                Bounds jb = bathJambS.GetComponent<MeshRenderer>().bounds;
                GameObject pivot = new GameObject("Bath_Door_Pivot");
                pivot.transform.SetParent(bathPanel.transform.parent, true);
                pivot.transform.position = new Vector3(pb.center.x, pb.min.y, jb.center.z);
                bathPanel.transform.SetParent(pivot.transform, true);
                foreach (string childName in new[] { "Bath_Door_FrostStrip", "Bath_Door_Handle" })
                {
                    GameObject ch = FindDescendantExact(worldRoot, childName);
                    if (ch != null) ch.transform.SetParent(pivot.transform, true);
                }

                Vector3 doorOffset = pb.center - pivot.transform.position;
                Vector3 toBath = bathFloorB.center - pivot.transform.position;
                float bestAng = Vector3.Dot(Quaternion.Euler(0f, -80f, 0f) * doorOffset, toBath)
                              >= Vector3.Dot(Quaternion.Euler(0f, 80f, 0f) * doorOffset, toBath) ? -80f : 80f;

                BoxCollider bc = bathPanel.GetComponent<BoxCollider>() ?? bathPanel.AddComponent<BoxCollider>();
                JejuDoorController dc = bathPanel.AddUdonSharpComponent<JejuDoorController>();
                dc.isSlidingDoor = false;
                dc.startOpen = false;
                dc.pivotTransform = pivot.transform;
                dc.closedAngle = 0f;
                dc.openAngle = bestAng;
                dc.doorBlockingColliders = new Collider[] { bc };
                dc.sfxSource = MakeSfxSource("SFX_BathDoor", pb.center, null, false);
                dc.openClip = clipOpen;
                dc.closeClip = clipClose;
                dc.closedInteractionText = "화장실 문 열기";
                dc.openInteractionText = "화장실 문 닫기";
                UdonSharpEditorUtility.CopyProxyToUdon(dc);
                bathDoorPivot = pivot.transform;
            }

            // 2. Korean Layer-1 Exterior Steel Entrance Fire Door (`Entry_SteelDoor_Pivot`)
            entryDoorPivot = null;
            GameObject steelPanel = FindDescendantExact(worldRoot, "Entry_Door_Panel");
            GameObject steelFrameL = FindDescendantExact(worldRoot, "Entry_SteelFrame_L");
            Bounds stoopB = GetLandmarkBounds(worldRoot, "Entry_Ext_Stoop");
            if (steelPanel != null && steelFrameL != null)
            {
                Bounds pb = steelPanel.GetComponent<MeshRenderer>().bounds;
                Bounds fb = steelFrameL.GetComponent<MeshRenderer>().bounds;
                GameObject pivot = new GameObject("Entry_SteelDoor_Pivot");
                pivot.transform.SetParent(steelPanel.transform.parent, true);
                pivot.transform.position = new Vector3(fb.center.x, pb.min.y, pb.center.z);

                List<Transform> moveParts = new List<Transform>();
                foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("Entry_Door_") && t.name != "Entry_Door_Threshold")
                        moveParts.Add(t);
                }
                foreach (Transform mp in moveParts) mp.SetParent(pivot.transform, true);

                Vector3 doorOffset = pb.center - pivot.transform.position;
                Vector3 toStoop = stoopB.center - pivot.transform.position;
                float bestAng = Vector3.Dot(Quaternion.Euler(0f, 82f, 0f) * doorOffset, toStoop)
                              >= Vector3.Dot(Quaternion.Euler(0f, -82f, 0f) * doorOffset, toStoop) ? 82f : -82f;

                BoxCollider bc = steelPanel.GetComponent<BoxCollider>() ?? steelPanel.AddComponent<BoxCollider>();
                JejuDoorController dc = steelPanel.AddUdonSharpComponent<JejuDoorController>();
                dc.isSlidingDoor = false;
                dc.startOpen = false;
                dc.pivotTransform = pivot.transform;
                dc.closedAngle = 0f;
                dc.openAngle = bestAng;
                dc.doorBlockingColliders = new Collider[] { bc };
                dc.sfxSource = MakeSfxSource("SFX_SteelEntryDoor", pb.center, null, false);
                dc.openClip = clipOpen;
                dc.closeClip = clipClose;
                dc.closedInteractionText = "현관 방화문 열기";
                dc.openInteractionText = "현관 방화문 닫기";
                UdonSharpEditorUtility.CopyProxyToUdon(dc);
                entryDoorPivot = pivot.transform;
            }

            // 3. Korean Layer-2 3-Panel Telescoping Sliding Middle Door (`Jungmun_*`)
            Bounds jFrameL = GetLandmarkBounds(worldRoot, "Jungmun_Frame_L");
            Bounds jFrameR = GetLandmarkBounds(worldRoot, "Jungmun_Frame_R");
            Bounds jTop = GetLandmarkBounds(worldRoot, "Jungmun_Frame_Top");
            GameObject jLeadGlass = FindDescendantExact(worldRoot, "Jungmun_Leaf_Lead_Glass");
            GameObject jMidGlass = FindDescendantExact(worldRoot, "Jungmun_Leaf_Mid_Glass");
            if (jLeadGlass != null && jMidGlass != null)
            {
                Bounds midB = GetAggregateBounds(worldRoot, "Jungmun_Leaf_Mid_");
                Bounds leadB = GetAggregateBounds(worldRoot, "Jungmun_Leaf_Lead_");

                GameObject midPivot = new GameObject("Jungmun_Mid_Pivot");
                midPivot.transform.SetParent(jMidGlass.transform.parent, true);
                midPivot.transform.position = midB.center;
                List<Transform> midParts = new List<Transform>();
                foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Jungmun_Leaf_Mid_")) midParts.Add(t);
                foreach (Transform t in midParts) t.SetParent(midPivot.transform, true);

                GameObject leadPivot = new GameObject("Jungmun_Lead_Pivot");
                leadPivot.transform.SetParent(jLeadGlass.transform.parent, true);
                leadPivot.transform.position = leadB.center;
                List<Transform> leadParts = new List<Transform>();
                foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Jungmun_Leaf_Lead_")) leadParts.Add(t);
                foreach (Transform t in leadParts) t.SetParent(leadPivot.transform, true);

                Vector3 leftWorldDir = (jFrameL.center - jFrameR.center);
                leftWorldDir.y = 0f;
                leftWorldDir = leftWorldDir.sqrMagnitude > 0.001f ? leftWorldDir.normalized : Vector3.left;

                Vector3 midLocalSlide = midPivot.transform.parent.InverseTransformVector(leftWorldDir * 0.34f);
                Vector3 leadLocalSlide = leadPivot.transform.parent.InverseTransformVector(leftWorldDir * 0.68f);

                // Dedicated doorway collider enabled only when sliding Jungmun is shut
                GameObject blockGo = new GameObject("Jungmun_Doorway_Collider");
                blockGo.transform.position = new Vector3((jFrameL.center.x + jFrameR.center.x) * 0.5f, 1.05f, jTop.center.z);
                BoxCollider blockCol = blockGo.AddComponent<BoxCollider>();
                blockCol.size = new Vector3(Mathf.Max(0.2f, jTop.size.x - 0.15f), 2.10f, 0.12f);
                blockCol.enabled = false;

                GameObject clickTrigger = new GameObject("Jungmun_InteractTrigger");
                clickTrigger.transform.position = leadB.center;
                BoxCollider clickCol = clickTrigger.AddComponent<BoxCollider>();
                clickCol.isTrigger = true;
                clickCol.size = new Vector3(0.56f, 2.04f, 0.12f);

                JejuDoorController jdc = clickTrigger.AddUdonSharpComponent<JejuDoorController>();
                jdc.isSlidingDoor = true;
                jdc.startOpen = true;
                jdc.slideLeafMid = midPivot.transform;
                jdc.slideLeafLead = leadPivot.transform;
                jdc.midOpenLocalPos = midPivot.transform.localPosition;
                jdc.midClosedLocalPos = midPivot.transform.localPosition + midLocalSlide;
                jdc.leadOpenLocalPos = leadPivot.transform.localPosition;
                jdc.leadClosedLocalPos = leadPivot.transform.localPosition + leadLocalSlide;
                jdc.doorBlockingColliders = new Collider[] { blockCol };
                jdc.sfxSource = MakeSfxSource("SFX_JungmunSlide", jTop.center, null, false);
                jdc.openClip = clipSlide;
                jdc.closeClip = clipSlide;
                jdc.closedInteractionText = "3연동 중문 열기";
                jdc.openInteractionText = "3연동 중문 닫기";
                UdonSharpEditorUtility.CopyProxyToUdon(jdc);
            }

            // 4. Stacked LG WashTower Combo (Spinning Laundry Drum + OLED UI + SFX)
            GameObject washDrum = FindDescendantExact(worldRoot, "WashTower_WashDrum");
            GameObject washUI = FindDescendantExact(worldRoot, "WashTower_UI_Quad");
            if (washDrum != null && washUI != null)
            {
                Bounds db = washDrum.GetComponent<MeshRenderer>().bounds;
                Vector3 drumForward = db.size.x <= db.size.z ? Vector3.right : Vector3.forward;
                GameObject drumPivot = new GameObject("WashTower_DrumPivot");
                drumPivot.transform.SetParent(washDrum.transform.parent, true);
                drumPivot.transform.position = db.center;
                drumPivot.transform.rotation = Quaternion.LookRotation(drumForward, Vector3.up);
                washDrum.transform.SetParent(drumPivot.transform, true);
                foreach (string ln in new[] { "WashTower_LaundryA", "WashTower_LaundryB" })
                {
                    GameObject lgo = FindDescendantExact(worldRoot, ln);
                    if (lgo != null) lgo.transform.SetParent(drumPivot.transform, true);
                }

                Bounds uiB = washUI.GetComponent<MeshRenderer>().bounds;
                GameObject wtInteract = new GameObject("WashTower_Interact");
                wtInteract.transform.position = uiB.center;
                BoxCollider wc = wtInteract.AddComponent<BoxCollider>();
                wc.isTrigger = true;
                wc.size = new Vector3(0.65f, 0.90f, 0.65f);

                JejuWashTowerController wtc = wtInteract.AddUdonSharpComponent<JejuWashTowerController>();
                wtc.washDrumPivot = drumPivot.transform;
                wtc.uiQuadRenderer = washUI.GetComponent<MeshRenderer>();
                wtc.loopAudio = MakeSfxSource("SFX_WashTower_Loop", uiB.center, clipWasher, true);
                wtc.chimeClip = clipChime;
                UdonSharpEditorUtility.CopyProxyToUdon(wtc);
            }

            // 5. Modern Sunflower Rain Shower + Deep Soaking Bathtub with Real Hot Water & Steam
            Bounds rainHeadB = GetLandmarkBounds(worldRoot, "Bath_Shower_RainHead");
            Bounds mixerBarB = GetLandmarkBounds(worldRoot, "Bath_Shower_MixerBar");
            showerSprayPs = CreateBathWaterParticle(
                "Shower_Spray_Particles",
                rainHeadB.center - Vector3.up * 0.04f,
                mats["ParticleRain"],
                new Color(0.78f, 0.90f, 0.98f, 0.56f),
                new Vector2(0.014f, 0.024f),
                3.6f,
                220f,
                new Vector3(0.22f, 0.02f, 0.22f),
                new Vector3(90f, 0f, 0f),
                1.8f);
            showerMistPs = CreateBathWaterParticle(
                "Shower_Mist_Particles",
                new Vector3(rainHeadB.center.x, bathFloorB.max.y + 0.14f, rainHeadB.center.z),
                mats["ParticleMist"],
                new Color(0.88f, 0.94f, 0.98f, 0.18f),
                new Vector2(0.18f, 0.34f),
                0.22f,
                24f,
                new Vector3(0.32f, 0.12f, 0.32f),
                new Vector3(-90f, 0f, 0f),
                -0.08f);

            GameObject showerInteract = new GameObject("Shower_Mixer_Interact");
            showerInteract.transform.position = mixerBarB.center;
            BoxCollider sc = showerInteract.AddComponent<BoxCollider>();
            sc.isTrigger = true;
            sc.size = new Vector3(0.28f, 0.50f, 0.45f);
            JejuBathFixtureController showerCtrl = showerInteract.AddUdonSharpComponent<JejuBathFixtureController>();
            showerCtrl.fixtureMode = 0;
            showerCtrl.primaryWaterParticles = showerSprayPs;
            showerCtrl.secondaryMistOrSteamParticles = showerMistPs;
            showerCtrl.waterAudio = MakeSfxSource("SFX_Shower_Loop", rainHeadB.center, clipShower, true);
            showerCtrl.offPrompt = "해바라기 샤워기 켜기";
            showerCtrl.onPrompt = "해바라기 샤워기 끄기";
            UdonSharpEditorUtility.CopyProxyToUdon(showerCtrl);

            GameObject tubObj = FindDescendantExact(worldRoot, "CC0_Bath_SoakingTub");
            GameObject bathWaterObj = FindDescendantExact(worldRoot, "Bath_Water_Surface");
            bathWaterTf = bathWaterObj != null ? bathWaterObj.transform : null;
            bathWaterMr = bathWaterObj != null ? bathWaterObj.GetComponent<MeshRenderer>() : null;
            Bounds tubB = tubObj != null ? tubObj.GetComponent<MeshRenderer>().bounds : new Bounds(bathFloorB.center, Vector3.one);

            float emptyY = bathWaterTf != null ? bathWaterTf.localPosition.y - 0.28f : -0.05f;
            float fullY = bathWaterTf != null ? bathWaterTf.localPosition.y : 0.36f;

            bathFaucetPs = CreateBathWaterParticle(
                "Bath_Faucet_Stream_Particles",
                new Vector3(tubB.center.x, tubB.max.y - 0.14f, tubB.max.z - 0.34f),
                mats["ParticleRain"],
                new Color(0.76f, 0.92f, 0.98f, 0.62f),
                new Vector2(0.018f, 0.032f),
                2.2f,
                95f,
                new Vector3(0.04f, 0.02f, 0.04f),
                new Vector3(95f, 0f, 0f),
                1.5f);
            bathSteamPs = CreateBathWaterParticle(
                "Bath_WarmSteam_Particles",
                new Vector3(tubB.center.x, tubB.min.y + 0.45f, tubB.center.z),
                mats["ParticleMist"],
                new Color(0.95f, 0.97f, 1.0f, 0.16f),
                new Vector2(0.24f, 0.48f),
                0.28f,
                16f,
                new Vector3(0.45f, 0.08f, 0.95f),
                new Vector3(-90f, 0f, 0f),
                -0.12f);
            var steamMain = bathSteamPs.main;
            steamMain.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);

            GameObject bathInteract = new GameObject("Bathtub_Faucet_Interact");
            bathInteract.transform.position = tubB.center + Vector3.up * 0.25f;
            BoxCollider tubBc = bathInteract.AddComponent<BoxCollider>();
            tubBc.isTrigger = true;
            tubBc.size = new Vector3(0.85f, 0.72f, 1.45f);
            JejuBathFixtureController bathCtrl = bathInteract.AddUdonSharpComponent<JejuBathFixtureController>();
            bathCtrl.fixtureMode = 1;
            bathCtrl.primaryWaterParticles = bathFaucetPs;
            bathCtrl.secondaryMistOrSteamParticles = bathSteamPs;
            bathCtrl.waterSurfaceTransform = bathWaterTf;
            bathCtrl.waterSurfaceRenderer = bathWaterMr;
            bathCtrl.waterEmptyLocalY = emptyY;
            bathCtrl.waterFullLocalY = fullY;
            bathCtrl.waterAudio = MakeSfxSource("SFX_BathFill_Loop", tubB.center, clipBath, true);
            bathCtrl.offPrompt = "욕조 온수 받기";
            bathCtrl.onPrompt = "욕조 물 끄기";
            UdonSharpEditorUtility.CopyProxyToUdon(bathCtrl);

            // 6. Modern Fusion Cafe-Style Panoramic Full-Glass Sliding Terrace Doors (100% clear view even when closed!)
            Bounds tFrameL = GetLandmarkBounds(worldRoot, "Terrace_DoorFrame_L");
            Bounds tFrameR = GetLandmarkBounds(worldRoot, "Terrace_DoorFrame_R");
            Bounds tFrameTop = GetLandmarkBounds(worldRoot, "Terrace_DoorFrame_Top");
            GameObject cMidGlass = FindDescendantExact(worldRoot, "Terrace_CafeDoor_Mid_Glass");
            GameObject cLeadGlass = FindDescendantExact(worldRoot, "Terrace_CafeDoor_Lead_Glass");
            if (cMidGlass != null && cLeadGlass != null)
            {
                Bounds midB = GetAggregateBounds(worldRoot, "Terrace_CafeDoor_Mid_");
                Bounds leadB = GetAggregateBounds(worldRoot, "Terrace_CafeDoor_Lead_");

                GameObject midPivot = new GameObject("Terrace_CafeDoor_Mid_Pivot");
                midPivot.transform.SetParent(cMidGlass.transform.parent, true);
                midPivot.transform.position = midB.center;
                List<Transform> midParts = new List<Transform>();
                foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Terrace_CafeDoor_Mid_")) midParts.Add(t);
                foreach (Transform t in midParts) t.SetParent(midPivot.transform, true);

                GameObject leadPivot = new GameObject("Terrace_CafeDoor_Lead_Pivot");
                leadPivot.transform.SetParent(cLeadGlass.transform.parent, true);
                leadPivot.transform.position = leadB.center;
                List<Transform> leadParts = new List<Transform>();
                foreach (Transform t in worldRoot.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Terrace_CafeDoor_Lead_")) leadParts.Add(t);
                foreach (Transform t in leadParts) t.SetParent(leadPivot.transform, true);

                Vector3 closeWorldDir = (tFrameR.center - tFrameL.center);
                closeWorldDir.y = 0f;
                closeWorldDir = closeWorldDir.sqrMagnitude > 0.001f ? closeWorldDir.normalized : Vector3.right;

                Vector3 midLocalSlide = midPivot.transform.parent.InverseTransformVector(closeWorldDir * 0.74f);
                Vector3 leadLocalSlide = leadPivot.transform.parent.InverseTransformVector(closeWorldDir * 1.48f);

                GameObject blockGo = new GameObject("Terrace_CafeDoor_Collider");
                blockGo.transform.position = new Vector3((tFrameL.center.x + tFrameR.center.x) * 0.5f, 1.06f, tFrameTop.center.z);
                BoxCollider blockCol = blockGo.AddComponent<BoxCollider>();
                blockCol.size = new Vector3(Mathf.Max(0.2f, tFrameTop.size.x - 0.16f), 2.12f, 0.14f);
                blockCol.enabled = false;

                GameObject cafeClick = new GameObject("Terrace_CafeDoor_InteractTrigger");
                cafeClick.transform.position = leadB.center + closeWorldDir * 0.30f;
                BoxCollider cc = cafeClick.AddComponent<BoxCollider>();
                cc.isTrigger = true;
                cc.size = new Vector3(1.10f, 2.04f, 0.30f);

                JejuDoorController cdc = cafeClick.AddUdonSharpComponent<JejuDoorController>();
                cdc.isSlidingDoor = true;
                cdc.startOpen = true;
                cdc.slideLeafMid = midPivot.transform;
                cdc.slideLeafLead = leadPivot.transform;
                cdc.midOpenLocalPos = midPivot.transform.localPosition;
                cdc.midClosedLocalPos = midPivot.transform.localPosition + midLocalSlide;
                cdc.leadOpenLocalPos = leadPivot.transform.localPosition;
                cdc.leadClosedLocalPos = leadPivot.transform.localPosition + leadLocalSlide;
                cdc.doorBlockingColliders = new Collider[] { blockCol };
                cdc.sfxSource = MakeSfxSource("SFX_CafeTerraceDoor", tFrameTop.center, null, false);
                cdc.openClip = clipSlide;
                cdc.closeClip = clipSlide;
                cdc.closedInteractionText = "카페 통유리 창문 열기";
                cdc.openInteractionText = "카페 통유리 창문 닫기";
                UdonSharpEditorUtility.CopyProxyToUdon(cdc);
            }

            // 7. Interactive Sheer Linen Terrace Curtains (smooth draw open/closed)
            GameObject curtL = FindDescendantExact(worldRoot, "Curtain_Left");
            GameObject curtR = FindDescendantExact(worldRoot, "Curtain_Right");
            if (curtL != null && curtR != null)
            {
                Bounds clB = curtL.GetComponent<MeshRenderer>().bounds;
                Bounds crB = curtR.GetComponent<MeshRenderer>().bounds;
                Vector3 leftToRight = (crB.center - clB.center);
                leftToRight.y = 0f;
                leftToRight = leftToRight.sqrMagnitude > 0.001f ? leftToRight.normalized : Vector3.right;

                Vector3 lClosedDelta = curtL.transform.parent.InverseTransformVector(leftToRight * 0.56f);
                Vector3 rClosedDelta = curtR.transform.parent.InverseTransformVector(-leftToRight * 0.56f);

                GameObject curtInteract = new GameObject("Terrace_Curtains_InteractTrigger");
                curtInteract.transform.position = new Vector3(crB.center.x, 1.24f, crB.center.z);
                BoxCollider cuc = curtInteract.AddComponent<BoxCollider>();
                cuc.isTrigger = true;
                cuc.size = new Vector3(0.55f, 1.85f, 0.32f);

                JejuDoorController curtCtrl = curtInteract.AddUdonSharpComponent<JejuDoorController>();
                curtCtrl.isSlidingDoor = true;
                curtCtrl.startOpen = true;
                curtCtrl.alsoScaleLeaves = true;
                curtCtrl.slideLeafMid = curtL.transform;
                curtCtrl.slideLeafLead = curtR.transform;
                curtCtrl.midOpenLocalPos = curtL.transform.localPosition;
                curtCtrl.midClosedLocalPos = curtL.transform.localPosition + lClosedDelta;
                curtCtrl.leadOpenLocalPos = curtR.transform.localPosition;
                curtCtrl.leadClosedLocalPos = curtR.transform.localPosition + rClosedDelta;
                curtCtrl.midOpenLocalScale = curtL.transform.localScale;
                curtCtrl.midClosedLocalScale = new Vector3(curtL.transform.localScale.x * 3.15f, curtL.transform.localScale.y, curtL.transform.localScale.z);
                curtCtrl.leadOpenLocalScale = curtR.transform.localScale;
                curtCtrl.leadClosedLocalScale = new Vector3(curtR.transform.localScale.x * 3.15f, curtR.transform.localScale.y, curtR.transform.localScale.z);
                curtCtrl.sfxSource = MakeSfxSource("SFX_CurtainDraw", tFrameTop.center, null, false);
                curtCtrl.openClip = clipSlide;
                curtCtrl.closeClip = clipSlide;
                curtCtrl.closedInteractionText = "커튼 열기";
                curtCtrl.openInteractionText = "커튼 치기";
                UdonSharpEditorUtility.CopyProxyToUdon(curtCtrl);
            }
        }

        private static void BuildEntryRosterPanel(
            Bounds rosterPanelBounds, Vector3 entryCenter, Font font,
            JejuPlayerRosterController rosterCtrl)
        {
            Vector3 inward = GetWallInwardNormal(rosterPanelBounds, entryCenter);
            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Textures/ui_roster_bg.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BasePath}/Textures/ui_pill_btn.png");
            Texture2D fallbackAvatarTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BasePath}/Textures/avatar_silhouette.png");

            string rtPath = $"{BasePath}/Textures/AvatarProfile_RT.renderTexture";
            RenderTexture portraitRt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (portraitRt == null)
            {
                portraitRt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
                portraitRt.name = "AvatarProfile_RT";
                AssetDatabase.CreateAsset(portraitRt, rtPath);
                AssetDatabase.SaveAssets();
            }

            GameObject profCamObj = new GameObject("AvatarProfile_Camera");
            Camera profCam = profCamObj.AddComponent<Camera>();
            profCam.enabled = false;
            profCam.clearFlags = CameraClearFlags.SolidColor;
            profCam.backgroundColor = new Color(0.16f, 0.14f, 0.12f, 1f);
            profCam.fieldOfView = 27f;
            profCam.nearClipPlane = 0.03f;
            profCam.farClipPlane = 1.6f;
            profCam.cullingMask = (1 << 18);
            profCam.targetTexture = portraitRt;

            GameObject fillLightObj = new GameObject("AvatarProfile_StudioLight");
            fillLightObj.transform.SetParent(profCamObj.transform, false);
            Light fillLight = fillLightObj.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 3.0f;
            fillLight.intensity = 0.85f;
            fillLight.color = new Color(1.0f, 0.96f, 0.90f);
            fillLight.shadows = LightShadows.None;
            fillLight.cullingMask = (1 << 18) | (1 << 9);
            fillLight.enabled = false;

            RenderTexture[] rowRts = new RenderTexture[6];
            for (int r = 0; r < 6; r++)
            {
                string rowRtPath = $"{BasePath}/Textures/AvatarRow_RT_{r}.renderTexture";
                RenderTexture rrt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rowRtPath);
                if (rrt == null)
                {
                    rrt = new RenderTexture(128, 128, 16, RenderTextureFormat.ARGB32);
                    rrt.name = "AvatarRow_RT_" + r;
                    AssetDatabase.CreateAsset(rrt, rowRtPath);
                }
                rowRts[r] = rrt;
            }
            AssetDatabase.SaveAssets();

            GameObject canvasObj = new GameObject("Entry_RosterPanel_Canvas");
            canvasObj.transform.position = rosterPanelBounds.center + inward * 0.018f;
            canvasObj.transform.rotation = Quaternion.LookRotation(-inward, Vector3.up);

            Canvas c = canvasObj.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            Type vrcUiShapeType = FindTypeInAssemblies("VRC.SDK3.Components.VRCUiShape");
            if (vrcUiShapeType != null) canvasObj.AddComponent(vrcUiShapeType);

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1100f, 680f);
            rt.localScale = Vector3.one * 0.00095f;

            Image bg = canvasObj.AddComponent<Image>();
            if (bgSprite != null) { bg.sprite = bgSprite; bg.color = Color.white; }
            else { bg.color = new Color(0.12f, 0.10f, 0.09f, 0.95f); }

            Color creamInk = new Color(0.95f, 0.91f, 0.82f);
            Color goldInk = new Color(0.94f, 0.78f, 0.52f);
            Color slateInk = new Color(0.78f, 0.86f, 0.92f);

            MakeLabel(canvasObj.transform, font, "RosterTitle", "GUEST ROSTER  ·  입실자 현황 & 프로필", new Vector2(-190f, 286f), new Vector2(620f, 44f), 26, FontStyle.Bold, creamInk);
            Text countHeaderTxt = MakeLabel(canvasObj.transform, font, "CountHeader", "접속 중  ·  아바타 얼굴 자동 인식", new Vector2(290f, 286f), new Vector2(460f, 40f), 20, FontStyle.Bold, goldInk);

            // Left Profile Card (Auto-Captured Live Avatar Face Portrait + Platform + Nickname + Eye Height Specs)
            GameObject portObj = new GameObject("ProfilePortraitFrame");
            portObj.transform.SetParent(canvasObj.transform, false);
            RectTransform prt = portObj.AddComponent<RectTransform>();
            prt.anchoredPosition = new Vector2(-295f, 92f);
            prt.sizeDelta = new Vector2(226f, 226f);
            RawImage rawPort = portObj.AddComponent<RawImage>();
            rawPort.texture = fallbackAvatarTex != null ? (Texture)fallbackAvatarTex : portraitRt;

            Text nickTxt = MakeLabel(canvasObj.transform, font, "ProfileNick", "Local Guest", new Vector2(-295f, -54f), new Vector2(360f, 40f), 25, FontStyle.Bold, creamInk);
            Text badgeTxt = MakeLabel(canvasObj.transform, font, "ProfileBadges", "INSTANCE VISITOR · AUTO FACE", new Vector2(-295f, -94f), new Vector2(360f, 30f), 17, FontStyle.Bold, goldInk);
            Text platTxt = MakeLabel(canvasObj.transform, font, "ProfilePlatform", "플랫폼: PC · VR / DESK", new Vector2(-295f, -132f), new Vector2(360f, 30f), 19, FontStyle.Normal, slateInk);
            Text specTxt = MakeLabel(canvasObj.transform, font, "ProfileSpecs", "아바타 신장 · 체류 시간 · AUTO", new Vector2(-295f, -168f), new Vector2(360f, 30f), 18, FontStyle.Normal, new Color(0.80f, 0.88f, 0.78f));

            MakeUdonButton(canvasObj.transform, font, "다음 유저 ▸", new Vector2(-385f, -242f), new Vector2(165f, 52f), new Color(0.25f, 0.36f, 0.44f), rosterCtrl, "NextPlayerProfile", pillSprite);
            MakeUdonButton(canvasObj.transform, font, "내 프로필", new Vector2(-200f, -242f), new Vector2(165f, 52f), new Color(0.45f, 0.35f, 0.23f), rosterCtrl, "SelectMyProfile", pillSprite);

            // Right Connected Player List (6 interactive rows with live mini avatar face thumbnails + page button)
            Text[] rowTexts = new Text[6];
            Image[] rowBgs = new Image[6];
            RawImage[] rowPortraits = new RawImage[6];
            float[] rowYs = { 164f, 100f, 36f, -28f, -92f, -156f };
            for (int r = 0; r < 6; r++)
            {
                string defaultRow = r == 0 ? "[PC · VR]  입실 시 얼굴 프로필 자동 표시" : "";
                Text rTxt = MakeUdonButton(
                    canvasObj.transform, font, defaultRow,
                    new Vector2(205f, rowYs[r]), new Vector2(590f, 52f),
                    new Color(0.22f, 0.19f, 0.16f, r == 0 ? 0.78f : 0.42f),
                    rosterCtrl, "SelectRow" + r, pillSprite);
                rTxt.fontSize = 18;
                rTxt.fontStyle = FontStyle.Normal;
                rTxt.alignment = TextAnchor.MiddleLeft;
                RectTransform lrt = rTxt.GetComponent<RectTransform>();
                lrt.offsetMin = new Vector2(64f, 4f);
                lrt.offsetMax = new Vector2(-12f, -4f);

                // Mini 44x44 live auto-captured avatar face thumbnail inside left side of each row
                GameObject thumbObj = new GameObject("RowThumb_" + r);
                thumbObj.transform.SetParent(rTxt.transform.parent, false);
                RectTransform trt = thumbObj.AddComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.5f);
                trt.anchorMax = new Vector2(0f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(32f, 0f);
                trt.sizeDelta = new Vector2(42f, 42f);
                RawImage rowRaw = thumbObj.AddComponent<RawImage>();
                rowRaw.texture = fallbackAvatarTex != null ? (Texture)fallbackAvatarTex : rowRts[r];
                rowRaw.enabled = (r == 0);

                rowTexts[r] = rTxt;
                rowBgs[r] = rTxt.transform.parent.GetComponent<Image>();
                rowPortraits[r] = rowRaw;
            }

            Text pageTxt = MakeLabel(canvasObj.transform, font, "PageIndicator", "1 / 1", new Vector2(85f, -242f), new Vector2(160f, 44f), 20, FontStyle.Bold, goldInk);
            MakeUdonButton(canvasObj.transform, font, "다음 페이지 ▸", new Vector2(325f, -242f), new Vector2(215f, 52f), new Color(0.27f, 0.40f, 0.33f), rosterCtrl, "NextPage", pillSprite);

            rosterCtrl.countHeaderLabel = countHeaderTxt;
            rosterCtrl.profilePortraitImage = rawPort;
            rosterCtrl.fallbackPortraitTexture = fallbackAvatarTex;
            rosterCtrl.portraitRenderTexture = portraitRt;
            rosterCtrl.profileSnapshotCamera = profCam;
            rosterCtrl.profileFillLight = fillLight;
            rosterCtrl.profileNicknameLabel = nickTxt;
            rosterCtrl.profileBadgesLabel = badgeTxt;
            rosterCtrl.profilePlatformLabel = platTxt;
            rosterCtrl.profileAvatarSpecLabel = specTxt;
            rosterCtrl.rowTextSlots = rowTexts;
            rosterCtrl.rowBackgrounds = rowBgs;
            rosterCtrl.rowPortraitImages = rowPortraits;
            rosterCtrl.rowPortraitRTs = rowRts;
            rosterCtrl.pageIndicatorLabel = pageTxt;
        }

        // =================================================================
        // 6. 2K GPU LIGHTMAPPING, OCCLUSION & 5 VERIFICATION SCREENSHOTS
        // =================================================================
        private static void BakeLightingAndOcclusion()
        {
            LightmapEditorSettings.lightmapper = LightmapEditorSettings.Lightmapper.ProgressiveGPU;
            LightmapEditorSettings.bounces = 3;
            LightmapEditorSettings.bakeResolution = 24f;
            LightmapEditorSettings.maxAtlasSize = 2048;
            LightmapEditorSettings.enableAmbientOcclusion = true;
            LightmapEditorSettings.aoMaxDistance = 0.90f;
            LightmapEditorSettings.directSampleCount = 32;
            LightmapEditorSettings.indirectSampleCount = 128;

            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            Debug.Log("[JejuWorldBuilder] Baking 2K Progressive GPU Lightmaps...");
            Lightmapping.Bake();

            Debug.Log("[JejuWorldBuilder] Computing Static Occlusion Culling...");
            StaticOcclusionCulling.Compute();
        }

        private static void CaptureVerificationRenders(
            GameObject worldRoot,
            Bounds entryBounds, Vector3 loungeCenter, Bounds deckBounds,
            Bounds deskBounds, Bounds workbenchBounds, Bounds mirrorBounds,
            Bounds spawnPanelBounds, Bounds rosterPanelBounds,
            Bounds projBounds, Bounds bathBounds, Bounds pcTowerBounds,
            Material skyMat, Material[] outdoorMats, Material villageWinMat,
            Light sunComfort, Light sunHighSpec, GameObject[] filterVolumes,
            ParticleSystem rainPs, ParticleSystem rainMistPs, ParticleSystem snowPs,
            ParticleSystem fireflyPs, ParticleSystem petalPs, GameObject rainOverlay,
            Transform bathDoorPivot, Transform bathWaterTf, MeshRenderer bathWaterMr,
            ParticleSystem showerSprayPs, ParticleSystem showerMistPs,
            ParticleSystem bathFaucetPs, ParticleSystem bathSteamPs)
        {
            Directory.CreateDirectory(ArtifactDir);
            GameObject capCamObj = new GameObject("Temp_VerifyCamera");
            Camera capCam = capCamObj.AddComponent<Camera>();
            capCam.fieldOfView = 58f;
            capCam.nearClipPlane = 0.03f;
            capCam.farClipPlane = 420f;
            capCam.clearFlags = CameraClearFlags.Skybox;

            PostProcessLayer ppl = capCamObj.AddComponent<PostProcessLayer>();
            PostProcessResources ppRes = AssetDatabase.LoadAssetAtPath<PostProcessResources>(
                "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
            if (ppRes == null) Debug.LogWarning("[JejuWorldBuilder] PostProcessResources.asset not found!");
            if (ppRes != null) ppl.Init(ppRes);
            ppl.volumeTrigger = capCamObj.transform;
            ppl.volumeLayer = ~0;
            ppl.antialiasingMode = PostProcessLayer.Antialiasing.None;
            ppl.enabled = false;
            ppl.enabled = true;

            void SetFilterMode(int filterIdx)
            {
                bool useHi = filterIdx > 0;
                for (int fi = 0; fi < filterVolumes.Length; fi++)
                {
                    if (filterVolumes[fi] != null) filterVolumes[fi].SetActive(filterIdx == (fi + 1));
                }
                sunComfort.gameObject.SetActive(!useHi);
                sunHighSpec.gameObject.SetActive(useHi);
            }

            void PrepParticles(bool rainOn, bool snowOn, bool fireflyOn, bool petalOn)
            {
                void Sim(ParticleSystem ps, bool on, float sec)
                {
                    if (ps == null) return;
                    if (on) ps.Simulate(sec, true, true);
                    else { ps.Clear(true); ps.Stop(true); }
                }
                Sim(rainPs, rainOn, 1.5f);
                Sim(rainMistPs, rainOn, 2.0f);
                Sim(snowPs, snowOn, 3.5f);
                Sim(fireflyPs, fireflyOn, 3.5f);
                Sim(petalPs, petalOn, 3.0f);
                foreach (string rn in new[] { "Eaves_Rain_DripCurtain", "Eaves_Rain_SplashBounce" })
                {
                    GameObject eg = GameObject.Find(rn);
                    if (eg != null) Sim(eg.GetComponent<ParticleSystem>(), rainOn, 1.2f);
                }
                GameObject esGo = GameObject.Find("Eaves_Snow_DriftFlakes");
                if (esGo != null) Sim(esGo.GetComponent<ParticleSystem>(), snowOn, 2.4f);
                GameObject iceGo = FindDescendantExact(worldRoot, "Veranda_Eaves_Icicles");
                if (iceGo != null) iceGo.SetActive(snowOn);
            }

            void PrepBathDemo(bool active)
            {
                if (bathDoorPivot != null)
                {
                    bathDoorPivot.localRotation = active ? Quaternion.Euler(0f, -80f, 0f) : Quaternion.identity;
                }
                if (bathWaterMr != null) bathWaterMr.enabled = active;
                void SimBath(ParticleSystem ps, float sec)
                {
                    if (ps == null) return;
                    if (active) ps.Simulate(sec, true, true);
                    else { ps.Clear(true); ps.Stop(true); }
                }
                SimBath(showerSprayPs, 0.8f);
                SimBath(showerMistPs, 1.2f);
                SimBath(bathFaucetPs, 0.8f);
                SimBath(bathSteamPs, 2.2f);
            }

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

            Vector3 deckOut = GetDeckOutward(deckBounds, loungeCenter);
            Vector3 deckSide = Vector3.Cross(Vector3.up, deckOut).normalized;
            Vector3 heroPos = new Vector3(loungeCenter.x, 1.50f, loungeCenter.z) - deckOut * 2.05f - deckSide * 1.45f;
            Vector3 heroTarget = new Vector3(deckBounds.center.x - 0.10f, loungeCenter.y + 1.25f, deckBounds.center.z - 0.25f);

            // Temporarily hide unpopulated Edit-Mode VRCMirror_LQ quad during static Editor camera capture so reflective Mat_MirrorGlass shows instead of a flat white box (restored active at end for VRChat!)
            GameObject activeMainMirror = GameObject.Find("VRCMirror_LQ");
            bool mainMirrorWasActive = activeMainMirror != null && activeMainMirror.activeSelf;
            if (mainMirrorWasActive) activeMainMirror.SetActive(false);

            // Pre-warm distant coastal wave surf mist & breakwater spray for screenshot capture
            foreach (string cName in new[] { "Coastal_WaveSurf_Mist", "Coastal_Breakwater_Spray" })
            {
                GameObject cGo = GameObject.Find(cName);
                ParticleSystem cPs = cGo != null ? cGo.GetComponent<ParticleSystem>() : null;
                if (cPs != null)
                {
                    cPs.Simulate(4.2f, true, true);
                    cPs.Play();
                }
            }

            // 1. Sunset Eye-Comfort Default (Wide Spacious Open Carpet Living Room + Kitchen Island + Cafe Glass Doors + 2F Bunk Loft!)
            ApplyPresetToMaterialForCapture(skyMat, outdoorMats, villageWinMat, sunComfort, sunHighSpec, 17.80f, 0f, 0f);
            SetFilterMode(0);
            rainOverlay.SetActive(false);
            PrepParticles(false, false, false, true);
            PrepBathDemo(false);
            Snap(heroPos, heroTarget, "unity_01_sunset_interior.png");

            // 2. South Feature Wall (Open Bathroom glimpse + Botanical + QvPen + TV + Full-Height Mirror + Dedicated Mirror Menu + AC, Film Filter)
            SetFilterMode(1);
            PrepBathDemo(true);
            Vector3 southInward = GetWallInwardNormal(projBounds, loungeCenter);
            Vector3 towardBath = Vector3.ProjectOnPlane(bathBounds.center - projBounds.center, southInward);
            towardBath = towardBath.sqrMagnitude > 0.001f ? towardBath.normalized : Vector3.Cross(Vector3.up, southInward).normalized;
            Vector3 featureCamPos = new Vector3(projBounds.center.x, 1.48f, projBounds.center.z)
                + southInward * 3.95f - towardBath * 0.10f;
            Vector3 featureTarget = new Vector3(projBounds.center.x, 1.44f, projBounds.center.z) - towardBath * 0.10f;
            Snap(featureCamPos, featureTarget, "unity_02_sunset_highspec_photo.png");

            // 3. Rainy Twilight Terrace (BlueHour Filter + Outdoor Rain + Damp Deck & Stone Wall + Scenic Terrace Mirror + Rich Village & Lush Trees)
            PrepBathDemo(false);
            ApplyPresetToMaterialForCapture(skyMat, outdoorMats, villageWinMat, sunComfort, sunHighSpec, 19.60f, 0.94f, 0f);
            SetFilterMode(3);
            PrepParticles(true, false, false, false);
            float innerHalf = Mathf.Min(deckBounds.extents.x, deckBounds.extents.z) - 0.22f;
            Vector3 terrCamPos = new Vector3(deckBounds.center.x, deckBounds.max.y + 1.50f, deckBounds.center.z)
                - deckOut * (innerHalf * 0.95f) - deckSide * 1.10f;
            Vector3 terrTarget = new Vector3(deckBounds.center.x, deckBounds.max.y + 0.78f, deckBounds.center.z)
                + deckOut * 4.2f + deckSide * 1.15f;
            Snap(terrCamPos, terrTarget, "unity_03_rainy_night_terrace.png");

            // 4. NW PC/VR Alcove Detail (Matte Black Mesh Herman Miller Flagship Chair + Dual Monitors + RTX 4090 PC + Modded Quest 3 + 4-Drawer Toolbox)
            ApplyPresetToMaterialForCapture(skyMat, outdoorMats, villageWinMat, sunComfort, sunHighSpec, 17.80f, 0f, 0f);
            SetFilterMode(1);
            PrepParticles(false, false, false, false);
            Vector3 deskInward = GetWallInwardNormal(deskBounds, loungeCenter);
            Vector3 towardEntryAlongDesk = Vector3.ProjectOnPlane(entryBounds.center - deskBounds.center, deskInward).normalized;
            Vector3 vrCamPos = deskBounds.center + deskInward * 1.52f + towardEntryAlongDesk * 1.04f + Vector3.up * 0.56f;
            Snap(vrCamPos, deskBounds.center + Vector3.up * 0.14f, "unity_04_vr_desk_detail.png");

            // 5. Cozy Smoked-Walnut/Hanji/Brass MENU Panel Close-Up inside Shoe Cabinet Alcove
            SetFilterMode(0);
            Vector3 spInward = GetWallInwardNormal(spawnPanelBounds, entryBounds.center);
            Snap(spawnPanelBounds.center + spInward * 0.96f + Vector3.up * 0.02f, spawnPanelBounds.center + Vector3.up * 0.02f, "unity_05_spawn_panel.png");

            // 6. Maker Workbench Detail (V-Shaped Touch Pro Charging Dock + ESD Mat + DIY SlimeVR + Multimeter + Bambu Lab X1C/AMS + Coupang/Amazon Parcels!)
            Vector3 wbInward = GetWallInwardNormal(workbenchBounds, loungeCenter);
            Vector3 towardLoungeAlongWb = Vector3.ProjectOnPlane(loungeCenter - workbenchBounds.center, wbInward).normalized;
            Vector3 wbCamPos = workbenchBounds.center + wbInward * 1.72f + towardLoungeAlongWb * 0.35f + Vector3.up * 0.48f;
            Snap(wbCamPos, workbenchBounds.center - Vector3.up * 0.06f, "unity_06_maker_workbench.png");

            // 7. Under-Desk PC Building Simulator RTX 4090 Tower Close-Up
            Vector3 pcGlassCenter = pcTowerBounds.center + towardEntryAlongDesk * 0.11f;
            Vector3 pcCamPos = pcGlassCenter + deskInward * 0.44f + towardEntryAlongDesk * 0.68f + Vector3.up * 0.04f;
            Snap(pcCamPos, pcGlassCenter - Vector3.up * 0.01f, "unity_07_pc_tower_detail.png");

            // 8. Clear Starry Milky Way Night Terrace (Dreamy Filter + Glowing Outdoor Fireflies + Scenic Terrace Mirror + Village & Trees)
            ApplyPresetToMaterialForCapture(skyMat, outdoorMats, villageWinMat, sunComfort, sunHighSpec, 22.60f, 0f, 0f);
            SetFilterMode(2);
            PrepParticles(false, false, true, false);
            Vector3 starryCamPos = new Vector3(deckBounds.center.x, deckBounds.max.y + 1.48f, deckBounds.center.z)
                - deckOut * (innerHalf * 0.95f) - deckSide * 1.15f;
            Vector3 starryTarget = new Vector3(deckBounds.center.x, deckBounds.max.y + 1.25f, deckBounds.center.z)
                + deckOut * 5.2f + deckSide * 0.85f;
            Snap(starryCamPos, starryTarget, "unity_08_starry_night_fireflies.png");

            // 9. Snowy Coastal Twilight Terrace (BlueHour Filter + Swirling Outdoor Snow + Snowdrifts Outdoors + Scenic Terrace Mirror)
            ApplyPresetToMaterialForCapture(skyMat, outdoorMats, villageWinMat, sunComfort, sunHighSpec, 18.40f, 0f, 0.92f);
            SetFilterMode(3);
            PrepParticles(false, true, false, false);
            Snap(terrCamPos, terrTarget, "unity_09_snowy_twilight_terrace.png");

            // 10. Luxury Bathroom (Open Hinged Door + Fixed Clerestory Window + Sunflower Rain Shower + Steaming 1.7m Soaking Tub)
            ApplyPresetToMaterialForCapture(skyMat, outdoorMats, villageWinMat, sunComfort, sunHighSpec, 17.80f, 0f, 0f);
            SetFilterMode(1);
            PrepParticles(false, false, false, false);
            PrepBathDemo(true);
            Vector3 bathDoorPos = bathDoorPivot != null ? bathDoorPivot.position : (bathBounds.center - southInward * 0.8f);
            Vector3 bathCamPos = new Vector3(bathDoorPos.x - 0.15f, 1.50f, bathBounds.center.z);
            Snap(bathCamPos, bathBounds.center + Vector3.up * 1.12f + (bathBounds.center - loungeCenter).normalized * 0.35f, "unity_10_bathroom_detail.png");
            PrepBathDemo(false);

            // 11. Korean Double-Door Entryway + Spawn + Connected Player Roster & Profile Board (clean straight-on frame!)
            SetFilterMode(0);
            Vector3 rpInward = GetWallInwardNormal(rosterPanelBounds, entryBounds.center);
            Vector3 rosterCamPos = rosterPanelBounds.center + rpInward * 1.16f + Vector3.up * 0.02f;
            Snap(rosterCamPos, rosterPanelBounds.center + Vector3.up * 0.01f, "unity_11_entryway_roster.png");

            // 12. Stacked LG WashTower Combo + Kitchen Island + Spacious Expanded Living Corridor
            Bounds wtBounds = GetLandmarkBounds(worldRoot, "WashTower_LowerBody");
            Vector3 wtInward = GetWallInwardNormal(wtBounds, loungeCenter);
            Vector3 wtCamPos = wtBounds.center + wtInward * 2.55f + Vector3.up * 0.72f - deckOut * 0.75f;
            Snap(wtCamPos, wtBounds.center + Vector3.up * 0.56f - deckOut * 0.35f, "unity_12_washtower_lounge.png");

            PrepParticles(false, false, false, false);
            if (mainMirrorWasActive && activeMainMirror != null) activeMainMirror.SetActive(true);
            UnityEngine.Object.DestroyImmediate(capCamObj);
        }

        private static Vector3 GetWallInwardNormal(Bounds b, Vector3 roomCenter)
        {
            if (b.size.x <= b.size.z)
                return roomCenter.x >= b.center.x ? Vector3.right : Vector3.left;
            return roomCenter.z >= b.center.z ? Vector3.forward : Vector3.back;
        }

        private static void ApplyPresetToMaterialForCapture(
            Material skyMat, Material[] outdoorMats, Material villageWinMat,
            Light sunComfort, Light sunHighSpec,
            float gameHour, float rainAmt, float snowAmt)
        {
            float precip = Mathf.Clamp01(rainAmt + snowAmt);
            float overcast = Mathf.Clamp01(Mathf.Pow(precip, 0.72f) * 0.94f);
            float snowTint = precip > 0.02f ? Mathf.Clamp01(snowAmt / precip) : 0f;

            float dawnGlow = Mathf.Exp(-Mathf.Pow((gameHour - 6.30f) / 1.15f, 2f));
            float duskGlow = Mathf.Exp(-Mathf.Pow((gameHour - 18.00f) / 1.35f, 2f));
            float sunsetW = Mathf.Clamp01(Mathf.Max(dawnGlow, duskGlow) * 1.12f);

            float eveningFall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18.55f, 20.30f, gameHour));
            float morningLift = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.80f, 6.60f, gameHour));
            float nightW = Mathf.Clamp01(gameHour >= 12f ? eveningFall : morningLift);

            float elevRad = (gameHour - 6.0f) / 12.6f * Mathf.PI;
            bool isDayArc = gameHour >= 5.5f && gameHour <= 18.8f;
            float sunElevDeg = isDayArc
                ? Mathf.Lerp(6f, 54f, Mathf.Clamp01(Mathf.Sin(elevRad)))
                : Mathf.Lerp(18f, 38f, Mathf.Sin(Mathf.Clamp01((gameHour > 18.8f ? (gameHour - 18.8f) : (gameHour + 5.2f)) / 10.7f) * Mathf.PI));
            float sunAzimDeg = isDayArc
                ? Mathf.Lerp(112f, 212f, Mathf.InverseLerp(5.5f, 18.8f, gameHour))
                : Mathf.Lerp(160f, 225f, Mathf.Clamp01((gameHour > 18.8f ? (gameHour - 18.8f) : (gameHour + 5.2f)) / 10.7f));

            Quaternion celRot = Quaternion.Euler(sunElevDeg, sunAzimDeg, 0f);
            Vector3 toLight = -(celRot * Vector3.forward);

            Color celCol = Color.Lerp(new Color(1.0f, 0.94f, 0.84f), new Color(1.0f, 0.70f, 0.44f), sunsetW);
            celCol = Color.Lerp(celCol, new Color(0.58f, 0.72f, 0.96f), nightW);
            celCol = Color.Lerp(celCol, Color.Lerp(new Color(0.56f, 0.68f, 0.78f), new Color(0.76f, 0.82f, 0.92f), snowTint), overcast * 0.82f);

            float baseSunInt = isDayArc ? Mathf.Lerp(0.84f, 0.66f, sunsetW) : 0.22f;
            baseSunInt = Mathf.Lerp(baseSunInt, isDayArc ? 0.24f : 0.14f, overcast);
            sunComfort.transform.rotation = celRot;
            sunComfort.color = celCol;
            sunComfort.intensity = baseSunInt;
            sunHighSpec.transform.rotation = celRot;
            sunHighSpec.color = celCol;
            sunHighSpec.intensity = baseSunInt * 1.10f;

            Color zenithCol = Color.Lerp(new Color(0.20f, 0.46f, 0.82f), new Color(0.16f, 0.20f, 0.42f), sunsetW);
            zenithCol = Color.Lerp(zenithCol, new Color(0.03f, 0.05f, 0.14f), nightW);
            Color horizonCol = Color.Lerp(new Color(0.76f, 0.88f, 0.96f), new Color(0.92f, 0.54f, 0.34f), sunsetW);
            horizonCol = Color.Lerp(horizonCol, new Color(0.10f, 0.16f, 0.30f), nightW);

            if (skyMat != null)
            {
                skyMat.SetColor("_ZenithColor", zenithCol);
                skyMat.SetColor("_HorizonColor", horizonCol);
                skyMat.SetColor("_GroundColor", Color.Lerp(new Color(0.18f, 0.20f, 0.22f), new Color(0.04f, 0.05f, 0.08f), nightW));
                skyMat.SetColor("_SunColor", celCol);
                skyMat.SetVector("_SunDir", new Vector4(toLight.x, toLight.y, toLight.z, 0f));
                skyMat.SetFloat("_StarIntensity", Mathf.Clamp01(nightW * (1f - overcast * 0.92f)));
                skyMat.SetFloat("_CloudCoverage", Mathf.Clamp01(0.38f + overcast * 0.45f));
                skyMat.SetFloat("_SunsetWeight", sunsetW);
                skyMat.SetFloat("_NightWeight", nightW);
                skyMat.SetFloat("_OvercastWeight", overcast);
                skyMat.SetFloat("_SnowTint", snowTint);
                skyMat.SetFloat("_Exposure", 0.88f);
                RenderSettings.skybox = skyMat;
            }

            Color ambCol = Color.Lerp(new Color(0.42f, 0.44f, 0.46f), new Color(0.34f, 0.30f, 0.31f), sunsetW);
            ambCol = Color.Lerp(ambCol, new Color(0.11f, 0.14f, 0.21f), nightW);
            Color stormAmb = Color.Lerp(new Color(0.16f, 0.21f, 0.27f), new Color(0.28f, 0.31f, 0.38f), snowTint) * Mathf.Lerp(1.0f, 0.48f, nightW);
            ambCol = Color.Lerp(ambCol, stormAmb, overcast * 0.85f);
            RenderSettings.ambientLight = ambCol;

            Color fogCol = Color.Lerp(new Color(0.68f, 0.80f, 0.90f), new Color(0.74f, 0.54f, 0.42f), sunsetW);
            fogCol = Color.Lerp(fogCol, new Color(0.08f, 0.12f, 0.20f), nightW);
            fogCol = Color.Lerp(fogCol, Color.Lerp(new Color(0.12f, 0.18f, 0.24f), new Color(0.44f, 0.49f, 0.56f), snowTint) * Mathf.Lerp(1.0f, 0.42f, nightW), overcast);
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = Mathf.Lerp(0.0022f, 0.0068f, overcast);

            if (outdoorMats != null)
            {
                Color skyGlow = Color.Lerp(horizonCol, stormAmb * 1.35f, overcast);
                float wet = Mathf.Clamp01(Mathf.Max(rainAmt * 0.95f, snowAmt * 0.24f));
                float snow = Mathf.Clamp01(snowAmt * 0.94f);
                foreach (Material om in outdoorMats)
                {
                    if (om == null) continue;
                    om.SetFloat("_Wetness", wet);
                    om.SetFloat("_SnowAmount", snow);
                    om.SetFloat("_RainIntensity", rainAmt);
                    om.SetColor("_SkyTint", skyGlow);
                }
            }

            if (villageWinMat != null)
            {
                float villageGlow = Mathf.Clamp01(sunsetW * 0.65f + nightW * 0.92f + overcast * 0.45f) * 0.95f;
                villageWinMat.SetColor("_EmissionColor", new Color(1.0f, 0.52f, 0.14f) * villageGlow);
            }

            // Night fishing fleet lamps (갈치잡이 집어등) + water starlight reflections: dim by day, luminous at dusk/night
            float fleetGlow = Mathf.Clamp01(0.04f + sunsetW * 0.50f + nightW * 0.96f);
            Material lampWarm = AssetDatabase.LoadAssetAtPath<Material>($"{BasePath}/Materials/Mat_FishingLampWarm.mat");
            if (lampWarm != null)
            {
                lampWarm.SetInt("_UseEmission", 1);
                lampWarm.SetColor("_EmissionColor", new Color(1.0f, 0.88f, 0.60f) * (2.8f * fleetGlow));
                EditorUtility.SetDirty(lampWarm);
            }
            Material lampCool = AssetDatabase.LoadAssetAtPath<Material>($"{BasePath}/Materials/Mat_FishingLampCool.mat");
            if (lampCool != null)
            {
                lampCool.SetInt("_UseEmission", 1);
                lampCool.SetColor("_EmissionColor", new Color(0.82f, 0.95f, 1.0f) * (3.0f * fleetGlow));
                EditorUtility.SetDirty(lampCool);
            }
            Material boatReflect = AssetDatabase.LoadAssetAtPath<Material>($"{BasePath}/Materials/Mat_BoatWaterReflect.mat");
            if (boatReflect != null)
            {
                float reflectGlow = fleetGlow * (1f - overcast * 0.35f);
                boatReflect.SetFloat("_Intensity", 1.85f * reflectGlow);
                EditorUtility.SetDirty(boatReflect);
            }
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
