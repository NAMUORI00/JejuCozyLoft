using UdonSharp;
using UnityEngine;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuEntryMonitor : UdonSharpBehaviour
    {
        public Camera entranceCamera;
        public GameObject videoPane;
        private float closeTime;

        public override void Interact()
        {
            if (entranceCamera.enabled) { CloseMonitor(); return; }
            entranceCamera.enabled = true;
            videoPane.SetActive(true);
            closeTime = Time.time + 15f;
            InteractionText = "현관 화면 닫기";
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
            InteractionText = "현관 보기";
        }
    }
}
