using UdonSharp;
using VRC.SDKBase;
using Yamadev.YamaStream;
using UnityEngine;
using UnityEngine.UI;

namespace JejuCozyLoft
{
    /// <summary>
    /// Controls Eye-Comfort brightness, 4-mode Post-Processing color filters (OFF / Film / Dreamy / BlueHour),
    /// interior lighting, ambient audio mixer.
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
        public AudioSource[] worldEffects;
        public Text effectsLabel, musicLabel, movieQuietLabel;
        public Yamadev.YamaStream.Controller videoPlayer;
        public JejuMirrorController livingMirror;
        public GameObject defaultGrade;
        public Material[] gradedWorldMaterials;
        public Color[] worldBaseColors;
        private int appliedGrade = -1;
        private bool effectsOn = true, musicOn = true;
        private bool movieLoaded;
        private bool loadingVideo;
        public Slider brightnessSlider, upstairsBrightness;
        public Text[] downstairsReadouts, upstairsReadouts;
        private float nextPanelUpdate;

        public void ApplyUpstairsBrightness()
        {
            if (upstairsBrightness == null || brightnessSlider == null) return;
            brightnessSlider.SetValueWithoutNotify(upstairsBrightness.value);
            ApplyBrightnessSlider();
        }

        private void RefreshUpstairsMenu()
        {
            if (upstairsBrightness == null || Time.unscaledTime < nextPanelUpdate) return;
            nextPanelUpdate = Time.unscaledTime + .25f;
            upstairsBrightness.SetValueWithoutNotify(brightnessSlider.value);
            for (int i=0; i<upstairsReadouts.Length; i++)
                if (upstairsReadouts[i].text != downstairsReadouts[i].text)
                    upstairsReadouts[i].text = downstairsReadouts[i].text;
        }

        private void Update()
        {
            RefreshUpstairsMenu();
            bool ready=videoPlayer!=null && videoPlayer.VideoPlayerHandle!=null;
            SetMediaState(ready && videoPlayer.IsLoading,
                ready && videoPlayer.IsPlaying && !videoPlayer.Paused && !videoPlayer.Stopped);
        }
        private void SetMediaState(bool loading,bool playing)
        {
            if(playing && !movieLoaded && livingMirror!=null) livingMirror.ShowVideo();
            if(movieLoaded==playing && loadingVideo==loading) return;
            movieLoaded=playing;
            loadingVideo=loading;
            ApplySoundSwitches();
        }
        public void ToggleWorldEffects() { effectsOn = !effectsOn; ApplySoundSwitches(); }
        public void ToggleWorldMusic() { musicOn = !musicOn; ApplySoundSwitches(); }
        [System.NonSerialized] public int soundRevision;
        [System.NonSerialized] public bool concertSilence;
        public void ApplySoundSwitches()
        {
            soundRevision++;
            if (worldEffects != null)
                for (int i = 0; i < worldEffects.Length; i++)
                    if (worldEffects[i] != null) worldEffects[i].mute = concertSilence || !effectsOn;
            if (bgmSource != null) bgmSource.mute = concertSilence || !musicOn || movieLoaded || loadingVideo;
            if (effectsLabel != null) effectsLabel.text = effectsOn ? "효과음 켜짐" : "효과음 꺼짐";
            if (musicLabel != null) musicLabel.text = musicOn ? "BGM 켜짐" : "BGM 꺼짐";
            if (movieQuietLabel != null) movieQuietLabel.text = "영상 로딩·재생 중에는 BGM만 음소거";
        }


        [Header("UI Labels")]
        public Text comfortStatusLabel;
        public Text highSpecButtonLabel;
        public Text lampsButtonLabel;
        public Text audioButtonLabel;

        // 0 = OFF, 1 = 필름, 2 = 몽환, 3 = 블루아워
        private int _filterMode = 1;
        private bool _lampsEnabled = true;
        private float _brightness = 0.85f;
        private int _audioPreset = 1; // 0 = Mute, 1 = Soft (Default), 2 = Full

