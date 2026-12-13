using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.UdonNetworkCalling;
using VRC.Udon.Common.Interfaces;

namespace JejuCozyLoft
{
    // A shared courtyard gate with a local keypad. Only the gate position is synced.
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuOlleGate : UdonSharpBehaviour
    {
        public BoxCollider latch;
        public BoxCollider railsTouch, keypadTouch;
        public GameObject tidePortal;
        public Text keypadLegend;
        public RectTransform reader;
        private Vector3 openedFrom;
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

        // Capacity is the SHA-256 single-block payload budget after salt and
        // padding. It has no relation to the combination chosen for the gate.
        private const int BufferSize = 64 - 16 - 9;
        private uint[] entered = new uint[BufferSize];
        private int length, misses, seconds = -1;
        private float heardKey, rejectUntil, expire, nextCheck, flashUntil, noticeUntil;
        private bool verified, open, moving, started, outside;
        private VRCPlayerApi[] people;
        [UdonSynced] private bool sharedOpen;
        private bool HasControl() { return verified || open || outside; }
        private float motion;

        private void Start()
        {
            started=true;
            latch.enabled = true;
            if (tidePortal != null) tidePortal.SetActive(false);
            reader.gameObject.SetActive(false);
            Prompt();
            SetControls();
            FollowGate();
        }

        private void SetControls()
        {
            // Never leave an invisible hit target in the opening. The button
            // on the back lets a visitor on the road return even if closed.
            bool free = !moving && !reader.gameObject.activeSelf;
            railsTouch.enabled = free && !open;
            keypadTouch.enabled = free;
            returnTouch.enabled = free && HasControl();
            numberKeys.SetActive(!HasControl());
            manualKey.SetActive(HasControl());
            InteractionText = !HasControl() ? "번호판 크게 보기" : (open ? "정낭 닫기" : "정낭 열기");
            if (HasControl())
            {
                string command = open ? "닫기" : "열기";
                actionText.text = moving ? (open ? "여는 중" : "닫는 중") : command;
                returnText.text = actionText.text;
                keypadLegend.text = moving ? "정낭" : (open ? "열림" : "닫힘");
                keypadLegend.color = open ? good : lit;
            }
            else
            {
                keypadLegend.text = "크게 보기";
                keypadLegend.color = lit;
                returnText.text = "잠김";
            }
        }

        public override void Interact()
        {
            if (HasControl()) _ToggleGate();
            else _Enlarge();
        }

        public void _Enlarge()
        {
            if (HasControl()) { _ToggleGate(); return; }
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player) || !CanReach(player.GetPosition()) ||
                moving || reader.gameObject.activeSelf) return;
            var pose = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            PlaceReader(pose.position,pose.rotation*Vector3.forward,player.GetPosition(),player.IsUserInVR());
        }

        private void PlaceReader(Vector3 eye,Vector3 forward,Vector3 feet,bool vr)
        {
            var face = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (face.sqrMagnitude < .012f) face = Vector3.ProjectOnPlane(transform.position-eye,Vector3.up);
            if (face.sqrMagnitude < .001f) face = Vector3.forward;
            face.Normalize();
            // Place once per click. The image stays still when a VR user turns
            // their head or reaches for the last row.
            float range = vr ? .834f : .956f;
            float pitch = Mathf.Clamp(forward.normalized.y,-.988f,.61f);
            float depth = Mathf.Sqrt(1f-pitch*pitch);
            float reach = Mathf.Max(.01f,face.z*(depth+.38f*Mathf.Abs(pitch)) + .26f*Mathf.Abs(face.x));
            // Guard the entire tilted rectangle, including its lower edge.
            if (face.z > .05f)
                range = Mathf.Clamp(((eye.x + face.x*depth*range > 3.09f ? 6.327f : 6.444f) - eye.z)/reach,.26f,range);
            openedFrom = feet;
            float rise = Mathf.Max(range*pitch, openedFrom.y+.041f+range*.362f-eye.y);
            Vector3 aim = eye + face*(range*depth) + Vector3.up*rise;
            reader.position = aim;
            reader.rotation = Quaternion.LookRotation(aim-eye,Vector3.up);
            reader.localScale = Vector3.one * (.000855f * range);
            expire = Time.time + 40f;
            seconds = -1;
            reader.gameObject.SetActive(true);
            SetControls();
            if (Time.time < rejectUntil) Show("잠시 후 다시 입력",warn);
            else Prompt();
            nextCheck = 0f;
        }

        public void _Dismiss()
        {
            Wipe();
            reader.gameObject.SetActive(false);
            SetControls();
            if (!HasControl()) Prompt();
        }

        private bool CanReach(Vector3 p)
        {
            float x = p.x - Mathf.Clamp(p.x,2.18f,3.62f);
            float z = p.z - 6.48f;
            return z < -.02f && x*x + z*z < 7.84f && p.y > -.80f && p.y < 1.96f;
        }

        private bool AcceptsKeys()
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player) || HasControl() || moving || Time.time < rejectUntil) return false;
            Vector3 p = player.GetPosition();
            if (!CanReach(p)) return false;
            if (reader.gameObject.activeSelf && (p-openedFrom).sqrMagnitude > 1.80f) return false;
            if (expire > 0f && Time.time >= expire) Wipe();
            expire = Time.time + 40f;
            nextCheck = 0f;
            return true;
        }

        private void Show(string message, Color tint)
        {
            status.text = message;
            status.color = tint;
            if (!HasControl())
            {
                keypadLegend.text = message;
                keypadLegend.color = tint;
            }
        }

        private void Prompt()
        {
            status.text = "비밀번호 입력";
            status.color = lit;
            keypadLegend.text = "크게 보기";
            keypadLegend.color = lit;
            inputFeedback.color = unlit;
            flashUntil = 0f;
            noticeUntil = 0f;
        }

        private void Wipe()
        {
            for (int i = 0; i < entered.Length; i++) entered[i] = 0u;
            length = 0;
            expire = 0f;
        }

        private void Touch(bool miss)
        {
            if (click==null || (!miss && Time.time<heardKey)) return;
            var tone=miss?errorClip:pressClip;
            if(tone!=null)click.PlayOneShot(tone,miss?.245f:.158f);
            heardKey=Time.time+.055f;
        }

        // One equal pulse per press. No counters, filled slots, automatic
        // submission, changing prompts or special response to the last digit.
        private void Pulse()
        {
            Touch(false);
            Show("입력 중",lit);
            inputFeedback.color = lit;
            flashUntil = Time.time + .16f;
            noticeUntil = Time.time + .74f;
        }

        private void InputDigit(uint value)
        {
            if (!AcceptsKeys()) return;
            if (length < entered.Length)
            {
                entered[length] = value + 48u;
                length++;
            }
            Pulse();
        }

        public void _Key0() { InputDigit(0u); }
        public void _Key1() { InputDigit(1u); }
        public void _Key2() { InputDigit(2u); }
        public void _Key3() { InputDigit(3u); }
        public void _Key4() { InputDigit(4u); }
        public void _Key5() { InputDigit(5u); }
        public void _Key6() { InputDigit(6u); }
        public void _Key7() { InputDigit(7u); }
        public void _Key8() { InputDigit(8u); }
        public void _Key9() { InputDigit(9u); }

        public void _Erase()
        {
            if (!AcceptsKeys()) return;
            if (length > 0) { length--; entered[length] = 0u; }
            Pulse();
        }

        public void _Clear()
        {
            if (!AcceptsKeys()) return;
            Wipe();
            expire = Time.time + 40f;
            Pulse();
        }

        public void _Confirm()
        {
            if (!AcceptsKeys()) return;
            bool ok = Check();
            Wipe();
            flashUntil = 0f;
            noticeUntil = 0f;
            if (!ok)
            {
                Touch(true);
                expire = Time.time + 40f;
                inputFeedback.color = warn;
                misses++;
                if (misses >= 3)
                {
                    misses = 0;
                    rejectUntil = Time.time + 10f;
                    seconds = -1;
                    Show("잠시 후 다시 입력",warn);
                }
                else
                {
                    Show("다시 입력",warn);
                    noticeUntil = Time.time + 1.55f;
                }
                return;
            }
            verified = true;
            misses = 0;
            reader.gameObject.SetActive(false);
            SetControls();
            AskFor(true);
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
            if (!HasControl() || moving || !Utilities.IsValid(player)) return;
            Vector3 p = player.GetPosition();
            float x = p.x - Mathf.Clamp(p.x,2.18f,3.62f);
            float z = p.z - 6.56f;
            if (p.y < -.8f || p.y > 1.96f || x*x + z*z > 7.84f) return;
            if (open && (InPassage(p) || Occupied()))
            {
                Touch(true);
                keypadLegend.text = InPassage(p) ? "뒤로 이동" : "통행 중";
                keypadLegend.color = warn;
                returnText.text = InPassage(p) ? "뒤로" : "대기";
                noticeUntil = Time.time + 1.55f;
                return;
            }
            AskFor(!open);
        }

        // Only the owner serializes the requested position. A duplicate packet
        // cannot toggle the gate twice. No input, identity or unlock flag travels.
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
            Wipe();
            reader.gameObject.SetActive(false);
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
            // A respawn never closes an open gate and never grants admission.
            outside = false;
            _Dismiss();
            nextCheck = Time.time + .65f;
        }

        private void Update()
        {
            float now = Time.time;
            if (moving) Slide(open ? 1f : 0f);
            if (flashUntil > 0f && now >= flashUntil)
            {
                inputFeedback.color = unlit;
                flashUntil = 0f;
            }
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
                if (HasControl()) SetControls();
                else Prompt();
            }
            if (open!=sharedOpen) FollowGate();
            // Shared passage is independent of permission to unlock again.
            // Keep an egress push available for anyone still on the street.
            bool home=InCourtyard(p);
            if (open)
            {
                if (p.z>=7.12f || !home) outside=true;
                else if (p.z<5.92f) outside=false;
                return;
            }
            if (outside && home && p.z<5.92f)
            {
                outside=false;
                SetControls();
            }
            if (moving || HasControl()) return;
            if (!home)
            {
                _Dismiss();
                player.SetVelocity(Vector3.zero);
                player.TeleportTo(insideLanding.position,insideLanding.rotation,
                    VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint,false);
                nextCheck = now + 1f;
                return;
            }
            if (rejectUntil > 0f)
            {
                int delay = Mathf.Max(0,Mathf.CeilToInt(rejectUntil - now));
                if (delay != seconds)
                {
                    seconds = delay;
                    if (delay > 0) Show(delay.ToString()+"초 대기",warn);
                    else { rejectUntil = 0f; Prompt(); }
                }
            }
            if ((reader.gameObject.activeSelf || expire > 0f) &&
                (now >= expire || !CanReach(p) ||
                 (reader.gameObject.activeSelf && (p-openedFrom).sqrMagnitude > 1.80f))) _Dismiss();
        }

        // Salted local puzzle check. The buffer is erased on confirm, cancel,
        // walking away and inactivity. No input is sent to other clients.
        private uint[] salt = new uint[] { 0x93525C7Du, 0x363F257Eu, 0xBBAFE86Du, 0xA341320Du };
        private uint[] expected = new uint[] { 0x83344878u, 0xb553c620u, 0xd3de00ddu, 0x2e5884d1u, 0xf3277414u, 0x62a1ed3du, 0x8fbe171du, 0x3c8364aeu };
        private uint[] w = new uint[64];
        private uint[] k = new uint[] {
            0x428a2f98u, 0x71374491u, 0xb5c0fbcfu, 0xe9b5dba5u, 0x3956c25bu, 0x59f111f1u, 0x923f82a4u, 0xab1c5ed5u,
            0xd807aa98u, 0x12835b01u, 0x243185beu, 0x550c7dc3u, 0x72be5d74u, 0x80deb1feu, 0x9bdc06a7u, 0xc19bf174u,
            0xe49b69c1u, 0xefbe4786u, 0x0fc19dc6u, 0x240ca1ccu, 0x2de92c6fu, 0x4a7484aau, 0x5cb0a9dcu, 0x76f988dau,
            0x983e5152u, 0xa831c66du, 0xb00327c8u, 0xbf597fc7u, 0xc6e00bf3u, 0xd5a79147u, 0x06ca6351u, 0x14292967u,
            0x27b70a85u, 0x2e1b2138u, 0x4d2c6dfcu, 0x53380d13u, 0x650a7354u, 0x766a0abbu, 0x81c2c92eu, 0x92722c85u,
            0xa2bfe8a1u, 0xa81a664bu, 0xc24b8b70u, 0xc76c51a3u, 0xd192e819u, 0xd6990624u, 0xf40e3585u, 0x106aa070u,
            0x19a4c116u, 0x1e376c08u, 0x2748774cu, 0x34b0bcb5u, 0x391c0cb3u, 0x4ed8aa4au, 0x5b9cca4fu, 0x682e6ff3u,
            0x748f82eeu, 0x78a5636fu, 0x84c87814u, 0x8cc70208u, 0x90befffau, 0xa4506cebu, 0xbef9a3f7u, 0xc67178f2u
        };
        private bool Check()
        {
            for (int i = 0; i < 4; i++) w[i] = salt[i];
            for (int i = 4; i < 15; i++) w[i] = 0u;
            for (int i = 0; i < length; i++) w[4+(i>>2)] |= entered[i] << (24-(i&3)*8);
            w[4+(length>>2)] |= 0x80u << (24-(length&3)*8);
            w[15] = (uint)(16+length)*8u;
            for (int i = 16; i < 64; i++)
            {
                uint x = w[i-15], y = w[i-2];
                uint s0 = ((x >> 7) | (x << 25)) ^ ((x >> 18) | (x << 14)) ^ (x >> 3);
                uint s1 = ((y >> 17) | (y << 15)) ^ ((y >> 19) | (y << 13)) ^ (y >> 10);
                w[i] = w[i-16] + s0 + w[i-7] + s1;
            }
            uint a=0x6a09e667u, b=0xbb67ae85u, c=0x3c6ef372u, d=0xa54ff53au;
            uint e=0x510e527fu, f=0x9b05688cu, g=0x1f83d9abu, h=0x5be0cd19u;
            for (int i = 0; i < 64; i++)
            {
                uint r1 = ((e >> 6) | (e << 26)) ^ ((e >> 11) | (e << 21)) ^ ((e >> 25) | (e << 7));
                uint r0 = ((a >> 2) | (a << 30)) ^ ((a >> 13) | (a << 19)) ^ ((a >> 22) | (a << 10));
                uint u = h + r1 + ((e & f) ^ (~e & g)) + k[i] + w[i];
                uint v = r0 + ((a & b) ^ (b & c) ^ (a & c));
                h=g; g=f; f=e; e=d+u; d=c; c=b; b=a; a=u+v;
                w[i]=0u;
            }
            return (a + 0x6a09e667u) == expected[0] && (b + 0xbb67ae85u) == expected[1] &&
                (c + 0x3c6ef372u) == expected[2] && (d + 0xa54ff53au) == expected[3] &&
                (e + 0x510e527fu) == expected[4] && (f + 0x9b05688cu) == expected[5] &&
                (g + 0x1f83d9abu) == expected[6] && (h + 0x5be0cd19u) == expected[7];
        }
    }
}
