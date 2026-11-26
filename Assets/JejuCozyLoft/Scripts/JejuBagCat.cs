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
            started=Time.time; running=true; facing=0f;SetSite();
            Pose(0f);score.Play();
        }
        private void Update()
        {
            if(!running)return;
            float beat=(Time.time-started)/BeatLength;
            if(beat>=44f){EndShow();return;}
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

        private void StageLighting(float beat)
        {
            float darkness=Mathf.Min(Mathf.SmoothStep(0,1,Mathf.InverseLerp(21,24,beat)),
                                     1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(40.5f,44,beat)));
            if(dimmer.activeSelf!=(darkness>.001f))dimmer.SetActive(darkness>.001f);
            if(dimmer.activeSelf)projection.SetFloat("_Strength",darkness);
            ChangeLights(beat>=23.8f && beat<41.2f);
            bool lit=beat>=23.25f && beat<43f;
            halo.gameObject.SetActive(lit);
            if(!lit)return;
            float build=Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,37,beat));
            float pulse=.5f+.5f*Mathf.Cos(beat*2f*Mathf.PI);
            float fade=Mathf.Min(Mathf.Clamp01(beat-23.25f),Mathf.Clamp01((43f-beat)*.8f));
            litFur.SetColor("_EmissionColor",Color.white*(.67f+.28f*build+.16f*pulse));
            ink.SetFloat("_Draw",Mathf.Clamp01((beat-23.25f)/9f));ink.SetFloat("_Glow",fade*(.58f+.36f*build+.34f*pulse));
            halo.localScale=Vector3.one*(.88f+build*.32f+.02f*pulse);
            halo.rotation=Quaternion.Euler(0,(beat-24)*16f+build*64f,0);
            for(int i=0;i<danceLights.Length;i++){
                var lamp=danceLights[i];
                lamp.intensity=fade*(1.5f+build*2.0f+pulse*.9f);
                var aim=route[6]+new Vector3(.28f*Mathf.Cos(beat*.81f+i),.20f,.22f*Mathf.Sin(beat*.81f+i));
                lamp.transform.rotation=Quaternion.LookRotation(aim-lamp.transform.position);
            }
            bool bow=beat>=39f && beat<42.75f;credit.gameObject.SetActive(bow);
            if(bow)credit.rotation=Quaternion.Euler(0,facing+180f,0);
        }
        private void Pose(float beat)
        {
            Vector3 p=route[0];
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
                if(beat>=24f && beat<40f)
                {
                    float bar=(beat-24f)/4f, phrase=(bar-Mathf.Floor(bar))*4f;
                    float spin=Mathf.SmoothStep(0,1,Mathf.Clamp01(phrase/2.86f));
                    yaw+=((int)bar%2==0?1f:-1f)*720f*spin;
                    float jump=Mathf.Max(0,Mathf.Sin(phrase*2f*Mathf.PI));
                    lift=phrase<2.86f?.053f*jump:0f;
                    squash=1f-.082f*jump;roll=phrase<2.86f?8f*Mathf.Sin(phrase*Mathf.PI):0f;
                }
                if(beat>40f){roll=8f*Mathf.Sin(Mathf.Min(1,(beat-40f)*.5f)*Mathf.PI);scale=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(42f,44f,beat));}
            }
            actor.position=p+Vector3.up*lift;
            tabby.localScale=new Vector3(scale*(2f-squash),scale*squash,scale);
            tabby.rotation=Quaternion.Euler(0,yaw,roll);
            float phrasePhase=Mathf.Repeat(beat-24f,4f);
            float morph=beat>=24f && beat<40f ? Mathf.Min(Mathf.Clamp01(phrasePhase*5f),Mathf.Clamp01((2.86f-phrasePhase)*5f)) : 0f;
            skin.SetBlendShapeWeight(0,morph*100f);
            StageLighting(beat);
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