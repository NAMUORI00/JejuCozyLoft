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
        private float[] savedRanges;
        private bool performanceLighting, restored;
        private long readyAt;
        private int hiding, nextHiding;
        public Material projection;
        private Material ink, litFur;
        private const string CooldownKey="cozy.oiia.ready";
        private const string HideKey="cozy.oiia.hide";
        private Vector3[] route;
        private bool running;
        private float started, facing;
        private int lastSample;
        // The 64 bars on the rug follow the arrangement of LoafShuffle.
        private const float Verse = 24f, Rise = 72f, Chorus = 104f, Bridge = 152f;
        private const float SecondRise = 184f, Finale = 216f, Bow = 280f, LastBeat = 288f;
        private const float BeatLength=60f/128f;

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
            for(int i=0;i<sites.Length;i++){
                sites[i].GetComponent<BoxCollider>().enabled=i==hiding && !running;
            }
            idleCat.position=clues[hiding].transform.position;
            idleCat.rotation=Quaternion.Euler(0,hiding==1?180f:15f,0);
            idleCat.gameObject.SetActive(!running);
        }
        public void RefreshReady()
        {
            if(director!=null || !restored)return;
            long left=readyAt-Now();
            sites[hiding].InteractionText=left>0?"쉬는 중":"살펴보기";
            if(left>0)SendCustomEventDelayedSeconds(nameof(RefreshReady),(float)left+1f);
        }
        public override void Interact()
        {
            if(director!=null)director.BeginAt(siteIndex);
            else BeginAt(0);
        }
        public void BeginAt(int index)
        {
            if(!restored || running || index!=hiding || Now()<readyAt)return;
            readyAt=Now()+600L;
            nextHiding=(hiding+Random.Range(1,sites.Length))%sites.Length;
            PlayerData.SetLong(CooldownKey,readyAt);
            PlayerData.SetInt(HideKey,nextHiding);
            route=hiding==0?marks:hiding==1?cartonMarks:terraceMarks;
            if(savedRanges==null){
                ink=glyphs.material;litFur=skin.material;
                savedRanges=new float[houseLights.Length];
            }
            actor.gameObject.SetActive(true);
            halo.gameObject.SetActive(false); credit.gameObject.SetActive(false);
            started=Time.unscaledTime; lastSample=0; running=true; facing=0f;SetSite();
            Pose(0f);score.Play();
        }
        private void Update()
        {
            if(!running)return;
            // Follow the music on an audible source. A virtualized source still gets a timed exit.
            int sample = score.timeSamples;
            if (score.isPlaying && sample > lastSample)
            {
                started = Time.unscaledTime - sample / (float)score.clip.frequency;
                lastSample = sample;
            }
            float beat = (Time.unscaledTime - started) / BeatLength;
            if (beat >= LastBeat) { EndShow(); return; }
            Pose(beat);
        }

        private void ChangeLights(bool dark)
        {
            if(dark==performanceLighting)return;
            performanceLighting=dark;
            // Other systems keep driving time, colour, intensity and enabled state as usual.
            for(int i=0;i<houseLights.Length;i++){
                var lamp=houseLights[i];if(lamp==null)continue;
                if(dark){savedRanges[i]=lamp.range;lamp.range=.01f;}
                else lamp.range=savedRanges[i];
            }
        }

        private float IntensityAt(float beat)
        {
            if (beat < Rise) return Mathf.SmoothStep(.28f, .45f, Mathf.InverseLerp(Verse, Rise, beat));
            if (beat < Chorus) return Mathf.SmoothStep(.45f, .85f, Mathf.InverseLerp(Rise, Chorus, beat));
            if (beat < Bridge) return .85f;
            if (beat < SecondRise) return Mathf.Lerp(.85f, .25f, Mathf.InverseLerp(Bridge, Bridge + 4f, beat));
            if (beat < Finale) return Mathf.SmoothStep(.25f, 1f, Mathf.InverseLerp(SecondRise, Finale, beat));
            return 1f;
        }

        private void StageLighting(float beat, float energy)
        {
            float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(21f, Verse, beat));
            float tail = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Bow + 1f, LastBeat, beat));
            float darkness = rise * tail;
            if (dimmer.activeSelf != (darkness > .001f)) dimmer.SetActive(darkness > .001f);
            if (dimmer.activeSelf) projection.SetFloat("_Strength", darkness);
            ChangeLights(beat >= Verse - .2f && beat < LastBeat - 2f);
            bool lit = beat >= Verse - .75f && beat < LastBeat - .25f;
            if (halo.gameObject.activeSelf != lit) halo.gameObject.SetActive(lit);
            if (!lit) return;

            float pulse = .5f + .5f * Mathf.Cos(beat * 2f * Mathf.PI);
            float fade = Mathf.Clamp01(beat - Verse + .75f) * tail;
            float draw = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Verse - .75f, Verse + 12f, beat));
            if (beat >= Bridge && beat < Finale)
                draw = 1f - .78f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Bridge, Bridge + 8f, beat))
                               * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(SecondRise, Finale, beat)));
            litFur.SetColor("_EmissionColor", Color.white * (.66f + (.26f * energy + .14f * pulse) * fade));
            ink.SetFloat("_Draw", draw);
            ink.SetFloat("_Glow", fade * (.40f + .49f * energy + .27f * pulse));
            halo.localScale = Vector3.one * (.85f + .31f * energy + .019f * pulse);
            halo.rotation = Quaternion.Euler(0, (beat - Verse) * 13.5f + energy * 22f, 0);
            float gold = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Finale - 4f, Finale + 4f, beat));
            for (int i = 0; i < danceLights.Length; i++)
            {
                var lamp = danceLights[i];
                Color baseColor = i == 0 ? new Color(.14f,.84f,1f) : new Color(1f,.24f,.68f);
                Color peakColor = i == 0 ? new Color(.38f,.43f,1f) : new Color(1f,.68f,.25f);
                lamp.color = Color.Lerp(baseColor, peakColor, gold);
                lamp.intensity = fade * (1.35f + energy * 2.1f + pulse * .76f);
                var aim = route[6] + new Vector3(.29f * Mathf.Cos(beat * .64f + i), .20f, .23f * Mathf.Sin(beat * .64f + i));
                lamp.transform.rotation = Quaternion.LookRotation(aim - lamp.transform.position);
            }
            bool showCredit = beat >= Bow && beat < LastBeat - 1.25f;
            if (credit.gameObject.activeSelf != showCredit) credit.gameObject.SetActive(showCredit);
            if (showCredit) credit.rotation = Quaternion.Euler(0, facing + 180f, 0);
        }

        private int TurnsInBar(float beat, int bar)
        {
            if (beat < Rise) return bar % 4 == 2 ? 1 : 0;
            if (beat < Chorus) return bar % 2;
            if (beat < Bridge) return bar % 2 == 0 ? 2 : 1;
            if (beat < SecondRise) return bar % 8 == 7 ? 1 : 0;
            if (beat < Finale) return bar % 4 == 3 ? 2 : bar % 2;
            return bar % 4 == 3 ? 1 : 2;
        }

        private void Pose(float beat)
        {
            Vector3 p=route[0];
            float morph = 0f, energy = IntensityAt(beat);
            float yaw=0f,roll=0f,lift=0f,scale=1f,squash=1f;
            if(beat<4f)
            {
                float reveal=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1f,2.35f,beat));
                float hop=Mathf.Clamp01((beat-2f)*.5f);
                p=Vector3.Lerp(route[0],route[1],hop)+Vector3.up*(.25f*Mathf.Sin(Mathf.PI*hop));
                scale=reveal;roll=9f*Mathf.Sin(beat*Mathf.PI);yaw=72f;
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
                if (beat >= Verse && beat < Bow)
                {
                    int bar = Mathf.FloorToInt((beat - Verse) / 4f);
                    float phase = Mathf.Repeat(beat - Verse, 4f);
                    float direction = bar % 2 == 0 ? 1f : -1f;
                    int turns = TurnsInBar(beat, bar);
                    // Every spun phrase returns to a front-facing still pose on the last beat.
                    float spin = Mathf.SmoothStep(0, 1, Mathf.Clamp01(phase / 2.86f));
                    yaw += direction * 360f * turns * spin;
                    float move = Mathf.Min(Mathf.Clamp01(phase * 5f), Mathf.Clamp01((2.86f - phase) * 5f));
                    float bounce = move * (.5f - .5f * Mathf.Cos(phase * 2f * Mathf.PI));
                    float sway = move * Mathf.Sin(phase * Mathf.PI);
                    morph = turns > 0 ? move : .35f * bounce;
                    roll = direction * sway * (3.5f + 4f * energy);
                    lift = bounce * (.014f + .045f * energy);
                    squash = 1f - bounce * (.03f + .045f * energy);
                    p += Quaternion.Euler(0, facing, 0) * Vector3.right * (direction * sway * (.028f + .040f * energy));
                }
                if (beat >= Bow)
                {
                    roll = 9f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(Bow, Bow + 3f, beat));
                    scale = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Bow + 3.5f, LastBeat, beat));
                }
            }
            actor.position=p+Vector3.up*lift;
            tabby.localScale=new Vector3(scale*(2f-squash),scale*squash,scale);
            tabby.rotation=Quaternion.Euler(0,yaw,roll);
            skin.SetBlendShapeWeight(0,morph*100f);
            StageLighting(beat, energy);
        }

        private void EndShow()
        {
            running=false;score.Stop();if(litFur!=null)litFur.SetColor("_EmissionColor",Color.white*.17f);actor.gameObject.SetActive(false);
            halo.gameObject.SetActive(false);credit.gameObject.SetActive(false);
            if(projection!=null)projection.SetFloat("_Strength",0);
            dimmer.SetActive(false);ChangeLights(false);
            hiding=nextHiding;SetSite();RefreshReady();
        }

        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if(player.isLocal && running)EndShow();
        }
    }
}