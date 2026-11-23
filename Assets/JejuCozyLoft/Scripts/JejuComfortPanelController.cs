using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace JejuCozyLoft
{
    /// <summary>
    /// Controls Eye-Comfort brightness, 4-mode Post-Processing color filters (OFF / Film / Dreamy / BlueHour),
    /// interior lighting, ambient audio mixer, and VRCStation seat toggles.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuComfortPanelController : UdonSharpBehaviour
    {
        public JejuTimeWeatherController timeWeatherController;

        [Header("Post-Processing Filters (0=Film, 1=Dreamy, 2=BlueHour)")]
        public GameObject[] filterVolumes;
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

        // 0 = OFF, 1 = 필름, 2 = 몽환, 3 = 블루아워
        private int _filterMode = 0;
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

        public void CycleFilterMode()
        {
            _filterMode = (_filterMode + 1) % 4;
            ApplyAll();
        }

        public void ToggleHighSpec()
        {
            CycleFilterMode();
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

            bool hasFilter = _filterMode > 0;
            if (filterVolumes != null && filterVolumes.Length > 0)
            {
                for (int i = 0; i < filterVolumes.Length; i++)
                {
                    if (filterVolumes[i] != null)
                    {
                        filterVolumes[i].SetActive(_filterMode == (i + 1));
                    }
                }
            }
            else if (pcPostProcessObject != null)
            {
                pcPostProcessObject.SetActive(hasFilter);
            }

            if (sunLightComfortObject != null)
            {
                sunLightComfortObject.SetActive(!hasFilter);
            }

            if (sunLightHighSpecObject != null)
            {
                sunLightHighSpecObject.SetActive(hasFilter);
            }

            if (pcPhotoAccentObjects != null)
            {
                for (int i = 0; i < pcPhotoAccentObjects.Length; i++)
                {
                    if (pcPhotoAccentObjects[i] != null)
                    {
                        pcPhotoAccentObjects[i].SetActive(hasFilter);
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
            string audioStr = "사운드: 보통";

            if (_audioPreset == 0)
            {
                bgmVol = 0.0f;
                rainScale = 0.0f;
                natureScale = 0.0f;
                audioStr = "사운드: 끔";
            }
            else if (_audioPreset == 2)
            {
                bgmVol = 0.34f;
                rainScale = 1.0f;
                natureScale = 1.0f;
                audioStr = "사운드: 크게";
            }

            if (bgmSource != null) bgmSource.volume = bgmVol;
            if (timeWeatherController != null) timeWeatherController.SetAmbientScales(rainScale, natureScale);

            string filterName = "OFF";
            if (_filterMode == 1) filterName = "필름";
            else if (_filterMode == 2) filterName = "몽환";
            else if (_filterMode == 3) filterName = "블루아워";

            if (highSpecButtonLabel != null)
                highSpecButtonLabel.text = "필터: " + filterName;

            if (lampsButtonLabel != null)
                lampsButtonLabel.text = _lampsEnabled ? "조명: ON" : "조명: OFF";

            if (seatsButtonLabel != null)
                seatsButtonLabel.text = _seatsEnabled ? "착석: ON" : "착석: OFF";

            if (audioButtonLabel != null)
                audioButtonLabel.text = audioStr;

            if (comfortStatusLabel != null)
            {
                string brightStr = _brightness < 0.7f ? "어둡게" : (_brightness > 0.98f ? "밝게" : "보통");
                comfortStatusLabel.text = "밝기: " + brightStr + "  |  필터: " + filterName;
            }
        }
    }
}
