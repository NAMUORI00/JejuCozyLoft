using UdonSharp;
using VRC.Udon.Common;
using VRC.SDKBase;
using Yamadev.YamaStream;
using UnityEngine;
using UnityEngine.UI;

namespace JejuCozyLoft
{
    /// <summary>
    /// Local brightness, fixed Film palette, individual lighting and audio.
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
        public AudioSource switchClick;
        private const float DefaultScore = .054f;
        private float scoreLevel = DefaultScore;
        private float gainNow, nextGain, prevGain;


        [Header("Local switches and dials")]
        public HarbourSwitch[] fittings;

        // The amber room pilot means "at least one lamp here is on". One
        // press darkens a partially lit room. A second press restores it all.
        public int[] roomCircuits;
        private bool IsRoomLit(int mask)
        {
            for (int n=0; n<16; n++)
                if ((mask & (1 << n))!=0 && timeWeatherController.IsFixtureOn(n)) return true;
            return false;
        }
        private void RefreshRoomPilots()
        {
            if (roomCircuits==null || timeWeatherController==null) return;
            for (int i=0; i<roomCircuits.Length; i++)
                Seat(22+i,IsRoomLit(roomCircuits[i]),0);
        }

        private void SwitchRoom(int slot)
        {
            if (roomCircuits==null || slot<0 || slot>=roomCircuits.Length || timeWeatherController==null) return;
            int mask=roomCircuits[slot];
            if (mask==0) return;
            bool light=!IsRoomLit(mask);
            if (switchClick!=null && !switchClick.mute) switchClick.Play();
            timeWeatherController.SetFixtureBank(mask,light);
            for(int n=0;n<16;n++)
                if ((mask & (1 << n))!=0) Seat(n,light,0);
            ShowLightStates();
            RefreshRoomPilots();
        }

        // A deliberate squeeze beside the face works on a VR controller.
        // No passive touch, hand polling, extra pickup, or distant grab.
        private float lastGrip=-1f, lastPoint=-1f;
        private bool byHand;
        private HarbourSwitch NearKey(Vector3 point,Vector3 eye,bool fingertip)
        {
            if (fittings==null) return null;
            float best=100f;
            HarbourSwitch result=null;
            for (int j=0;j<fittings.Length;j++){
                HarbourSwitch key=fittings[j];
                if (key==null) continue;
                Transform frame=key.transform;
                Vector3 face=frame.position;
                if ((point-face).sqrMagnitude>.029f || Vector3.Dot(eye-face,frame.forward)<.008f) continue;
                Vector3 p=frame.InverseTransformPoint(point);
                float depth=p.z-(key.rotary?.029f:.009f)*key.cap.localScale.x;
                if (depth<-.014f || depth>(fingertip?.042f:.106f)) continue;
                float reach=Mathf.Clamp((key.rotary?.038f:.043f)*key.cap.localScale.x,.024f,.045f);
                float v=p.x*p.x+p.y*p.y*(key.rotary ? 1f:.78f);
                if (v>reach*reach) continue;
                float cost=v+depth*depth*.25f;
                if (cost>=best || !key.GetComponent<BoxCollider>().enabled) continue;
                best=cost; result=key;
            }
            return result;
        }
        public override void InputGrab(bool pressed, UdonInputEventArgs args)
        {
            if (!pressed || Time.unscaledTime-lastPoint<.16f || Time.unscaledTime-lastGrip<.16f) return;
            VRCPlayerApi me=Networking.LocalPlayer;
            if (!Utilities.IsValid(me) || !me.IsUserInVR()) return;
            bool left=args.handType==HandType.LEFT;
            if (Utilities.IsValid(me.GetPickupInHand(left?VRC_Pickup.PickupHand.Left:VRC_Pickup.PickupHand.Right))) return;
            Vector3 hand=me.GetTrackingData(left?VRCPlayerApi.TrackingDataType.LeftHand:VRCPlayerApi.TrackingDataType.RightHand).position;
            Vector3 eye=me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            Vector3 tip=me.GetBonePosition(left?HumanBodyBones.LeftIndexDistal:HumanBodyBones.RightIndexDistal);
            HarbourSwitch hit=null;
            if(tip!=Vector3.zero && (tip-hand).sqrMagnitude<.0484f)
                hit=NearKey(tip,eye,true);
            if (hit==null) hit=NearKey(hand,eye,false);
            if (hit==null) return;
            lastGrip=Time.unscaledTime;
            byHand=true;
            hit.Interact();
            byHand=false;
        }


        private void Seat(int circuit, bool lit, int step)
        {
            if (fittings == null) return;
            for (int i=0; i<fittings.Length; ++i)
            {
                HarbourSwitch f=fittings[i];
                if (f!=null && f.circuit==circuit) f.SetPosition(lit,step);
            }
        }

