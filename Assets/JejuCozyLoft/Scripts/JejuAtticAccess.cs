using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuAtticAccess : UdonSharpBehaviour
    {
        public GameObject keypad;
        public Text readout;
        public Transform landing, kitchen;
        public BoxCollider roomBounds;
        public float ridgeHeight, roofSlope;
        private bool roomWatchScheduled;
        public JejuMirrorController roomMirror, windowWallMirror;
        // A separate instance on the room trigger forwards local boundary events to the skylight.
        public JejuAtticAccess gateway;
        [System.NonSerialized] public bool admitted;
        private string digits = "";

        public override void Interact() { OpenPad(); }
        public void OpenPad()
        {
            if (keypad == null || !Utilities.IsValid(Networking.LocalPlayer)) return;
            var eyes = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            var place = new Vector3(7.12f, Mathf.Clamp(eyes.y-.10f,1.12f,3.55f), -.19f);
            Vector3 away=place-eyes;
            away.y=0;
            keypad.transform.SetPositionAndRotation(place,Quaternion.LookRotation(away.sqrMagnitude>.005f?away:Vector3.forward));
            digits=""; readout.text="비밀번호 입력"; keypad.SetActive(true);
        }
        public void ClosePad() { digits=""; if(keypad!=null)keypad.SetActive(false); }
        private void Digit(string digit)
        {
            if(!keypad.activeSelf || digits.Length>=11)return;
            digits+=digit; Mask();
        }
        private void Mask(){string dots=""; for(int i=0;i<digits.Length;i++)dots+="●";readout.text=digits.Length>0?dots:"비밀번호 입력";}
        public void Backspace(){if(digits.Length>0)digits=digits.Substring(0,digits.Length-1);Mask();}
        public void Digit0(){Digit("0");}
        public void Digit1(){Digit("1");}
        public void Digit2(){Digit("2");}
        public void Digit3(){Digit("3");}
        public void Digit4(){Digit("4");}
        public void Digit5(){Digit("5");}
        public void Digit6(){Digit("6");}
        public void Digit7(){Digit("7");}
        public void Digit8(){Digit("8");}
        public void Digit9(){Digit("9");}
        public void Confirm()
        {
            if(keypad==null || !keypad.activeSelf)return;
            int a=0,b=0;
            for(int i=0;i<digits.Length;i++){int d="0123456789".IndexOf(digits.Substring(i,1))+1;a=(a*31+d)%1000003;b=(b*47+d)%1000033;}
            if(digits.Length!=11 || a!=67058 || b!=263005){digits="";readout.text="다시 입력해 주세요";return;}
            admitted=true;ClosePad();
            MoveLocalPlayer(landing);
            ScheduleRoomWatch();
        }

        private void MoveLocalPlayer(Transform destination)
        {
            VRCPlayerApi player=Networking.LocalPlayer;
            if(destination==null || !Utilities.IsValid(player))return;
            player.SetVelocity(Vector3.zero);
            player.TeleportTo(destination.position,destination.rotation,VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint,false);
        }

        private void ScheduleRoomWatch()
        {
            if(roomWatchScheduled || !admitted)return;
            roomWatchScheduled=true;
            SendCustomEventDelayedSeconds(nameof(WatchRoom),.20f);
        }

        public void WatchRoom()
        {
            roomWatchScheduled=false;
            if(!admitted)return;
            RecoverOutsideRoom();
            ScheduleRoomWatch();
        }

        public void RecoverOutsideRoom()
        {
            if(!admitted || roomBounds==null || !Utilities.IsValid(Networking.LocalPlayer))return;
            var feet=Networking.LocalPlayer.GetPosition();
            var box=roomBounds.bounds;
            float roofAtFeet=ridgeHeight-Mathf.Abs(feet.x-box.center.x)*roofSlope;
            if(feet.x<box.min.x-.08f || feet.x>box.max.x+.08f ||
               feet.z<box.min.z-.08f || feet.z>box.max.z+.08f ||
               feet.y<box.min.y-.11f || feet.y>roofAtFeet+.025f)
                MoveLocalPlayer(landing);
        }

        public void LeaveRoom(){admitted=false;if(windowWallMirror!=null)windowWallMirror.SuspendViews();if(roomMirror!=null && roomMirror.sharedTVMirror==null)roomMirror.SuspendViews();}
        public void ReturnToKitchen(){LeaveRoom();ClosePad();MoveLocalPlayer(kitchen);}
        public override void OnPlayerTriggerEnter(VRCPlayerApi p){if(gateway!=null&&p!=null&&p.isLocal&&!gateway.admitted)gateway.ReturnToKitchen();}
        public override void OnPlayerTriggerExit(VRCPlayerApi p)
        {
            if(gateway!=null && p!=null && p.isLocal && gateway.admitted)
                SendCustomEventDelayedFrames(nameof(CheckRoomDeparture),2);
        }
        public void CheckRoomDeparture()
        {
            if(gateway!=null)gateway.RecoverOutsideRoom();
        }
        public override void OnPlayerRespawn(VRCPlayerApi p){if(p!=null&&p.isLocal&&keypad!=null){ClosePad();LeaveRoom();}}
    }
}
