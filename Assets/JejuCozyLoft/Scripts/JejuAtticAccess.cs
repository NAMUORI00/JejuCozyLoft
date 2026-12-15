using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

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
        public Transform eastSash;
        public Vector3 eastClosed, insideStep, outsideStep;
        public BoxCollider paneTouch, sillTouch;
        public Transform sillRocker;
        public AudioSource glideAudio;
        private int windowPhase;
        private bool entering;
        private float windowHoldUntil, crossingUntil;
        public JejuAtticAccess windowHandle;
        private bool roomWatchScheduled, onRoof, passedJoin;
        private float slide;
        public JejuMirrorController roomMirror, windowWallMirror;
        // A separate instance on the room trigger forwards local boundary events to the skylight.
        public JejuAtticAccess gateway;
        [System.NonSerialized] public bool admitted;
        private const float HatchOpenSeconds = 1.15f, HatchCloseSeconds = .85f;
        private const int HatchIdle = 0, HatchOpening = 1, HatchOpen = 2, HatchClosing = 3;
        private int hatchPhase;
        private float hatchFraction, hatchHoldUntil;
        private bool descending;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            DrawLabel();
        }

        // Every instance writes its own hint: the hatch follows the trip state,
        // the window handle, sill rocker and rooflight face keep a fixed one.
        private void DrawLabel()
        {
            if (isWindowHandle) InteractionText = ko ? "창문 열고 방으로" : "Window to room";
            else if (isSill) InteractionText = ko ? "창문 열고 지붕으로" : "Window to roof";
            else if (isHatchFace) InteractionText = ko ? "채광창" : "Skylight";
            else if (hatchPivot != null)
                InteractionText = onRoof || admitted ? (ko ? "주방으로" : "To kitchen") : (ko ? "지붕으로" : "To roof");
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            DrawLabel();
            if (hatchPivot != null)
            {
                if (keypad != null) keypad.SetActive(false);
                CloseWindow();
            }
        }

        public override void Interact()
        {
            if (isWindowHandle && gateway != null) gateway.EnterAtWindow();
            else if (isSill && gateway != null) gateway.PressSillSwitch();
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
            if (windowPhase != HatchIdle || hatchPhase != HatchIdle || hatchPivot == null || kitchen == null || roofLanding == null ||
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
                    DrawLabel();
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

        // The roof keeps its broad pane. Indoors the only departure control
        // is the small rocker in the wall under the sill.
        private bool CanReachSash(bool fromRoof)
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player) || hatchPhase != HatchIdle || paneTouch == null ||
                sillTouch == null || windowBlocker == null || sash == null || eastSash == null) return false;
            Vector3 feet = player.GetPosition();
            Vector3 centre = paneTouch.transform.TransformPoint(paneTouch.center);
            float depth = feet.z - centre.z;
            if (fromRoof)
                return onRoof && !admitted && passedJoin && depth < 0f && depth > -1.24f &&
                    Mathf.Abs(feet.x-centre.x) <= paneTouch.size.x*.5f+.32f &&
                    Mathf.Abs(feet.y-windowBlocker.bounds.min.y) <= 1.34f;

            if (!admitted || onRoof || depth <= 0f || !roomBounds.bounds.Contains(feet)) return false;
            Vector3 reach = feet - sillTouch.transform.position;
            return reach.x*reach.x + reach.z*reach.z <= 2.05f*2.05f && Mathf.Abs(reach.y) < 1.08f;
        }

        private void UpdatePaneTouch()
        {
            bool idle = windowPhase == HatchIdle && hatchPhase == HatchIdle;
            bool glass = idle && onRoof && CanReachSash(true);
            bool button = idle && admitted && CanReachSash(false);
            if (paneTouch != null && paneTouch.enabled != glass) paneTouch.enabled = glass;
            if (sillTouch != null && sillTouch.enabled != button) sillTouch.enabled = button;
        }

        // Check the selected side again on delivery. A stale hover or delayed
        // click on a pane must never take someone back out of the bedroom.
        public void EnterAtWindow()
        {
            if (paneTouch != null && paneTouch.enabled) BeginWindowTrip(true);
        }

        public void PressSillSwitch()
        {
            if (sillTouch != null && sillTouch.enabled) BeginWindowTrip(false);
        }

        private void BeginWindowTrip(bool fromRoof)
        {
            if (windowPhase != HatchIdle || !CanReachSash(fromRoof)) return;
            entering = fromRoof;
            paneTouch.enabled = false;
            sillTouch.enabled = false;
            windowPhase = HatchOpening;
            windowHoldUntil = 0f;
            if (glideAudio != null) { glideAudio.pitch = .93f; glideAudio.Play(); }
        }

        private void LateUpdate()
        {
            if (hatchPhase != HatchIdle) UpdateHatch();
            if (windowPhase != HatchIdle) UpdateSash();
        }

        private void UpdateSash()
        {
            if ((windowPhase == HatchOpening || windowPhase == HatchOpen) &&
                (entering != onRoof || !CanReachSash(entering)))
            {
                // Walking away, respawning or changing floors cancels the trip.
                windowPhase = HatchClosing;
                windowHoldUntil = 0f;
            }
            if (windowPhase == HatchOpening)
            {
                slide = Mathf.MoveTowards(slide,1f,Time.deltaTime/.93f);
                if (slide >= 1f)
                {
                    windowPhase = HatchOpen;
                    windowHoldUntil = Time.time + .14f;
                }
            }
            else if (windowPhase == HatchOpen)
            {
                if (Time.time < windowHoldUntil) return;
                var player = Networking.LocalPlayer;
                windowPhase = HatchClosing;
                windowHoldUntil = Time.time + .43f;
                // Like the hatch, cross once with a stable horizon. The closed
                // sill stays solid to prevent a second crossing or a roof fall.
                admitted = entering;
                onRoof = !entering;
                passedJoin = true;
                if (!entering)
                {
                    if (windowWallMirror != null) windowWallMirror.SuspendViews();
                    if (roomMirror != null && roomMirror.sharedTVMirror == null) roomMirror.SuspendViews();
                }
                crossingUntil = Time.time + .25f;
                player.SetVelocity(Vector3.zero);
                player.TeleportTo(entering ? insideStep : outsideStep, player.GetRotation(),
                    VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint, false);
                ScheduleRoomWatch();
            }
            else if (windowPhase == HatchClosing)
            {
                if (Time.time < windowHoldUntil) return;
                if (slide >= 1f && glideAudio != null) { glideAudio.pitch = 1.045f; glideAudio.Play(); }
                slide = Mathf.MoveTowards(slide,0f,Time.deltaTime/.81f);
                if (slide <= 0f) windowPhase = HatchIdle;
            }
            if (!entering && sillRocker != null)
            {
                float press = windowPhase == HatchOpening ? Mathf.Clamp01(1f-slide/.22f) : 0f;
                sillRocker.localRotation = Quaternion.Euler(press*6f,0f,0f);
            }
            float distance = sashTravel * Mathf.SmoothStep(0f,1f,slide);
            sash.localPosition = Vector3.left * distance;
            eastSash.localPosition = eastClosed + Vector3.right * distance;
            if (windowPhase == HatchIdle) UpdatePaneTouch();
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
            if (Time.time < crossingUntil) { ScheduleRoomWatch(); return; }
            if (onRoof)
            {
                bool inWalk = false;
                for (int i=0;i<roofAreas.Length;i++)
                    if (roofAreas[i].Contains(feet)) { inWalk=true; break; }
                if (!inWalk || roomBounds.bounds.Contains(feet)) { RecoverToKitchen(); return; }
                if (roofJoin.Contains(feet)) passedJoin = true;
            }
            else if (admitted) RecoverOutsideRoom();
            UpdatePaneTouch();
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
            if (paneTouch != null) paneTouch.enabled = false;
            if (sillTouch != null) sillTouch.enabled = false;
            if (sillRocker != null) sillRocker.localRotation = Quaternion.identity;
            if (windowBlocker != null) windowBlocker.enabled = true;
            if (glideAudio != null) glideAudio.Stop();
            windowPhase = HatchIdle;
            slide = 0f;
            crossingUntil = 0f;
            if (sash != null) sash.localPosition = Vector3.zero;
            if (eastSash != null) eastSash.localPosition = eastClosed;
        }

        public void LeaveRoom()
        {
            admitted=false; onRoof=false; passedJoin=false;
            DrawLabel();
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
