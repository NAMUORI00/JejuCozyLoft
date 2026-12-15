using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuWashTowerController : UdonSharpBehaviour
    {
        public Transform washDrumPivot;
        public AudioSource loopAudio;
        public AudioSource signalAudio;
        public AudioClip startupClip;
        public AudioClip chimeClip;
        public MeshRenderer uiQuadRenderer;
        public UnityEngine.UI.Text cycleDisplay;
        private int lastDisplayState = -1;
        private int lastSeconds = -1;
        private void RefreshDisplay(float now)
        {
            if (cycleDisplay == null) return;
            int remaining = phase == 1 ? Mathf.Max(0,Mathf.CeilToInt(cycleSeconds-(now-startedAt))) : 0;
            if (phase == lastDisplayState && remaining == lastSeconds) return;
            lastDisplayState=phase;lastSeconds=remaining;
            int seconds=remaining%60;
            if (phase == 1) cycleDisplay.text=(ko?"세탁 중   ":"Washing   ")+(remaining/60)+":"+(seconds<10?"0":"")+seconds;
            else cycleDisplay.text=phase==0?(ko?"대기":"Idle"):(ko?"완료":"Done");
        }

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            // Force a redraw of the current phase and countdown.
            lastDisplayState = -1;
            RefreshDisplay(Time.time);
        }
        public float cycleSeconds=90f;
        private int phase;
        private bool near;
        private float startedAt;
        private float nextCheck;
        private float finishedAt;
        private float speed;

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            if(loopAudio!=null){loopAudio.playOnAwake=false;loopAudio.volume=0;loopAudio.Stop();}
        }
        private void Update()
        {
            var player=Networking.LocalPlayer;
            if(!Utilities.IsValid(player))return;
            float now=Time.time;
            if(now>=nextCheck){
                nextCheck=now+.16f;
                Vector3 delta=player.GetPosition()-transform.position;
                near=delta.y<.65f && delta.y>-1.6f && delta.x<.35f &&
                    delta.x*delta.x+delta.z*delta.z<(near?2.15f*2.15f:1.6f*1.6f);
                if(phase==3 && !near && now-finishedAt>180f)phase=0;
                if(phase==0 && near){
                    startedAt=now;phase=1;
                    if(signalAudio!=null && startupClip!=null)signalAudio.PlayOneShot(startupClip,.65f);
                }
                if(phase==1 && now-startedAt>=cycleSeconds)phase=2;
                if(phase==2 && near){
                    if(signalAudio!=null && chimeClip!=null)signalAudio.PlayOneShot(chimeClip,.68f);
                    phase=3;finishedAt=now;
                }
            }
            RefreshDisplay(now);
            bool turning=phase==1 && now-startedAt>.85f;
            speed=Mathf.MoveTowards(speed,turning?115f:0f,Time.deltaTime*112f);
            if(washDrumPivot!=null&&speed>.1f)washDrumPivot.Rotate(Vector3.forward,speed*(Mathf.Sin((now-startedAt)*.42f)>-.12f?1:-.72f)*Time.deltaTime,Space.Self);
            if(loopAudio==null)return;
            loopAudio.volume=Mathf.MoveTowards(loopAudio.volume,near&&turning?.171f:0f,Time.deltaTime*.32f);
            if(loopAudio.volume>.004f&&!loopAudio.isPlaying)loopAudio.Play();
            if(loopAudio.volume<=.004f&&loopAudio.isPlaying)loopAudio.Pause();
        }
    }
}
