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
