using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    /// <summary>
    /// Simple Interact-to-Sit helper for cushions, bench, chair, and loft futon bed.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuLocalSitStation : UdonSharpBehaviour
    {
        public VRCStation station;

        public override void Interact()
        {
            if (station != null && Networking.LocalPlayer != null)
            {
                station.UseStation(Networking.LocalPlayer);
            }
        }
    }
}