        public void TurnFitting(int number, Vector3 point)
        {
            if (!byHand && Time.unscaledTime-lastGrip<.16f) return;
            lastPoint=Time.unscaledTime;
            if (switchClick!=null) switchClick.transform.position=point;
            if (number>=22) { SwitchRoom(number-22); return; }

            if ((number>=0 && number<16) || number==20 || number==21) { SwitchFixture(number); return; }
            if (number==16) { ToggleAutomaticLighting(); return; }
            if (number==17) ToggleWorldMusic();
            else if (number==18) ToggleWorldEffects();
            else if (number==19) TurnDimmer();
            else return;
            ClickLamp();
        }

        // Centre detent retains the original Film exposure. No post-process edits.
        private int dimmer;
        private int direction=1;
        private void TurnDimmer()
        {
            dimmer+=direction;
            if (dimmer>=3 || dimmer<=-3) direction=-direction;
            _brightness=dimmer<0 ? .85f+.55f*dimmer/3f : .85f+.40f*dimmer/3f;
            if (timeWeatherController!=null) timeWeatherController.SetBrightnessMultiplier(_brightness);
            Seat(19,true,dimmer);
        }
        private void ClickLamp()
        {
            if(switchClick!=null && !switchClick.mute) switchClick.Play();
        }
        private void SmoothScore()
        {
            float now=Time.unscaledTime;
            if (bgmSource==null || now<nextGain) return;
            float step=Mathf.Clamp(now-prevGain,.004f,.175f);
            prevGain=now;
            nextGain=now+.037f;
            float goal=(bgmSource.mute || concertSilence)?0f:scoreLevel;
            if(timeWeatherController!=null)goal*=timeWeatherController.musicSpace;
            gainNow=Mathf.Lerp(gainNow,goal,1f-Mathf.Exp(-step*(goal>gainNow?1.11f:2.78f)));
            if(Mathf.Abs(gainNow-goal)<.0003f)gainNow=goal;
            bgmSource.volume=gainNow;
        }
        public AudioSource[] worldEffects;
        public Text effectsLabel, musicLabel, movieQuietLabel;
        public Yamadev.YamaStream.Controller videoPlayer;
        public JejuMirrorController livingMirror;
        public GameObject defaultGrade;
        public Material[] gradedWorldMaterials;
        public Color[] worldBaseColors;
        private bool paletteApplied;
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
            if (upstairsReadouts == null || downstairsReadouts == null || Time.unscaledTime < nextPanelUpdate) return;
            nextPanelUpdate = Time.unscaledTime + .25f;
            if (upstairsBrightness!=null && brightnessSlider!=null) upstairsBrightness.SetValueWithoutNotify(brightnessSlider.value);
            for (int i=0; i<upstairsReadouts.Length; i++)
                if (upstairsReadouts[i].text != downstairsReadouts[i].text)
                    upstairsReadouts[i].text = downstairsReadouts[i].text;
        }

        private void Update()
        {
            RefreshUpstairsMenu();
            SmoothScore();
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
                    if (worldEffects[i] != null) worldEffects[i].mute = concertSilence || !effectsOn || _audioPreset==0;
            if (bgmSource != null) bgmSource.mute = concertSilence || !musicOn || movieLoaded || loadingVideo || _audioPreset==0;
            if(bgmSource!=null && bgmSource.mute){gainNow=0;bgmSource.volume=0;}
            Seat(17,musicOn,0);
            Seat(18,effectsOn,0);
            if (effectsLabel != null) effectsLabel.text = effectsOn ? (ko ? "효과음 켜짐" : "SFX on") : (ko ? "효과음 꺼짐" : "SFX off");
            if (musicLabel != null) musicLabel.text = musicOn ? (ko ? "BGM 켜짐" : "BGM on") : (ko ? "BGM 꺼짐" : "BGM off");
            if (movieQuietLabel != null) movieQuietLabel.text = ko ? "영상 로딩·재생 중에는 BGM만 음소거" : "BGM mutes while video loads/plays";
        }


        [Header("UI Labels")]
        public Text comfortStatusLabel;
        public Text highSpecButtonLabel;
        public Text lampsButtonLabel;
        public Text audioButtonLabel;

        [Header("Personal light controls on both floors")]
        public GameObject[] lightingPages;
        public Text[] lightReadouts, automaticReadouts;
        public Image[] lightTiles;
        public string[] fixtureNames;
        // English names in the same order, filled by Jeju/Language/Fill world language board.
        public string[] fixtureNamesEn;

        private float _brightness = 0.85f;
        private int _audioPreset = 1; // 0 = Mute, 1 = Soft (Default), 2 = Full

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            // ApplyAll is what Start runs. It re-applies the current local settings (idempotent) and
            // redraws the sound, audio-level, light-state and brightness labels. Nothing it uses is
            // set up in Start, so it is also safe if this fires before Start.
            ApplyAll();
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            ApplyAll();
            RefreshRoomPilots();
            // The saved TV playlist remains available through the TV controls.
            // On join the local score plays until someone selects a video.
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

        public void ToggleAutomaticLighting()
        {
            if (timeWeatherController == null) return;
            ClickLamp();
            timeWeatherController.SetAutomaticLighting(!timeWeatherController.automaticLighting);
            Seat(16,timeWeatherController.automaticLighting,0);
            ShowLightStates();
        }

        public void ShowRoomLights()
        {
            ShowLightStates();
            SetLightingPage(true);
        }

        public void CloseRoomLights() { SetLightingPage(false); }

        private void SetLightingPage(bool visible)
        {
            if (lightingPages == null) return;
            for (int i = 0; i < lightingPages.Length; i++)
                if (lightingPages[i] != null) lightingPages[i].SetActive(visible);
        }

        private void ShowLightStates()
        {
            if (timeWeatherController == null) return;
            bool follow = timeWeatherController.automaticLighting;
            if (automaticReadouts != null)
                for (int i = 0; i < automaticReadouts.Length; i++)
                    automaticReadouts[i].text = follow ? (ko ? "낮밤 자동 조명  켜짐" : "Day/night auto lights  On") : (ko ? "낮밤 자동 조명  꺼짐" : "Day/night auto lights  Off");
            if (fixtureNames == null || fixtureNames.Length == 0 || lightReadouts == null) return;
            for (int i = 0; i < lightReadouts.Length; i++)
            {
                int slot = i % fixtureNames.Length;
                bool lit = timeWeatherController.IsFixtureOn(slot);
                string fixture = ko || fixtureNamesEn == null || slot >= fixtureNamesEn.Length ? fixtureNames[slot] : fixtureNamesEn[slot];
                lightReadouts[i].text = fixture + (lit ? (ko ? "   켜짐" : "   On") : (ko ? "   꺼짐" : "   Off"));
                lightTiles[i].color = lit ? new Color(.29f,.36f,.31f) : new Color(.18f,.19f,.20f);
            }
        }

        private void SwitchFixture(int index)
        {
            if (timeWeatherController == null) return;
            ClickLamp();
            timeWeatherController.ToggleFixture(index);
            Seat(index,timeWeatherController.IsFixtureOn(index),0);
            if(index<16)RefreshRoomPilots();
            ShowLightStates();
        }

        // Compatibility with previously authored Udon events. New switches use TurnFitting.
        public void SwitchLamp0() { SwitchFixture(0); }
        public void SwitchLamp1() { SwitchFixture(1); }
        public void SwitchLamp2() { SwitchFixture(2); }
        public void SwitchLamp3() { SwitchFixture(3); }
        public void SwitchLamp4() { SwitchFixture(4); }
        public void SwitchLamp5() { SwitchFixture(5); }
        public void SwitchLamp6() { SwitchFixture(6); }
        public void SwitchLamp7() { SwitchFixture(7); }
        public void SwitchLamp8() { SwitchFixture(8); }
        public void SwitchLamp9() { SwitchFixture(9); }
        public void SwitchLamp10() { SwitchFixture(10); }
        public void SwitchLamp11() { SwitchFixture(11); }
        public void SwitchLamp12() { SwitchFixture(12); }
        public void SwitchLamp13() { SwitchFixture(13); }
        public void SwitchLamp14() { SwitchFixture(14); }
        public void SwitchLamp15() { SwitchFixture(15); }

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
            }

            ApplyWorldPalette();
            ApplySoundSwitches();

            float bgmVol = DefaultScore;
            float rainScale = 0.65f;
            float natureScale = 0.60f;
            string audioStr = ko ? "음량 보통" : "Normal volume";

            if (_audioPreset == 0)
            {
                bgmVol = 0.0f;
                rainScale = 0.0f;
                natureScale = 0.0f;
                audioStr = ko ? "사운드: 끔" : "Sound: off";
            }
            else if (_audioPreset == 2)
            {
                bgmVol = DefaultScore * 1.4f;
                rainScale = .84f;
                natureScale = .782f;
                audioStr = ko ? "음량 크게" : "Loud volume";
            }

            scoreLevel = bgmVol;
            if (timeWeatherController != null) timeWeatherController.SetAmbientScales(rainScale, natureScale);

            ShowLightStates();

            if (audioButtonLabel != null)
                audioButtonLabel.text = audioStr;

            UpdateComfortText();
        }
        private void ApplyWorldPalette()
        {
            if (paletteApplied || gradedWorldMaterials == null || worldBaseColors == null) return;
            paletteApplied = true;
            for (int i = 0; i < gradedWorldMaterials.Length; i++)
            {
                Material mat = gradedWorldMaterials[i];
                if (mat == null) continue;
                Color c = worldBaseColors[i];
                // Original Film uses Mathf.Lerp at 1.09, clamped to 1 in Unity.
                c = new Color(c.r * 1.045f, c.g * .99f, c.b * .935f, c.a);
                mat.SetColor("_Color", c);
            }
        }

        private void UpdateComfortText()
        {
            if (comfortStatusLabel == null) return;
            string label = Mathf.Abs(_brightness-.85f)<.009f ? (ko ? "기본" : "Default") : (_brightness<=.31f ? (ko ? "수면" : "Sleep") : (_brightness>=1.24f ? (ko ? "밝음" : "Bright") : Mathf.RoundToInt(_brightness/.85f*100f)+"%"));
            comfortStatusLabel.text = (ko ? "밝기  " : "Brightness  ")+label+(ko ? "     ·     필름 고정" : "     ·     Film locked");
        }
    }
}
