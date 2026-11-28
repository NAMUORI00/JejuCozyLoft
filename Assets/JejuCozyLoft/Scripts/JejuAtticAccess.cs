using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuAtticAccess : UdonSharpBehaviour
    {
        // Older scenes contain an inactive number pad.
        [HideInInspector] public GameObject keypad;
        [HideInInspector] public UnityEngine.UI.Text readout;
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
        private const float HatchOpenSeconds = 1.15f, HatchCloseSeconds = .85f;
        private const int HatchIdle = 0, HatchOpening = 1, HatchOpen = 2, HatchClosing = 3;
        private int hatchPhase;
        private float hatchFraction, hatchHoldUntil;
        private bool descending;

        private void Start()
        {
            if (isWindowHandle) { sashGrip=GetComponent<BoxCollider>(); sashGrip.enabled=false; }
            if (hatchPivot != null)
            {
                if (keypad != null) keypad.SetActive(false);
                InteractionText = "지붕으로";
            }
        }

        public override void Interact()
        {
            if (isSill && gateway != null) gateway.MountSill();
            else if (isWindowHandle && gateway != null)
            {
                lastTouch = Time.frameCount;
                if (Time.frameCount - lastPress <= 1) BeginSashDrag();
            }
            else if (isHatchFace && gateway != null) gateway.UseHatch();
            else UseHatch();
        }

        public void UseHatch()
        {
            if (hatchPivot == null || admitted) return;
            StartHatchTrip(onRoof);
        }

        // The upstairs return panel and both faces of the kitchen hatch use the same hinge.
        public void ReturnToKitchen()
        {
            if (admitted || onRoof) StartHatchTrip(true);
        }

        private bool AtDeparture(bool toKitchen)
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return false;
            var feet = player.GetPosition();
            if (!toKitchen) return !onRoof && !admitted && kitchenAccess.Contains(feet);
            if (admitted) return roomBounds != null && roomBounds.bounds.Contains(feet);
            var delta = feet - transform.position;
            return onRoof && Mathf.Abs(delta.x)<2.1f && Mathf.Abs(delta.z)<1.7f && Mathf.Abs(delta.y)<1.3f;
        }

        private void StartHatchTrip(bool toKitchen)
        {
            if (hatchPhase != HatchIdle || hatchPivot == null || kitchen == null || roofLanding == null ||
                !AtDeparture(toKitchen)) return;
            descending = toKitchen;
            hatchPhase = HatchOpening;
        }

        private void UpdateHatch()
        {
            if (hatchPhase == HatchOpening || hatchPhase == HatchOpen)
            {
                if (!AtDeparture(descending)) { hatchPhase = HatchClosing; hatchHoldUntil = 0f; }
            }
            if (hatchPhase == HatchOpening)
            {
                hatchFraction = Mathf.MoveTowards(hatchFraction, 1f, Time.deltaTime / HatchOpenSeconds);
                if (hatchFraction >= 1f)
                {
                    hatchPhase = HatchOpen;
                    hatchHoldUntil = Time.time + .12f;
                }
            }
            else if (hatchPhase == HatchOpen)
            {
                if (Time.time < hatchHoldUntil) return;
                hatchPhase = HatchClosing;
                hatchHoldUntil = Time.time + .35f;
                LeaveRoom();
                if (descending) MoveLocalPlayer(kitchen);
                else
                {
                    onRoof = true;
                    InteractionText = "주방으로";
                    lastFeet = roofLanding.position;
                    MoveLocalPlayer(roofLanding);
                    ScheduleRoomWatch();
                }
            }
            else if (hatchPhase == HatchClosing)
            {
                if (Time.time < hatchHoldUntil) return;
                hatchFraction = Mathf.MoveTowards(hatchFraction, 0f, Time.deltaTime / HatchCloseSeconds);
                if (hatchFraction <= 0f) hatchPhase = HatchIdle;
            }
            hatchPivot.localRotation = Quaternion.Euler(-64f * Mathf.SmoothStep(0f, 1f, hatchFraction), 0f, 0f);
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
            if (hatchPhase != HatchIdle) UpdateHatch();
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
                    if ((!inWalk && !inRoom) || (inRoom && !crossedSill)) { RecoverToKitchen(); return; }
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
                feet.y<box.min.y-.12f || feet.y>roofAtFeet+.025f) RecoverToKitchen();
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
            InteractionText = "지붕으로";
            CloseWindow();
            if (windowWallMirror != null) windowWallMirror.SuspendViews();
            if (roomMirror != null && roomMirror.sharedTVMirror == null) roomMirror.SuspendViews();
        }

        private void ResetHatch()
        {
            hatchPhase = HatchIdle;
            hatchFraction = 0f;
            hatchPivot.localRotation = Quaternion.identity;
        }

        private void RecoverToKitchen()
        {
            ResetHatch();
            LeaveRoom();
            MoveLocalPlayer(kitchen);
        }

        public void CheckAdmission()
        {
            if (admitted || onRoof || !Utilities.IsValid(Networking.LocalPlayer)) return;
            if (roomBounds.bounds.Contains(Networking.LocalPlayer.GetPosition())) RecoverToKitchen();
        }

        public override void OnPlayerTriggerStay(VRCPlayerApi player)
        {
            if (gateway != null && !isWindowHandle && !isSill && !isHatchFace && Utilities.IsValid(player) && player.isLocal) gateway.CheckAdmission();
        }

        public override void OnPlayerRespawn(VRCPlayerApi p)
        {
            if (hatchPivot != null && Utilities.IsValid(p) && p.isLocal) { ResetHatch(); LeaveRoom(); }
        }
    }
}
