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
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuTimeWeatherController : UdonSharpBehaviour
    {
        [Header("Core References")]
        public Material skyboxMaterial;
        public Light sunLightComfort;
        public Light sunLightHighSpec;
        public GameObject rainWindowOverlay;
        public Material rainWindowOverlayMaterial;
        public Material villageWindowMaterial;
        public Material roadLampWhiteMaterial;
        public Material alleyLampWarmMaterial;
        public Material fishingLampWarmMaterial;
        public Material fishingLampCoolMaterial;
        public Material boatReflectMaterial;
        public Transform[] nightFleetBoats;
        public Vector3[] nightFleetBasePositions;
        public Transform[] windTurbineRotors;

        [Header("Weather Particle Layers")]
        public ParticleSystem rainParticles;
        public ParticleSystem rainSplashParticles;
        public ParticleSystem harborRainParticles;
        public ParticleSystem harborSnowParticles;
        public Transform courtyardShelter;
        public BoxCollider lanternCap;
        public BoxCollider lanternClip;
        private float canvasCover;
        public ParticleSystem courtRainParticles;
        public ParticleSystem courtSnowParticles;
        public Material reedMaterial;
        public ParticleSystem snowParticles;
        public ParticleSystem dustMotesParticles;
        public ParticleSystem firefliesParticles;
        public ParticleSystem breezePetalsParticles;
        public ParticleSystem coastalSurfMistParticles;
        public ParticleSystem breakwaterSprayParticles;
        public ParticleSystem eavesRainDripParticles;
        public ParticleSystem eavesSlowDripParticles;
        public ParticleSystem eavesRainSplashParticles;
        public ParticleSystem eavesSnowDriftParticles;
        public ParticleSystem treeShedLeavesParticles;
        public GameObject eavesSnowIciclesObj;
        public Material coastalSprayMaterial;
        public Material treeCanopyMaterial;

        [Header("Exterior Dynamic Weather Materials")]
        public Material[] outdoorWeatherMaterials;

        [Header("Interior Lamps (Driven by Comfort Brightness + Time)")]
        public Light[] interiorLights;
        public Transform cruiseLiner, cargoCoaster, highAircraft;
        public Material diningWindows, cafeWindows, cafeSign;
        public Material[] villageSurfaces;
        public Material districtWarmGlass, districtQuietGlass, districtRoadLamp, festoonGlass, grillSign;
        public Light[] duskFixtures;
        public Material junctionSignals;
        public Transform routeBus, passingCar, marineBeam;
        public Material trailGlow, marineHaze, marineLens;
        public float[] busHeights, carHeights;
        public Vector3[] coachRoute, villageRoute;
        public Quaternion[] coachRoll, villageRoll;
        private float beaconNight;
        public Material coilSnow, citrusLeaves;
        public ParticleSystem incenseSmoke;
        public AudioSource thunderSource;
        private double lastThunderSlot = -100000000.0;
        private double armedThunderSlot = -100000000.0;
        private float SunBreak(double timeSec){
            float a=Mathf.Sin(PhaseRadians(timeSec+73.0,405.0));
            float b=Mathf.Cos(PhaseRadians(timeSec-48.0,681.0));
            return Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.12f,.76f,.66f*a+.34f*b));
        }

        // The same weather front crosses every client, including late arrivals.
        private float WindFront(double seconds) {
            if (weatherOverride == 4 || weatherOverride == 5) return 1f;
            if (weatherOverride != 0) return 0f;
            float pressure = .64f * Mathf.Sin(PhaseRadians(seconds + 408, 1177))
                + .36f * Mathf.Cos(PhaseRadians(seconds - 171, 1889));
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.41f, .70f, pressure));
        }
        // Eight weather windows per game day. Two keep the ordinary weather field.
        // Dawn/afternoon and night windows alternate; the four other fronts rotate between days.
        private const int SeaFog = 1, Drizzle = 2, SunShower = 3, SummitSnow = 4, SnowDrift = 5, OffshoreStorm = 6;
        private int currentFront;
        private float frontWeight, frontPhase;
        public GameObject harborBankRoot,hillBankRoot,showerBankRoot;
        public Material summitMaterial, ridgeTop;
        public Renderer summitTerrain;
        public Material harborMist, hillCloud, showerShaft;
        public ParticleSystem driftSnow;
        public AudioSource drizzleDrops, snowWhisper, offshoreRumble;

        private int Forecast(double seconds, out float weight, out float phase)
        {
            double period = dayLengthSeconds > 60f ? dayLengthSeconds : 1800.0;
            double clock = seconds / period + 17.2 / 24.0;
            double day = Math.Floor(clock);
            double window = (clock - day) * 8.0;
            int slot = (int)Math.Floor(window);
            phase = (float)(window - slot);
            weight = 0f;
            if (weatherOverride != 0) return 0;
            int rotation = (int)(day - 6.0 * Math.Floor(day / 6.0));
            bool odd = rotation % 2 != 0;
            int kind;
            if (slot == (odd ? 7 : 0)) kind = OffshoreStorm;
            else if (slot == (odd ? 2 : 5)) kind = SunShower;
            else
            {
                int index = slot == 0 || slot == 7 ? 0 : slot == 2 || slot == 5 ? 1
                          : slot == 1 ? 2 : slot == 3 ? 3 : slot == 4 ? 4 : 5;
                int choice = (rotation + index) % 6;
                kind = choice == 0 ? SeaFog : choice == 1 ? Drizzle : choice == 2 ? SummitSnow : choice == 3 ? SnowDrift : 0;
            }
            if (kind == 0) return 0;
            float hour = ComputeGameHour(seconds);
            float daylight = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5.7f,7.1f,hour))
                           * (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(17.7f,19.1f,hour)));
            weight = Mathf.SmoothStep(0f,1f,Mathf.Min(phase,1f-phase)/.18f);
            if (kind == SunShower) weight *= daylight;
            if (kind == OffshoreStorm) weight *= 1f-daylight;
            return kind;
        }

        private float FrontWind(int kind,float phase)
        {
            if (kind == SnowDrift)
                return Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.25f,.50f,phase))*.94f;
            if (kind == SummitSnow) return .34f;
            return kind == SeaFog ? .18f : .12f;
        }

        private void ApplyWeatherVeil(GameObject bank,Material material,float opacity,float phase,Color tint)
        {
            bool visible=opacity>.001f;
            if(bank!=null && bank.activeSelf!=visible)bank.SetActive(visible);
            if(material==null || !visible)return;
            material.SetVector("_Weather",new Vector4(opacity,Mathf.Cos(phase),Mathf.Sin(phase),0));
            material.SetColor("_MistTint",tint);
        }

        private float FrontCloud(float normal,int kind,float weight)
        {
            float deck = kind == Drizzle ? .77f : kind == SummitSnow ? .53f
                       : kind == SnowDrift ? .36f : kind == SeaFog ? .13f : .10f;
            return Mathf.Lerp(normal,deck,weight);
        }

        private float OffshoreFlash(double seconds)
        {
            // Only the cloud bank at sea lights up. Thunder can arrive well after the light.
            double slot = Math.Floor(seconds / 41.0);
            float seed = (float)(slot - Math.Floor(slot/137.0)*137.0);
            float eventTime = 6f + 20f * (.5f+.5f*Mathf.Sin(seed*2.73f));
            float age = CycleSeconds(seconds,41.0) - eventTime;
            float delay = 11f + 5f * (.5f+.5f*Mathf.Cos(seed*1.72f));
            if (age >= delay && age < delay+1f && slot != lastOffshoreEcho)
            {
                lastOffshoreEcho = slot;
                float w, p;
                if (offshoreRumble != null && !offshoreRumble.mute && Forecast(seconds-age,out w,out p)==OffshoreStorm && w>.35f)
                {
                    offshoreRumble.volume = .104f*w*_natureVolumeScale*(1f-.33f*canvasCover);
                    offshoreRumble.Play();
                }
            }
            return age<0f || age>1.6f ? 0f : frontWeight * Mathf.Min(1f,age/.19f)*Mathf.Exp(-2.8f*Mathf.Max(0f,age-.19f));
        }
        private double lastOffshoreEcho = double.NegativeInfinity;


        private float windFront;
        private float crownWind;
        private float CoastalStorm(double seconds, float rain, float snow){
            double interval = weatherOverride == 5 ? 52.0 : 105.0;
            double slot=Math.Floor(seconds/interval);
            float phase=(float)(seconds-slot*interval);
            float seed=(float)(slot-Math.Floor(slot/1031.0)*1031.0);
            float choice=Mathf.Repeat(Mathf.Sin(seed*19.113f+.76f)*731.63f,1);
            if((weatherOverride!=5 && choice>.67f) || rain<.55f || snow>.09f || weatherOverride==1 || weatherOverride==3 || weatherOverride==4){
                armedThunderSlot=-100000000.0;
                return 0;
            }
            float distance=Mathf.Repeat(Mathf.Cos(seed*3.791f)*859.23f,1);
            float onset=8f+choice*(float)(interval-19.0);
            float age=phase-onset;
            if(age>=0 && age<1.15f)armedThunderSlot=slot;
            float echo=age-(2.9f+distance*3.8f);
            if(armedThunderSlot==slot && lastThunderSlot!=slot && echo>=0 && echo<1.35f){
                lastThunderSlot=slot;
                if(thunderSource!=null && !thunderSource.mute){
                    thunderSource.pitch=.90f+distance*.18f;
                    thunderSource.volume=(.131f-distance*.043f)*_rainVolumeScale*(1f-.24f*canvasCover);
                    thunderSource.Play();
                }
            }
            if (age < 0 || age > 1.15f) return 0f;
            float envelope = Mathf.Clamp01(age / .14f) * Mathf.Exp(-3.4f * Mathf.Max(0,age-.14f));
            return envelope * Mathf.Lerp(.30f,.49f,1f-distance);
        }
        public Material duskDiffuser;
        public Material[] hanjiGlowMaterials;
        public GameObject fairyLightsRoot;

        [Header("Audio Sources")]
        public AudioSource rainAudio;
        public AudioSource cricketsAudio;
        public AudioSource breezeAudio;
        public AudioSource oceanWavesAudio;
        public AudioSource closeWater;
        [System.NonSerialized] public float musicSpace=1f;
        public AudioSource eastTyres, westTyres, laneTyres, coachIdle;
        public float[] coastLine;
        private float nearSurf;
        private void StreetSound(AudioSource source,float speed,bool bus,float gain,Vector3 ear)
        {
            if(source==null || !source.gameObject.activeInHierarchy)return;
            float d2=(source.transform.position-ear).sqrMagnitude;
            float volume=(bus?.119f:.106f)*gain*(bus?.43f+.57f*speed:.12f+.88f*speed);
            source.volume=d2>529f?0f:volume*Mathf.SmoothStep(1f,0f,Mathf.InverseLerp(160f,529f,d2));
            if(d2<530f)source.pitch=Mathf.Lerp(bus?.89f:.735f,bus?1.09f:1.03f,speed);
        }
        private float busTravel, laneTravel;


        [Header("UI Readout")]
        public Text statusLabel;
        public Text clockLabel;
        public Text weatherButtonLabel;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            // Redraw the clock, status and weather-button labels for the current state.
            // Skipped until the first evaluation has run (Start draws them in the right language).
            if (_baseRatesCached) EvaluateCycleAndApply(GetSyncedSeconds(), .02f, true);
        }

        [Header("Rust-Style Global Time & Weather Config")]
        public float dayLengthSeconds = 1800f; // 30 real minutes = 24h game day
        [UdonSynced] public bool globalTimeMode = true;
        [UdonSynced] public float manualGameHour = 17.75f;
        // 0 = 자동 글로벌, 1 = 맑음, 2 = 비, 3 = 눈
        [UdonSynced] public int weatherOverride = 0;

        // The wall rheostat feeds only the indoor lamp circuit. Daylight,
        // the sky, outside lamps and the lantern battery retain their own gain.
        private const float EnvironmentGain=.85f;
        private float _brightnessMultiplier = EnvironmentGain;
        // Deliberately local. Only the clock and weather belong to the instance.
        [System.NonSerialized] public bool automaticLighting = true;
        [Header("Individual lamp lenses and shades")]
        public Material deckDiffuser;
        public Material[] fixtureShades;
        public float[] fixtureOutput;
        private int disabledLights;
        private bool lightSampleReady;
        private float lightNight, lightSunset, lightCloud, lampLevel, streetDarkness;
        private float sunLevel, shadowLevel;
        private Color directTint, ambientTint;
        private Quaternion lightRotation;
        private float _rainVolumeScale = 0.65f;
        private float _natureVolumeScale = 0.60f;

        private float _tickTimer = 0f;
        public bool IsHeavyCourtyardRain() { return _smoothRain >= .70f; }
        private float _smoothRain = 0f;
        private float _smoothSnow = 0f;
        private float _smoothOvercast = 0f;
        private float _surfaceWetness = 0f;
        private float _roofRunoff = 0f;
        private float _snowAccumulation = 0f;
        private float _icicleGrowth = 0f;
        private float _icicleMeltRate = 0f;
        private float _icicleFreezeDrip = 0f;
        private float _snowMeltRate = 0f;
        private float _treeLeafDensity = 1.0f;
        private float _treeAutumnTint = 0f;
        private float _leafShedActivity = 0f;
        private int lastShownFront=-1;
        private int _lastMinuteInt = -1;
        private float[] _turbineAngles;
        private float[] _turbineSpeeds;

        // Cached base emission rates for continuous gradual particle intensity ramping (UdonSharp-safe)
        private bool _baseRatesCached = false;
        private float _baseRainRate = 850f;
        private float _baseCourtRainRate = 119f, _baseCourtSnowRate = 29f;
        private float _baseRainSplashRate = 190f;
        private float _baseSnowRate = 340f;
        private float _baseFirefliesRate = 6.5f;
        private float _basePetalsRate = 5.5f;
        private float _baseCoastalSurfRate = 6.5f;
        private float _baseBreakwaterSprayRate = 5.2f;
        private float _baseEavesRainDripRate = 185f;
        private float _baseEavesSlowDripRate = 28f;
        private float _baseEavesRainSplashRate = 135f;
        private float _baseEavesSnowDriftRate = 105f;
        private float _baseTreeShedLeavesRate = 38f;

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            if(summitTerrain!=null && summitMaterial!=null)
            {
                var land=summitTerrain.bounds;
                summitMaterial.SetVector("_SummitRange",new Vector4(land.min.y,land.max.y,0,0));
            }
            UpdateRealClocks();
            CacheParticleBaseRates();
            double nowSec = GetSyncedSeconds();
            InitWindTurbines(nowSec);
            SimulateInitialInertia(nowSec);
            EvaluateCycleAndApply(nowSec, 0.15f, true);
        }

        private bool starsVisible;

        private void Update()
        {
            double nowSec = GetSyncedSeconds();
            // Meteor heads travel every frame. Double precision is retained before wrapping.
            if (starsVisible && skyboxMaterial != null)
                skyboxMaterial.SetFloat("_MarinePhase",(float)((nowSec % 96.0 + 96.0) % 96.0));
            UpdateWindTurbines(nowSec, Time.deltaTime);
            MoveVillageTraffic(nowSec, true);
            MoveVillageTraffic(nowSec, false);
            MoveCoast(nowSec, false);
            MoveCoast(nowSec, true);
            RotateMarineBeacon(nowSec);
            _tickTimer += Time.deltaTime;
            if (_tickTimer >= 0.15f)
            {
                UpdateRealClocks();
                float dt = _tickTimer;
                _tickTimer = 0f;
                EvaluateCycleAndApply(nowSec, dt, false);
            }
        }

        public void SetGlobalTime()
        {
            if (!OwnEnvironment(nameof(SetGlobalTime))) return;
            globalTimeMode = true;
            RequestSerialization();
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void SetPresetDay()
        {
            if (!OwnEnvironment(nameof(SetPresetDay))) return;
            globalTimeMode = false;
            manualGameHour = 13.25f;
            RequestSerialization();
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void SetPresetSunset()
        {
            if (!OwnEnvironment(nameof(SetPresetSunset))) return;
            globalTimeMode = false;
            manualGameHour = 17.80f;
            RequestSerialization();
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void SetPresetNight()
        {
            if (!OwnEnvironment(nameof(SetPresetNight))) return;
            globalTimeMode = false;
            manualGameHour = 22.60f;
            RequestSerialization();
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        // Backward-compatible event aliases
        public void SetAutoKst() { SetGlobalTime(); }
        public void SetPresetAfternoon() { SetPresetDay(); }
        public void SetPresetClearNight() { SetPresetNight(); }
        public void SetPresetRainyNight()
        {
            if (!OwnEnvironment(nameof(SetPresetRainyNight))) return;
            globalTimeMode = false;
            manualGameHour = 20.40f;
            weatherOverride = 2;
            RequestSerialization();
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public void CycleWeatherMode()
        {
            if (!OwnEnvironment(nameof(CycleWeatherMode))) return;
            weatherOverride = (weatherOverride + 1) % 6;
            RequestSerialization();
            EvaluateCycleAndApply(GetSyncedSeconds(), 0.05f, true);
        }

        public Transform wallHourHand, wallMinuteHand, wallSecondHand;
        public Text computerClock;
        public Text[] additionalDeviceClocks;
        private int lastRealSecond = -1;
        private int lastRealMinute = -1; // minute of day in UTC+9

        // Both locations share a four-hour cycle on the same KST clock, including late joins.
        // Snow can advance the winter canopy locally without resetting the calendar.
        private float seasonHour;
        private Vector4 ShoreSeasons()
        {
            float year = Mathf.Repeat(seasonHour, 4f);
            float a = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.22f,.78f,year-Mathf.Floor(year)));
            Vector4 weights = year<1f ? new Vector4(1f-a,a,0,0) :
                              year<2f ? new Vector4(0,1f-a,a,0) :
                              year<3f ? new Vector4(0,0,1f-a,a) : new Vector4(a,0,0,1f-a);
            float frost = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(_snowAccumulation*1.32f+_smoothSnow*.44f));
            return Vector4.Lerp(weights,new Vector4(0,0,0,1),frost);
        }


        private void UpdateRealClocks()
        {
            DateTime utc = Networking.GetNetworkDateTime();
            if (utc.Year < 2000) utc = DateTime.UtcNow;
            DateTime local = utc.AddHours(9);
            seasonHour = local.Hour % 4 + local.Minute / 60f + local.Second / 3600f;
            int minuteOfDay = local.Hour * 60 + local.Minute;
            if (local.Second == lastRealSecond && minuteOfDay == lastRealMinute) return;
            lastRealSecond = local.Second;
            float minutes = local.Minute + local.Second / 60f;
            if (wallHourHand != null) wallHourHand.localRotation = Quaternion.Euler(0,0,-30f*(local.Hour%12 + minutes/60f));
            if (wallMinuteHand != null) wallMinuteHand.localRotation = Quaternion.Euler(0,0,-6f*minutes);
            if (wallSecondHand != null) wallSecondHand.localRotation = Quaternion.Euler(0,0,-6f*local.Second);
            if (lastRealMinute != minuteOfDay) {
                string display = local.ToString("HH:mm");
                if (computerClock != null) computerClock.text = display;
                if (additionalDeviceClocks != null)
                    for (int i = 0; i < additionalDeviceClocks.Length; i++)
                        if (additionalDeviceClocks[i] != null) additionalDeviceClocks[i].text = display;
                lastRealMinute = minuteOfDay;
            }
        }

        private bool OwnEnvironment(string action)
        {
            if (!Utilities.IsValid(Networking.LocalPlayer) || Networking.IsOwner(gameObject)) return true;
            SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.Owner, action);
            return false;
        }

        public override void OnDeserialization()
        {
            double now = GetSyncedSeconds();
            SimulateInitialInertia(now);
            EvaluateCycleAndApply(now, .15f, true);
        }
        public void SetBrightnessMultiplier(float mult)
        {
            _brightnessMultiplier = Mathf.Clamp(mult, 0.30f, 1.25f);
            if (!lightSampleReady) EvaluateCycleAndApply(GetSyncedSeconds(), 0.02f, true);
            else ApplyFixtures();
        }

        public void SetAutomaticLighting(bool followClock)
        {
            automaticLighting = followClock;
            if (followClock || !lightSampleReady)
                EvaluateCycleAndApply(GetSyncedSeconds(), .02f, true);
        }

        public bool IsFixtureOn(int slot)
        {
            return ((slot >= 0 && slot < 16) || slot == 20 || slot == 21) && (disabledLights & (1 << slot)) == 0;
        }

        // One light update per press. The two outside photocells keep their masks.
        public void SetFixtureBank(int mask,bool on)
        {
            mask &= 65535;
            if (on) disabledLights &= ~mask;
            else disabledLights |= mask;
            ApplyFixtures();
        }

        public void ToggleFixture(int slot)
        {
            if (slot < 0 || (slot >= 16 && slot != 20 && slot != 21)) return;
            disabledLights ^= 1 << slot;
            if (slot>=20) { ApplyDuskFixtures(); return; }
            ApplyFixtures();
        }

        // The two house circuits arm their photocells independently. The road
        // lights beyond the gate always follow the original village schedule.
        private void ApplyDuskFixtures()
        {
            float deck = IsFixtureOn(20) ? streetDarkness : 0f;
            float court = IsFixtureOn(21) ? streetDarkness : 0f;
            if (duskFixtures != null)
            {
                for (int i=0; i<duskFixtures.Length; i++)
                {
                    Light light = duskFixtures[i];
                    if (light == null) continue;
                    float amount = i >= 5 ? streetDarkness : ((i==0 || i==3) ? deck : court);
                    light.intensity = amount * .85f;
                    light.enabled = amount > .015f;
                }
            }
            Color tint = new Color(1f,.63f,.32f) * .72f;
            if (duskDiffuser != null) duskDiffuser.SetColor("_EmissionColor",tint * court);
            if (deckDiffuser != null) deckDiffuser.SetColor("_EmissionColor",tint * deck);
        }

        private void ApplyFixtures()
        {
            float level = lampLevel * _brightnessMultiplier;
            if (interiorLights != null)
                for (int i = 0; i < interiorLights.Length; i++)
                {
                    Light lamp = interiorLights[i];
                    if (lamp == null) continue;
                    float power = fixtureOutput != null && i < fixtureOutput.Length ? fixtureOutput[i] : 1f;
                    lamp.intensity = IsFixtureOn(i) ? (i==9 ? EnvironmentGain : level) * power : 0f;
                    lamp.enabled = lamp.intensity > .02f;
                }

            // Appliance LEDs and the paper window material do not follow a room switch.
            Color baseGlow = new Color(1f,.81f,.52f) * .69f;
            Color warm = baseGlow * level;
            Color battery = baseGlow * EnvironmentGain;
            if (hanjiGlowMaterials != null)
                for (int i = 0; i < hanjiGlowMaterials.Length; i++)
                    if (hanjiGlowMaterials[i] != null)
                        hanjiGlowMaterials[i].SetColor("_EmissionColor", battery * lampLevel);
            if (fixtureShades != null)
                for (int i = 0; i < fixtureShades.Length; i++)
                    if (fixtureShades[i] != null)
                        fixtureShades[i].SetColor("_EmissionColor", IsFixtureOn(i) ? (i==9 ? battery : warm) : Color.black);

            if (festoonGlass != null)
                festoonGlass.SetColor("_EmissionColor", new Color(1f,.75f,.41f) *
                    (IsFixtureOn(6) ? Mathf.Lerp(.035f,.66f,streetDarkness) * _brightnessMultiplier : 0f));
            if (fairyLightsRoot != null)
                fairyLightsRoot.SetActive(IsFixtureOn(6) && (lightSunset + lightNight + lightCloud) > .25f);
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
            // Signed server timestamps are valid on either side of zero.
            return s;
        }

        private float CycleSeconds(double seconds, double period)
        {
            return (float)(seconds-Math.Floor(seconds/period)*period);
        }

        [Header("Coastal drive, metres sampled along each lane")]
        public Transform eastCompact, westCompact;
        public Vector3[] eastTrace, westTrace;
        public Vector4[] eastSuspension, westSuspension;
        public Material eastBody, westBody, laneCarPaint, coachPaint;
        public float eastMetres, westMetres;
        public Material coastalRoad, seasonalCrown, seasonalHills;
        public Material channelSurface, channelShips, islandWoodland;
        private bool inChannel;

        // Follow the instance clock without a network object or a physics simulation.
        private void MoveCoast(double seconds, bool west)
        {
            Transform car = west ? westCompact : eastCompact;
            if (car == null) return;
            Vector3[] trace = west ? westTrace : eastTrace;
            if (trace == null || trace.Length < 3) return;
            float length = west ? westMetres : eastMetres;
            float duration = length / (west ? 4.95f : 5.38f);
            float t = CycleSeconds(seconds + (west ? 21.0 : 0.0), duration + (west ? 40.0 : 31.0));
            bool visible = t < duration;
            if (car.gameObject.activeSelf != visible){
                car.gameObject.SetActive(visible);
                if(!visible && coastalRoad!=null && coastalRoad.HasProperty("_TrafficA"))
                    coastalRoad.SetVector(west?"_TrafficB":"_TrafficA",Vector4.zero);
            }
            if (!visible) return;
            float progress = t / duration;
            float f = progress * (trace.Length - 1);
            int i = Mathf.Min((int)f, trace.Length-2);
            Vector3 a=trace[Mathf.Max(i-1,0)], b=trace[i], c=trace[i+1], d=trace[Mathf.Min(i+2,trace.Length-1)];
            Vector3 heading=Vector3.Lerp(c-a,d-b,f-i);
            car.SetPositionAndRotation(Vector3.Lerp(b,c,f-i),Quaternion.LookRotation(heading));
            Material paint=west ? westBody : eastBody;
            if (paint!=null)
            {
                float dist=progress*length;
                float fade=Mathf.SmoothStep(0f,1f,Mathf.Min(dist,length-dist)/8f);
                paint.SetVector("_Drive",new Vector4(dist/.297f,fade,streetDarkness,_surfaceWetness));
                Vector4[] ride=west?westSuspension:eastSuspension;
                if(ride!=null && ride.Length>1){
                    float cursor=progress*(ride.Length-1);
                    int slot=Mathf.Min((int)cursor,ride.Length-2);
                    paint.SetVector("_Travel",Vector4.Lerp(ride[slot],ride[slot+1],cursor-slot));
                }
                if(coastalRoad!=null && coastalRoad.HasProperty("_TrafficA")){
                    Vector3 p=car.position;
                    // Assign the flattened vector explicitly. Mutating Normalize() on a struct
                    // can leave the original slope-dependent XZ length in the Udon VM.
                    Vector3 forward=car.forward;
                    Vector2 axis=new Vector2(forward.x,forward.z).normalized;
                    coastalRoad.SetVector(west?"_TrafficB":"_TrafficA",new Vector4(p.x,p.z,axis.x*fade,axis.y*fade));
                }
            }
        }


        private void MoveVillageTraffic(double seconds,bool bus)
        {
            Transform vehicle=bus?routeBus:passingCar;
            if(vehicle==null)return;
            // Start farther around the corner without changing the arrival or
            // departure time at the existing stop. Speed also drives the local motor sound.
            float t=CycleSeconds(seconds+7.0-(bus?0:56),bus?224:112);
            float start=bus?3:12, arrive=bus?36:39, leave=63.4f, end=bus?96:90;
            Vector3[] route=bus?coachRoute:villageRoute;
            Quaternion[] roll=bus?coachRoll:villageRoll;
            bool visible=t>=start && t<=end && route!=null && roll!=null && route.Length>2 && route.Length==roll.Length;
            if(vehicle.gameObject.activeSelf!=visible)vehicle.gameObject.SetActive(visible);
            if(!visible)return;
            float part=t<leave?Mathf.InverseLerp(start,arrive,t):Mathf.InverseLerp(leave,end,t);
            float rolling=4f*part*(1f-part);
            if(bus)busTravel=rolling;else laneTravel=rolling;
            // Hold the front of each body behind the painted bar, including the
            // projecting mirrors and the turn of the carriageway at the stop.
            float stop=bus?8.72f:-6.27f;
            float reach=(route.Length-1)*.5f;
            float from=bus?reach:-reach;
            float s=t<leave?Mathf.SmoothStep(from,stop,part):Mathf.SmoothStep(stop,-from,part);
            float station=s+reach;
            int i=Mathf.Min(route.Length-2,Mathf.FloorToInt(station));
            float blend=station-i;
            vehicle.SetPositionAndRotation(Vector3.Lerp(route[i],route[i+1],blend),Quaternion.Slerp(roll[i],roll[i+1],blend));
            if(bus && coachPaint!=null){
                float brake=(t>arrive-3.9f && t<leave-.3f)?1f:0f;
                float signal=t>arrive-4.2f && t<arrive+.84f?1f:(t>leave-2.88f && t<leave+2.62f?-1f:0f);
                coachPaint.SetVector("_Motion",new Vector4((2f*reach-station)/.46f,brake,signal,t*1.36f));
            }
            if(!bus && laneCarPaint!=null)laneCarPaint.SetVector("_Drive",new Vector4(station/.324f,1f,streetDarkness,_surfaceWetness));
        }

        private void RotateMarineBeacon(double seconds)
        {
            if(marineBeam==null)return;
            bool active=beaconNight>.025f;
            if(marineBeam.gameObject.activeSelf!=active)marineBeam.gameObject.SetActive(active);
            if(!active)return;
            marineBeam.rotation=Quaternion.Euler(0,CycleSeconds(seconds,16)*22.5f,0);
            Vector3 inland=-marineBeam.position;inland.y=0;
            float seaward=Mathf.InverseLerp(.35f,-.25f,Vector3.Dot(marineBeam.forward,inland.normalized));
            marineHaze.SetFloat("_Strength",beaconNight*seaward);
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

        private float ShowerLevel(double cell)
        {
            double seed = Math.Sin(cell * 91.371 + 13.057) * 43758.5453;
            float u = (float)(seed - Math.Floor(seed));
            return u < .32f ? Mathf.Lerp(.13f,.33f,u/.32f) :
                 (u < .67f ? Mathf.Lerp(.34f,.65f,(u-.32f)/.35f) : Mathf.Lerp(.70f,1f,(u-.67f)/.33f));
        }
        private float AirMass(double seconds)
        {
            return .62f*Mathf.Sin(PhaseRadians(seconds+41.0,1933.0)) + .38f*Mathf.Sin(PhaseRadians(seconds+503.0,3119.0));
        }

        private void EvaluateWeatherField(
            double serverSec,
            out float rainTarget, out float snowTarget,
            out float gust, out float cloudWobble, out int kind, out float weight, out float phase, out float wind)
        {
            // Non-uniform incommensurate-wave synced weather field (avoid predictable repeating timers)
            float sig =
                0.48f * Mathf.Sin(PhaseRadians(serverSec, 417.0)) +
                0.34f * Mathf.Sin(PhaseRadians(serverSec + 113.0, 739.0)) +
                0.18f * Mathf.Sin(PhaseRadians(serverSec + 271.0, 1291.0));

            float coldFront = AirMass(serverSec);

            float g1 = PhaseRadians(serverSec, 19.0);
            float g2 = PhaseRadians(serverSec + 7.0, 43.0);
            float g3 = PhaseRadians(serverSec + 23.0, 97.0);
            gust = Mathf.Clamp01(0.50f + 0.30f * Mathf.Sin(g1) + 0.20f * Mathf.Cos(g2));
            cloudWobble = Mathf.Clamp01(0.50f + 0.30f * Mathf.Sin(g2) + 0.20f * Mathf.Cos(g3));

            double stormClock=serverSec/79.0;
            double slot=Math.Floor(stormClock);
            float showerPhase=(float)(stormClock-slot);
            float shower=Mathf.Lerp(ShowerLevel(slot),ShowerLevel(slot+1),Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.66f,1f,showerPhase)));
            rainTarget = 0f;
            snowTarget = 0f;

            float front=WindFront(serverSec);
            kind=Forecast(serverSec,out weight,out phase);
            wind=Mathf.Lerp(front,FrontWind(kind,phase),weight);
            gust=Mathf.Lerp(gust,.78f+.22f*gust,wind);
            if(weatherOverride==5){
                rainTarget=.86f+.14f*gust;
                return;
            }
            if (weatherOverride == 1 || weatherOverride == 4)
            {
                return;
            }
            if (weatherOverride == 2)
            {
                rainTarget = shower * (.91f + .09f * gust);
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
                rainTarget = stormStrength * shower * (1f - snowRatio);
                snowTarget = stormStrength * snowRatio;
                rainTarget *= 1f-front;
                snowTarget *= 1f-front;
            }
            if (weight > 0f)
            {
                float localRain = kind == Drizzle ? .17f+.07f*shower : kind == SummitSnow ? .38f+.21f*shower : 0f;
                // The first part of the drifting-snow front lays powder before the wind lifts it.
                float localSnow = kind == SnowDrift ? .85f*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.22f,.43f,phase))) : 0f;
                rainTarget=Mathf.Lerp(rainTarget,localRain,weight);
                snowTarget=Mathf.Lerp(snowTarget,localSnow,weight);
                if(kind==SeaFog || kind==OffshoreStorm)
                    gust=Mathf.Lerp(gust,.20f+.18f*gust,weight);
            }
        }

        private void CacheParticleBaseRates()
        {
            if (_baseRatesCached) return;
            _baseRatesCached = true;
            _baseRainRate = ReadBaseRate(rainParticles, 850f);
            _baseCourtRainRate = ReadBaseRate(courtRainParticles, 119f);
            _baseCourtSnowRate = ReadBaseRate(courtSnowParticles, 29f);
            _baseRainSplashRate = ReadBaseRate(rainSplashParticles, 190f);
            _baseSnowRate = ReadBaseRate(snowParticles, 340f);
            _baseFirefliesRate = ReadBaseRate(firefliesParticles, 6.5f);
            _basePetalsRate = ReadBaseRate(breezePetalsParticles, 5.5f);
            _baseCoastalSurfRate = ReadBaseRate(coastalSurfMistParticles, 6.5f);
            _baseBreakwaterSprayRate = ReadBaseRate(breakwaterSprayParticles, 5.2f);
            _baseEavesRainDripRate = ReadBaseRate(eavesRainDripParticles, 185f);
            _baseEavesSlowDripRate = ReadBaseRate(eavesSlowDripParticles, 28f);
            _baseEavesRainSplashRate = ReadBaseRate(eavesRainSplashParticles, 135f);
            _baseEavesSnowDriftRate = ReadBaseRate(eavesSnowDriftParticles, 105f);
            _baseTreeShedLeavesRate = ReadBaseRate(treeShedLeavesParticles, 38f);
        }

        private float ReadBaseRate(ParticleSystem ps, float fallback)
        {
            if (ps == null) return fallback;
            ParticleSystem.EmissionModule em = ps.emission;
            float r = em.rateOverTimeMultiplier;
            return r > 0.01f ? r : fallback;
        }

        private void ResetWeatherInertia()
        {
            _surfaceWetness = 0f;
            _roofRunoff = 0f;
            _snowAccumulation = 0f;
            _icicleGrowth = 0f;
            _icicleMeltRate = 0f;
            _icicleFreezeDrip = 0f;
            _snowMeltRate = 0f;
            _treeLeafDensity = 1.0f;
            _treeAutumnTint = 0f;
            _leafShedActivity = 0f;
            _smoothRain = 0f;
            _smoothSnow = 0f;
            _smoothOvercast = 0f;
        }

        private void SimulateInitialInertia(double nowSec)
        {
            autoReady=false;
            if (weatherOverride==0) return;
            ResetWeatherInertia();
            float r,s,g,cw,w,p,wind;
            int kind;
            for (int step = 24; step >= 0; step--)
            {
                double tSample = nowSec - (double)step * 5.0;
                float hrSample = ComputeGameHour(tSample);
                bool isDaySample = hrSample >= 5.5f && hrSample <= 18.8f;
                EvaluateWeatherField(tSample, out r,out s,out g,out cw,out kind,out w,out p,out wind);
                _smoothRain = Mathf.Lerp(_smoothRain, r, 0.72f);
                _smoothSnow = Mathf.Lerp(_smoothSnow, s, 0.72f);
                float pMax = Mathf.Clamp01(Mathf.Max(r + s, _smoothRain + _smoothSnow));
                float ovTarget = Mathf.Clamp01(Mathf.Pow(pMax, 0.72f) * 0.94f + cw * 0.06f * pMax);
                _smoothOvercast = Mathf.Lerp(_smoothOvercast, ovTarget, 0.62f);
                float cVis = 1f - _smoothOvercast * 0.85f;
                StepSurfaceInertia(_smoothRain, _smoothSnow, 5.0f, isDaySample, cVis, g, 0f);
            }
        }

        // Two shared four-second samples bracket render time. Reconstruct their history on
        // the same clock grid for a fresh join, a suspended client, or a settings change.
        private double autoTick;
        private bool autoReady, autoGlobal;
        private float autoHour, autoPeriod;
        private float[] autoLow = new float[13], autoHigh = new float[13];
        private void AdvanceAutoSample(double seconds,float dt)
        {
            float rain,snow,gust,cloud,wind,weight,phase;
            int kind;
            EvaluateWeatherField(seconds,out rain,out snow,out gust,out cloud,out kind,out weight,out phase,out wind);
            float blend=1f-Mathf.Exp(-.245f*dt);
            _smoothRain=Mathf.Lerp(_smoothRain,rain,blend);
            _smoothSnow=Mathf.Lerp(_smoothSnow,snow,blend);
            float prec=Mathf.Clamp01(Mathf.Max(rain+snow,_smoothRain+_smoothSnow));
            float target=FrontCloud(Mathf.Clamp01(Mathf.Pow(prec,.72f)*.94f+cloud*.06f*prec),kind,weight);
            _smoothOvercast=Mathf.Lerp(_smoothOvercast,target,1f-Mathf.Exp(-.175f*dt));
            float hour=ComputeGameHour(seconds);
            StepSurfaceInertia(_smoothRain,_smoothSnow,dt,hour>=5.5f && hour<=18.8f,1f-.85f*_smoothOvercast,gust,kind==SnowDrift ? weight : 0f);
        }
        private void RebuildAutoSample(double tick)
        {
            ResetWeatherInertia();
            double anchor = Math.Floor(tick/32.0)*128.0;
            for(int i=95;i>=0;i--) AdvanceAutoSample(anchor-i*5.0,5f);
            for(double t=anchor+4.0;t<=tick*4.0;t+=4.0) AdvanceAutoSample(t,4f);
        }
        private void FillNextAutoSample()
        {
            double next=autoTick+1.0;
            if(next==32.0*Math.Floor(next/32.0)) RebuildAutoSample(next);
            else AdvanceAutoSample(next*4.0,4f);
            StoreAutoState(autoHigh);
        }
        private void ApplyAutoWeather(double seconds)
        {
            double tick=Math.Floor(seconds/4.0);
            if(!autoReady || autoGlobal!=globalTimeMode || autoHour!=manualGameHour || autoPeriod!=dayLengthSeconds || tick<autoTick || tick-autoTick>8.0){
                autoReady=true;autoGlobal=globalTimeMode;autoHour=manualGameHour;autoPeriod=dayLengthSeconds;
                autoTick=tick;
                RebuildAutoSample(tick);
                StoreAutoState(autoLow);
                FillNextAutoSample();
            }
            while(autoTick<tick){
                autoTick+=1.0;
                float[] swap=autoLow;autoLow=autoHigh;autoHigh=swap;
                ReadAutoState(autoLow,autoLow,0f);
                FillNextAutoSample();
            }
            ReadAutoState(autoLow,autoHigh,(float)(seconds/4.0-tick));
        }

        private void StoreAutoState(float[] values)
        {
            values[0]=_smoothRain;
            values[1]=_smoothSnow;
            values[2]=_smoothOvercast;
            values[3]=_surfaceWetness;
            values[4]=_roofRunoff;
            values[5]=_snowAccumulation;
            values[6]=_icicleGrowth;
            values[7]=_icicleMeltRate;
            values[8]=_icicleFreezeDrip;
            values[9]=_snowMeltRate;
            values[10]=_treeLeafDensity;
            values[11]=_treeAutumnTint;
            values[12]=_leafShedActivity;
        }
        private void ReadAutoState(float[] a,float[] b,float blend)
        {
            _smoothRain=Mathf.Lerp(a[0],b[0],blend);
            _smoothSnow=Mathf.Lerp(a[1],b[1],blend);
            _smoothOvercast=Mathf.Lerp(a[2],b[2],blend);
            _surfaceWetness=Mathf.Lerp(a[3],b[3],blend);
            _roofRunoff=Mathf.Lerp(a[4],b[4],blend);
            _snowAccumulation=Mathf.Lerp(a[5],b[5],blend);
            _icicleGrowth=Mathf.Lerp(a[6],b[6],blend);
            _icicleMeltRate=Mathf.Lerp(a[7],b[7],blend);
            _icicleFreezeDrip=Mathf.Lerp(a[8],b[8],blend);
            _snowMeltRate=Mathf.Lerp(a[9],b[9],blend);
            _treeLeafDensity=Mathf.Lerp(a[10],b[10],blend);
            _treeAutumnTint=Mathf.Lerp(a[11],b[11],blend);
            _leafShedActivity=Mathf.Lerp(a[12],b[12],blend);
        }

        private void StepSurfaceInertia(float r, float s, float dt, bool isDayArc, float clearVis, float gust, float coldWind)
        {
            // 1. Ground/stone surface wetness inertia
            float wetTarget = Mathf.Clamp01(Mathf.Max(r * 1.12f, s * 0.24f));
            if (wetTarget > _surfaceWetness)
            {
                _surfaceWetness = Mathf.Min(wetTarget, _surfaceWetness + 0.060f * dt);
            }
            else
            {
                // Melted snow leaves ground gently damp until clear & dry
                float dampFloor = _snowAccumulation * 0.22f;
                float target = Mathf.Max(wetTarget, dampFloor);
                _surfaceWetness = Mathf.Max(target, _surfaceWetness - 0.014f * dt);
            }

            // 2. Physical roof rainwater runoff inertia (roof saturates slightly behind rain, drains slowly afterward)
            float runoffTarget = Mathf.Clamp01(r * 1.05f);
            if (runoffTarget > _roofRunoff)
            {
                _roofRunoff = Mathf.Min(runoffTarget, _roofRunoff + 0.048f * dt);
            }
            else
            {
                _roofRunoff = Mathf.Max(runoffTarget, _roofRunoff - 0.018f * dt);
            }

            // 3. Snow accumulation & gradual melt
            float prevSnow = _snowAccumulation;
            bool isWarmThaw = (r > 0.10f) || (isDayArc && coldWind < .5f && clearVis > 0.45f && s < 0.05f);
            if (s > 0.08f)
            {
                float snowTarget = Mathf.Clamp01(0.25f + s * 0.80f);
                // A weakening flurry can add less snow without removing the layer already on the ground.
                if (_snowAccumulation < snowTarget)
                    _snowAccumulation = Mathf.Min(snowTarget, _snowAccumulation + (0.018f + 0.024f * s) * dt);
            }
            else if (isWarmThaw || _snowAccumulation <= 0.25f)
            {
                float meltRate = 0.012f + r * 0.036f + (isDayArc ? clearVis * 0.008f : 0f);
                _snowAccumulation = Mathf.Max(0f, _snowAccumulation - meltRate * Mathf.Lerp(1f, .14f, coldWind) * dt);
            }
            else
            {
                // Cold night post-snow: snow lingers slowly rather than vanishing immediately
                _snowAccumulation = Mathf.Max(0f, _snowAccumulation - 0.0025f * Mathf.Lerp(1f, .18f, coldWind) * dt);
            }
            _snowMeltRate = dt > 0.0001f ? Mathf.Clamp01((prevSnow - _snowAccumulation) / (0.050f * dt)) : 0f;

            // 4. Natural-law 4-phase icicle lifecycle (Seepage -> Freezing Growth -> Fixed Rigid Ice -> Thawing Drip)
            float prevIcicle = _icicleGrowth;
            _icicleFreezeDrip = 0f;
            if (s > 0.08f && _snowAccumulation > 0.18f)
            {
                // Phase B: Water drips off slightly warm roof snow and freezes layer by layer into growing icicles
                float icicleTarget = Mathf.InverseLerp(0.18f, 0.90f, _snowAccumulation);
                if (icicleTarget > _icicleGrowth)
                {
                    _icicleGrowth = Mathf.Min(icicleTarget, _icicleGrowth + 0.011f * dt);
                    _icicleFreezeDrip = 0.28f;
                }
                else
                {
                    _icicleFreezeDrip = 0.14f;
                }
            }
            else if (s > 0.05f && _snowAccumulation > 0.14f)
            {
                // Phase A: Early roof-snow seepage before icicles begin elongating
                _icicleFreezeDrip = 0.18f;
            }
            else if (!isWarmThaw && _snowAccumulation > 0.25f && _icicleGrowth > 0.05f)
            {
                // Phase C: Frozen fixed ice (얼음이 고정) — holds length steadily in cold night/overcast air, tip dripping pauses!
                _icicleFreezeDrip = 0f;
            }
            else
            {
                // Phase D: Warm daytime sun or warm rain thaws icicles slowly, actively dripping meltwater
                float thawSpeed = 0.010f + r * 0.028f + (isDayArc ? clearVis * 0.008f : 0f);
                _icicleGrowth = Mathf.Max(0f, _icicleGrowth - thawSpeed * dt);
            }
            _icicleMeltRate = dt > 0.0001f ? Mathf.Clamp01((prevIcicle - _icicleGrowth) / (0.036f * dt)) : 0f;

            // 5. Gradual seasonal tree canopy leaf shedding & regrowth (lush green <-> sparse russet winter branches)
            float prevLeaf = _treeLeafDensity;
            if (s > 0.08f || _snowAccumulation > 0.14f)
            {
                float targetLeaf = Mathf.Lerp(1.0f, 0.74f, Mathf.Clamp01(_snowAccumulation * 1.15f));
                float targetAutumn = Mathf.Clamp01(_snowAccumulation * .38f);
                if (targetLeaf < _treeLeafDensity)
                {
                    _treeLeafDensity = Mathf.Max(targetLeaf, _treeLeafDensity - 0.012f * dt);
                }
                _treeAutumnTint = Mathf.MoveTowards(_treeAutumnTint, targetAutumn, 0.018f * dt);
            }
            else if (_snowAccumulation < 0.10f && s < 0.05f)
            {
                _treeLeafDensity = Mathf.Min(1.0f, _treeLeafDensity + 0.014f * dt);
                _treeAutumnTint = Mathf.Max(0f, _treeAutumnTint - 0.016f * dt);
            }
            float shedRate = dt > 0.0001f ? Mathf.Clamp01((prevLeaf - _treeLeafDensity) / (0.012f * dt)) : 0f;
            float gustShed = (_treeLeafDensity > 0.22f && gust > 0.72f)
                ? Mathf.InverseLerp(0.72f, 1.0f, gust) * (0.18f + 0.35f * _treeAutumnTint)
                : 0f;
            _leafShedActivity = Mathf.Clamp01(shedRate * 0.85f + gustShed);
        }

        private void EvaluateCycleAndApply(double serverSec, float dt, bool forceClock)
        {
            if (!_baseRatesCached) CacheParticleBaseRates();
            float gameHour = ComputeGameHour(serverSec);

            float rainTarget, snowTarget, gust, cloudWobble;
            EvaluateWeatherField(serverSec,out rainTarget,out snowTarget,out gust,out cloudWobble,
                out currentFront,out frontWeight,out frontPhase,out windFront);
            if(weatherOverride==0) ApplyAutoWeather(serverSec);
            else
            {
                autoReady=false;
                float precipBlend=Mathf.Clamp01(dt*.22f);
                _smoothRain=Mathf.Lerp(_smoothRain,rainTarget,precipBlend);
                _smoothSnow=Mathf.Lerp(_smoothSnow,snowTarget,precipBlend);
                float lead=Mathf.Clamp01(Mathf.Max(rainTarget+snowTarget,_smoothRain+_smoothSnow));
                float target=Mathf.Clamp01(Mathf.Pow(lead,.72f)*.94f+cloudWobble*.06f*lead);
                _smoothOvercast=Mathf.Lerp(_smoothOvercast,target,Mathf.Clamp01(dt*.16f));
            }
            float precip=Mathf.Clamp01(_smoothRain+_smoothSnow);
            float overcast = _smoothOvercast;
            float snowTint = precip > 0.02f ? Mathf.Clamp01(_smoothSnow / precip) : 0f;

            // Smooth Sunrise/Noon/Sunset/Night Weights & Solar Orbit
            float dawnGlow = Mathf.Exp(-Mathf.Pow((gameHour - 6.30f) / 1.15f, 2f));
            float duskGlow = Mathf.Exp(-Mathf.Pow((gameHour - 18.00f) / 1.35f, 2f));
            float sunsetW = Mathf.Clamp01(Mathf.Max(dawnGlow, duskGlow) * 1.12f);

            float eveningFall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18.55f, 20.30f, gameHour));
            float morningLift = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.80f, 6.60f, gameHour));
            float nightW = gameHour >= 12f ? eveningFall : morningLift;
            nightW = Mathf.Clamp01(nightW);
            // The automatic switch holds the lighting sample. Room dimmers stay live.
            // The sky, tide, precipitation and shared time continue to advance.
            bool updateLights = automaticLighting || !lightSampleReady;
            if (updateLights)
            {
                lightNight = nightW;
                lightSunset = sunsetW;
                lightCloud = overcast;
                streetDarkness = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(nightW + sunsetW * .38f + overcast * .33f));
                lampLevel = Mathf.Lerp(.66f, 1.14f, Mathf.Clamp01(sunsetW * .85f + nightW + overcast * .65f));
            }
            ApplyDuskFixtures();
            float darkness = streetDarkness;
            if (junctionSignals != null) junctionSignals.SetFloat("_SignalTime", CycleSeconds(serverSec,56));
            beaconNight=Mathf.SmoothStep(0,1,Mathf.Clamp01(nightW+sunsetW*.42f));
            if(trailGlow!=null)trailGlow.SetColor("_EmissionColor",new Color(1f,.62f,.29f)*beaconNight*2.1f);
            if(marineLens!=null)marineLens.SetColor("_EmissionColor",new Color(1f,.91f,.73f)*beaconNight*1.9f);
            UpdateDistantTraffic(serverSec,gameHour,overcast);
            if(villageSurfaces!=null)for(int i=0;i<villageSurfaces.Length;i++)if(villageSurfaces[i]!=null)villageSurfaces[i].SetFloat("_Night",darkness);
            if(cafeWindows!=null)cafeWindows.SetColor("_EmissionColor",new Color(.96f,.83f,.65f)*(.13f+.29f*darkness));
            if(cafeSign!=null)cafeSign.SetColor("_EmissionColor",new Color(.92f,.94f,.85f)*(.13f+.24f*darkness));
            if(diningWindows!=null)diningWindows.SetColor("_EmissionColor",new Color(1f,.86f,.66f)*(.19f+.39f*darkness));
            if(grillSign!=null)grillSign.SetColor("_EmissionColor",new Color(1f,.85f,.65f)*(.10f+.57f*darkness));
            if(districtWarmGlass!=null)districtWarmGlass.SetColor("_EmissionColor",new Color(.046f,.060f,.071f)+new Color(.53f,.34f,.18f)*darkness*.54f);
            if(districtQuietGlass!=null)districtQuietGlass.SetColor("_EmissionColor",new Color(.040f,.053f,.064f)+new Color(.15f,.20f,.23f)*darkness*.32f);
            if(districtRoadLamp!=null)districtRoadLamp.SetColor("_EmissionColor",new Color(.88f,.72f,.52f)*darkness*1.18f);
            float clearVis = 1f - overcast * 0.85f;
            float dayVis = Mathf.Clamp01(1f - nightW - sunsetW * 0.75f);
            Vector4 seasons = ShoreSeasons();
            if (seasonalCrown != null)
            {
                seasonalCrown.SetVector("_Seasons",seasons);
                seasonalCrown.SetVector("_Canopy",new Vector4(windFront,darkness,_snowAccumulation,_smoothRain));
            }
            if (seasonalHills != null) seasonalHills.SetVector("_Seasons",seasons);
            if (islandWoodland != null) islandWoodland.SetVector("_Seasons",seasons);
            float warmSeason = seasons.x * .74f + seasons.z * .44f;
            Color seasonalTint = new Color(1f+.042f*warmSeason-.056f*seasons.w,
                1f+.008f*seasons.x-.024f*seasons.w,1f-.056f*warmSeason+.016f*seasons.w);
            float winterCloud = 1f-.16f*_smoothSnow;

            // Continuous Sun/Moon Trajectory
            float elevRad = (gameHour - 6.0f) / 12.6f * Mathf.PI;
            bool isDayArc = gameHour >= 5.5f && gameHour <= 18.8f;

            // Step thermal/surface/runoff/icicle/canopy inertia using live solar arc & sky clarity
            if(weatherOverride!=0) StepSurfaceInertia(_smoothRain,_smoothSnow,dt,isDayArc,clearVis,gust,0f);
            // Match the eastern and western twilight arcs at the horizon, including midnight wrap.
            float solarWeight = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5.15f,6.65f,gameHour))
                              * (1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(18.15f,19.75f,gameHour)));
            float dayPhase=Mathf.Clamp01((gameHour-5.5f)/13.3f);
            float nightPhase=Mathf.Repeat(gameHour-18.8f,24f)/10.7f;
            float moonArc=Mathf.Sin(Mathf.PI*Mathf.Clamp01(nightPhase));
            float sunElevDeg=isDayArc?6f+48f*Mathf.Sin(dayPhase*Mathf.PI):6f+32f*moonArc;
            float sunAzimDeg=isDayArc?Mathf.Lerp(112f,212f,dayPhase):Mathf.Lerp(212f,112f,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(nightPhase)));
            Quaternion celRot=Quaternion.Euler(sunElevDeg,sunAzimDeg,0f);
            Vector3 toLight = -(celRot * Vector3.forward);

            Color daySunCol = new Color(1.0f, 0.966f, 0.915f);
            Color sunsetSunCol = new Color(1.0f, 0.70f, 0.44f);
            Color nightMoonCol = new Color(0.58f, 0.72f, 0.96f);
            Color stormCol = Color.Lerp(new Color(0.56f, 0.68f, 0.78f), new Color(0.76f, 0.82f, 0.92f), snowTint);

            Color celCol = Color.Lerp(daySunCol, sunsetSunCol, sunsetW);
            celCol = Color.Lerp(celCol, nightMoonCol, nightW);
            celCol = Color.Lerp(celCol, stormCol, overcast * 0.82f);

            celCol *= seasonalTint * winterCloud;
            // Cloud & gust solar modulation for organic sunlight feel
            float sunCloudDim = Mathf.Lerp(1.0f, 0.86f + 0.14f * cloudWobble, dayVis);
            float baseSunIntensity = Mathf.Lerp(.22f,Mathf.Lerp(.91f,.66f,sunsetW),solarWeight);
            baseSunIntensity = Mathf.Lerp(baseSunIntensity, Mathf.Lerp(.14f,.24f,solarWeight), overcast);
            float sunBreak=SunBreak(serverSec)*clearVis*clearVis*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.20f,.70f,toLight.y))*solarWeight;
            float fogBank=currentFront==SeaFog?frontWeight:0f;
            float lowDeck=currentFront==Drizzle?frontWeight:0f;
            float passingShower=currentFront==SunShower?frontWeight:0f;
            float rime = weatherOverride==0 ? .48f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.16f,-.71f,AirMass(serverSec))) : 0;
            float alpineFront = currentFront==SummitSnow || currentFront==SnowDrift ? frontWeight : 0;
            float alpineSnow = Mathf.Max(Mathf.Max(rime, alpineFront), Mathf.Max(_smoothSnow, _snowAccumulation));
            if (ridgeTop!=null) {
                ridgeTop.SetVector("_RidgeClimate",new Vector4(nightW,sunsetW,overcast,EnvironmentGain));
                ridgeTop.SetVector("_RidgeWater",new Vector4(alpineSnow,_smoothSnow,_smoothRain,fogBank));
                ridgeTop.SetVector("_CrownCycle",seasons);
                ridgeTop.SetVector("_AlpineLight",new Vector4(toLight.x,toLight.y,toLight.z,1f));
            }
            if (seasonalHills!=null) {
                seasonalHills.SetVector("_RidgeClimate",new Vector4(nightW,sunsetW,overcast,EnvironmentGain));
                seasonalHills.SetVector("_RidgeWater",new Vector4(alpineSnow,_smoothSnow,_smoothRain,fogBank));
                seasonalHills.SetVector("_CrownCycle",seasons);
                seasonalHills.SetVector("_AlpineLight",new Vector4(toLight.x,toLight.y,toLight.z,1f));
            }
            float offshore=currentFront==OffshoreStorm?frontWeight:0f;
            float blowing=currentFront==SnowDrift?frontWeight*FrontWind(currentFront,frontPhase):0f;
            sunBreak=Mathf.Max(sunBreak,passingShower*solarWeight*.86f);
            float flash=.46f*CoastalStorm(serverSec,_smoothRain,_smoothSnow);
            if (updateLights)
            {
                float noon = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.13f,.68f,toLight.y)) * dayVis * (1f-overcast);
                sunLevel = baseSunIntensity * sunCloudDim * (1f-.155f*noon) * (1f+(.22f-.095f*noon)*sunBreak);
                directTint = celCol;
                lightRotation = celRot;
                shadowLevel = Mathf.Lerp(.22f,.61f,solarWeight) * (1f-.53f*overcast);
            }
            // Lightning is transient and must never be frozen into the room.
            float finalSun = (sunLevel + (automaticLighting ? flash * .12f : 0f)) * EnvironmentGain;

            Color zenithCol = Color.Lerp(new Color(0.20f, 0.46f, 0.82f), new Color(0.16f, 0.20f, 0.42f), sunsetW);
            zenithCol = Color.Lerp(zenithCol, new Color(0.03f, 0.05f, 0.14f), nightW);
            Color horizonCol = Color.Lerp(new Color(0.76f, 0.88f, 0.96f), new Color(0.92f, 0.54f, 0.34f), sunsetW);
            horizonCol = Color.Lerp(horizonCol, new Color(0.10f, 0.16f, 0.30f), nightW);

            zenithCol *= seasonalTint * winterCloud;
            horizonCol *= seasonalTint * winterCloud;
            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetColor("_ZenithColor", zenithCol * EnvironmentGain);
                skyboxMaterial.SetColor("_HorizonColor", horizonCol * EnvironmentGain);
                skyboxMaterial.SetColor("_GroundColor", Color.Lerp(new Color(0.18f, 0.20f, 0.22f), new Color(0.04f, 0.05f, 0.08f), nightW) * EnvironmentGain);
                skyboxMaterial.SetColor("_SunColor", celCol);
                skyboxMaterial.SetVector("_SunDir", new Vector4(toLight.x, toLight.y, toLight.z, 0f));
                skyboxMaterial.SetFloat("_SunSize", Mathf.Lerp(0.045f, 0.064f, sunsetW));
                skyboxMaterial.SetFloat("_HorizonGlow", Mathf.Lerp(0.32f, 0.74f, sunsetW) * (1f - overcast * 0.7f));
                float stars = Mathf.Clamp01(nightW * (1f - overcast * 0.92f));
                if (stars > .01f && !starsVisible) skyboxMaterial.SetFloat("_MarinePhase",(float)((serverSec % 96.0 + 96.0) % 96.0));
                starsVisible = stars > .01f;
                skyboxMaterial.SetFloat("_StarIntensity", stars);
                skyboxMaterial.SetColor("_CloudTint", Color.Lerp(new Color(1.0f, 0.96f, 0.92f), new Color(0.98f, 0.68f, 0.48f), sunsetW) * EnvironmentGain);
                skyboxMaterial.SetColor("_CloudShadowTint", Color.Lerp(new Color(0.64f, 0.72f, 0.84f), new Color(0.42f, 0.36f, 0.48f), sunsetW) * EnvironmentGain);
                float low=PhaseRadians(serverSec,1150.0);
                float high=PhaseRadians(serverSec+44.0,1555.0);
                skyboxMaterial.SetVector("_CloudFlow",new Vector4(2.38f*Mathf.Sin(low),1.24f*Mathf.Cos(low),2.65f*Mathf.Sin(high),1.83f*Mathf.Cos(high)));
                skyboxMaterial.SetFloat("_DistantLightning",flash);
                float bow=passingShower*solarWeight*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.71f,.54f,toLight.y));
                skyboxMaterial.SetVector("_CoastalSky",new Vector4(bow,lowDeck,offshore,offshore>0f ? .52f*OffshoreFlash(serverSec):0f));
                skyboxMaterial.SetFloat("_CloudCoverage",Mathf.Clamp01(.40f+cloudWobble*.19f+overcast*.39f-.22f*sunBreak));
                skyboxMaterial.SetFloat("_SunsetWeight", sunsetW);
                skyboxMaterial.SetFloat("_NightWeight", nightW);
                skyboxMaterial.SetFloat("_OvercastWeight", overcast);
                skyboxMaterial.SetFloat("_SnowTint", snowTint);
                skyboxMaterial.SetFloat("_Exposure", Mathf.Clamp(0.88f * EnvironmentGain * winterCloud, 0.35f, 1.10f));
                RenderSettings.skybox = skyboxMaterial;
            }

            if (sunLightComfort != null)
            {
                sunLightComfort.transform.rotation = lightRotation;
                sunLightComfort.color = directTint;
                sunLightComfort.intensity = finalSun;
            }
            if (sunLightHighSpec != null)
            {
                sunLightHighSpec.transform.rotation = lightRotation;
                sunLightHighSpec.color = directTint;
                sunLightHighSpec.intensity = finalSun * 1.10f;
                sunLightHighSpec.shadowStrength = shadowLevel;
            }

            Color ambCol = Color.Lerp(new Color(0.50f, 0.54f, 0.59f), new Color(0.34f, 0.30f, 0.31f), sunsetW);
            ambCol = Color.Lerp(ambCol, new Color(0.11f, 0.14f, 0.21f), nightW);
            Color stormAmb = Color.Lerp(new Color(0.16f, 0.21f, 0.27f), new Color(0.28f, 0.31f, 0.38f), snowTint);
            stormAmb *= Mathf.Lerp(1.0f, 0.48f, nightW);
            ambCol = Color.Lerp(ambCol, stormAmb, overcast * 0.85f) * seasonalTint * winterCloud;
            if (updateLights) ambientTint = ambCol;
            lightSampleReady = true;
            RenderSettings.ambientLight = ambientTint * EnvironmentGain;

            Color fogCol = Color.Lerp(new Color(0.68f, 0.80f, 0.90f), new Color(0.74f, 0.54f, 0.42f), sunsetW);
            fogCol = Color.Lerp(fogCol, new Color(0.08f, 0.12f, 0.20f), nightW);
            fogCol = Color.Lerp(fogCol, Color.Lerp(new Color(0.12f, 0.18f, 0.24f), new Color(0.44f, 0.49f, 0.56f), snowTint) * Mathf.Lerp(1.0f, 0.42f, nightW), overcast);
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = Mathf.Lerp(0.0022f, 0.0060f, overcast);

            Color bankTint=Color.Lerp(fogCol,ambCol,.28f)*EnvironmentGain;
            float flow=PhaseRadians(serverSec,113.0);
            ApplyWeatherVeil(harborBankRoot,harborMist,fogBank,flow,bankTint);
            ApplyWeatherVeil(hillBankRoot,hillCloud,lowDeck,flow,bankTint);
            ApplyWeatherVeil(showerBankRoot,showerShaft,passingShower,flow,Color.Lerp(bankTint,new Color(.47f,.57f,.63f),.35f));
            if (summitMaterial!=null) summitMaterial.SetFloat("_AlpineSnow",alpineSnow);

            if (outdoorWeatherMaterials != null)
            {
                // Use the instance clock for the gust phase, and the shader clock between weather ticks.
                crownWind = weatherOverride==0 ? windFront : Mathf.MoveTowards(crownWind, windFront, .32f * dt);
                float windClockOffset = CycleSeconds(serverSec - Time.timeSinceLevelLoad, 64.0);
                Vector4 crownGust = new Vector4(crownWind, windClockOffset, 0f, 0f);
                Color skyGlowTint = Color.Lerp(horizonCol, stormAmb * 1.35f, overcast) * EnvironmentGain;
                for (int i = 0; i < outdoorWeatherMaterials.Length; i++)
                {
                    Material om = outdoorWeatherMaterials[i];
                    if (om != null)
                    {
                        om.SetFloat("_Wetness", _surfaceWetness);
                        om.SetFloat("_SnowAmount", _snowAccumulation);
                        om.SetFloat("_RainIntensity", Mathf.Clamp01(_smoothRain * (0.7f + 0.3f * gust)));
                        om.SetColor("_SkyTint", skyGlowTint);
                        if (om != reedMaterial && om.HasProperty("_CrownGust"))
                            om.SetVector("_CrownGust", crownGust);
                    }
                }
            }

            // Interior Lamps + Hanji + Fairy Bulbs + Distant Concept-2 Village Windows
            ApplyFixtures();
            if (villageWindowMaterial != null)
            {
                float villageGlow = Mathf.Clamp01(lightSunset * 0.65f + lightNight * 0.92f + lightCloud * 0.45f) * 0.33f;
                villageWindowMaterial.SetColor("_EmissionColor", new Color(1.0f, 0.52f, 0.14f) * villageGlow);
            }
            // Korean coastal road white LED streetlights vs warm golden-yellow residential alley lamps (smooth dusk/night ramp)
            float streetLampOn = Mathf.Lerp(0.12f, 1.0f, Mathf.Clamp01(lightSunset * 0.75f + lightNight * 1.15f + lightCloud * 0.55f));
            if (roadLampWhiteMaterial != null)
            {
                roadLampWhiteMaterial.SetColor("_EmissionColor", new Color(1.8f, 2.05f, 2.24f) * streetLampOn);
            }
            if (alleyLampWarmMaterial != null)
            {
                alleyLampWarmMaterial.SetColor("_EmissionColor", new Color(1.48f, 1.05f, .51f) * streetLampOn);
            }
            // Nighttime Jeju Squid/Hairtail Fishing Fleet (갈치잡이 집어등):
            // Dusk (15:30-18:45): depart from coast toward far horizon; Night (18:45-04:45): far horizon starlight;
            // Morning (04:45-09:15): lamps off, sail away along sea & gradually fade/disappear during daytime!
            // A departure is cancelled for the whole voyage if the weather front met the fleet at sailing time.
            bool canFish=weatherOverride!=2 && weatherOverride!=3 && weatherOverride!=4 && weatherOverride!=5
                && offshore<.12f && passingShower<.15f && fogBank<.58f && Mathf.Max(rainTarget,_smoothRain)<.07f && Mathf.Max(snowTarget,_smoothSnow)<.09f && windFront<.68f;
            if(canFish && globalTimeMode && weatherOverride==0){
                double lastDeparture=serverSec-Mathf.Repeat(gameHour-15.30f,24f)/24.0*dayLengthSeconds;
                float departingRain,departingSnow,departingGust,departingCloud,weight,phase,departingWind;
                int kind;
                EvaluateWeatherField(lastDeparture,out departingRain,out departingSnow,out departingGust,out departingCloud,
                    out kind,out weight,out phase,out departingWind);
                canFish=departingRain<.07f && departingSnow<.09f && departingWind<.68f
                    && !(kind==OffshoreStorm && weight>=.12f || kind==SunShower && weight>=.15f || kind==SeaFog && weight>=.58f);
            }
            float fleetGlow = canFish ? Mathf.Clamp01(sunsetW * 0.45f + nightW * 1.15f) : 0f;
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
            UpdateNightFishingFleet(gameHour, (float)(serverSec % 86400.0),canFish);

            // Continuous Weather-Reactive Outdoor Atmospheric Particle Layers (ZERO binary pops!)
            float gustMod = 0.78f + 0.22f * gust;
            float meltRateFactor = Mathf.Clamp01(Mathf.Max(_icicleMeltRate, _snowMeltRate));
            float liquidWet = _surfaceWetness * Mathf.Clamp01(1f - _smoothSnow * 1.15f);

            float rainFactor = WeatherRamp(0.03f, 0.92f, _smoothRain) * gustMod;
            float rainSplashFactor = WeatherRamp(0.08f, 0.90f, _smoothRain) * Mathf.Lerp(0.35f, 1.0f, _surfaceWetness) * gustMod;

            // Natural-law eaves dripping:
            // - Light rain / post-rain runoff / icicle freezing seepage / thawing meltwater -> Eaves_SlowDrip_Beads (individual drops)
            // - Heavy steady roof runoff (_roofRunoff > 0.35) -> Eaves_Rain_DripCurtain ramps smoothly in alongside splashes!
            float rainSlowDrip = Mathf.Clamp01(_roofRunoff * 1.45f) * (1f - WeatherRamp(0.45f, 0.90f, _roofRunoff) * 0.45f);
            float eavesSlowDripFactor = Mathf.Clamp01(Mathf.Max(rainSlowDrip, Mathf.Max(_icicleFreezeDrip, meltRateFactor * 0.85f)));
            float eavesCurtainFactor = WeatherRamp(0.35f, 0.92f, _roofRunoff);
            float eavesSplashFactor = Mathf.Clamp01(eavesCurtainFactor * 0.90f + eavesSlowDripFactor * 0.38f);

            float snowFactor = WeatherRamp(0.03f, 0.92f, _smoothSnow) * gustMod;
            float eavesSnowRaw = Mathf.Clamp01(_smoothSnow * 0.75f + _snowAccumulation * 0.45f * gust);
            float eavesSnowFactor = WeatherRamp(0.03f, 0.95f, eavesSnowRaw);

            float fireflyFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f,.80f,nightW)) * Mathf.Clamp01(1f-precip*1.65f);
            float petalFactor = Mathf.Clamp01(dayVis * (1f - precip * 1.4f)) * .27f * seasons.x;
            float pulse = (float)((serverSec % 17.0 + 17.0) % 17.0);
            float stormSurfFactor = pulse < 1.9f ? WeatherRamp(.28f, .76f, _smoothRain) * (1f - .70f * nightW) : 0f;

            SetParticleIntensity(rainParticles, _baseRainRate, rainFactor * .87f);
            SetParticleIntensity(rainSplashParticles, _baseRainSplashRate, rainSplashFactor * .78f);
            SetParticleIntensity(snowParticles, _baseSnowRate, snowFactor * .88f);
            SetParticleIntensity(harborRainParticles, 240f, Mathf.Max(rainFactor,passingShower*.86f));
            SetParticleIntensity(harborSnowParticles, 64f, snowFactor * .88f);
            SetParticleIntensity(courtRainParticles, _baseCourtRainRate, rainFactor * .87f);
            SetParticleIntensity(courtSnowParticles, _baseCourtSnowRate, snowFactor * .88f);
            if (reedMaterial != null)
            {
                reedMaterial.SetFloat("_WindStrength", Mathf.Lerp(.085f, .32f, Mathf.Clamp01(gust * .62f + precip * .20f + windFront * .35f)));
                reedMaterial.SetFloat("_WindSpeed", Mathf.Lerp(.82f, 1.65f, gust));
            }
            if(coilSnow!=null)coilSnow.SetFloat("_SnowAmount",_snowAccumulation);
            if(citrusLeaves!=null)citrusLeaves.SetFloat("_SnowAmount",_snowAccumulation);
            float emberDry=(1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((_surfaceWetness-.10f)/.45f)))
                          *(1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((_snowAccumulation-.03f)/.22f)));
            SetParticleIntensity(incenseSmoke,4.3f,emberDry*(1f-Mathf.Clamp01((_smoothRain+_smoothSnow)*5f)));
            SetParticleIntensity(dustMotesParticles, 0f, 0f);
            if (firefliesParticles != null && fireflyFactor <= .001f)
            {
                if (firefliesParticles.isPlaying || firefliesParticles.particleCount > 0)
                    firefliesParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else SetParticleIntensity(firefliesParticles, Mathf.Min(_baseFirefliesRate,2.4f), fireflyFactor);
            SetParticleIntensity(breezePetalsParticles, _basePetalsRate, petalFactor);
            SetParticleIntensity(coastalSurfMistParticles, _baseCoastalSurfRate, stormSurfFactor);
            SetParticleIntensity(breakwaterSprayParticles, _baseBreakwaterSprayRate, stormSurfFactor);
            SetParticleIntensity(eavesRainDripParticles, _baseEavesRainDripRate, eavesCurtainFactor);
            SetParticleIntensity(eavesSlowDripParticles, _baseEavesSlowDripRate, eavesSlowDripFactor);
            SetParticleIntensity(eavesRainSplashParticles, _baseEavesRainSplashRate, eavesSplashFactor);
            float powder = blowing*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.08f,.48f,_snowAccumulation));
            SetParticleIntensity(driftSnow,64f,powder);
            SetParticleIntensity(eavesSnowDriftParticles, _baseEavesSnowDriftRate, eavesSnowFactor);
            SetParticleIntensity(treeShedLeavesParticles, _baseTreeShedLeavesRate, _leafShedActivity);

            // Dynamic seasonal tree leaf density & autumn russet tint
            if (treeCanopyMaterial != null)
            {
                treeCanopyMaterial.SetFloat("_LeafDensity", _treeLeafDensity);
                treeCanopyMaterial.SetFloat("_AutumnTint", _treeAutumnTint);
            }

            // Gradual downward icicle growth, rigid cold hold, & thawing melt from the top-anchored eaves GrowPivot
            if (eavesSnowIciclesObj != null)
            {
                bool showIcicles = _icicleGrowth >= 0.01f;
                if (eavesSnowIciclesObj.activeSelf != showIcicles)
                {
                    eavesSnowIciclesObj.SetActive(showIcicles);
                }
                if (showIcicles)
                {
                    float xzScale = Mathf.Lerp(0.32f, 1.0f, _icicleGrowth);
                    eavesSnowIciclesObj.transform.localScale = new Vector3(xzScale, _icicleGrowth, xzScale);
                }
                else
                {
                    eavesSnowIciclesObj.transform.localScale = Vector3.zero;
                }
            }

            if (coastalSprayMaterial != null)
            {
                Color sprayCol = Color.Lerp(new Color(0.88f, 0.93f, 0.97f, 0.22f), new Color(0.95f, 0.78f, 0.62f, 0.20f), sunsetW);
                sprayCol = Color.Lerp(sprayCol, new Color(0.42f, 0.56f, 0.74f, 0.14f), nightW);
                sprayCol = Color.Lerp(sprayCol, new Color(0.68f, 0.78f, 0.88f, 0.26f), overcast * 0.55f);
                if (coastalSprayMaterial.HasProperty("_TintColor")) coastalSprayMaterial.SetColor("_TintColor", sprayCol);
                if (coastalSprayMaterial.HasProperty("_Color")) coastalSprayMaterial.SetColor("_Color", sprayCol);
            }

            if (rainWindowOverlay != null && rainWindowOverlay.activeSelf)
                rainWindowOverlay.SetActive(false);

            ApplyAudioMix(_smoothRain, _smoothSnow, gameHour, gust);
            UpdateClockAndLabels(gameHour, sunsetW, nightW, _smoothRain, _smoothSnow, forceClock);
        }

        private float WeatherRamp(float low, float high, float amount)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(low, high, amount));
        }

        private void SetParticleIntensity(ParticleSystem ps, float baseRate, float factor01)
        {
            if (ps == null) return;
            float clamped = Mathf.Max(0f, factor01);
            ParticleSystem.EmissionModule em = ps.emission;
            if (clamped <= 0.005f || baseRate <= 0.0001f)
            {
                em.rateOverTime = 0f;
                if (ps.isPlaying) ps.Stop();
                return;
            }
            em.rateOverTime = baseRate * clamped;
            if (!ps.isPlaying) ps.Play();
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
        /// With 3 offshore turbines, 2-3 spin organically at varying coastal wind speeds while 0-1 periodically feathers & parks.
        /// </summary>
        private float ComputeTargetTurbineDegPerSec(int idx, double nowSec)
        {
            // Shared ~130s grid-dispatch epoch across the 3 offshore turbines:
            // At most ONE turbine is curtailed in any epoch (~26% curtailment duty cycle per turbine),
            // guaranteeing 2-3 turbines are always gracefully spinning and never all 3 parked simultaneously.
            double epochLen = 130.0;
            int epoch = (int)Math.Floor(nowSec / epochLen);
            float eh = Mathf.Abs(Mathf.Sin(epoch * 12.9898f + 37.719f) * 43758.5453f);
            float eFrac = eh - Mathf.Floor(eh);
            int curtailedIdx = -1;
            if (eFrac < 0.28f) curtailedIdx = 0;
            else if (eFrac < 0.56f) curtailedIdx = 1;
            else if (eFrac < 0.84f) curtailedIdx = 2;

            if (idx == curtailedIdx)
            {
                double localTime = nowSec - (double)epoch * epochLen;
                double startPad = 3.0 + (idx * 3.0);
                double endPad = epochLen - 3.0;
                if (localTime >= startPad && localTime <= endPad)
                {
                    return 0f;
                }
            }

            // Active spinning turbine: realistic Jeju coastal wind (~6 to 14 RPM = 36 to 84 deg/sec) with organic gust wave
            float t = (float)(nowSec % 3600.0);
            float gustWave = 0.72f + 0.28f * Mathf.Sin(t * (0.045f + idx * 0.008f) + idx * 2.1f)
                           + 0.14f * Mathf.Sin(t * 0.13f + idx * 4.7f);
            float baseDegPerSec = 42f + (idx % 3) * 11f;
            return Mathf.Clamp(baseDegPerSec * gustWave * (1f+.31f*windFront), 24f, 95f);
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

        private void UpdateNightFishingFleet(float gameHour, float nowSec,bool canFish)
        {
            if (nightFleetBoats == null || nightFleetBasePositions == null) return;
            int n = Mathf.Min(nightFleetBoats.Length, nightFleetBasePositions.Length);
            for (int i = 0; i < n; i++)
            {
                Transform boat = nightFleetBoats[i];
                if (boat == null) continue;
                if (!canFish) { if(boat.gameObject.activeSelf)boat.gameObject.SetActive(false); continue; }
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

        private void UpdateDistantTraffic(double seconds,float hour,float cloud)
        {
            if(cruiseLiner==null || highAircraft==null)return;
            // One passage slot per 21 real minutes. The fourth slot carries freight.
            const double slotSeconds=1260.0;
            double slot=Math.Floor(seconds/slotSeconds);
            float sail=(float)(seconds-slot*slotSeconds);
            bool freight=slot-4.0*Math.Floor(slot/4.0)==3.0;
            float duration=freight?128f:148f;
            float fly=(float)(((seconds+59d)%331d+331d)%331d);
            bool day=hour>6.75f&&hour<18.85f;
            bool passage=day&&sail<duration&&cloud<.84f;
            bool cruise=passage&&!freight, cargo=passage&&freight;
            if(cruiseLiner.gameObject.activeSelf!=cruise)cruiseLiner.gameObject.SetActive(cruise);
            if(cargoCoaster!=null&&cargoCoaster.gameObject.activeSelf!=cargo)cargoCoaster.gameObject.SetActive(cargo);
            bool plane=day&&fly<83f&&cloud<.54f;
            if(highAircraft.gameObject.activeSelf!=plane)highAircraft.gameObject.SetActive(plane);
            if(passage){
                Transform vessel=freight?cargoCoaster:cruiseLiner;
                if(vessel!=null){
                    // Bend offshore before the eastern headland. Vanishing first and
                    // second derivatives keep the turn continuous at both waypoints.
                    float progress=sail/duration;
                    float x=(freight?-1f:1f)*Mathf.Lerp(-149f,149f,progress);
                    float u=Mathf.Clamp01((x+88f)/150f);
                    float rise=freight?74f:76f;
                    float offset=u*u*u*(10f+u*(-15f+6f*u));
                    float z=(freight?-126f:-116f)-rise*offset;
                    float rate=-.2f*rise*u*u*(1f-u)*(1f-u);
                    float heading=(freight?180f:0f)-Mathf.Atan(rate)*Mathf.Rad2Deg;
                    float swell=.036f*Mathf.Sin(sail*.54f)+.021f*Mathf.Sin(sail*.278f+1.3f);
                    vessel.SetPositionAndRotation(new Vector3(x,-6.824f+swell,z),Quaternion.Euler(.52f*Mathf.Sin(sail*.594f),heading,.28f*Mathf.Sin(sail*.383f)));
                    float alpha=Mathf.SmoothStep(0f,1f,Mathf.Min(sail,duration-sail)/8f);
                    Vector4 pose=new Vector4(x,z,rate,freight?-alpha:alpha);
                    if(channelShips!=null)channelShips.SetVector("_Passage",pose);
                    if(channelSurface!=null)channelSurface.SetVector("_Passage",pose);
                    inChannel=true;
                }
            }else if(inChannel){
                if(channelSurface!=null)channelSurface.SetVector("_Passage",Vector4.zero);
                if(channelShips!=null)channelShips.SetVector("_Passage",Vector4.zero);
                inChannel=false;
            }
            if(plane){float t=fly/83f;highAircraft.position=new Vector3(Mathf.Lerp(-167,167,t),45+8*t,-158f-9*t);
                highAircraft.localScale=Vector3.one*Mathf.SmoothStep(0f,1f,Mathf.Min(fly,83f-fly)/4f);}
        }

        // The close surf replaces the distant wash. During a front, make room for
        // roof runoff and rain without stacking full-volume coastal loops.
        // Reuse the listener sample for the two sides of the tent. A ray
        // aimed at an opaque rain fly must never operate the interior switch.
        private void CheckCanvas(Vector3 ear)
        {
            canvasCover=0f;
            if(courtyardShelter!=null){
                Vector3 p=courtyardShelter.InverseTransformPoint(ear);
                float roof=1.17f-.68f*Mathf.Pow(Mathf.Clamp01(Mathf.Abs(p.x)/1.17f),2);
                float clearance=Mathf.Min(Mathf.Min(1.13f-Mathf.Abs(p.x),roof-p.y),Mathf.Min(p.z+1f,1.05f-p.z));
                bool inside=clearance>.012f&&p.y>-.03f;
                bool opening=p.z>.65f&&p.x>-1.33f&&p.x<1.41f;
                if(lanternCap!=null&&lanternCap.enabled!=inside)lanternCap.enabled=inside;
                if(lanternClip!=null&&lanternClip.enabled!=opening)lanternClip.enabled=opening;
                canvasCover=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.06f,.24f,clearance))
                    *Mathf.Lerp(1f,.44f,Mathf.InverseLerp(.12f,.99f,p.z));
            }
        }

        private void ApplyAudioMix(float rainAmt, float snowAmt, float gameHour, float gust)
        {
            var listener=Networking.LocalPlayer;
            Vector3 head=Utilities.IsValid(listener)?listener.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position:Vector3.zero;
            if(Utilities.IsValid(listener))CheckCanvas(head);
            float front=-36f;
            if (coastLine!=null && coastLine.Length>1){
                float m=Mathf.Clamp(head.x+55f,0,coastLine.Length-1.001f);
                int ix=(int)m;
                front=Mathf.Lerp(coastLine[ix],coastLine[ix+1],m-ix);
            }
            float surf=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(19f,-6f,head.z-front));
            nearSurf=Mathf.Lerp(nearSurf,surf,.365f);
            if(closeWater!=null)closeWater.volume=nearSurf*(.093f+.018f*gust-.021f*rainAmt)*_natureVolumeScale;
            float far=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(8f,26f,Mathf.Max(Mathf.Abs(head.x),Mathf.Abs(head.z))));
            musicSpace=(1f-.132f*rainAmt-.052f*snowAmt)*(1f-.25f*far-.157f*nearSurf);
            float tyres=_natureVolumeScale*(1f+.193f*_surfaceWetness-.243f*_snowAccumulation);
            StreetSound(eastTyres,.91f,false,tyres,head);
            StreetSound(westTyres,.77f,false,tyres,head);
            StreetSound(laneTyres,laneTravel,false,tyres,head);
            StreetSound(coachIdle,busTravel,true,tyres,head);
            float rainDensity=Mathf.Clamp01(rainAmt);
            float breezeBed=.741f-.218f*rainDensity;
            float horizonBed=.79f-.169f*rainDensity;
            if (rainAudio != null)
            {
                // Continuous rain + gentle residual eaves runoff crossfade (zero sudden cutoff)
                float liquidResidue = _surfaceWetness * Mathf.Clamp01(1f - snowAmt * 1.15f) * 0.20f;
                float rainAudFactor = WeatherRamp(0.015f, 0.92f, Mathf.Clamp01(rainAmt + liquidResidue));
                rainAudio.volume = .132f * rainAudFactor * .716f * _rainVolumeScale * (1f-.43f*canvasCover);
            }
            float drizzle=currentFront==Drizzle?frontWeight:0f;
            if(drizzleDrops!=null) drizzleDrops.volume=.097f*drizzle*_rainVolumeScale*(1f-.32f*canvasCover);
            if(snowWhisper!=null)
                snowWhisper.volume=(currentFront==SnowDrift?frontWeight*windFront:0f)*Mathf.Clamp01(_snowAccumulation*2f)*.144f*_natureVolumeScale*(1f-.6f*canvasCover);
            if (cricketsAudio != null)
            {
                float duskFadeIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(16.8f, 18.6f, gameHour));
                float dawnFadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.8f, 6.4f, gameHour));
                float nightOrDuskWeight = gameHour >= 12f ? duskFadeIn : dawnFadeOut;
                float calmFactor = Mathf.Clamp01(1f - (rainAmt + snowAmt) * 1.15f);
                cricketsAudio.volume = .157f * nightOrDuskWeight * calmFactor * _natureVolumeScale*(1f-.74f*nearSurf);
            }
            if (breezeAudio != null)
            {
                breezeAudio.volume = breezeBed * (.091f + .064f * gust + .057f * windFront + .041f * snowAmt + .025f * _smoothOvercast) * _natureVolumeScale * (1f-.58f*canvasCover);
            }
            if (oceanWavesAudio != null)
            {
                // Distant coastal ocean waves: gentle rolling swell, gradually livelier in rainy/overcast coastal wind
                oceanWavesAudio.volume = horizonBed * (.142f + (currentFront==SeaFog ? .027f*frontWeight : 0f) + .013f * rainAmt + .029f * gust + .015f * _smoothOvercast) * _natureVolumeScale*(1f-.73f*nearSurf);
            }
        }

        private void UpdateClockAndLabels(float gameHour, float sunsetW, float nightW, float rainAmt, float snowAmt, bool force)
        {
            int totalMins = Mathf.FloorToInt(gameHour * 60f);
            int shownFront=frontWeight>.32f?currentFront:0;
            if (!force && totalMins == _lastMinuteInt && shownFront==lastShownFront) return;
            lastShownFront=shownFront;
            _lastMinuteInt = totalMins;

            int hh = (totalMins / 60) % 24;
            int mm = totalMins % 60;
            if (clockLabel != null)
            {
                string hStr = hh < 10 ? "0" + hh.ToString() : hh.ToString();
                string mStr = mm < 10 ? "0" + mm.ToString() : mm.ToString();
                clockLabel.text = (ko ? "시각  " : "Time  ") + hStr + ":" + mStr;
            }

            string todTitle = nightW > 0.55f ? (ko ? "밤" : "Night") : (sunsetW > 0.42f ? (gameHour < 12f ? (ko ? "새벽" : "Dawn") : (ko ? "노을" : "Sunset")) : (ko ? "낮" : "Day"));
            string wxTitle = weatherOverride==5 || rainAmt>.70f && nightW>.5f ? (ko ? "폭풍우" : "Storm") :
                windFront>.8f && rainAmt+snowAmt<.09f ? (ko ? "강풍" : "Gale") : snowAmt > 0.14f ? (ko ? "눈" : "Snow") : (rainAmt > 0.14f ? (ko ? "비" : "Rain") : (ko ? "맑음" : "Clear"));
            if(shownFront==SeaFog) wxTitle=ko ? "해무 · 해풍" : "Sea fog · breeze";
            else if(shownFront==Drizzle) wxTitle=ko ? "낮은 구름 · 이슬비" : "Low cloud · drizzle";
            else if(shownFront==SunShower) wxTitle=ko ? "햇살 · 소나기" : "Sun · showers";
            else if(shownFront==SummitSnow) wxTitle=ko ? "해안 비 · 한라산 눈" : "Rain · snow on Mt. Halla";
            else if(shownFront==SnowDrift) wxTitle=ko ? "눈 · 돌풍" : "Snow · gusts";
            else if(shownFront==OffshoreStorm) wxTitle=ko ? "먼바다 뇌우" : "Offshore storm";
            if (statusLabel != null)
            {
                string prefix = globalTimeMode ? (ko ? "자동 · " : "Auto · ") : (ko ? "고정 · " : "Fixed · ");
                statusLabel.text = prefix + todTitle + " · " + wxTitle;
            }
            if (weatherButtonLabel != null)
            {
                string ovStr = ko ? "자동" : "Auto";
                if (weatherOverride == 1) ovStr = ko ? "맑음" : "Clear";
                else if (weatherOverride == 2) ovStr = ko ? "비" : "Rain";
                else if (weatherOverride == 3) ovStr = ko ? "눈" : "Snow";
                else if (weatherOverride == 4) ovStr = ko ? "강풍" : "Gale";
                else if (weatherOverride == 5) ovStr = ko ? "폭풍우" : "Storm";
                weatherButtonLabel.text = (ko ? "날씨  ·  " : "Weather  ·  ") + ovStr;
            }
        }
    }
}
