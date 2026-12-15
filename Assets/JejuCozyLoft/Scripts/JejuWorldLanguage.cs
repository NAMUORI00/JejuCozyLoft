using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.SDK3.Components;
using VRC.Udon;

namespace JejuCozyLoft
{
    // Shows fixed scene labels, interaction hints and pickup hints in the
    // player's VRChat language: Korean for Korean, English for everyone else.
    // Labels that a script redraws at runtime are localized by that script.
    // The arrays are filled by Jeju/Language/Fill world language board.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuWorldLanguage : UdonSharpBehaviour
    {
        public Text[] labels;
        public string[] labelKo, labelEn;
        public UdonBehaviour[] hints;
        public string[] hintKo, hintEn;
        public VRCPickup[] pickups;
        public string[] grabKo, grabEn, useKo, useEn;
        // Video player panels with their own translations (SetLanguageKorean/English).
        public UdonBehaviour[] videoPanels;

        private bool ko, started, packagesReady;

        private bool IsKorean(string language) { return language != null && language.StartsWith("ko"); }

        private void Start()
        {
            ko = IsKorean(VRCPlayerApi.GetCurrentLanguage());
            started = true;
            Apply();
            // Packages write their own pickup hints and build their panels in
            // their first frames, so follow up once they are settled.
            SendCustomEventDelayedSeconds(nameof(_AfterPackages), 2f);
        }

        public override void OnLanguageChanged(string language)
        {
            ko = IsKorean(language);
            if (started) Apply();
        }

        public void _AfterPackages()
        {
            packagesReady = true;
            Apply();
        }

        private void Apply()
        {
            for (int i = 0; i < labels.Length; i++)
                if (labels[i] != null) labels[i].text = ko ? labelKo[i] : labelEn[i];
            for (int i = 0; i < hints.Length; i++)
                if (hints[i] != null) hints[i].InteractionText = ko ? hintKo[i] : hintEn[i];
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] == null) continue;
                pickups[i].InteractionText = ko ? grabKo[i] : grabEn[i];
                pickups[i].UseText = ko ? useKo[i] : useEn[i];
            }
            if (!packagesReady) return;
            for (int i = 0; i < videoPanels.Length; i++)
                if (videoPanels[i] != null) videoPanels[i].SendCustomEvent(ko ? "SetLanguageKorean" : "SetLanguageEnglish");
        }
    }
}
