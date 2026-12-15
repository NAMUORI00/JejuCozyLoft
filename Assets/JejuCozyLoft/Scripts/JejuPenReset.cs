using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;
using QvPen.UdonScript;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuPenReset : UdonSharpBehaviour
    {
        public QvPen_PenManager[] pens;
        public QvPen_EraserManager[] erasers;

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

        // The owner resets the whole station. Everyone else erases only their own ink.
        private void DrawLabel()
        {
            bool owner = Utilities.IsValid(Networking.LocalPlayer) && Networking.IsOwner(gameObject);
            InteractionText = owner ? (ko ? "전체 초기화" : "Reset all") : (ko ? "내 잉크 지우기" : "Erase my ink");
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            DrawLabel();
        }

        public override void Interact()
        {
            if (!Networking.IsOwner(gameObject)) {
                for(int i=0;i<pens.Length;i++) if(Utilities.IsValid(pens[i])) pens[i].EraseOwnInk();
                return;
            }
            // One station event instead of one queued network broadcast per pen.
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(ResetStation));
        }

        public void ResetStation()
        {
            for (int i = 0; i < pens.Length; i++)
                if (Utilities.IsValid(pens[i])) pens[i].ResetPen();
            for (int i = 0; i < erasers.Length; i++)
                if (Utilities.IsValid(erasers[i])) erasers[i].ResetEraser();
        }
    }
}
