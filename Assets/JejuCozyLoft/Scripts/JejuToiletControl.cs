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

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            DrawLabel();
        }

        // The lid handle follows the lid. The flush button keeps a fixed hint.
        private void DrawLabel()
        {
            if (hinge != null) InteractionText = lidUp ? (ko ? "변기 뚜껑 닫기" : "Close lid") : (ko ? "변기 뚜껑 열기" : "Open lid");
            else InteractionText = ko ? "물 내리기" : "Flush";
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            DrawLabel();
            if (bowlWater != null) restingWaterY = bowlWater.localPosition.y;
        }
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
                DrawLabel();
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
