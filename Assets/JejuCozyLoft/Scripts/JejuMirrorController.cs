using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace JejuCozyLoft
{
    /// <summary>
    /// Controls the 1F full-length mirror by toggling pre-configured VRCMirror variants
    /// (Off / LQ / HQ / Cutout Transparent).
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuMirrorController : UdonSharpBehaviour
    {
        public GameObject mirrorLQ;
        public GameObject mirrorHQ;
        public GameObject mirrorCutout;
        public Text[] mirrorStatusLabels;

        private void Start()
        {
            SetMirrorLQ();
        }

        public void SetMirrorOff()
        {
            if (mirrorLQ != null) mirrorLQ.SetActive(false);
            if (mirrorHQ != null) mirrorHQ.SetActive(false);
            if (mirrorCutout != null) mirrorCutout.SetActive(false);
            UpdateLabels("거울: OFF");
        }

        public void SetMirrorLQ()
        {
            if (mirrorLQ != null) mirrorLQ.SetActive(true);
            if (mirrorHQ != null) mirrorHQ.SetActive(false);
            if (mirrorCutout != null) mirrorCutout.SetActive(false);
            UpdateLabels("거울: 저화질(LQ)");
        }

        public void SetMirrorHQ()
        {
            if (mirrorLQ != null) mirrorLQ.SetActive(false);
            if (mirrorHQ != null) mirrorHQ.SetActive(true);
            if (mirrorCutout != null) mirrorCutout.SetActive(false);
            UpdateLabels("거울: 고화질(HQ)");
        }

        public void SetMirrorCutout()
        {
            if (mirrorLQ != null) mirrorLQ.SetActive(false);
            if (mirrorHQ != null) mirrorHQ.SetActive(false);
            if (mirrorCutout != null) mirrorCutout.SetActive(true);
            UpdateLabels("거울: 아바타 투명");
        }

        private void UpdateLabels(string txt)
        {
            if (mirrorStatusLabels == null) return;
            for (int i = 0; i < mirrorStatusLabels.Length; i++)
            {
                if (mirrorStatusLabels[i] != null)
                {
                    mirrorStatusLabels[i].text = txt;
                }
            }
        }
    }
}
