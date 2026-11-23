using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace JejuCozyLoft
{
    /// <summary>
    /// Controls the 4 Jeju world atmosphere presets (Afternoon, Sunset, Clear Night, Rainy Night),
    /// with optional real-time KST (UTC+9) clock sync and manual override.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuTimeWeatherController : UdonSharpBehaviour
    {
        [Header("Core References")]
        public Material skyboxMaterial;
        public Light sunLightComfort;
        public Light sunLightHighSpec;
        public ParticleSystem rainParticles;
        public GameObject rainWindowOverlay;
        public Material villageWindowMaterial;

        [Header("Interior Lamps (Driven by Comfort Brightness + Time)")]
        public Light[] interiorLights;
        public Material[] hanjiGlowMaterials;
        public GameObject fairyLightsRoot;

        [Header("Audio Sources")]
        public AudioSource rainAudio;
        public AudioSource cricketsAudio;
        public AudioSource breezeAudio;

        [Header("UI Readout")]
        public Text statusLabel;
        public Text clockLabel;

        [Header("State")]
        public bool autoKstMode = true;
        // 0 = 맑은 오후, 1 = 해 질 녘 노을, 2 = 별빛 맑은 밤, 3 = 비 오는 밤
        public int currentMode = 1;

        private float _brightnessMultiplier = 0.85f;
        private bool _interiorLampsOn = true;
        private float _rainVolumeScale = 0.65f;
        private float _natureVolumeScale = 0.60f;
        private float _kstTimer = 0f;

        private void Start()
        {
            if (autoKstMode)
            {
                SyncToKstClock();
            }
            ApplyEnvironment();
        }

        private void Update()
        {
            _kstTimer += Time.deltaTime;
            if (_kstTimer >= 15.0f)
            {
                _kstTimer = 0f;
                if (autoKstMode)
                {
                    SyncToKstClock();
                    ApplyEnvironment();
                }
                else
                {
                    UpdateClockText();
                }
            }
        }

        public void SetAutoKst()
        {
            autoKstMode = true;
            SyncToKstClock();
            ApplyEnvironment();
        }

        public void SetPresetAfternoon()
        {
            autoKstMode = false;
            currentMode = 0;
            ApplyEnvironment();
        }

        public void SetPresetSunset()
        {
            autoKstMode = false;
            currentMode = 1;
            ApplyEnvironment();
        }

        public void SetPresetClearNight()
        {
            autoKstMode = false;
            currentMode = 2;
            ApplyEnvironment();
        }

        public void SetPresetRainyNight()
        {
            autoKstMode = false;
            currentMode = 3;
            ApplyEnvironment();
        }

        public void SetBrightnessMultiplier(float mult)
        {
            _brightnessMultiplier = Mathf.Clamp(mult, 0.30f, 1.25f);
            ApplyEnvironment();
        }

        public void SetInteriorLampsEnabled(bool enabled)
        {
            _interiorLampsOn = enabled;
            ApplyEnvironment();
        }

        public void SetAmbientScales(float rainScale, float natureScale)
        {
            _rainVolumeScale = Mathf.Clamp01(rainScale);
            _natureVolumeScale = Mathf.Clamp01(natureScale);
            ApplyAudioMix();
        }

        private void SyncToKstClock()
        {
            DateTime kst = DateTime.UtcNow.AddHours(9);
            int hour = kst.Hour;
            if (hour >= 7 && hour < 17)
            {
                currentMode = 0;
            }
            else if (hour >= 17 && hour < 20)
            {
                currentMode = 1;
            }
            else
            {
                currentMode = 2;
            }
            UpdateClockText();
        }

        private void UpdateClockText()
        {
            if (clockLabel == null) return;
            DateTime kst = DateTime.UtcNow.AddHours(9);
            string hStr = kst.Hour < 10 ? "0" + kst.Hour.ToString() : kst.Hour.ToString();
            string mStr = kst.Minute < 10 ? "0" + kst.Minute.ToString() : kst.Minute.ToString();
            clockLabel.text = "제주 시간 (KST) " + hStr + ":" + mStr;
        }

        public void ApplyEnvironment()
        {
            UpdateClockText();

            Color zenith = Color.black;
            Color horizon = Color.black;
            Color ground = Color.black;
            Color sunCol = Color.white;
            Color cloudTint = Color.white;
            Vector4 sunDir = new Vector4(0.2f, 0.3f, 0.9f, 0f);
            float sunSize = 0.045f;
            float horizonGlow = 0.5f;
            float stars = 0f;
            float clouds = 0.35f;

            Vector3 sunRot = new Vector3(45f, 145f, 0f);
            float sunIntensity = 1.0f;
            float lampBoost = 0.6f;
            float villageWinGlow = 0.0f;
            bool isRain = false;
            string modeTitle = "";

            if (currentMode == 0)
            {
                zenith = new Color(0.24f, 0.52f, 0.86f);
                horizon = new Color(0.76f, 0.88f, 0.96f);
                ground = new Color(0.24f, 0.28f, 0.25f);
                sunCol = new Color(1.0f, 0.96f, 0.86f);
                cloudTint = new Color(0.98f, 0.98f, 0.99f);
                sunDir = new Vector4(-0.28f, 0.62f, 0.73f, 0f);
                sunSize = 0.045f;
                horizonGlow = 0.25f;
                stars = 0.0f;
                clouds = 0.42f;
                sunRot = new Vector3(50f, 155f, 0f);
                sunIntensity = 1.25f;
                lampBoost = 0.22f;
                villageWinGlow = 0.0f;
                modeTitle = "맑은 오후";
            }
            else if (currentMode == 1)
            {
                zenith = new Color(0.18f, 0.22f, 0.44f);
                horizon = new Color(0.96f, 0.54f, 0.32f);
                ground = new Color(0.16f, 0.13f, 0.18f);
                sunCol = new Color(1.0f, 0.78f, 0.44f);
                cloudTint = new Color(1.0f, 0.68f, 0.48f);
                sunDir = new Vector4(-0.22f, 0.19f, 0.95f, 0f);
                sunSize = 0.065f;
                horizonGlow = 0.85f;
                stars = 0.12f;
                clouds = 0.45f;
                sunRot = new Vector3(17f, 162f, 0f);
                sunIntensity = 0.95f;
                lampBoost = 0.95f;
                villageWinGlow = 1.4f;
                modeTitle = "해 질 녘 노을";
            }
            else if (currentMode == 2)
            {
                zenith = new Color(0.03f, 0.05f, 0.14f);
                horizon = new Color(0.10f, 0.17f, 0.32f);
                ground = new Color(0.04f, 0.05f, 0.08f);
                sunCol = new Color(0.84f, 0.90f, 1.0f);
                cloudTint = new Color(0.14f, 0.20f, 0.34f);
                sunDir = new Vector4(0.30f, 0.42f, 0.85f, 0f);
                sunSize = 0.035f;
                horizonGlow = 0.20f;
                stars = 1.0f;
                clouds = 0.22f;
                sunRot = new Vector3(30f, 200f, 0f);
                sunIntensity = 0.28f;
                lampBoost = 1.05f;
                villageWinGlow = 2.4f;
                modeTitle = "별빛 맑은 밤";
            }
            else
            {
                zenith = new Color(0.04f, 0.08f, 0.15f);
                horizon = new Color(0.09f, 0.18f, 0.24f);
                ground = new Color(0.04f, 0.06f, 0.09f);
                sunCol = new Color(0.55f, 0.70f, 0.80f);
                cloudTint = new Color(0.10f, 0.16f, 0.22f);
                sunDir = new Vector4(0.15f, 0.35f, 0.92f, 0f);
                sunSize = 0.025f;
                horizonGlow = 0.18f;
                stars = 0.0f;
                clouds = 0.85f;
                sunRot = new Vector3(38f, 185f, 0f);
                sunIntensity = 0.18f;
                lampBoost = 1.15f;
                villageWinGlow = 2.6f;
                isRain = true;
                modeTitle = "비 오는 밤";
            }

            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetColor("_ZenithColor", zenith * _brightnessMultiplier);
                skyboxMaterial.SetColor("_HorizonColor", horizon * _brightnessMultiplier);
                skyboxMaterial.SetColor("_GroundColor", ground * _brightnessMultiplier);
                skyboxMaterial.SetColor("_SunColor", sunCol);
                skyboxMaterial.SetColor("_CloudTint", cloudTint * _brightnessMultiplier);
                skyboxMaterial.SetVector("_SunDir", sunDir);
                skyboxMaterial.SetFloat("_SunSize", sunSize);
                skyboxMaterial.SetFloat("_HorizonGlow", horizonGlow);
                skyboxMaterial.SetFloat("_StarIntensity", stars);
                skyboxMaterial.SetFloat("_CloudCoverage", clouds);
                RenderSettings.skybox = skyboxMaterial;
            }

            Quaternion qRot = Quaternion.Euler(sunRot);
            float finalSun = sunIntensity * _brightnessMultiplier;
            if (sunLightComfort != null)
            {
                sunLightComfort.transform.rotation = qRot;
                sunLightComfort.color = sunCol;
                sunLightComfort.intensity = finalSun;
            }
            if (sunLightHighSpec != null)
            {
                sunLightHighSpec.transform.rotation = qRot;
                sunLightHighSpec.color = sunCol;
                sunLightHighSpec.intensity = finalSun;
            }

            float finalLamp = _interiorLampsOn ? (lampBoost * _brightnessMultiplier) : 0.0f;
            if (interiorLights != null)
            {
                for (int i = 0; i < interiorLights.Length; i++)
                {
                    if (interiorLights[i] != null)
                    {
                        interiorLights[i].intensity = finalLamp * 1.45f;
                        interiorLights[i].enabled = finalLamp > 0.02f;
                    }
                }
            }

            if (hanjiGlowMaterials != null)
            {
                Color emCol = new Color(1.0f, 0.78f, 0.45f) * (finalLamp * 1.15f);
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
                fairyLightsRoot.SetActive(_interiorLampsOn && currentMode != 0);
            }

            if (villageWindowMaterial != null)
            {
                villageWindowMaterial.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.38f) * villageWinGlow);
            }

            if (rainParticles != null)
            {
                if (isRain && !rainParticles.isPlaying) rainParticles.Play();
                else if (!isRain && rainParticles.isPlaying) rainParticles.Stop();
            }

            if (rainWindowOverlay != null)
            {
                rainWindowOverlay.SetActive(isRain);
            }

            ApplyAudioMix();

            if (statusLabel != null)
            {
                string prefix = autoKstMode ? "[자동 KST] " : "[수동 고정] ";
                statusLabel.text = prefix + modeTitle;
            }
        }

        private void ApplyAudioMix()
        {
            bool isRain = currentMode == 3;
            bool isNight = currentMode == 2;
            if (rainAudio != null)
            {
                rainAudio.volume = isRain ? (0.48f * _rainVolumeScale) : 0.0f;
            }
            if (cricketsAudio != null)
            {
                cricketsAudio.volume = isNight ? (0.35f * _natureVolumeScale) : (currentMode == 1 ? 0.14f * _natureVolumeScale : 0.0f);
            }
            if (breezeAudio != null)
            {
                breezeAudio.volume = isRain ? (0.12f * _natureVolumeScale) : (0.34f * _natureVolumeScale);
            }
        }
    }
}
