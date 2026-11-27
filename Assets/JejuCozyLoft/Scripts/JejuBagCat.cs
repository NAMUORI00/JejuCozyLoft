using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Persistence;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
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
        private bool restored, ready;
        private BoxCollider activeSpot;
        private Material stageInk;
        private float[] roomRanges;
        private float darkness, relightStarted;
        private bool lightingActive, relighting;
        private float nextProbe;
        private long readyAt;
        private int hiding, nextHiding;
        public Material projection;

        private const string CooldownKey="cozy.oiia.ready";
        private const string HideKey="cozy.oiia.hide";
        private Vector3[] route;
        private bool running;
        private float started, facing;
        private int lastSample;
        private const float Arrival = 8f, Loop = 6.25f, Ascent = 51.75f, End = 60f;
        private const float HiddenScale = .085f;
        private const float HiddenDepth = .027f;

        private long Now(){return Networking.GetNetworkDateTime().Ticks/10000000L;}
        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if(director!=null || !player.isLocal || restored)return;
            long saved;
            if(PlayerData.TryGetLong(player,CooldownKey,out saved))readyAt=saved;
            int site;
            if(PlayerData.TryGetInt(player,HideKey,out site))hiding=Mathf.Clamp(site,0,sites.Length-1);
            restored=true; SetSite(); RefreshReady();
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
            idleCat.gameObject.SetActive(!running);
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
        public void RefreshReady()
        {
            if(director!=null || !restored)return;
            long left=readyAt-Now();
            ready = left <= 0;
            if(left>0)SendCustomEventDelayedSeconds(nameof(RefreshReady),(float)left+1f);
        }
        public override void Interact()
        {
            if(director!=null)director.BeginAt(siteIndex);
            else BeginAt(0);
        }
        public void BeginAt(int index)
        {
            if(!restored || running || index!=hiding || Now()<readyAt || !WithinReach())return;
            readyAt=Now()+600L;
            nextHiding=(hiding+Random.Range(1,sites.Length))%sites.Length;
            PlayerData.SetLong(CooldownKey,readyAt);
            PlayerData.SetInt(HideKey,nextHiding);
            route=hiding==0?marks:hiding==1?cartonMarks:terraceMarks;
            ready = false;
            actor.gameObject.SetActive(true);
            halo.gameObject.SetActive(false); credit.gameObject.SetActive(false);
            started=Time.unscaledTime; lastSample=0; running=true; facing=0f;SetSite();
            BeginLighting();
            Pose(0f);score.Play();
        }
        private void Update()
        {
            if (relighting)
            {
                float fade = Mathf.Clamp01((Time.unscaledTime - relightStarted) / 1.2f);
                if (fade >= 1f) RestoreLighting();
                else SetDarkness(1f - Mathf.SmoothStep(0f, 1f, fade));
            }
            if (!running)
            {
                if (restored && ready && (activeSpot.enabled || Time.unscaledTime >= nextProbe))
                {
                    activeSpot.enabled = WithinReach();
                    nextProbe = Time.unscaledTime + .08f;
                }
                return;
            }
            // Follow the music on an audible source. A virtualized source still gets a timed exit.
            int sample = score.timeSamples;
            if (score.isPlaying && sample > lastSample)
            {
                started = Time.unscaledTime - sample / (float)score.clip.frequency;
                lastSample = sample;
            }
            float elapsed = Time.unscaledTime - started;
            if (elapsed >= End) { EndShow(); return; }
            Pose(elapsed);
        }

        private void Pose(float elapsed)
        {
            // The original clip contains a short call, a stare in silence, then a longer call.
            float beat = elapsed * (22f / Arrival);
            Vector3 p = route[0];
            float morph = 0f, yaw = 0f, roll = 0f, lift = 0f, scale = 1f;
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
                facing=yaw;
            }
            else
            {
                p=route[6];
                var player=Networking.LocalPlayer;
                if(Utilities.IsValid(player))
                {
                    var toward=player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position-p;
                    if(toward.x*toward.x+toward.z*toward.z>.03f)
                        facing=Mathf.MoveTowardsAngle(facing,Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,Time.deltaTime*200f);
                }
                yaw=facing;
                float phase = Mathf.Repeat(elapsed - Arrival, Loop);
                if (elapsed < Ascent)
                {
                    float turn = 0f;
                    if (phase >= 1.20f && phase < 2.79f) turn = (phase - 1.20f) / 1.59f * 3f;
                    else if (phase >= 3.86f && phase < 6.13f) turn = (phase - 3.86f) / 2.27f * 5f;
                    if (turn > 0f) { yaw += turn * 360f; morph = 1f; }
                }
                else
                {
                    float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Ascent, End, elapsed));
                    lift = 2.65f * rise;
                    scale = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(End - 3f, End, elapsed));
                    bool signature = elapsed >= End - 4.0f && elapsed < End - 1.3f;
                    if (credit.gameObject.activeSelf != signature) credit.gameObject.SetActive(signature);
                    if (signature) credit.rotation = Quaternion.Euler(0, facing + 180f, 0);
                }
            }
            actor.position=p+Vector3.up*lift;
            tabby.localScale=Vector3.one*scale;
            tabby.rotation=Quaternion.Euler(0,yaw,roll);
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
                houseLights[i].range = Mathf.Lerp(roomRanges[i], .01f, amount);
            projection.SetFloat("_Strength", amount * .88f);
            if (dimmer.activeSelf != (amount > 0f)) dimmer.SetActive(amount > 0f);
        }

        private void UpdateLighting(float elapsed)
        {
            SetDarkness(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 2.5f)));
            float entrance = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.25f, Arrival, elapsed));
            if (entrance <= 0f) return;
            if (!halo.gameObject.activeSelf) halo.gameObject.SetActive(true);

            // One revolution per pair of original calls. Keep sweeping through the silent stare.
            float angle = (elapsed - Arrival) * (360f / Loop);
            float wave = Mathf.Sin(angle * Mathf.Deg2Rad);
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Ascent, End, elapsed));
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(End - 1.5f, End, elapsed));
            float level = entrance * fade;
            halo.localRotation = Quaternion.Euler(0f, angle, 0f);
            stageInk.SetFloat("_Draw", entrance);
            stageInk.SetFloat("_Glow", level * (.62f + .16f * wave + .35f * rise));

            for (int i = 0; i < danceLights.Length; i++)
            {
                Light lamp = danceLights[i];
                float side = i == 0 ? 1f : -1f;
                Vector3 aim = halo.position + halo.right * (.47f * side * (1f - rise));
                aim.y += .22f + 2.65f * rise;
                lamp.transform.rotation = Quaternion.LookRotation(aim - lamp.transform.position);
                lamp.intensity = level * (3.2f + side * wave * .85f);
                Color color = i == 0 ? new Color(.18f,.82f,1f) : new Color(1f,.19f,.63f);
                lamp.color = Color.Lerp(color, new Color(1f,.69f,.32f), rise * .73f);
            }
        }

        private void RestoreLighting()
        {
            if (!lightingActive) return;
            SetDarkness(0f);
            halo.gameObject.SetActive(false);
            lightingActive = false;
            relighting = false;
        }

        private void EndShow()
        {
            running=false;score.Stop();actor.gameObject.SetActive(false);
            halo.gameObject.SetActive(false);credit.gameObject.SetActive(false);

            relightStarted = Time.unscaledTime;
            relighting = true;
            hiding=nextHiding;SetSite();RefreshReady();
        }

        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if (!player.isLocal) return;
            if (running) EndShow();
            RestoreLighting();
        }

        private void OnDisable()
        {
            if (running) EndShow();
            RestoreLighting();
        }
    }
}