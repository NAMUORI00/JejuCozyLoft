using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class JejuCampFloorSeat : UdonSharpBehaviour
    {
        public VRCStation station;
        public Transform seatAnchor;
        // Height above the cushion anchor that leaves the head inside the sloping canopy.
        public float eyeClearance = .77f;
        [UdonSynced] private float drop;
        private bool seatedHere;

        public override void Interact()
        {
            if (Utilities.IsValid(Networking.LocalPlayer)) station.UseStation(Networking.LocalPlayer);
        }

        public override void OnStationEntered(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            seatedHere = true;
            Networking.SetOwner(player, gameObject);
            drop = 0;
            seatAnchor.localPosition = Vector3.zero;
            RequestSerialization();
            SendCustomEventDelayedSeconds(nameof(FitSeatedHeight), .4f);
        }

        public void FitSeatedHeight()
        {
            if (!seatedHere || !Networking.IsOwner(gameObject)) return;
            Vector3 head = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
            float localEye = transform.InverseTransformPoint(head).y;
            drop = Mathf.Clamp(localEye + drop - eyeClearance, 0, .58f);
            RequestSerialization();
        }

        public override void OnAvatarEyeHeightChanged(VRCPlayerApi player, float previousEyeHeightAsMeters)
        {
            if (Utilities.IsValid(player) && player.isLocal && seatedHere)
                SendCustomEventDelayedSeconds(nameof(FitSeatedHeight), .8f);
        }

        public override void OnStationExited(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal) return;
            seatedHere = false;
            drop = 0;
            RequestSerialization();
        }

        private void Update()
        {
            float target = -Mathf.Clamp(drop, 0, .58f);
            if (seatAnchor.localPosition.y == target) return;
            seatAnchor.localPosition = Vector3.up * Mathf.MoveTowards(seatAnchor.localPosition.y,target,.76f*Time.deltaTime);
        }
    }
}
