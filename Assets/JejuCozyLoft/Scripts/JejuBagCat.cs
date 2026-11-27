using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components.Video;
using VRC.SDK3.Video.Components.AVPro;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuBagCat : UdonSharpBehaviour
    {
        public Transform actor, tabby, halo;
        public AudioSource score;
        public JejuDoorController entrySlider;
        public Vector3[] marks, cartonMarks, terraceMarks;
        public JejuDoorController terraceSlider;
        public SkinnedMeshRenderer skin;
        public JejuBagCat director;
        public JejuBagCat[] sites;
        public GameObject[] clues;
        public Transform idleCat;
        public int siteIndex;
        public Light[] houseLights, danceLights;
        public GameObject dimmer;
        public Renderer glyphs;
        public Transform credit;
        private const int Hidden = 0, Approaching = 1, Performing = 2;
        [UdonSynced] private int phase, sequence, hiding, performerId, phaseStart;
        private int appliedSequence = -1, appliedPhase = -1;
        private bool initialized, localPerformer, decoderReady, playRequested, audioFocused;
        private float nextReport;
        private bool finishing;
        private int receivedLevels, lastSampleStamp;
        private float lastReport, reportedTime;
        public AudioEchoFilter[] mediaSilencers;
        private BoxCollider activeSpot;
        private Material stageInk;
        private float[] roomRanges;
        private float darkness, relightStarted;
        private bool lightingActive, relighting;
        private float nextProbe;
        public Material projection;

        private Vector3[] route;
        private bool running;
        private float facing;
        public VRCAVProVideoPlayer concert;
        public VRCUrl musicVideo;
        public Transform[] doubles;
        public AudioSource[] worldSounds;
        public JejuComfortPanelController comfort;
        private bool loading, retryPending, retried;
        private float deadline, lastTime, lastProgress, spectrumTime;
        private bool[] mutedBefore;
        private int menuAudioRevision;
        private bool tvWasMuted;
        private VRCPlayerApi[] listeners = new VRCPlayerApi[100];
        private float[] voiceDistances = new float[100];
        private float[] spectrum = new float[512];
        private float[] bands = new float[8];
        private bool hasSpectrum;
        private const float Arrival = 8f, BeatSeconds = .40f, Ascent = 121.2f, End = 134f;
        private const float HiddenScale = .085f;
        private const float HiddenDepth = .027f;

        private void Start()
        {
            if (director != null) return;
            initialized = true;
            ApplyInstanceState();
        }

        private float Age(int stamp)
        {
            return Mathf.Max(0f, (Networking.GetServerTimeInMilliseconds() - stamp) * .001f);
        }

        public override void OnDeserialization()
        {
            if (initialized && director == null) ApplyInstanceState();
        }

        private void Publish()
        {
            RequestSerialization();
            ApplyInstanceState();
        }

        private void ApplyInstanceState()
        {
            if (appliedSequence == sequence && appliedPhase == phase) return;
            bool newShow = appliedSequence != sequence;
            appliedSequence = sequence;
            appliedPhase = phase;
            if (phase == Hidden)
            {
                StopLocalShow();
                SetSite();
                return;
            }
            if (newShow || !actor.gameObject.activeSelf)
            {
                StopLocalShow();
                localPerformer = Networking.LocalPlayer.playerId == performerId;
                SetSite();
                route = hiding == 0 ? marks : hiding == 1 ? cartonMarks : terraceMarks;
                actor.gameObject.SetActive(true);
                credit.gameObject.SetActive(false);
                BeginLighting();
                finishing = false;
                nextReport = 0f;
                lastReport = -100f;
                hasSpectrum = false;
                spectrumTime = -1f;
                for (int i = 0; i < bands.Length; i++) bands[i] = 0f;
                if (localPerformer && phase == Approaching)
                {
                    loading = true;
                    retried = false;
                    deadline = Time.unscaledTime + 35f;
                    concert.LoadURL(musicVideo);
                }
            }
            if (phase == Approaching) PoseApproach(Age(phaseStart));
            if (phase == Performing)
            {
                running = true;
                PoseConcert(Mathf.Min(Age(phaseStart), End));
            }
        }

        private void SetSite()
        {
            for (int i = 0; i < sites.Length; i++) sites[i].GetComponent<BoxCollider>().enabled = false;
            activeSpot = sites[hiding].GetComponent<BoxCollider>();
            var pocket = clues[hiding].transform;
            idleCat.position = hiding == 1 ? pocket.position + Vector3.forward*.031f - Vector3.up*.017f
                                           : pocket.position - pocket.up*HiddenDepth;
            idleCat.localScale = Vector3.one * HiddenScale;
            idleCat.rotation = pocket.rotation;
            idleCat.gameObject.SetActive(phase == Hidden);
            nextProbe = 0f;
        }

        private bool WithinReach()
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return false;
            Vector3 point = clues[hiding].transform.position;
            if (player.IsUserInVR())
            {
                Vector3 left = player.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position;
                Vector3 right = player.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position;
                return (left - point).sqrMagnitude <= .065f * .065f || (right - point).sqrMagnitude <= .065f * .065f;
            }
            var head = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            Vector3 offset = point - head.position;
            // Desktop users can go prone beside the low carton. Require the gaze to land on the pocket.
            float along = Vector3.Dot(offset, head.rotation * Vector3.forward);
            return along > 0f && offset.sqrMagnitude <= .30f * .30f &&
                offset.x * offset.x + offset.z * offset.z <= .16f * .16f &&
                (offset - head.rotation * Vector3.forward * along).sqrMagnitude <= .035f * .035f;
        }
        public override void Interact()
        {
            if(director!=null)director.BeginAt(siteIndex);
            else BeginAt(0);
        }
        public void BeginAt(int index)
        {
            if (!initialized || phase != Hidden || index != hiding || !WithinReach()) return;
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestShow), index, sequence);
        }

        [NetworkCallable]
        public void RequestShow(int site, int ticket)
        {
            var sender = NetworkCalling.CallingPlayer;
            if (director != null || !Networking.IsOwner(gameObject) || !Utilities.IsValid(sender) ||
                phase != Hidden || ticket != sequence || site != hiding) return;
            sequence++;
            performerId = sender.playerId;
            phaseStart = Networking.GetServerTimeInMilliseconds();
            phase = Approaching;
            Publish();
        }

        private bool FromPerformer(int ticket)
        {
            var sender = NetworkCalling.CallingPlayer;
            return director == null && Utilities.IsValid(sender) && sender.playerId == performerId && ticket == sequence;
        }

        [NetworkCallable]
        public void ReportStarted(int ticket, int stamp)
        {
            if (!Networking.IsOwner(gameObject) || !FromPerformer(ticket) || phase != Approaching) return;
            phase = Performing;
            phaseStart = stamp;
            Publish();
        }

        [NetworkCallable]
        public void ReportFinished(int ticket)
        {
            if (Networking.IsOwner(gameObject) && phase != Hidden && FromPerformer(ticket)) ReturnToPocket();
        }

        private void ReturnToPocket()
        {
            if (phase == Performing) hiding = (hiding + Random.Range(1, sites.Length)) % sites.Length;
            phase = Hidden;
            performerId = 0;
            Publish();
        }

        public override void OnVideoReady()
        {
            if (!loading || finishing) return;
            decoderReady = true;
            TryStartMusic();
        }

        private void TryStartMusic()
        {
            if (!loading || !decoderReady || playRequested || finishing || Age(phaseStart) < Arrival) return;
            PoseApproach(Arrival);
            playRequested = true;
            SetAudioFocus(true);
            concert.Play();
        }

        public override void OnVideoStart()
        {
            if (!loading || !playRequested || finishing) return;
            loading = false;
            running = true;
            lastTime = 0f;
            lastProgress = Time.unscaledTime;
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(ReportStarted), sequence, Networking.GetServerTimeInMilliseconds());
        }

        private void FinishPlayback()
        {
            if (finishing || !localPerformer) return;
            finishing = true;
            loading = false;
            running = false;
            SetAudioFocus(false);
            concert.Stop();
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(ReportFinished), sequence);
        }

        public override void OnVideoEnd()
        {
            if (localPerformer && (running || loading)) FinishPlayback();
        }

        public override void OnVideoError(VideoError error)
        {
            if (finishing || (!loading && !running)) return;
            if (loading && !retried && error == VideoError.RateLimited)
            {
                retried = true;
                retryPending = true;
                decoderReady = false;
                playRequested = false;
                SetAudioFocus(false);
                deadline = Time.unscaledTime + 6f;
                return;
            }
            FinishPlayback();
        }

        [NetworkCallable(maxEventsPerSecond: 6)]
        public void ReceiveMeter(int ticket, int millis, int stamp, int levels)
        {
            if (!FromPerformer(ticket) || phase != Performing || localPerformer) return;
            lastReport = Time.unscaledTime;
            lastSampleStamp = stamp;
            reportedTime = Mathf.Clamp(millis * .001f, 0f, End);
            receivedLevels = levels;
        }

        private void Update()
        {
            if (!initialized || director != null) return;
            if (phase == Hidden)
            {
                if (relighting)
                {
                    float fade = (Time.unscaledTime - relightStarted) / 1.2f;
                    if (fade >= 1f) RestoreLighting();
                    else SetDarkness(1f - Mathf.SmoothStep(0f, 1f, fade));
                }
                if (activeSpot.enabled || Time.unscaledTime >= nextProbe)
                {
                    activeSpot.enabled = WithinReach();
                    nextProbe = Time.unscaledTime + .08f;
                }
                return;
            }
            float age = Age(phaseStart);
            if (Networking.IsOwner(gameObject) && (!Utilities.IsValid(VRCPlayerApi.GetPlayerById(performerId)) ||
                age > (phase == Approaching ? 85f : End + 32f)))
            {
                ReturnToPocket();
                return;
            }
            if (finishing) return;
            if (phase == Approaching && !running)
            {
                PoseApproach(age);
                if (!loading) return;
                if (Time.unscaledTime >= deadline)
                {
                    if (retryPending)
                    {
                        retryPending = false;
                        deadline = Time.unscaledTime + 35f;
                        concert.LoadURL(musicVideo);
                    }
                    else FinishPlayback();
                    return;
                }
                TryStartMusic();
                return;
            }

            float elapsed = age;
            if (localPerformer)
            {
                elapsed = concert.GetTime();
                if (elapsed >= End || (elapsed <= lastTime && Time.unscaledTime - lastProgress > 25f))
                {
                    FinishPlayback();
                    return;
                }
                if (elapsed > lastTime) { lastTime = elapsed; lastProgress = Time.unscaledTime; }
                ReadSpectrum(elapsed);
                if (phase == Performing && Time.unscaledTime >= nextReport)
                {
                    int levels = 0;
                    for (int i = 0; i < bands.Length; i++) levels |= Mathf.RoundToInt(bands[i] * 15f) << (4 * i);
                    SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(ReceiveMeter), sequence, Mathf.RoundToInt(elapsed * 1000f), Networking.GetServerTimeInMilliseconds(), levels);
                    nextReport = Time.unscaledTime + .25f;
                }
            }
            else if (Time.unscaledTime - lastReport < 1.5f)
            {
                elapsed = reportedTime + Mathf.Min(.5f, Age(lastSampleStamp));
                for (int i = 0; i < bands.Length; i++) bands[i] = ((receivedLevels >> (4 * i)) & 15) / 15f;
            }
            else BeatEnvelope(elapsed);
            PoseConcert(Mathf.Clamp(elapsed, 0f, End));
        }

        private void PoseApproach(float elapsed)
        {
            elapsed = Mathf.Clamp(elapsed, 0f, Arrival);
            // Keep the emergence and walk within the opening eight seconds.
            float beat = elapsed * (22f / Arrival);
            Vector3 p = route[0];
            float yaw = 0f, roll = 0f, lift = 0f, scale = 1f;
            if(beat<4f)
            {
                float reveal=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1f,2.35f,beat));
                float hop=Mathf.Clamp01((beat-2f)*.5f);
                p=Vector3.Lerp(idleCat.position,route[1],hop)+Vector3.up*(.25f*Mathf.Sin(Mathf.PI*hop));
                scale=Mathf.Lerp(HiddenScale,.24f,reveal) + .76f*hop;roll=9f*Mathf.Sin(beat*Mathf.PI);yaw=72f;
            }
            else if(beat<22f)
            {
                int a=1;float lo=4f,hi=8f;
                if(beat>=8f){a=2;lo=8f;hi=10f;}
                if(beat>=10f){a=3;lo=10f;hi=12.6f;}
                if(beat>=12.6f){a=4;lo=12.6f;hi=15f;}
                if(beat>=15f){a=5;lo=15f;hi=22f;}
                float u=Mathf.InverseLerp(lo,hi,beat);
                var forward=route[a+1]-route[a]; forward.y=0;forward.Normalize();
                p=Vector3.Lerp(route[a],route[a+1],u);
                float sway=Mathf.Sin(beat*Mathf.PI*2f);
                p+=Vector3.Cross(Vector3.up,forward)*(.027f*sway);
                lift=.023f*Mathf.Abs(sway);roll=8.5f*sway;
                float target=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
                float oldYaw=72f;
                if(a>1){var prev=route[a]-route[a-1];oldYaw=Mathf.Atan2(prev.x,prev.z)*Mathf.Rad2Deg;}
                yaw=Mathf.LerpAngle(oldYaw,target,Mathf.SmoothStep(0,1,Mathf.Min(1,u*3f)))+5f*sway;
                // A closed shared vestibule door gets a local disappearance between its two faces.
                if(a==3 && ((hiding==0 && entrySlider.OpenFraction()<.8f) || (hiding==2 && terraceSlider.OpenFraction()<.8f)))
                    scale=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.26f,.53f,Mathf.Abs(u-.5f)));
            }
            else
            {
                p = halo.position;
                Vector3 lastLeg = route[6] - route[5];
                yaw = Mathf.Atan2(lastLeg.x,lastLeg.z) * Mathf.Rad2Deg;
            }
            actor.position = p + Vector3.up * lift;
            tabby.localScale = Vector3.one * scale;
            tabby.rotation = Quaternion.Euler(0, yaw, roll);
            skin.SetBlendShapeWeight(0, 0f);
            SetDarkness(Mathf.SmoothStep(0f, 1f, elapsed / Arrival));
            if (!halo.gameObject.activeSelf) halo.gameObject.SetActive(true);
            halo.localRotation = Quaternion.identity;
            stageInk.SetFloat("_Draw", Mathf.SmoothStep(0f, 1f, elapsed / Arrival));
            stageInk.SetFloat("_Glow", .24f);
            stageInk.SetVector("_BandsLow", Vector4.zero);
            stageInk.SetVector("_BandsHigh", Vector4.zero);
            for (int i = 0; i < danceLights.Length; i++) danceLights[i].intensity = 0f;
        }

        private void PoseConcert(float elapsed)
        {
            Vector3 lastLeg = route[6] - route[5];
            facing = Mathf.Atan2(lastLeg.x, lastLeg.z) * Mathf.Rad2Deg;
            float beatPhase = Mathf.Repeat(elapsed / BeatSeconds, 1f);
            // Two complete revolutions per beat, including the ascent.
            float yaw = facing + beatPhase * 720f + Mathf.Sin(beatPhase * Mathf.PI * 2f) * 12f;
            float morph = Mathf.Lerp(.8f, 1f, Mathf.Max(BuildUp(elapsed), bands[2]));
            float lift = 0f, scale = 1f;
            if (elapsed >= Ascent)
            {
                float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Ascent, End, elapsed));
                lift = 2.65f * rise;
                scale = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(End - 3f, End, elapsed));
                bool signature = elapsed >= End - 4.0f && elapsed < End - 1.3f;
                if (credit.gameObject.activeSelf != signature) credit.gameObject.SetActive(signature);
                if (signature) credit.rotation = Quaternion.Euler(0, facing + 180f, 0);
            }
            actor.position=halo.position+Vector3.up*lift;
            tabby.localScale=Vector3.one*scale;
            tabby.rotation=Quaternion.Euler(0,yaw,0);
            skin.SetBlendShapeWeight(0,morph*100f);
            UpdateLighting(elapsed);
        }

        private void BeginLighting()
        {
            if (lightingActive) RestoreLighting();
            if (roomRanges == null) roomRanges = new float[houseLights.Length];
            for (int i = 0; i < houseLights.Length; i++)
                roomRanges[i] = houseLights[i].range;
            if (stageInk == null) stageInk = glyphs.material;
            darkness = -1f;
            lightingActive = true;
            SetDarkness(0f);
        }

        private void SetDarkness(float amount)
        {
            if (darkness == amount) return;
            darkness = amount;
            // The room switches and weather system keep control of enabled state and intensity.
            for (int i = 0; i < houseLights.Length; i++)
                if (houseLights[i] != null) houseLights[i].range = Mathf.Lerp(roomRanges[i], .01f, amount);
            if (projection != null) projection.SetFloat("_Strength", amount * .88f);
            if (dimmer != null && dimmer.activeSelf != (amount > 0f)) dimmer.SetActive(amount > 0f);
        }

        private void UpdateLighting(float elapsed)
        {
            SetDarkness(1f);
            if (!halo.gameObject.activeSelf) halo.gameObject.SetActive(true);

            float beats = elapsed / BeatSeconds;
            float build = BuildUp(elapsed);
            float angle = beats * 22.5f + build * 120f;
            float wave = Mathf.Sin(angle * Mathf.Deg2Rad);
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Ascent, End, elapsed));
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(End - 1.5f, End, elapsed));
            float level = fade;
            halo.localRotation = Quaternion.Euler(0f, angle, 0f);
            stageInk.SetFloat("_Draw", 1f);
            stageInk.SetFloat("_Glow", level * (.30f + .46f * build + .8f * bands[0]));
            stageInk.SetVector("_BandsLow", new Vector4(bands[0],bands[1],bands[2],bands[3]));
            stageInk.SetVector("_BandsHigh", new Vector4(bands[4],bands[5],bands[6],bands[7]));
            stageInk.SetFloat("_Spread", .55f + .48f * build + .30f * bands[0]);
            for (int j = 0; j < doubles.Length; j++)
            {
                float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(43f + j * 17f, 48f + j * 17f, elapsed));
                float orbit = reveal * (1f - rise);
                Transform copy = doubles[j];
                if (copy.gameObject.activeSelf != (orbit > .015f)) copy.gameObject.SetActive(orbit > .015f);
                if (orbit <= .015f) continue;
                float azimuth = (angle + j * 90f) * Mathf.Deg2Rad;
                float radius = orbit * (.47f + .34f * build + .065f * bands[0]);
                copy.localPosition = new Vector3(Mathf.Cos(azimuth)*radius, .075f + .09f*bands[1] + .32f*rise, Mathf.Sin(azimuth)*radius);
                copy.localRotation = Quaternion.Euler(0f, beats * 180f + j * 90f, 0f);
                copy.localScale = Vector3.one * orbit * (.30f + .19f * build);
            }

            for (int i = 0; i < danceLights.Length; i++)
            {
                Light lamp = danceLights[i];
                float side = i == 0 ? 1f : -1f;
                Vector3 aim = halo.position + halo.right * (.47f * side * (1f - rise));
                aim.y += .22f + 2.65f * rise;
                lamp.transform.rotation = Quaternion.LookRotation(aim - lamp.transform.position);
                float hit = i == 0 ? bands[0] : Mathf.Max(bands[2], bands[5]);
                lamp.spotAngle = 21f + build * 17f + hit * 37f;
                lamp.intensity = level * (1.5f + 1.4f * build + hit * (2.6f + 2f * build));

                Color color = i == 0 ? new Color(.18f,.82f,1f) : new Color(1f,.19f,.63f);
                lamp.color = Color.Lerp(color, new Color(1f,.69f,.32f), rise * .73f);
            }
        }

        private float BuildUp(float elapsed)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, Ascent, elapsed));
        }

        private void ReadSpectrum(float elapsed)
        {
            if (Time.unscaledTime < spectrumTime) return;
            spectrumTime = Time.unscaledTime + 1f / 40f;
            score.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
            int low = 1;
            float sum = 0f;
            for (int band = 0; band < bands.Length; band++)
            {
                int high = 2 << band;
                float peak = 0f;
                for (int bin = low; bin < high; bin++) peak = Mathf.Max(peak, spectrum[bin]);
                sum += peak;
                bands[band] = Mathf.Max(Mathf.Clamp01(Mathf.Sqrt(peak) * (3.7f + band * .8f)), bands[band] * .65f);
                low = high;
            }
            if (sum > .0001f) hasSpectrum = true;
            // Some platform decoders do not expose PCM. Keep those clients on the media clock.
            if (!hasSpectrum) BeatEnvelope(elapsed);
        }

        private void BeatEnvelope(float elapsed)
        {
            for (int i = 0; i < bands.Length; i++)
            {
                float offset = Mathf.Repeat(elapsed / BeatSeconds * (i < 3 ? 1f : .5f) - i * .065f, 1f);
                bands[i] = Mathf.Exp(-offset * (5f + .4f*i)) * (.5f + .45f * BuildUp(elapsed));
            }
        }

        private void SetAudioFocus(bool active)
        {
            if (active == audioFocused) return;
            audioFocused = active;
            comfort.concertSilence = active;
            for (int i = 0; i < mediaSilencers.Length; i++) mediaSilencers[i].enabled = active;
            if (active)
            {
                menuAudioRevision = comfort.soundRevision;
                tvWasMuted = comfort.videoPlayer != null && comfort.videoPlayer.Mute;
                if (mutedBefore == null) mutedBefore = new bool[worldSounds.Length];
                for (int i = 0; i < worldSounds.Length; i++)
                    if (worldSounds[i] != null) { mutedBefore[i] = worldSounds[i].mute; worldSounds[i].mute = true; }
                VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
                VRCPlayerApi.GetPlayers(players);
                for (int i = 0; i < players.Length; i++) QuietPlayer(players[i]);
            }
            else
            {
                for (int i = 0; i < worldSounds.Length; i++)
                    if (worldSounds[i] != null) worldSounds[i].mute = mutedBefore[i];
                // Apply the current menu and TV choices, including changes made during the show.
                if (comfort != null && menuAudioRevision != comfort.soundRevision) comfort.ApplySoundSwitches();
                if (comfort != null && comfort.videoPlayer != null && tvWasMuted != comfort.videoPlayer.Mute)
                    comfort.videoPlayer.UpdateAudio();
                for (int i = 0; i < listeners.Length; i++)
                {
                    VRCPlayerApi person = listeners[i];
                    if (Utilities.IsValid(person))
                    {
                        if (!person.isLocal) person.SetVoiceDistanceFar(voiceDistances[i]);
                        person.SetAvatarAudioFarRadius(40f);
                        person.SetAvatarAudioForceSpatial(false);
                    }
                    listeners[i] = null;
                }
            }
        }

        private void QuietPlayer(VRCPlayerApi person)
        {
            if (!Utilities.IsValid(person)) return;
            for (int i = 0; i < listeners.Length; i++)
                if (Utilities.IsValid(listeners[i]) && listeners[i].playerId == person.playerId) return;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (Utilities.IsValid(listeners[i])) continue;
                listeners[i] = person;
                if (!person.isLocal)
                {
                    voiceDistances[i] = person.GetVoiceDistanceFar();
                    person.SetVoiceDistanceFar(0f);
                }
                // This world uses the SDK default avatar far radius outside of the performance.
                person.SetAvatarAudioForceSpatial(true);
                person.SetAvatarAudioFarRadius(0f);
                return;
            }
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (audioFocused) QuietPlayer(player);
        }

        private void LateUpdate()
        {
            if (!audioFocused) return;
            for (int i = 0; i < worldSounds.Length; i++)
                if (worldSounds[i] != null && !worldSounds[i].mute) worldSounds[i].mute = true;
        }

        private void RestoreLighting()
        {
            if (!lightingActive) return;
            SetDarkness(0f);
            if (halo != null) halo.gameObject.SetActive(false);
            lightingActive = false;
            relighting = false;
        }

        private void StopLocalShow()
        {
            bool stopDecoder = localPerformer && (loading || running || playRequested);
            localPerformer = false;
            running = false;
            loading = false;
            finishing = false;
            decoderReady = false;
            playRequested = false;
            retryPending = false;
            if (stopDecoder) concert.Stop();
            SetAudioFocus(false);
            actor.gameObject.SetActive(false);
            for (int i = 0; i < doubles.Length; i++) doubles[i].gameObject.SetActive(false);
            halo.gameObject.SetActive(false);
            credit.gameObject.SetActive(false);
            if (lightingActive)
            {
                relightStarted = Time.unscaledTime - (1f - darkness) * 1.2f;
                relighting = true;
            }
        }

        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if (player.isLocal && localPerformer && phase != Hidden) FinishPlayback();
        }

        private void OnDisable()
        {
            if (!initialized || director != null) return;
            StopLocalShow();
            RestoreLighting();
            appliedSequence = -1;
        }

        private void OnEnable()
        {
            if (!initialized || director != null) return;
            ApplyInstanceState();
            if (localPerformer && phase == Performing && !playRequested) FinishPlayback();
        }
    }
}
