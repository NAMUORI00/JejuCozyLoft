using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuBathFixtureController : UdonSharpBehaviour
    {
        [Tooltip("0 shower, 1 bath mixer, 2 bath drain handle")]
        public int fixtureMode;
        public JejuBathFixtureController bathMixer;
        public ParticleSystem primaryWaterParticles;
        public ParticleSystem secondaryMistOrSteamParticles;
        public Transform waterSurfaceTransform;
        public MeshRenderer waterSurfaceRenderer;
        public float waterEmptyLocalY=.08f;
        public float waterFullLocalY=.36f;
        public Transform flowVisual;
        public Transform impactPlane;
        public AudioSource waterAudio;
        public string offPrompt="켜기";
        public string onPrompt="끄기";

        [UdonSynced] public bool isRunning;
        [UdonSynced] private bool draining;
        [UdonSynced] private float levelAtChange;
        [UdonSynced] private int changedAtMs;
        private float gain;
        private bool visualsRunning;
        private float shownLevel=-1;
        private Material poolMaterial;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            DrawLabel(visualsRunning);
        }

        private void DrawLabel(bool running)
        {
            if(fixtureMode==2){InteractionText=ko?"욕조 배수 마개 여닫기":"Open or close bath drain";return;}
            InteractionText=Prompt(running);
        }

        // offPrompt/onPrompt hold the Korean hint set per fixture in the scene.
        private string Prompt(bool running)
        {
            string label=running?onPrompt:offPrompt;
            if(ko)return label;
            if(label=="켜기")return "On";
            if(label=="끄기")return "Off";
            if(label=="욕조 온수 받기")return "Fill bath";
            if(label=="욕조 물 끄기")return "Turn off bath tap";
            if(label=="해바라기 샤워기 켜기")return "Turn on rain shower";
            if(label=="해바라기 샤워기 끄기")return "Turn off rain shower";
            return running?"Off":"On";
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            if(fixtureMode==2){DrawLabel(false);return;}
            if(waterSurfaceRenderer!=null)poolMaterial=waterSurfaceRenderer.material;
            SetFlow(isRunning);
            if(waterAudio!=null)waterAudio.volume=0;
            RefreshLevel();
        }

        private void OwnMixer()
        {
            if(Utilities.IsValid(Networking.LocalPlayer)&&!Networking.IsOwner(gameObject))
                Networking.SetOwner(Networking.LocalPlayer,gameObject);
        }

        private float WaterLevel()
        {
            if(!isRunning&&!draining)return levelAtChange;
            float elapsed=Mathf.Max(0,(Networking.GetServerTimeInMilliseconds()-changedAtMs)*.001f);
            return Mathf.Clamp01(levelAtChange+elapsed*(isRunning?1f/31f:-1f/21f));
        }

        private void StampLevel()
        {
            levelAtChange=WaterLevel();
            changedAtMs=Networking.GetServerTimeInMilliseconds();
        }

        public override void Interact()
        {
            if(fixtureMode==2){if(bathMixer!=null)bathMixer.ToggleDrain();return;}
            OwnMixer();
            if(fixtureMode==1){StampLevel();draining=false;}
            isRunning=!isRunning;
            SetFlow(isRunning);RefreshLevel();
            RequestSerialization();
        }

        public void ToggleDrain()
        {
            if(fixtureMode!=1)return;
            OwnMixer();StampLevel();
            // A fully drained bath always leaves its plug ready for the next fill.
            draining=levelAtChange>.001f&&!draining;isRunning=false;
            SetFlow(false);RefreshLevel();RequestSerialization();
        }

        public override void OnDeserialization()
        {
            if(fixtureMode==2)return;
            SetFlow(isRunning);RefreshLevel();
        }

        private void SetFlow(bool running)
        {
            visualsRunning=running;
            if(poolMaterial!=null&&poolMaterial.HasProperty("_Pouring"))poolMaterial.SetFloat("_Pouring",running?1:0);
            DrawLabel(running);
            if(flowVisual!=null)flowVisual.gameObject.SetActive(running);
            if(primaryWaterParticles!=null){
                if(running)primaryWaterParticles.Play();else primaryWaterParticles.Stop(true,ParticleSystemStopBehavior.StopEmitting);
            }
            if(secondaryMistOrSteamParticles!=null){
                if(running)secondaryMistOrSteamParticles.Play();else secondaryMistOrSteamParticles.Stop(true,ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void RefreshLevel()
        {
            if(fixtureMode!=1||waterSurfaceTransform==null)return;
            float level=WaterLevel();
            if(level==shownLevel)return;
            shownLevel=level;
            var p=waterSurfaceTransform.localPosition;
            p.y=Mathf.Lerp(waterEmptyLocalY,waterFullLocalY,level);waterSurfaceTransform.localPosition=p;
            // Follow the curved basin walls while rising from the flat bottom.
            waterSurfaceTransform.localScale=new Vector3(Mathf.Lerp(.85f,1,Mathf.Sqrt(level)),1,Mathf.Lerp(.80f,1,Mathf.Sqrt(level)));
            if(waterSurfaceRenderer!=null)waterSurfaceRenderer.enabled=level>.003f;
            if(impactPlane!=null){
                var impact=impactPlane.position;impact.y=waterSurfaceTransform.position.y;impactPlane.position=impact;
                if(secondaryMistOrSteamParticles!=null)secondaryMistOrSteamParticles.transform.position=impact+Vector3.up*.006f;
                if(flowVisual!=null)flowVisual.localScale=new Vector3(1,Mathf.Max(.01f,flowVisual.position.y-impact.y),1);
            }
        }

        private void Update()
        {
            if(fixtureMode==2)return;
            if(isRunning!=visualsRunning)SetFlow(isRunning);
            if(fixtureMode==1&&(isRunning||draining))RefreshLevel();
            if(waterAudio==null||(!isRunning&&gain<=0))return;
            float level=fixtureMode==1?WaterLevel():0;
            float target=isRunning?(fixtureMode==0?.135f:Mathf.Lerp(.152f,.113f,level)):0;
            gain=Mathf.MoveTowards(gain,target,Time.deltaTime*(isRunning?.276f:.451f));
            waterAudio.volume=gain;
            if(fixtureMode==1)waterAudio.pitch=Mathf.Lerp(.92f,1.065f,level);
            if(gain>.001f&&!waterAudio.isPlaying)waterAudio.Play();
            if(gain<=.001f&&waterAudio.isPlaying)waterAudio.Stop();
        }
    }
}
