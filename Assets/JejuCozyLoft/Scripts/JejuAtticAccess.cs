using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon.Common;
using VRC.SDK3.Persistence;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuAtticAccess : UdonSharpBehaviour
    {
        public GameObject keypad;
        public Text readout;
        public Transform landing, kitchen;
        public BoxCollider roomBounds;
        public float ridgeHeight, roofSlope, sashTravel;
        public Transform roofLanding, sash, hatchPivot;
        public BoxCollider windowBlocker;
        public Bounds[] roofAreas;
        public Bounds kitchenAccess, roofJoin;
        public bool isSill;
        public JejuAtticAccess sillButton;
        public bool isWindowHandle, isHatchFace;
        private bool dragging, leftGrip;
        private int lastPress = -10, lastTouch = -10;
        private float firstPoint, firstSlide, dragDepth;
        private BoxCollider sashGrip;
        private const float WristReach = .065f, DesktopReach = .45f;
        public JejuAtticAccess windowHandle;
        private bool roomWatchScheduled, onRoof, passedJoin, crossedSill, opening;
        private float slide;
        private Vector3 lastFeet;
        public JejuMirrorController roomMirror, windowWallMirror;
        // A separate instance on the room trigger forwards local boundary events to the skylight.
        public JejuAtticAccess gateway;
        [System.NonSerialized] public bool admitted;
        private string digits = "";
        // The owner issues an instance stamp. Only the local player's own passes are persisted.
        [UdonSynced] private string instanceStamp = "";
        private const string PassKey = "cozy.skylight.visits";
        private bool verifiedLocally, dataReady;
        private string visits = "";

        private void Start()
        {
            if (isWindowHandle) { sashGrip=GetComponent<BoxCollider>(); sashGrip.enabled=false; }
            EnsureInstanceStamp();
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player) { EnsureInstanceStamp(); }

        private void EnsureInstanceStamp()
        {
            if (keypad == null || !Networking.IsOwner(gameObject) || instanceStamp != "") return;
            instanceStamp = Networking.GetNetworkDateTime().Ticks.ToString() + "-" + Random.Range(100000, 999999).ToString();
            RequestSerialization();
            RestoreVisit();
        }

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (keypad == null || !Utilities.IsValid(player) || !player.isLocal) return;
            string saved;
            visits = PlayerData.TryGetString(player, PassKey, out saved) ? saved : "";
            dataReady = true;
            RestoreVisit();
        }

        public override void OnDeserialization() { RestoreVisit(); }

        private void RestoreVisit()
        {
            if (!dataReady || string.IsNullOrEmpty(instanceStamp)) return;
            string stamp = "|" + instanceStamp + "|";
            if (visits.Contains(stamp)) verifiedLocally = true;
            else if (verifiedLocally)
            {
                // Keep one compact value for the player's recent instances.
                if (visits.Length > 2400) visits = visits.Substring(visits.IndexOf("|", 1200));
                visits += stamp;
                PlayerData.SetString(PassKey, visits);
            }
            if (verifiedLocally) { RevealHatch(); if (!onRoof) InteractionText = "지붕으로"; }
            if (verifiedLocally && keypad.activeSelf) EnterRoof();
        }

        private void RevealHatch()
        {
            if (hatchPivot != null)
                hatchPivot.localRotation = Quaternion.Euler(-64f,0f,0f);
        }

        public override void Interact()
        {
            if (isSill && gateway != null) gateway.MountSill();
            else if (isWindowHandle && gateway != null)
            {
                lastTouch = Time.frameCount;
                if (Time.frameCount - lastPress <= 1) BeginSashDrag();
            }
            else if (isHatchFace && gateway != null) gateway.OpenPad();
            else OpenPad();
        }
        public void OpenPad()
        {
            if (keypad == null || !Utilities.IsValid(Networking.LocalPlayer)) return;
            Vector3 feet = Networking.LocalPlayer.GetPosition();
            if (onRoof && verifiedLocally && Mathf.Abs(feet.x-transform.position.x)<2.1f &&
                Mathf.Abs(feet.z-transform.position.z)<1.7f && Mathf.Abs(feet.y-transform.position.y)<1.3f)
            { ReturnToKitchen(); return; }
            if (!kitchenAccess.Contains(feet)) return;
            if (verifiedLocally) { EnterRoof(); return; }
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
            if(keypad==null || !keypad.activeSelf || !kitchenAccess.Contains(Networking.LocalPlayer.GetPosition()))return;
            if (!MatchesCode(digits)) { digits=""; readout.text="다시 입력해 주세요"; return; }
            verifiedLocally = true;
            RevealHatch();
            EnterRoof();
            RestoreVisit();
        }

        private bool MatchesCode(string value)
        {
            if (value == null || value.Length != 11) return false;
            int a=0,b=0;
            for(int i=0;i<value.Length;i++){int d="0123456789".IndexOf(value.Substring(i,1))+1;if(d==0)return false;a=(a*31+d)%1000003;b=(b*47+d)%1000033;}
            return a==67058 && b==263005;
        }

        private void EnterRoof()
        {
            ClosePad();
            if (!verifiedLocally || roofLanding == null || !Utilities.IsValid(Networking.LocalPlayer) ||
                !kitchenAccess.Contains(Networking.LocalPlayer.GetPosition())) return;
            LeaveRoom();
            onRoof = true;
            InteractionText = "주방으로";
            lastFeet = roofLanding.position;
            MoveLocalPlayer(roofLanding);
            ScheduleRoomWatch();
        }

        private bool CanReachSash()
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player) || (!admitted && !(onRoof && passedJoin))) return false;
            var feet = player.GetPosition();
            var frame = new Bounds(windowBlocker.transform.position, windowBlocker.size);
            bool outside = feet.z < frame.center.z;
            return (outside ? onRoof : admitted) && Mathf.Abs(feet.z - frame.center.z) < 1.75f &&
                feet.x >= frame.min.x - .9f && feet.x <= frame.max.x + sashTravel + .7f &&
                Mathf.Abs(feet.y - frame.min.y) <= 1.36f;
        }

        public override void InputUse(bool pressed, UdonInputEventArgs args)
        {
            if (!isWindowHandle) return;
            bool left = args.handType == HandType.LEFT;
            if (pressed && !dragging)
            {
                leftGrip = left; lastPress = Time.frameCount;
                if (Time.frameCount - lastTouch <= 1) BeginSashDrag();
            }
            else if (!pressed && left == leftGrip)
            {
                dragging = false; lastPress = -10; lastTouch = -10;
            }
        }

        // A grab and a use on this pane may arrive in either order in one input frame.
        private void BeginSashDrag()
        {
            if (dragging || gateway == null || !gateway.CanReachSash()) return;
            var player = Networking.LocalPlayer;
            var pose = player.GetTrackingData(player.IsUserInVR()
                ? (leftGrip ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand)
                : VRCPlayerApi.TrackingDataType.Head);
            if (!NearGrip(pose.position, player.IsUserInVR() ? WristReach : DesktopReach)) return;
            if (!player.IsUserInVR())
            {
                float distance;
                var localBounds = new Bounds(sashGrip.center,sashGrip.size);
                var ray = new Ray(transform.InverseTransformPoint(pose.position),transform.InverseTransformDirection(pose.rotation * Vector3.forward));
                if (!localBounds.IntersectRay(ray,out distance) || distance > DesktopReach) return;
            }
            var track = gateway.sash.parent;
            Vector3 direction = track.InverseTransformDirection(pose.rotation * Vector3.forward);
            Vector3 origin = track.InverseTransformPoint(pose.position);
            // Keep the original reach when the wrist or desktop camera turns, even at a grazing angle.
            dragDepth = Mathf.Abs(direction.z) > .06f ? Mathf.Clamp(-origin.z / direction.z, 0f, 2.2f) : 0f;
            firstPoint = origin.x + direction.x * dragDepth;
            firstSlide = gateway.slide;
            dragging = true;
        }

        private bool NearGrip(Vector3 point,float reach)
        {
            var bounds = new Bounds(sashGrip.center,sashGrip.size);
            return bounds.SqrDistance(transform.InverseTransformPoint(point)) <= reach*reach;
        }

        private void LateUpdate()
        {
            if (!isWindowHandle || sashGrip == null) return;
            if (!dragging)
            {
                var local = Networking.LocalPlayer;
                bool near = false;
                if (Utilities.IsValid(local) && gateway.CanReachSash())
                {
                    if (local.IsUserInVR())
                        near = NearGrip(local.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position,WristReach)
                            || NearGrip(local.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position,WristReach);
                    else near = NearGrip(local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position,DesktopReach);
                }
                if (sashGrip.enabled != near) sashGrip.enabled = near;
                return;
            }
            if (!gateway.CanReachSash()) { dragging = false; return; }
            var player = Networking.LocalPlayer;
            var pose = player.GetTrackingData(player.IsUserInVR()
                ? (leftGrip ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand)
                : VRCPlayerApi.TrackingDataType.Head);
            if (Mathf.Abs(transform.InverseTransformPoint(pose.position).z - sashGrip.center.z) > (player.IsUserInVR() ? .30f : .73f))
            { dragging=false; return; }
            float point = gateway.sash.parent.InverseTransformPoint(pose.position + pose.rotation * Vector3.forward * dragDepth).x;
            gateway.SetSashPosition(firstSlide + (point - firstPoint) / gateway.sashTravel);
        }

        private void SetSashPosition(float amount)
        {
            float next = Mathf.Clamp01(amount);
            if (Mathf.Abs(slide-next)<.0001f) return;
            var frame = new Bounds(windowBlocker.transform.position, windowBlocker.size);
            var feet = Networking.LocalPlayer.GetPosition();
            if (opening && next < .93f && Mathf.Abs(feet.z-frame.center.z)<.31f &&
                Mathf.Abs(feet.x-frame.center.x)<frame.extents.x+.18f) return;
            slide = next;
            sash.localPosition = Vector3.right * (sashTravel * slide);
            opening = slide >= .93f;
            windowBlocker.enabled = !opening;
            if (sillButton != null && sillButton.gameObject.activeSelf != (onRoof && opening))
                sillButton.gameObject.SetActive(onRoof && opening);
        }

        public void MountSill()
        {
            var player=Networking.LocalPlayer;
            if(!Utilities.IsValid(player) || !onRoof || !passedJoin || !opening)return;
            var frame=new Bounds(windowBlocker.transform.position,windowBlocker.size);
            var feet=player.GetPosition();
            if(Mathf.Abs(feet.x-frame.center.x)>frame.extents.x+.15f || feet.z>=frame.center.z ||
                feet.z<frame.center.z-1.1f || feet.y>=frame.min.y-.05f || feet.y<frame.min.y-1.02f)return;
            player.SetVelocity(Vector3.zero);
            player.TeleportTo(new Vector3(frame.center.x,frame.min.y+.027f,frame.center.z-.04f),
                player.GetRotation(),VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint,false);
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
            if (roomWatchScheduled || (!onRoof && !admitted)) return;
            roomWatchScheduled = true;
            SendCustomEventDelayedSeconds(nameof(WatchRoom),.08f);
        }

        public void WatchRoom()
        {
            roomWatchScheduled = false;
            if (!Utilities.IsValid(Networking.LocalPlayer)) return;
            Vector3 feet = Networking.LocalPlayer.GetPosition();
            if (onRoof)
            {
                // Test the actual crossing, even if a frame straddles the threshold.
                Vector3 frame = windowBlocker.transform.position;
                if (passedJoin && opening && !windowBlocker.enabled && !crossedSill &&
                    lastFeet.z <= frame.z && feet.z > frame.z && Vector3.Distance(lastFeet,feet)<1.5f)
                {
                    var through = Vector3.Lerp(lastFeet, feet, (frame.z-lastFeet.z)/(feet.z-lastFeet.z));
                    crossedSill = Mathf.Abs(through.x-frame.x)<windowBlocker.size.x*.5f &&
                        through.y >= frame.y-windowBlocker.size.y*.5f-.18f && through.y < frame.y+windowBlocker.size.y*.5f;
                }
                if (crossedSill && feet.z > frame.z+.38f && roomBounds.bounds.Contains(feet))
                {
                    admitted = true;
                    onRoof = false;
                    if(sillButton!=null)sillButton.gameObject.SetActive(false);
                }
                else
                {
                    bool inWalk = false;
                    for (int i=0;i<roofAreas.Length;i++)
                        if (roofAreas[i].Contains(feet)) inWalk = true;
                    if (roofJoin.Contains(feet)) passedJoin = true;
                    bool inRoom=roomBounds.bounds.Contains(feet);
                    if ((!inWalk && !inRoom) || (inRoom && !crossedSill)) { ReturnToKitchen(); return; }
                }
                lastFeet = feet;
            }
            else if (admitted)
            {
                var frame=new Bounds(windowBlocker.transform.position,windowBlocker.size);
                if(opening && !windowBlocker.enabled && lastFeet.z>=frame.center.z && feet.z<frame.center.z &&
                    Vector3.Distance(lastFeet,feet)<1.5f)
                {
                    var through=Vector3.Lerp(lastFeet,feet,(lastFeet.z-frame.center.z)/(lastFeet.z-feet.z));
                    if(Mathf.Abs(through.x-frame.center.x)<frame.extents.x && through.y>=frame.min.y-.18f && through.y<frame.max.y)
                    {
                        admitted=false;onRoof=true;passedJoin=true;crossedSill=false;
                        if(sillButton!=null)sillButton.gameObject.SetActive(true);
                    }
                }
                if(admitted)RecoverOutsideRoom();
                lastFeet=feet;
            }
            ScheduleRoomWatch();
        }

        public void RecoverOutsideRoom()
        {
            if (!admitted || roomBounds == null || !Utilities.IsValid(Networking.LocalPlayer)) return;
            var feet = Networking.LocalPlayer.GetPosition();
            var box = roomBounds.bounds;
            float roofAtFeet = ridgeHeight-Mathf.Abs(feet.x-box.center.x)*roofSlope;
            if (feet.x<box.min.x-.08f || feet.x>box.max.x+.08f ||
                feet.z<box.min.z-.08f || feet.z>box.max.z+.08f ||
                feet.y<box.min.y-.12f || feet.y>roofAtFeet+.025f) ReturnToKitchen();
        }

        private void CloseWindow()
        {
            opening = false;
            if(sillButton!=null)sillButton.gameObject.SetActive(false);
            if (windowHandle != null) windowHandle.dragging = false;
            if (windowBlocker != null) windowBlocker.enabled = true;
            slide = 0f;
            if (sash != null) sash.localPosition = Vector3.zero;
        }

        public void LeaveRoom()
        {
            admitted=false; onRoof=false; passedJoin=false; crossedSill=false;
            InteractionText = verifiedLocally ? "지붕으로" : "채광창 살펴보기";
            CloseWindow();
            if (windowWallMirror != null) windowWallMirror.SuspendViews();
            if (roomMirror != null && roomMirror.sharedTVMirror == null) roomMirror.SuspendViews();
        }

        public void ReturnToKitchen() { LeaveRoom(); ClosePad(); MoveLocalPlayer(kitchen); }

        public void CheckAdmission()
        {
            if (admitted || onRoof || !Utilities.IsValid(Networking.LocalPlayer)) return;
            if (roomBounds.bounds.Contains(Networking.LocalPlayer.GetPosition())) ReturnToKitchen();
        }

        public override void OnPlayerTriggerStay(VRCPlayerApi player)
        {
            if (gateway != null && !isWindowHandle && !isSill && !isHatchFace && Utilities.IsValid(player) && player.isLocal) gateway.CheckAdmission();
        }

        public override void OnPlayerRespawn(VRCPlayerApi p)
        {
            if (keypad != null && Utilities.IsValid(p) && p.isLocal) { ClosePad(); LeaveRoom(); }
        }
    }
}
