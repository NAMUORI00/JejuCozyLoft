using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace JejuCozyLoft
{
    /// <summary>
    /// Spawn-area Eye-Comfort & PC High-Spec / Photo Mode control panel,
    /// plus indoor lighting, ambient audio mixer, and seat station toggles.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuComfortPanelController : UdonSharpBehaviour
    {
        public JejuTimeWeatherController timeWeatherController;

        [Header("High-Spec PC Visuals (Default OFF for Eye-Comfort)")]
        public GameObject pcPostProcessObject;
        public GameObject sunLightComfortObject;
        public GameObject sunLightHighSpecObject;
        public GameObject[] pcPhotoAccentObjects;

        [Header("Audio Sources")]
        public AudioSource bgmSource;

        [Header("Seat Stations")]
        public Collider[] seatColliders;

        [Header("UI Labels")]
        public Text comfortStatusLabel;
        public Text highSpecButtonLabel;
        public Text lampsButtonLabel;
        public Text seatsButtonLabel;
        public Text audioButtonLabel;

        private bool _highSpecEnabled = false;
        private bool _lampsEnabled = true;
        private bool _seatsEnabled = true;
        private float _brightness = 0.85f;
        private int _audioPreset = 1; // 0 = Mute, 1 = Soft (Default), 2 = Full

        private void Start()
        {
            ApplyAll();
        }

        public void SetBrightnessDark()
        {
            _brightness = 0.55f;
            ApplyAll();
        }

        public void SetBrightnessComfort()
        {
            _brightness = 0.85f;
            ApplyAll();
        }

        public void SetBrightnessBright()
        {
            _brightness = 1.10f;
            ApplyAll();
        }

        public void ToggleHighSpec()
        {
            _highSpecEnabled = !_highSpecEnabled;
            ApplyAll();
        }

        public void ToggleInteriorLamps()
        {
            _lampsEnabled = !_lampsEnabled;
            ApplyAll();
        }

        public void ToggleSeats()
        {
            _seatsEnabled = !_seatsEnabled;
            ApplyAll();
        }

        public void CycleAudioLevel()
        {
            _audioPreset = (_audioPreset + 1) % 3;
            ApplyAll();
        }

        private void ApplyAll()
        {
            if (timeWeatherController != null)
            {
                timeWeatherController.SetBrightnessMultiplier(_brightness);
                timeWeatherController.SetInteriorLampsEnabled(_lampsEnabled);
            }

            if (pcPostProcessObject != null)
            {
                pcPostProcessObject.SetActive(_highSpecEnabled);
            }

            if (sunLightComfortObject != null)
            {
                sunLightComfortObject.SetActive(!_highSpecEnabled);
            }

            if (sunLightHighSpecObject != null)
            {
                sunLightHighSpecObject.SetActive(_highSpecEnabled);
            }

            if (pcPhotoAccentObjects != null)
            {
                for (int i = 0; i < pcPhotoAccentObjects.Length; i++)
                {
                    if (pcPhotoAccentObjects[i] != null)
                    {
                        pcPhotoAccentObjects[i].SetActive(_highSpecEnabled);
                    }
                }
            }

            if (seatColliders != null)
            {
                for (int i = 0; i < seatColliders.Length; i++)
                {
                    if (seatColliders[i] != null)
                    {
                        seatColliders[i].enabled = _seatsEnabled;
                    }
                }
            }

            float bgmVol = 0.16f;
            float rainScale = 0.65f;
            float natureScale = 0.60f;
            string audioStr = "환경음: 은은함";

            if (_audioPreset == 0)
            {
                bgmVol = 0.0f;
                rainScale = 0.0f;
                natureScale = 0.0f;
                audioStr = "환경음: 음소거";
            }
            else if (_audioPreset == 2)
            {
                bgmVol = 0.34f;
                rainScale = 1.0f;
                natureScale = 1.0f;
                audioStr = "환경음: 선명함";
            }

            if (bgmSource != null) bgmSource.volume = bgmVol;
            if (timeWeatherController != null) timeWeatherController.SetAmbientScales(rainScale, natureScale);

            if (highSpecButtonLabel != null)
                highSpecButtonLabel.text = _highSpecEnabled ? "PC 최고사양: ON" : "PC 최고사양: OFF";

            if (lampsButtonLabel != null)
                lampsButtonLabel.text = _lampsEnabled ? "실내 무드등: ON" : "실내 무드등: OFF";

            if (seatsButtonLabel != null)
                seatsButtonLabel.text = _seatsEnabled ? "의자·방석 착석: ON" : "의자·방석 착석: OFF";

            if (audioButtonLabel != null)
                audioButtonLabel.text = audioStr;

            if (comfortStatusLabel != null)
            {
                string brightStr = _brightness < 0.7f ? "어둡게" : (_brightness > 0.98f ? "밝게" : "눈편안함");
                string specStr = _highSpecEnabled ? "최고사양·포토" : "VR 눈보호";
                comfortStatusLabel.text = "밝기: " + brightStr + "  |  화질: " + specStr;
            }
        }
    }
}
