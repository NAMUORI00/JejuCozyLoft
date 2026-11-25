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
        public GameObject opening;
        public AudioSource sound;
        public AudioClip openClip;
        public AudioClip useClip;
        [UdonSynced] public int portions=4;
        [UdonSynced] public bool opened;
        private bool againstMouth;
        private float nextUse;
        private float droppedEmptyAt=-1f;
        private bool knownOpened;
        private int knownPortions=4;
        private Vector3 fullScale;
        private void Start(){fullScale=wrapping.localScale;Show();}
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
                else if(opened && portions<knownPortions && useClip!=null)sound.PlayOneShot(useClip,.65f);
            }
            knownOpened=opened;knownPortions=portions;
            if(opening!=null)opening.SetActive(opened);
            if(pullTab!=null)pullTab.localRotation=Quaternion.Euler(opened?28f:0,0,0);
            if(!drink && wrapping!=null && fullScale.sqrMagnitude>0f){
                var scale=fullScale;scale.y*=Mathf.Lerp(.55f,1f,portions*.25f);scale.z*=Mathf.Lerp(.55f,1f,portions*.25f);wrapping.localScale=scale;
            }
            if(pickup!=null)pickup.UseText=!opened?"포장 열기":(portions==0?"비었음":(drink?"한 모금 · ":"한 입 · ")+portions);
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
            if(portions==0&&!pickup.IsHeld){
                if(droppedEmptyAt<0f)droppedEmptyAt=Time.time;
                if(Time.time-droppedEmptyAt>=14f){portions=4;opened=false;droppedEmptyAt=-1f;Show();objectSync.Respawn();}
            }
        }
    }
}
