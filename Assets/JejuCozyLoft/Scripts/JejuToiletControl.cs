using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuToiletControl : UdonSharpBehaviour
    {
        public Transform hinge;
        public Transform bowlWater;
        public AudioSource flushAudio;
        [UdonSynced] private bool lidUp;
        [UdonSynced] private bool hasFlushed;
        [UdonSynced] private int started;
        private int heard;
        private float angle;
        private float restingWaterY;
        private void Start() { if (bowlWater != null) restingWaterY = bowlWater.localPosition.y; }
        public override void Interact()
        {
            if (!Utilities.IsValid(Networking.LocalPlayer)) return;
            int now = Networking.GetServerTimeInMilliseconds();
            if (hinge == null && hasFlushed && now-started >= 0 && now-started < 4300) return;
            Networking.SetOwner(Networking.LocalPlayer,gameObject);
            if (hinge != null) lidUp = !lidUp;
            else { hasFlushed = true; started = now; }
            RequestSerialization();
        }
        private void Update()
        {
            if (hinge != null)
            {
                angle = Mathf.MoveTowards(angle, lidUp ? 79f : 0f, Time.deltaTime * 160f);
                hinge.localRotation = Quaternion.Euler(angle,0,0);
                InteractionText = lidUp ? "변기 뚜껑 닫기" : "변기 뚜껑 열기";
            }
            else if (bowlWater != null && hasFlushed)
            {
                float t = (Networking.GetServerTimeInMilliseconds()-started)*.001f;
                if (heard != started)
                {
                    heard = started;
                    if (flushAudio != null && t >= 0f && t < .9f) { flushAudio.time=t; flushAudio.Play(); }
                }
                float drop = t >= 0f && t < 4.3f ? Mathf.Min(Mathf.Clamp01(t/.8f),Mathf.Clamp01((4.3f-t)/2.6f)) : 0f;
                var pos = bowlWater.localPosition; pos.y=restingWaterY-.062f*drop;bowlWater.localPosition=pos;
            }
        }
    }
}
