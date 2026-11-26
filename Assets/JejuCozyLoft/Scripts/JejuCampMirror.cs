using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuCampMirror : UdonSharpBehaviour
    {
        public GameObject reflection;

        public override void OnPlayerTriggerEnter(VRCPlayerApi player)
        {
            if (player.isLocal) reflection.SetActive(true);
        }

        public override void OnPlayerTriggerExit(VRCPlayerApi player)
        {
            if (player.isLocal) reflection.SetActive(false);
        }

        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if (player.isLocal) reflection.SetActive(false);
        }
    }
}
