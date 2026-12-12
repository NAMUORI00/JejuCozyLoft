using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuShoreWalk : UdonSharpBehaviour
    {
        public Transform destination;

        public override void Interact()
        {
            var player=Networking.LocalPlayer;
            if(!Utilities.IsValid(player) || destination==null)return;
            player.TeleportTo(destination.position,destination.rotation,
                VRC_SceneDescriptor.SpawnOrientation.AlignPlayerWithSpawnPoint,false);
        }
    }
}
