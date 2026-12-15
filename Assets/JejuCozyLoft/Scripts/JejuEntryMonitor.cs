using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuEntryMonitor : UdonSharpBehaviour
    {
        public Camera entranceCamera;
        public GameObject videoPane;
        private float closeTime;

        // Korean when the player's VRChat display language is Korean, English otherwise.
        private bool ko;
        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            DrawLabel();
        }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            DrawLabel();
        }

        private void DrawLabel()
        {
            bool showing = entranceCamera != null && entranceCamera.enabled;
            InteractionText = showing ? (ko ? "현관 화면 닫기" : "Close entrance view") : (ko ? "현관 보기" : "View entrance");
        }

        public override void Interact()
        {
            if (entranceCamera.enabled) { CloseMonitor(); return; }
            entranceCamera.enabled = true;
            videoPane.SetActive(true);
            closeTime = Time.time + 15f;
            DrawLabel();
            SendCustomEventDelayedSeconds(nameof(CheckTimeout), 15.05f);
        }

        public void CheckTimeout()
        {
            if (entranceCamera.enabled && Time.time >= closeTime) CloseMonitor();
        }

        public void CloseMonitor()
        {
            entranceCamera.enabled = false;
            videoPane.SetActive(false);
            DrawLabel();
        }
    }
}
