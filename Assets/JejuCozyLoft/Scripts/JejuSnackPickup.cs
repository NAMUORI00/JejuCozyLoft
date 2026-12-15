using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.SDK3.Components;
namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
    public class JejuSnackPickup : UdonSharpBehaviour
    {
        public bool drink;
        public VRCPickup pickup;
        public VRCObjectSync objectSync;
        public Transform wrapping;
        public Transform pullTab;
        public GameObject sealedLip;
        public GameObject[] chips;
        public BoxCollider pouchGrip;
        public bool returnFromSea;
        private Vector3 home;
        private Vector3 fullGrip;
        private float lostAt=-1f;
        public GameObject opening;
        public AudioSource sound;
        public AudioClip openClip;
        public AudioClip useClip;
        public AudioClip[] portionClips;
        [UdonSynced] public int portions=4;
        [UdonSynced] public bool opened;
        private bool againstMouth;
        private float nextUse;
        private float droppedEmptyAt=-1f;
        private bool knownOpened;
        private int knownPortions=4;
        private Vector3 fullScale;
        // The pickup's grab hint as set in the scene (Korean), read once in Start.
        private string grabLabel;
        private bool started;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            DrawLabels();
        }

        private void DrawLabels(){
            if(!started||pickup==null)return;
            pickup.InteractionText=ko?grabLabel:GrabEnglish();
            pickup.UseText=!opened?(ko?"포장 열기":(drink?"Open can":"Open bag")):(portions==0?(ko?"비었음":"Empty"):(drink?(ko?"한 모금 · ":"Sip · "):(ko?"한 입 · ":"Bite · "))+portions);
        }
        private string GrabEnglish(){
            if(grabLabel=="라거 집기")return "Pick up lager";
            if(grabLabel=="감자칩 집기")return "Pick up chips";
            return "Pick up";
        }
        private void Start(){
            ko=IsKorean(VRCPlayerApi.GetCurrentLanguage());
            if(pickup!=null)grabLabel=pickup.InteractionText;
            started=true;
            fullScale=wrapping.localScale;
            home=transform.position;
            if(pouchGrip!=null)fullGrip=pouchGrip.size;
            Show();
        }
        public override void OnPickup(){droppedEmptyAt=-1f;againstMouth=false;}
        public override void OnPickupUseDown(){
            if(!Networking.IsOwner(gameObject))return;
            if(!opened){opened=true;Show();nextUse=Time.time+.4f;return;}
            Consume();
        }
        private void Consume(){
            if(portions<=0||Time.time<nextUse)return;
            portions--;nextUse=Time.time+.65f;Show();
        }
        public override void OnDrop(){if(portions==0)droppedEmptyAt=Time.time;}
        public override void OnDeserialization(){Show();}
        private void Show(){
            if(sound!=null){
                if(opened && !knownOpened && openClip!=null)sound.PlayOneShot(openClip,.55f);
                else if(opened && portions<knownPortions && useClip!=null){
                    var bite=useClip;
                    if(portionClips!=null && portions>=0 && portions<portionClips.Length && portionClips[portions]!=null)
                        bite=portionClips[portions];
                    sound.PlayOneShot(bite,drink?.51f:.59f);
                }
            }
            knownOpened=opened;knownPortions=portions;
            if(opening!=null)opening.SetActive(opened);
            if(sealedLip!=null)sealedLip.SetActive(!opened);
            if(chips!=null){
                for(int i=0;i<chips.Length;i++)if(chips[i]!=null)chips[i].SetActive(opened && portions>i);
            }
            if(pullTab!=null)pullTab.localRotation=Quaternion.Euler(opened?28f:0,0,0);
            if(!drink && wrapping!=null && fullScale.sqrMagnitude>0f){
                var scale=fullScale;scale.y*=Mathf.Lerp(.55f,1f,portions*.25f);scale.z*=Mathf.Lerp(.55f,1f,portions*.25f);wrapping.localScale=scale;
                if(pouchGrip!=null && fullGrip.y>0){
                    float factor=Mathf.Lerp(.55f,1f,portions*.25f);
                    pouchGrip.size=new Vector3(fullGrip.x,fullGrip.y*factor,fullGrip.z*factor);
                    pouchGrip.center=Vector3.up*(fullGrip.y*factor*.5f);
                }
            }
            DrawLabels();
        }
        private void Update(){
            if(!Networking.IsOwner(gameObject)||pickup==null)return;
            if(pickup.IsHeld && opened && portions>0 && Utilities.IsValid(Networking.LocalPlayer) && Networking.LocalPlayer.IsUserInVR()){
                Vector3 head=Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                float height=Mathf.Clamp(Networking.LocalPlayer.GetAvatarEyeHeightAsMeters(),.5f,2.3f);
                float distance=Vector3.Distance(transform.position,head-Vector3.up*(height*.075f));
                if(!againstMouth && distance<height*.14f){againstMouth=true;Consume();}
                if(distance>height*.21f)againstMouth=false;
            }
            if(returnFromSea && !pickup.IsHeld && portions>0 && Vector3.Distance(transform.position,home)>.52f){
                if(lostAt<0f)lostAt=Time.time;
                if(Time.time-lostAt>=(transform.position.y<.45f?2f:95f)){
                    lostAt=-1f;againstMouth=false;
                    objectSync.Respawn();
                }
            }else lostAt=-1f;
            if(portions==0&&!pickup.IsHeld){
                if(droppedEmptyAt<0f)droppedEmptyAt=Time.time;
                if(Time.time-droppedEmptyAt>=14f){portions=4;opened=false;droppedEmptyAt=-1f;Show();objectSync.Respawn();}
            }
        }
    }
}
