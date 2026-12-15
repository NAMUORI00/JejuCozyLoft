using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace JejuCozyLoft
{
    // A shared courtyard gate worked by a switch on either side of the post.
    // Only the gate position is synced.
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuOlleGate : UdonSharpBehaviour
    {
        public BoxCollider latch;
        public BoxCollider railsTouch, keypadTouch;
        public GameObject tidePortal;
        public Text keypadLegend;
        // The retired number keypad (reader, keys, status, feedback) stays in
        // the scene for the editor fitting tools and is hidden at start.
        public RectTransform reader;
        public Transform[] poles;
        public Vector3[] closed;
        public Transform insideLanding;
        public Text status, actionText, returnText;
        public GameObject numberKeys, manualKey;
        public Image inputFeedback;
        public BoxCollider returnTouch;
        public AudioSource click;
        public AudioClip moveClip, settleClip, pressClip, errorClip;
        public Color unlit, lit, good, warn;

        private float heardKey, nextCheck, noticeUntil;
        private bool open, moving, started, outside;
        private VRCPlayerApi[] people;
        [UdonSynced] private bool sharedOpen;
        private float motion;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            if (started) SetControls();
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            started=true;
            latch.enabled = true;
            if (tidePortal != null) tidePortal.SetActive(false);
            reader.gameObject.SetActive(false);
            numberKeys.SetActive(false);
            manualKey.SetActive(true);
            SetControls();
            FollowGate();
        }

        private void SetControls()
        {
            // Never leave an invisible hit target in the opening.
            bool free = !moving;
            railsTouch.enabled = free && !open;
            keypadTouch.enabled = free;
            returnTouch.enabled = free;
            InteractionText = ko ? (open ? "정낭 닫기" : "정낭 열기") : (open ? "Close gate" : "Open gate");
            actionText.text = ko ? (moving ? (open ? "여는 중" : "닫는 중") : (open ? "닫기" : "열기"))
                                 : (moving ? (open ? "Opening" : "Closing") : (open ? "Close" : "Open"));
            returnText.text = actionText.text;
            keypadLegend.text = ko ? (moving ? "정낭" : (open ? "열림" : "닫힘"))
                                   : (moving ? "Gate" : (open ? "Open" : "Closed"));
            keypadLegend.color = open ? good : lit;
        }

        public override void Interact()
        {
            _ToggleGate();
        }

        // The legend strip above the switch still sends this event name.
        public void _Enlarge()
        {
            _ToggleGate();
        }

        private void Touch(bool miss)
        {
            if (click==null || (!miss && Time.time<heardKey)) return;
            var tone=miss?errorClip:pressClip;
            if(tone!=null)click.PlayOneShot(tone,miss?.245f:.158f);
            heardKey=Time.time+.055f;
        }

        private bool InPassage(Vector3 p)
        {
            // Include the avatar's body radius at both ends of the stop.
            return p.x > 1.64f && p.x < 3.94f && p.y > -1.1f && p.y < 3.5f &&
                   p.z > 5.92f && p.z < 7.12f;
        }

        public void _ToggleGate()
        {
            var player = Networking.LocalPlayer;
            if (moving || !Utilities.IsValid(player)) return;
            Vector3 p = player.GetPosition();
            float x = p.x - Mathf.Clamp(p.x,2.18f,3.62f);
            float z = p.z - 6.56f;
            if (p.y < -.8f || p.y > 1.96f || x*x + z*z > 7.84f) return;
            if (open && (InPassage(p) || Occupied()))
            {
                Touch(true);
                bool here = InPassage(p);
                keypadLegend.text = ko ? (here ? "뒤로 이동" : "통행 중") : (here ? "Step back" : "Path in use");
                keypadLegend.color = warn;
                returnText.text = ko ? (here ? "뒤로" : "대기") : (here ? "Back" : "Wait");
                noticeUntil = Time.time + 1.55f;
                return;
            }
            Touch(false);
            AskFor(!open);
        }

        // Only the owner serializes the requested position. A duplicate packet
        // cannot toggle the gate twice.
        private void AskFor(bool opening)
        {
            if (Networking.IsOwner(gameObject))
            {
                if (opening) LiftForWalk(); else LowerAfterWalk();
                return;
            }
            if (opening) SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(LiftForWalk));
            else SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(LowerAfterWalk));
        }

        private bool Occupied()
        {
            int n=VRCPlayerApi.GetPlayerCount();
            if (people==null || people.Length<n) people=new VRCPlayerApi[n+4];
            VRCPlayerApi.GetPlayers(people);
            for(int i=0; i<n; i++)
                if (Utilities.IsValid(people[i]) && InPassage(people[i].GetPosition())) return true;
            return false;
        }

        [NetworkCallable(maxEventsPerSecond: 3)]
        public void LiftForWalk()
        {
            if (!Networking.IsOwner(gameObject) || sharedOpen) return;
            sharedOpen=true;
            RequestSerialization();
            FollowGate();
        }

        [NetworkCallable(maxEventsPerSecond: 3)]
        public void LowerAfterWalk()
        {
            if (!Networking.IsOwner(gameObject) || !sharedOpen || Occupied()) return;
            sharedOpen=false;
            RequestSerialization();
            FollowGate();
        }

        public override void OnDeserialization()
        {
            FollowGate();
        }

        private void FollowGate()
        {
            if (!started || open==sharedOpen) return;
            var me=Networking.LocalPlayer;
            if (!Utilities.IsValid(me)) return;
            var p=me.GetPosition();
            // A player may have entered while the owner's close was in transit.
            // Wait for clear space here too, before enabling solid collision.
            if (!sharedOpen && InPassage(p)) return;
            if (open) outside = p.z>=7.12f || !InCourtyard(p);
            MoveGate(sharedOpen);
        }

        private bool InCourtyard(Vector3 p)
        {
            return p.x > -7.21f && p.x < 9.04f && p.z > -5.28f && p.z < 7.39f;
        }

        private void MoveGate(bool opening)
        {
            open = opening;
            moving = true;
            noticeUntil = 0f;
            if (!opening) latch.enabled = true;
            SetControls();
            if (click != null && moveClip != null) click.PlayOneShot(moveClip,.288f);
        }

        private void Slide(float drive)
        {
            motion = Mathf.MoveTowards(motion,drive,Time.deltaTime * .98f);
            for (int i = 0; i < 3; i++)
            {
                float t = Mathf.Clamp01((motion - .104f*i) / .792f);
                poles[i].position = closed[i] + Vector3.right * (1.584f*t*t*(3f-2f*t));
            }
            if (motion != drive) return;
            latch.enabled = !open;
            moving = false;
            SetControls();
            if (click != null && settleClip != null) click.PlayOneShot(settleClip,.206f);
        }

        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            if (tidePortal != null) tidePortal.SetActive(false);
            // A respawn never moves the gate. The spawn point is indoors.
            outside = false;
            nextCheck = Time.time + .65f;
        }

        private void Update()
        {
            float now = Time.time;
            if (moving) Slide(open ? 1f : 0f);
            if (now < nextCheck) return;
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return;
            Vector3 p = player.GetPosition();
            nextCheck = now + .18f;
            if (tidePortal != null)
            {
                float d2 = (p - tidePortal.transform.position).sqrMagnitude;
                if (!tidePortal.activeSelf && d2 <= 25f) tidePortal.SetActive(true);
                else if (tidePortal.activeSelf && d2 >= 42.25f) tidePortal.SetActive(false);
            }
            if (noticeUntil > 0f && now >= noticeUntil)
            {
                noticeUntil = 0f;
                SetControls();
            }
            if (open!=sharedOpen) FollowGate();
            bool home=InCourtyard(p);
            if (open)
            {
                if (p.z>=7.12f || !home) outside=true;
                else if (p.z<5.92f) outside=false;
                return;
            }
            if (outside && home && p.z<5.92f) outside=false;
            // The gate is the only way out. Anyone on the street while it is
            // shut, who did not walk out through it, is returned indoors.
            if (moving || outside || home) return;
            player.SetVelocity(Vector3.zero);
            player.TeleportTo(insideLanding.position,insideLanding.rotation,
                VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint,false);
            nextCheck = now + 1f;
        }
    }
}
