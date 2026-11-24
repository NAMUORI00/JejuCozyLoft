using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    /// <summary>
    /// Controls Rust-style globally synchronized game time (sunrise/sunset/starry night cycle),
    /// non-uniform seeded global weather (Clear / Rain / Snow with organic surface wetness & snow inertia),
    /// outdoor weather shader parameters, 6 atmospheric particle layers, interior lamps, and spatial audio.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuTimeWeatherController : UdonSharpBehaviour
    {
        [Header("Core References")]
        public Material skyboxMaterial;
        public Light sunLightComfort;
        public Light sunLightHighSpec;
        public GameObject rainWindowOverlay;
        public Material villageWindowMaterial;
        public Material fishingLampWarmMaterial;
        public Material fishingLampCoolMaterial;
        public Material boatReflectMaterial;
        public Transform[] nightFleetBoats;
        public Vector3[] nightFleetBasePositions;
        public Transform[] windTurbineRotors;

        [Header("Weather Particle Layers (11 Layers incl. Eaves Rain/Snow)")]
        public ParticleSystem rainParticles;
        public ParticleSystem rainSplashParticles;
        public ParticleSystem snowParticles;
        public ParticleSystem dustMotesParticles;
        public ParticleSystem firefliesParticles;
        public ParticleSystem breezePetalsParticles;
        public ParticleSystem coastalSurfMistParticles;
        public ParticleSystem breakwaterSprayParticles;
        public ParticleSystem eavesRainDripParticles;
        public ParticleSystem eavesRainSplashParticles;
        public ParticleSystem eavesSnowDriftParticles;
        public GameObject eavesSnowIciclesObj;
        public Material coastalSprayMaterial;

        [Header("Exterior Dynamic Weather Materials")]
        public Material[] outdoorWeatherMaterials;

        [Header("Interior Lamps (Driven by Comfort Brightness + Time)")]
        public Light[] interiorLights;
        public Material[] hanjiGlowMaterials;
        public GameObject fairyLightsRoot;

        [Header("Audio Sources")]
        public AudioSource rainAudio;
        public AudioSource cricketsAudio;
        public AudioSource breezeAudio;
        public AudioSource oceanWavesAudio;

        [Header("UI Readout")]
        public Text statusLabel;
        public Text clockLabel;
        public Text weatherButtonLabel;

        [Header("Rust-Style Global Time & Weather Config")]
        public float dayLengthSeconds = 1800f; // 30 real minutes = 24h game day
        public bool globalTimeMode = true;
        public float manualGameHour = 17.75f;
        // 0 = 자동 글로벌, 1 = 맑음, 2 = 비, 3 = 눈
        public int weatherOverride = 0;

        private float _brightnessMultiplier = 0.85f;
        private bool _interiorLampsOn = true;
        private float _rainVolumeScale = 0.65f;
        private float _natureVolumeScale = 0.60f;

        private float _tickTimer = 0f;
        private float _smoothRain = 0f;
        private float _smoothSnow = 0f;
        private float _surfaceWetness = 0f;
        private float _snowAccumulation = 0f;
        private int _lastMinuteInt = -1;
        private float[] _turbineAngles;
        private float[] _turbineSpeeds;

        private void Start()
        {
            double nowSec = GetSyncedSeconds();
            InitWindTurbines(nowSec);
            SimulateInitialInertia(nowSec);
            EvaluateCycleAndApply(nowSec, 0.15f, true);
        }

        private void Update()
        {
            double nowSec = GetSyncedSeconds();
            UpdateWindTurbines(nowSec, Time.deltaTime);
            _tickTimer += Time.deltaTime;
            if (_tickTimer >= 0.15f)
            {
                float dt = _tickTimer;
                _tickTimer = 0f;
                EvaluateCycleAndApply(nowSec, dt, false);
            }
        }

        public void SetGlobalTime()
        {
            globalTimeMode = true;
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void SetPresetDay()
        {
            globalTimeMode = false;
            manualGameHour = 13.25f;
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void SetPresetSunset()
        {
            globalTimeMode = false;
            manualGameHour = 17.80f;
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void SetPresetNight()
        {
            globalTimeMode = false;
            manualGameHour = 22.60f;
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        // Backward-compatible event aliases
        public void SetAutoKst() { SetGlobalTime(); }
        public void SetPresetAfternoon() { SetPresetDay(); }
        public void SetPresetClearNight() { SetPresetNight(); }
        public void SetPresetRainyNight()
        {
            globalTimeMode = false;
            manualGameHour = 20.40f;
            weatherOverride = 2;
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void CycleWeatherMode()
        {
            weatherOverride = (weatherOverride + 1) % 4;
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void SetBrightnessMultiplier(float mult)
        {
            _brightnessMultiplier = Mathf.Clamp(mult, 0.30f, 1.25f);
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.02f, true);
        }

        public void SetInteriorLampsEnabled(bool enabled)
        {
            _interiorLampsOn = enabled;
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.02f, true);
        }

        public void SetAmbientScales(float rainScale, float natureScale)
        {
            _rainVolumeScale = Mathf.Clamp01(rainScale);
            _natureVolumeScale = Mathf.Clamp01(natureScale);
            ApplyAudioMix(_smoothRain, _smoothSnow, ComputeGameHour(GetSyncedSeconds()), 0.5f);
        }

        public void ApplyEnvironment()
        {
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        private double GetSyncedSeconds()
        {
            double s = Networking.GetServerTimeInSeconds();
            if (s <= 1.0) s = (double)Time.time;
            return s;
        }

        private float PhaseRadians(double t, double periodSec)
        {
            double cycles = Math.Floor(t / periodSec);
            double frac = (t - cycles * periodSec) / periodSec;
            return (float)(frac * 6.28318530718);
        }

        private float ComputeGameHour(double serverSec)
        {
            if (!globalTimeMode) return manualGameHour;
            double period = dayLengthSeconds > 60f ? (double)dayLengthSeconds : 1800.0;
            double cycles = Math.Floor(serverSec / period);
            double frac = (serverSec - cycles * period) / period;
            float hr = (float)(frac * 24.0) + 17.2f;
            if (hr >= 24f) hr -= 24f;
            if (hr < 0f) hr += 24f;
            return hr;
        }

        private void EvaluateWeatherField(
            double serverSec,
            out float rainTarget, out float snowTarget,
            out float gust, out float cloudWobble)
        {
            // Non-uniform incommensurate-wave synced weather field (avoid predictable repeating timers)
            float sig =
                0.48f * Mathf.Sin(PhaseRadians(serverSec, 417.0)) +
                0.34f * Mathf.Sin(PhaseRadians(serverSec + 113.0, 739.0)) +
                0.18f * Mathf.Sin(PhaseRadians(serverSec + 271.0, 1291.0));

            float coldFront =
                0.62f * Mathf.Sin(PhaseRadians(serverSec + 41.0, 1933.0)) +
                0.38f * Mathf.Sin(PhaseRadians(serverSec + 503.0, 3119.0));

            float g1 = PhaseRadians(serverSec, 19.0);
            float g2 = PhaseRadians(serverSec + 7.0, 43.0);
            float g3 = PhaseRadians(serverSec + 23.0, 97.0);
            gust = Mathf.Clamp01(0.50f + 0.30f * Mathf.Sin(g1) + 0.20f * Mathf.Cos(g2));
            cloudWobble = Mathf.Clamp01(0.50f + 0.30f * Mathf.Sin(g2) + 0.20f * Mathf.Cos(g3));

            rainTarget = 0f;
            snowTarget = 0f;

            if (weatherOverride == 1)
            {
                return;
            }
            if (weatherOverride == 2)
            {
                rainTarget = 0.72f + 0.28f * gust;
                return;
            }
            if (weatherOverride == 3)
            {
                snowTarget = 0.72f + 0.28f * gust;
                return;
            }

            float stormStrength = Mathf.InverseLerp(0.24f, 0.54f, sig);
            if (stormStrength > 0.001f)
            {
                float snowRatio = Mathf.InverseLerp(0.06f, -0.34f, coldFront);
                rainTarget = stormStrength * (1f - snowRatio);
                snowTarget = stormStrength * snowRatio;
            }
        }

        private void SimulateInitialInertia(double nowSec)
        {
            _surfaceWetness = 0f;
            _snowAccumulation = 0f;
            float r, s, g, cw;
            for (int step = 18; step >= 0; step--)
            {
                double tSample = nowSec - (double)step * 5.0;
                EvaluateWeatherField(tSample, out r, out s, out g, out cw);
                StepSurfaceInertia(r, s, 5.0f);
                _smoothRain = r;
                _smoothSnow = s;
            }
        }

        private void StepSurfaceInertia(float r, float s, float dt)
        {
            float wetTarget = Mathf.Clamp01(Mathf.Max(r * 1.12f, s * 0.26f));
            if (wetTarget > _surfaceWetness)
            {
                _surfaceWetness = Mathf.Min(wetTarget, _surfaceWetness + 0.085f * dt);
            }
            else
            {
                // Melted snow leaves ground gently damp until clear & dry
                float dampFloor = _snowAccumulation * 0.22f;
                float target = Mathf.Max(wetTarget, dampFloor);
                _surfaceWetness = Mathf.Max(target, _surfaceWetness - 0.016f * dt);
            }

            if (s > 0.12f)
            {
                _snowAccumulation = Mathf.Min(Mathf.Clamp01(0.35f + s * 0.70f), _snowAccumulation + (0.025f + 0.025f * s) * dt);
            }
            else
            {
                float meltRate = 0.015f + r * 0.035f;
                _snowAccumulation = Mathf.Max(0f, _snowAccumulation - meltRate * dt);
            }
        }

        private void EvaluateCycleAndApply(double serverSec, float dt, bool forceClock)
        {
            float gameHour = ComputeGameHour(serverSec);

            float rainTarget, snowTarget, gust, cloudWobble;
            EvaluateWeatherField(serverSec, out rainTarget, out snowTarget, out gust, out cloudWobble);

            float blendStep = Mathf.Clamp01(dt * 0.65f);
            _smoothRain = Mathf.Lerp(_smoothRain, rainTarget, blendStep);
            _smoothSnow = Mathf.Lerp(_smoothSnow, snowTarget, blendStep);
            StepSurfaceInertia(_smoothRain, _smoothSnow, dt);

            float precip = Mathf.Clamp01(_smoothRain + _smoothSnow);
            float overcast = Mathf.Clamp01(Mathf.Pow(precip, 0.72f) * 0.94f + cloudWobble * 0.06f * precip);
            float snowTint = precip > 0.02f ? Mathf.Clamp01(_smoothSnow / precip) : 0f;

            // Smooth Sunrise/Noon/Sunset/Night Weights & Solar Orbit
            float dawnGlow = Mathf.Exp(-Mathf.Pow((gameHour - 6.30f) / 1.15f, 2f));
            float duskGlow = Mathf.Exp(-Mathf.Pow((gameHour - 18.00f) / 1.35f, 2f));
            float sunsetW = Mathf.Clamp01(Mathf.Max(dawnGlow, duskGlow) * 1.12f);

            float eveningFall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18.55f, 20.30f, gameHour));
            float morningLift = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.80f, 6.60f, gameHour));
            float nightW = gameHour >= 12f ? eveningFall : morningLift;
            nightW = Mathf.Clamp01(nightW);

            float clearVis = 1f - overcast * 0.85f;
            float dayVis = Mathf.Clamp01(1f - nightW - sunsetW * 0.75f);

            // Continuous Sun/Moon Trajectory
            float elevRad = (gameHour - 6.0f) / 12.6f * Mathf.PI;
            bool isDayArc = gameHour >= 5.5f && gameHour <= 18.8f;
            float sunElevDeg;
            float sunAzimDeg;
            if (isDayArc)
            {
                sunElevDeg = Mathf.Lerp(6f, 54f, Mathf.Clamp01(Mathf.Sin(elevRad)));
                sunAzimDeg = Mathf.Lerp(112f, 212f, Mathf.InverseLerp(5.5f, 18.8f, gameHour));
            }
            else
            {
                float nightPhase = gameHour > 18.8f ? (gameHour - 18.8f) / 10.7f : (gameHour + 5.2f) / 10.7f;
                sunElevDeg = Mathf.Lerp(18f, 38f, Mathf.Sin(Mathf.Clamp01(nightPhase) * Mathf.PI));
                sunAzimDeg = Mathf.Lerp(160f, 225f, Mathf.Clamp01(nightPhase));
            }

            Quaternion celRot = Quaternion.Euler(sunElevDeg, sunAzimDeg, 0f);
            Vector3 toLight = -(celRot * Vector3.forward);

            Color daySunCol = new Color(1.0f, 0.94f, 0.84f);
            Color sunsetSunCol = new Color(1.0f, 0.70f, 0.44f);
            Color nightMoonCol = new Color(0.58f, 0.72f, 0.96f);
            Color stormCol = Color.Lerp(new Color(0.56f, 0.68f, 0.78f), new Color(0.76f, 0.82f, 0.92f), snowTint);

            Color celCol = Color.Lerp(daySunCol, sunsetSunCol, sunsetW);
            celCol = Color.Lerp(celCol, nightMoonCol, nightW);
            celCol = Color.Lerp(celCol, stormCol, overcast * 0.82f);

            // Cloud & gust solar modulation for organic sunlight feel
            float sunCloudDim = Mathf.Lerp(1.0f, 0.86f + 0.14f * cloudWobble, dayVis);
            float baseSunIntensity = isDayArc ? Mathf.Lerp(0.84f, 0.66f, sunsetW) : 0.22f;
            baseSunIntensity = Mathf.Lerp(baseSunIntensity, isDayArc ? 0.24f : 0.14f, overcast);
            float finalSun = baseSunIntensity * sunCloudDim * _brightnessMultiplier;

            Color zenithCol = Color.Lerp(new Color(0.20f, 0.46f, 0.82f), new Color(0.16f, 0.20f, 0.42f), sunsetW);
            zenithCol = Color.Lerp(zenithCol, new Color(0.03f, 0.05f, 0.14f), nightW);
            Color horizonCol = Color.Lerp(new Color(0.76f, 0.88f, 0.96f), new Color(0.92f, 0.54f, 0.34f), sunsetW);
            horizonCol = Color.Lerp(horizonCol, new Color(0.10f, 0.16f, 0.30f), nightW);

            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetColor("_ZenithColor", zenithCol * _brightnessMultiplier);
                skyboxMaterial.SetColor("_HorizonColor", horizonCol * _brightnessMultiplier);
                skyboxMaterial.SetColor("_GroundColor", Color.Lerp(new Color(0.18f, 0.20f, 0.22f), new Color(0.04f, 0.05f, 0.08f), nightW) * _brightnessMultiplier);
                skyboxMaterial.SetColor("_SunColor", celCol);
                skyboxMaterial.SetVector("_SunDir", new Vector4(toLight.x, toLight.y, toLight.z, 0f));
                skyboxMaterial.SetFloat("_SunSize", Mathf.Lerp(0.045f, 0.064f, sunsetW));
                skyboxMaterial.SetFloat("_HorizonGlow", Mathf.Lerp(0.32f, 0.74f, sunsetW) * (1f - overcast * 0.7f));
                skyboxMaterial.SetFloat("_StarIntensity", Mathf.Clamp01(nightW * (1f - overcast * 0.92f)));
                skyboxMaterial.SetColor("_CloudTint", Color.Lerp(new Color(1.0f, 0.96f, 0.92f), new Color(0.98f, 0.68f, 0.48f), sunsetW) * _brightnessMultiplier);
                skyboxMaterial.SetColor("_CloudShadowTint", Color.Lerp(new Color(0.64f, 0.72f, 0.84f), new Color(0.42f, 0.36f, 0.48f), sunsetW) * _brightnessMultiplier);
                skyboxMaterial.SetFloat("_CloudCoverage", Mathf.Clamp01(0.30f + cloudWobble * 0.22f + overcast * 0.42f));
                skyboxMaterial.SetFloat("_SunsetWeight", sunsetW);
                skyboxMaterial.SetFloat("_NightWeight", nightW);
                skyboxMaterial.SetFloat("_OvercastWeight", overcast);
                skyboxMaterial.SetFloat("_SnowTint", snowTint);
                skyboxMaterial.SetFloat("_Exposure", Mathf.Clamp(0.88f * _brightnessMultiplier, 0.35f, 1.10f));
                RenderSettings.skybox = skyboxMaterial;
            }

            if (sunLightComfort != null)
            {
                sunLightComfort.transform.rotation = celRot;
                sunLightComfort.color = celCol;
                sunLightComfort.intensity = finalSun;
            }
            if (sunLightHighSpec != null)
            {
                sunLightHighSpec.transform.rotation = celRot;
                sunLightHighSpec.color = celCol;
                sunLightHighSpec.intensity = finalSun * 1.10f;
            }

            Color ambCol = Color.Lerp(new Color(0.42f, 0.44f, 0.46f), new Color(0.34f, 0.30f, 0.31f), sunsetW);
            ambCol = Color.Lerp(ambCol, new Color(0.11f, 0.14f, 0.21f), nightW);
            Color stormAmb = Color.Lerp(new Color(0.16f, 0.21f, 0.27f), new Color(0.28f, 0.31f, 0.38f), snowTint);
            stormAmb *= Mathf.Lerp(1.0f, 0.48f, nightW);
            ambCol = Color.Lerp(ambCol, stormAmb, overcast * 0.85f);
            RenderSettings.ambientLight = ambCol * _brightnessMultiplier;

            Color fogCol = Color.Lerp(new Color(0.68f, 0.80f, 0.90f), new Color(0.74f, 0.54f, 0.42f), sunsetW);
            fogCol = Color.Lerp(fogCol, new Color(0.08f, 0.12f, 0.20f), nightW);
            fogCol = Color.Lerp(fogCol, Color.Lerp(new Color(0.12f, 0.18f, 0.24f), new Color(0.44f, 0.49f, 0.56f), snowTint) * Mathf.Lerp(1.0f, 0.42f, nightW), overcast);
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = Mathf.Lerp(0.0022f, 0.0068f, overcast);

            if (outdoorWeatherMaterials != null)
            {
                Color skyGlowTint = Color.Lerp(horizonCol, stormAmb * 1.35f, overcast) * _brightnessMultiplier;
                for (int i = 0; i < outdoorWeatherMaterials.Length; i++)
                {
                    Material om = outdoorWeatherMaterials[i];
                    if (om != null)
                    {
                        om.SetFloat("_Wetness", _surfaceWetness);
                        om.SetFloat("_SnowAmount", _snowAccumulation);
                        om.SetFloat("_RainIntensity", Mathf.Clamp01(_smoothRain * (0.7f + 0.3f * gust)));
                        om.SetColor("_SkyTint", skyGlowTint);
                    }
                }
            }

            // Interior Lamps + Hanji + Fairy Bulbs + Distant Concept-2 Village Windows
            float lampBoost = Mathf.Lerp(0.20f, 0.72f, Mathf.Clamp01(sunsetW * 0.85f + nightW + overcast * 0.65f));
            float finalLamp = _interiorLampsOn ? (lampBoost * _brightnessMultiplier) : 0.0f;
            if (interiorLights != null)
            {
                for (int i = 0; i < interiorLights.Length; i++)
                {
                    if (interiorLights[i] != null)
                    {
                        interiorLights[i].intensity = finalLamp * 1.05f;
                        interiorLights[i].enabled = finalLamp > 0.02f;
                    }
                }
            }
            if (hanjiGlowMaterials != null)
            {
                Color emCol = new Color(1.0f, 0.78f, 0.45f) * (finalLamp * 0.85f);
                for (int i = 0; i < hanjiGlowMaterials.Length; i++)
                {
                    if (hanjiGlowMaterials[i] != null)
                    {
                        hanjiGlowMaterials[i].SetColor("_EmissionColor", emCol);
                    }
                }
            }
            if (fairyLightsRoot != null)
            {
                fairyLightsRoot.SetActive(_interiorLampsOn && (sunsetW + nightW + overcast) > 0.25f);
            }
            if (villageWindowMaterial != null)
            {
                float villageGlow = Mathf.Clamp01(sunsetW * 0.65f + nightW * 0.92f + overcast * 0.45f) * 0.95f;
                villageWindowMaterial.SetColor("_EmissionColor", new Color(1.0f, 0.52f, 0.14f) * villageGlow);
            }
            // Nighttime Jeju Squid/Hairtail Fishing Fleet (갈치잡이 집어등):
            // Dusk (15:30-18:45): depart from coast toward far horizon; Night (18:45-04:45): far horizon starlight;
            // Morning (04:45-09:15): lamps off, sail away along sea & gradually fade/disappear during daytime!
            float fleetGlow = Mathf.Clamp01(sunsetW * 0.45f + nightW * 1.15f);
            if (fishingLampWarmMaterial != null)
            {
                fishingLampWarmMaterial.SetColor("_EmissionColor", new Color(1.0f, 0.90f, 0.64f) * Mathf.Lerp(0.02f, 3.6f, fleetGlow));
            }
            if (fishingLampCoolMaterial != null)
            {
                fishingLampCoolMaterial.SetColor("_EmissionColor", new Color(0.84f, 0.96f, 1.0f) * Mathf.Lerp(0.02f, 3.8f, fleetGlow));
            }
            if (boatReflectMaterial != null)
            {
                boatReflectMaterial.SetFloat("_Intensity", Mathf.Lerp(0.0f, 2.35f, fleetGlow));
            }
            UpdateNightFishingFleet(gameHour, (float)(serverSec % 86400.0));

            // Weather-Reactive Outdoor Atmospheric Particle Layers (Zero indoor particle clutter!)
            bool activeRain = _smoothRain > 0.14f;
            bool activeSnow = _smoothSnow > 0.14f;
            bool activeFireflies = !activeRain && !activeSnow && (sunsetW > 0.32f || nightW > 0.32f);
            bool activePetals = !activeRain && !activeSnow && dayVis > 0.20f;

            ToggleParticle(rainParticles, activeRain);
            ToggleParticle(rainSplashParticles, activeRain);
            ToggleParticle(snowParticles, activeSnow);
            ToggleParticle(dustMotesParticles, false);
            ToggleParticle(firefliesParticles, activeFireflies);
            ToggleParticle(breezePetalsParticles, activePetals);
            ToggleParticle(coastalSurfMistParticles, true);
            ToggleParticle(breakwaterSprayParticles, true);
            ToggleParticle(eavesRainDripParticles, activeRain);
            ToggleParticle(eavesRainSplashParticles, activeRain);
            ToggleParticle(eavesSnowDriftParticles, activeSnow);
            if (eavesSnowIciclesObj != null)
            {
                eavesSnowIciclesObj.SetActive(_snowAccumulation > 0.22f || activeSnow);
            }

            if (coastalSprayMaterial != null)
            {
                Color sprayCol = Color.Lerp(new Color(0.88f, 0.93f, 0.97f, 0.22f), new Color(0.95f, 0.78f, 0.62f, 0.20f), sunsetW);
                sprayCol = Color.Lerp(sprayCol, new Color(0.42f, 0.56f, 0.74f, 0.14f), nightW);
                sprayCol = Color.Lerp(sprayCol, new Color(0.68f, 0.78f, 0.88f, 0.26f), overcast * 0.55f);
                if (coastalSprayMaterial.HasProperty("_TintColor")) coastalSprayMaterial.SetColor("_TintColor", sprayCol);
                if (coastalSprayMaterial.HasProperty("_Color")) coastalSprayMaterial.SetColor("_Color", sprayCol);
            }

            if (rainWindowOverlay != null)
            {
                rainWindowOverlay.SetActive(activeRain);
            }

            ApplyAudioMix(_smoothRain, _smoothSnow, gameHour, gust);
            UpdateClockAndLabels(gameHour, sunsetW, nightW, _smoothRain, _smoothSnow, forceClock);
        }

        private void ToggleParticle(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            if (active && !ps.isPlaying) ps.Play();
            else if (!active && ps.isPlaying) ps.Stop();
        }

        private void InitWindTurbines(double nowSec)
        {
            if (windTurbineRotors == null) return;
            int n = windTurbineRotors.Length;
            _turbineAngles = new float[n];
            _turbineSpeeds = new float[n];
            for (int i = 0; i < n; i++)
            {
                _turbineAngles[i] = (float)(((nowSec * (12.0 + i * 3.7)) + i * 53.0) % 360.0);
                _turbineSpeeds[i] = ComputeTargetTurbineDegPerSec(i, nowSec);
            }
        }

        /// <summary>
        /// Deterministic per-turbine Jeju wind speed + autonomous grid-curtailment (출력제어/컷테일) schedule.
        /// Some turbines spin organically at varying wind speeds while 2-3 turbines slowly feather & park for curtailment.
        /// </summary>
        private float ComputeTargetTurbineDegPerSec(int idx, double nowSec)
        {
            // Long non-uniform curtailment block per turbine (~90s to ~155s cycle, unique prime offset per turbine)
            double cycleLen = 95.0 + (idx % 4) * 21.0 + (idx / 4) * 17.0;
            double phase = nowSec + idx * 41.3;
            int blockIdx = (int)Math.Floor(phase / cycleLen);
            float h = Mathf.Abs(Mathf.Sin(blockIdx * 12.9898f + idx * 78.233f) * 43758.5453f);
            float frac = h - Mathf.Floor(h);
            // ~34% chance a given turbine is currently curtailed (출력제어 -> target speed 0 -> coasts gently to a stop!)
            if (frac < 0.34f)
            {
                return 0f;
            }
            // Active spinning turbine: realistic Jeju coastal wind (~6 to 14 RPM = 36 to 84 deg/sec) with organic gust wave
            float t = (float)(nowSec % 3600.0);
            float gustWave = 0.72f + 0.28f * Mathf.Sin(t * (0.045f + idx * 0.008f) + idx * 2.1f)
                           + 0.14f * Mathf.Sin(t * 0.13f + idx * 4.7f);
            float baseDegPerSec = 42f + (idx % 3) * 11f;
            return Mathf.Clamp(baseDegPerSec * gustWave, 24f, 88f);
        }

        private void UpdateWindTurbines(double nowSec, float dt)
        {
            if (windTurbineRotors == null || dt <= 0f) return;
            int n = windTurbineRotors.Length;
            if (_turbineAngles == null || _turbineAngles.Length != n) InitWindTurbines(nowSec);

            for (int i = 0; i < n; i++)
            {
                Transform rotor = windTurbineRotors[i];
                if (rotor == null) continue;
                float targetSpd = ComputeTargetTurbineDegPerSec(i, nowSec);
                // Heavy realistic rotor inertia: decelerates slowly (~14-18s) when curtailed, ramps up smoothly when resuming!
                float accelRate = targetSpd < _turbineSpeeds[i] ? 4.2f : 5.5f;
                _turbineSpeeds[i] = Mathf.MoveTowards(_turbineSpeeds[i], targetSpd, accelRate * dt);
                if (_turbineSpeeds[i] > 0.05f)
                {
                    _turbineAngles[i] = (_turbineAngles[i] + _turbineSpeeds[i] * dt) % 360f;
                    rotor.localRotation = Quaternion.Euler(0f, 0f, _turbineAngles[i]);
                }
            }
        }

        private void UpdateNightFishingFleet(float gameHour, float nowSec)
        {
            if (nightFleetBoats == null || nightFleetBasePositions == null) return;
            int n = Mathf.Min(nightFleetBoats.Length, nightFleetBasePositions.Length);
            for (int i = 0; i < n; i++)
            {
                Transform boat = nightFleetBoats[i];
                if (boat == null) continue;
                Vector3 basePos = nightFleetBasePositions[i];
                float stagger = (i * 0.16f);

                // Schedule per boat:
                // - Daytime (09:10+stagger .. 15:30+stagger): completely departed / hidden
                // - Late Afternoon / Sunset Departure (15:30 .. 18:30): sail outward from near-coast toward far horizon
                // - Night Fishing (18:30 .. 04:45): anchored far out on horizon (hulls invisible, star-like 집어등 lights glow!)
                // - Dawn / Morning Return & Fade-Out (04:45 .. 09:10): lamps dim, cruise sideways/away & smoothly vanish!
                float departStart = 15.30f + stagger;
                float departEnd = 18.30f + stagger;
                float vanishStart = 4.75f + stagger;
                float vanishEnd = 9.00f + stagger;

                bool visible = true;
                float scaleFactor = 1.0f;
                Vector3 offset = Vector3.zero;
                float dirZ = basePos.z >= 0f ? 1f : -1f; // outward sea axis in Unity world space
                float sideDir = (i % 2 == 0) ? 1f : -1f;

                if (gameHour >= vanishEnd && gameHour < departStart)
                {
                    visible = false;
                }
                else if (gameHour >= departStart && gameHour < departEnd)
                {
                    // Departing outward toward the far night horizon around sunset
                    float u = Mathf.Clamp01((gameHour - departStart) / (departEnd - departStart));
                    float ease = u * u * (3f - 2f * u);
                    float approachDist = Mathf.Lerp(-58f, 0f, ease);
                    float driftX = Mathf.Lerp(-18f * sideDir, 0f, ease);
                    offset = new Vector3(driftX, Mathf.Sin(nowSec * 0.65f + i) * 0.08f, dirZ * approachDist);
                    scaleFactor = Mathf.SmoothStep(0.05f, 1.0f, Mathf.Clamp01(u * 2.5f));
                }
                else if (gameHour >= vanishStart && gameHour < vanishEnd)
                {
                    // Morning/daytime departure: boats cruise away along sea & gradually fade/disappear!
                    float u = Mathf.Clamp01((gameHour - vanishStart) / (vanishEnd - vanishStart));
                    float ease = u * u;
                    offset = new Vector3(sideDir * 52f * u, Mathf.Sin(nowSec * 0.55f + i) * 0.06f, dirZ * (36f * ease));
                    scaleFactor = Mathf.SmoothStep(1.0f, 0.0f, Mathf.Clamp01((u - 0.15f) / 0.85f));
                    if (scaleFactor < 0.02f) visible = false;
                }
                else
                {
                    // Deep Night Fishing far out on the horizon: gentle ocean swell bobbing & minimal drift
                    offset = new Vector3(Mathf.Sin(nowSec * 0.08f + i * 1.7f) * 1.4f, Mathf.Sin(nowSec * 0.7f + i * 1.3f) * 0.09f, Mathf.Cos(nowSec * 0.06f + i) * 0.9f);
                    scaleFactor = 1.0f;
                }

                if (boat.gameObject.activeSelf != visible) boat.gameObject.SetActive(visible);
                if (visible)
                {
                    boat.position = basePos + offset;
                    boat.localScale = Vector3.one * scaleFactor;
                }
            }
        }

        private void ApplyAudioMix(float rainAmt, float snowAmt, float gameHour, float gust)
        {
            if (rainAudio != null)
            {
                rainAudio.volume = rainAmt > 0.10f ? (0.42f * rainAmt * _rainVolumeScale) : 0.0f;
            }
            bool isNightOrDusk = gameHour >= 17.5f || gameHour <= 5.5f;
            if (cricketsAudio != null)
            {
                float calmFactor = Mathf.Clamp01(1f - (rainAmt + snowAmt));
                cricketsAudio.volume = isNightOrDusk ? (0.26f * calmFactor * _natureVolumeScale) : 0.0f;
            }
            if (breezeAudio != null)
            {
                breezeAudio.volume = (0.16f + 0.14f * gust + 0.10f * snowAmt) * _natureVolumeScale;
            }
            if (oceanWavesAudio != null)
            {
                // Distant coastal ocean waves: gentle rolling swell, slightly livelier in rainy coastal wind
                oceanWavesAudio.volume = (0.34f + 0.16f * rainAmt + 0.08f * gust) * _natureVolumeScale;
            }
        }

        private void UpdateClockAndLabels(float gameHour, float sunsetW, float nightW, float rainAmt, float snowAmt, bool force)
        {
            int totalMins = Mathf.FloorToInt(gameHour * 60f);
            if (!force && totalMins == _lastMinuteInt) return;
            _lastMinuteInt = totalMins;

            int hh = (totalMins / 60) % 24;
            int mm = totalMins % 60;
            if (clockLabel != null)
            {
                string hStr = hh < 10 ? "0" + hh.ToString() : hh.ToString();
                string mStr = mm < 10 ? "0" + mm.ToString() : mm.ToString();
                clockLabel.text = (globalTimeMode ? "GAME  " : "FIXED  ") + hStr + ":" + mStr;
            }

            string todTitle = nightW > 0.55f ? "밤" : (sunsetW > 0.42f ? (gameHour < 12f ? "새벽" : "노을") : "낮");
            string wxTitle = snowAmt > 0.14f ? "눈" : (rainAmt > 0.14f ? "비" : "맑음");
            if (statusLabel != null)
            {
                string prefix = globalTimeMode ? "GLOBAL · " : "FIXED · ";
                statusLabel.text = prefix + todTitle + " · " + wxTitle;
            }
            if (weatherButtonLabel != null)
            {
                string ovStr = "자동";
                if (weatherOverride == 1) ovStr = "맑음";
                else if (weatherOverride == 2) ovStr = "비";
                else if (weatherOverride == 3) ovStr = "눈";
                weatherButtonLabel.text = "날씨: " + ovStr;
            }
        }
    }
}