        private void Start()
        {
            ApplyAll();
            if (videoPlayer != null && (videoPlayer.IsLocal || (Networking.IsMaster && Networking.IsOwner(videoPlayer.gameObject))))
                SendCustomEventDelayedSeconds(nameof(PrepareDefaultTV), 1.5f);
        }

        public void PrepareDefaultTV()
        {
            if (videoPlayer == null || (!videoPlayer.IsLocal && (!Networking.IsMaster || !Networking.IsOwner(videoPlayer.gameObject)))) return;
            if (videoPlayer.IsLoading || videoPlayer.IsPlaying || videoPlayer.Track.GetUrl() != string.Empty) return;
            var lists = videoPlayer.Playlists;
            if (lists == null || lists.Length == 0 || lists[0] == null || lists[0].PlaylistName != "로프트 플레이리스트" || lists[0].Length == 0) return;
            videoPlayer.Paused = true;
            videoPlayer.PlayTrack(lists[0], 0);
        }

        public void ScrollBrightness()
        {
            if (brightnessSlider == null) return;
            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (wheel != 0f) brightnessSlider.value = Mathf.Clamp01(brightnessSlider.value + Mathf.Sign(wheel)*.025f);
        }

        public void ApplyBrightnessSlider()
        {
            if (brightnessSlider == null) return;
            float level=brightnessSlider.value;
            _brightness=level<=.5f ? Mathf.Lerp(.30f,.85f,level*2f) : Mathf.Lerp(.85f,1.25f,(level-.5f)*2f);
            if (timeWeatherController != null) timeWeatherController.SetBrightnessMultiplier(_brightness);
            UpdateComfortText();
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

        public void CycleAudioLevel()
        {
            _audioPreset = _audioPreset == 1 ? 2 : 1;
            ApplyAll();
        }

        private void ApplyAll()
        {
            if (timeWeatherController != null)
            {
                timeWeatherController.SetBrightnessMultiplier(_brightness);
                timeWeatherController.SetInteriorLampsEnabled(_lampsEnabled);
            }

            ApplyWorldPalette();
            ApplySoundSwitches();

            float bgmVol = 0.16f;
            float rainScale = 0.65f;
            float natureScale = 0.60f;
            string audioStr = "음량 보통";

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
                audioStr = "음량 크게";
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


            if (audioButtonLabel != null)
                audioButtonLabel.text = audioStr;

            UpdateComfortText();
        }
        private void ApplyWorldPalette()
        {
            if (appliedGrade == _filterMode || gradedWorldMaterials == null || worldBaseColors == null) return;
            appliedGrade = _filterMode;
            for (int i = 0; i < gradedWorldMaterials.Length; i++)
            {
                Material mat = gradedWorldMaterials[i];
                if (mat == null) continue;
                Color c = worldBaseColors[i];
                float l = c.grayscale;
                if (_filterMode == 1)
                    c = new Color(Mathf.Lerp(l,c.r,1.09f)*1.045f, Mathf.Lerp(l,c.g,1.09f)*.99f, Mathf.Lerp(l,c.b,1.09f)*.935f, c.a);
                else if (_filterMode == 2)
                    c = new Color(Mathf.Lerp(l,c.r,.80f)*1.07f, Mathf.Lerp(l,c.g,.80f)*1.025f, Mathf.Lerp(l,c.b,.80f)*1.09f, c.a);
                else if (_filterMode == 3)
                    c = new Color(c.r*.81f,c.g*.94f,c.b*1.12f,c.a);
                mat.SetColor("_Color", c);
            }
        }

        private void UpdateComfortText()
        {
            if (comfortStatusLabel == null) return;
            string filter = _filterMode == 1 ? "필름" : (_filterMode == 2 ? "몽환" : (_filterMode == 3 ? "블루아워" : "OFF"));
            string label = Mathf.Abs(_brightness-.85f)<.009f ? "기본" : (_brightness<=.31f ? "수면" : (_brightness>=1.24f ? "밝음" : Mathf.RoundToInt(_brightness/.85f*100f)+"%"));
            comfortStatusLabel.text = "밝기: "+label+"  |  필터: "+filter;
        }
    }
}
