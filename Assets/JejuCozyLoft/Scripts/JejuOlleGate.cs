using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    // This is a local game puzzle. Nothing here grants access to services.
    // The panel, motion and collision state belong to the player on this client.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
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
        public Text status;
        public Image[] lamps;
        public AudioSource click;
        public AudioClip moveClip, settleClip, pressClip, errorClip;
        private float heardKey;
        public Color unlit, lit, good, warn;

        private uint[] entered = new uint[11];
        private int length;
        private int misses;
        private float rejectUntil, expire, nextCheck;
        private int phase; // 0 closed, 1 departure, 2 arriving home
        private bool travelling, returning;
        private float motion;
        private float closeAfter;
        private int seconds = -1;

        private float lastZ;

        private void Start()
        {
            latch.enabled = true;
            if (tidePortal != null) tidePortal.SetActive(false);
            reader.gameObject.SetActive(false);
            ReadyForInput(true);
            Show("비밀번호 입력", lit);
        }

        private void ReadyForInput(bool ready)
        {
            // Only the pointing targets change here. The solid gate has its own
            // layer and stays locked until all three rails have cleared the path.
            if (keypadTouch != null) keypadTouch.enabled = ready;
            if (railsTouch != null) railsTouch.enabled = ready;
            if (keypadLegend != null)
                keypadLegend.text = ready ? "번호 입력" : (phase != 0 ? "열림" : "잠김");
        }

        public override void Interact()
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player) || !CanReach(player.GetPosition()) ||
                phase != 0 || motion > 0f || travelling || reader.gameObject.activeSelf) return;
            Wipe();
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
            float reach = Mathf.Max(.01f,face.z*(depth+.36f*Mathf.Abs(pitch)) + .255f*Mathf.Abs(face.x));
            // Guard the entire tilted rectangle, including its lower edge.
            if (face.z > .05f)
                range = Mathf.Clamp(((eye.x + face.x*depth*range > 3.09f ? 6.329f : 6.485f) - eye.z)/reach,.19f,range);
            openedFrom = feet;
            float rise = Mathf.Max(range*pitch, openedFrom.y+.041f+range*.362f-eye.y);
            Vector3 aim = eye + face*(range*depth) + Vector3.up*rise;
            reader.position = aim;
            reader.rotation = Quaternion.LookRotation(aim-eye,Vector3.up);
            reader.localScale = Vector3.one * (.000822f * range);
            expire = Time.time + 24f;
            if (rejectUntil > Time.time) Show("잠시 후 다시 입력",warn);
            else Show("비밀번호 입력",lit);
            seconds = -1;
            ReadyForInput(false);
            reader.gameObject.SetActive(true);
            nextCheck = 0f;
        }

        public void _Dismiss()
        {
            Wipe();
            reader.gameObject.SetActive(false);
            ReadyForInput(phase == 0 && !travelling && motion <= 0f);
            Show("비밀번호 입력", lit);
        }

        // Only the inside of the actual courtyard gate accepts a request.
        private bool CanReach(Vector3 p)
        {
            float x = p.x - Mathf.Clamp(p.x,2.18f,3.58f);
            float z = p.z - 6.48f;
            return z < -.02f && x*x + z*z < 6.56f && p.y > -.80f && p.y < 1.96f;
        }

        private bool AcceptsKeys()
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player) || travelling || phase != 0 ||
                motion > 0f || Time.time < rejectUntil) return false;
            if (!reader.gameObject.activeSelf || !CanReach(player.GetPosition())) return false;
            expire = Time.time + 24f;
            nextCheck = 0;
            return true;
        }

        private void Show(string s, Color c)
        {
            status.text = s;
            status.color = c;
            for (int i = 0; i < lamps.Length; i++)
                lamps[i].color = i < length || phase != 0 ? c : unlit;
        }

        private void Wipe()
        {
            for (int i = 0; i < 11; i++) entered[i] = 0u;
            length = 0;
        }

        private void Touch(bool miss)
        {
            if (click==null || (!miss && Time.time<heardKey)) return;
            var tone=miss?errorClip:pressClip;
            if(tone!=null)click.PlayOneShot(tone,miss?.245f:.158f);
            heardKey=Time.time+.055f;
        }

        private void InputDigit(uint value)
        {
            if (!AcceptsKeys() || length >= 11) return;
            Touch(false);
            entered[length] = value + 48u;
            length++;
            Show(length == 11 ? "확인을 눌러 주세요" : "비밀번호 입력",lit);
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
            Touch(false);
            if (length > 0) { length--; entered[length] = 0u; }
            Show("비밀번호 입력", lit);
        }

        public void _Clear()
        {
            if (!AcceptsKeys()) return;
            Touch(false);
            Wipe();
            Show("비밀번호 입력", lit);
        }

        public void _Confirm()
        {
            if (!AcceptsKeys()) return;
            if (length != 11)
            {
                Touch(true);
                Show("숫자를 더 입력하세요", warn);
                return;
            }
            bool ok = Check();
            Wipe();
            if (!ok)
            {
                Touch(true);
                misses++;
                if (misses >= 3)
                {
                    misses = 0;
                    rejectUntil = Time.time + 10f;
                    seconds = -1;
                    Show("잠시 후 다시 입력", warn);
                }
                else
                {
                    Show("다시 입력하세요", warn);
                }
                return;
            }
            misses = 0;
            OpenFor(1);
        }

        private void OpenFor(int purpose)
        {
            phase = purpose;
            _Dismiss();
            closeAfter = Time.time + 16f;
            nextCheck = 0f;
            seconds = -1;
            Show(purpose == 1 ? "산책 잘 다녀오세요" : "어서 오세요", good);
            if (click != null && moveClip != null) click.PlayOneShot(moveClip, .288f);
        }

        private void Close()
        {
            if(phase!=0 && motion>.7f && click!=null && settleClip!=null)click.PlayOneShot(settleClip,.206f);
            phase = 0;
            latch.enabled = true;
            _Dismiss();
        }

        private void Slide(float drive)
        {
            motion = Mathf.MoveTowards(motion,drive,Time.deltaTime * .98f);
            for (int i = 0; i < 3; i++)
            {
                float t = Mathf.Clamp01((motion - .104f*i) / .792f);
                poles[i].position = closed[i] + Vector3.right * (1.584f*t*t*(3f-2f*t));
            }
            if (drive > .9f && motion >= .999f) latch.enabled = false;
            if (drive <= 0f && motion <= 0f) ReadyForInput(!travelling);
        }

        private void _ReturnHome()
        {
            travelling = false;
            returning = false;
            Close();
            nextCheck = Time.time + .65f;
        }

        public override void OnPlayerRespawn(VRCPlayerApi p)
        {
            if (!Utilities.IsValid(p) || !p.isLocal) return;
            if (tidePortal != null) tidePortal.SetActive(false);
            _ReturnHome();
        }

        private void Update()
        {
            float now = Time.time;
            if (phase != 0 && motion < 1f) Slide(1f);
            if (phase == 0 && motion > 0f) Slide(0f);
            if (now < nextCheck) return;
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return;
            Vector3 p = player.GetPosition();
            nextCheck = now + .205f;
            // The timber berth is permanent. Only this player's SDK marker
            // and its trigger sleep offshore, with a margin for walking back.
            if (tidePortal != null)
            {
                float d2 = (p - tidePortal.transform.position).sqrMagnitude;
                if (!tidePortal.activeSelf && d2 <= 25f) tidePortal.SetActive(true);
                else if (tidePortal.activeSelf && d2 >= 42.25f) tidePortal.SetActive(false);
            }
            bool inLine = p.x > 2.01f && p.x < 3.56f && p.y > -1 && p.y < 4f;
            bool threshold = inLine && p.z > 6.195f && p.z < 7.585f;
            bool home = p.x > -7.21f && p.x < 9.04f && p.z > -5.28f && p.z < 7.39f;
            bool towardHome = p.z < lastZ - .024f;
            lastZ = p.z;

            if (phase == 1)
            {
                if (p.z >= 7.56f && !latch.enabled && p.x >= 1.98f && p.x <= 4.44f)
                {
                    travelling = true;
                    returning = false;
                    Close();
                }
                else if (!threshold && (now > closeAfter || p.z < 3.38f ||
                         Mathf.Abs(p.x - 2.79f) > 3.16f || p.z > 9.38f)) Close();
                return;
            }

            if (phase == 2)
            {
                if (p.z < 6.07f && home) _ReturnHome();
                else if (!threshold && (now > closeAfter || p.z > 8.95f ||
                         Mathf.Abs(p.x - 2.79f) > 2.11f)) Close();
                return;
            }

            if (travelling)
            {
                if (home && (p.z < 6.45f || !inLine)) { _ReturnHome(); return; }
                if (p.z > 8.41f || towardHome) returning = true;
                if (returning && p.z < 8.26f && p.z > 6.38f && inLine && motion <= 0f) OpenFor(2);
                return;
            }

            // Keep the loft, roof, terrace and walled campsite intact. Catch an
            // unapproved hop over the wall or a user-carried station outside.
            if (!home)
            {
                _ReturnHome();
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
                    Show(delay > 0 ? delay.ToString() + "초 후 다시 입력" : "비밀번호 입력", delay > 0 ? warn : lit);
                }
                if (delay == 0) rejectUntil = 0;
            }
            if (reader.gameObject.activeSelf && (now > expire || !CanReach(p) ||
                (p-openedFrom).sqrMagnitude > 1.48f)) _Dismiss();
        }

        // One block of SHA-256 over a per-installation 16-byte salt and eleven
        // ASCII digits. Numeric input never becomes UI text or network data.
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
            for (int i = 0; i < 11; i++) w[4+(i>>2)] |= entered[i] << (24-(i&3)*8);
            w[6] |= 128u;
            w[15] = 216u;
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
