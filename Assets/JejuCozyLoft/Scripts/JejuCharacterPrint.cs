using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;

namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuCharacterPrint : UdonSharpBehaviour
    {
        public VRC_Pickup grip;
        public Transform originalPrint;
        public MeshRenderer preview;
        public Texture artwork;
        public float aspect;
        public bool onHiddenShelf;
        public float shelfEyeHeight;

        private bool viewing;
        private bool inVR;
        private bool leftHand;
        private bool textureReady;

        private void Start()
        {
            if (onHiddenShelf) RefreshShelfAccess();
        }

        public void RefreshShelfAccess()
        {
            var player = Networking.LocalPlayer;
            if (!viewing && Utilities.IsValid(player))
                grip.pickupable = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position.y >= shelfEyeHeight;
            SendCustomEventDelayedSeconds(nameof(RefreshShelfAccess), .25f);
        }

        public override void OnPickup()
        {
            var player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return;
            if (onHiddenShelf && player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position.y < shelfEyeHeight) {
                grip.Drop();
                return;
            }
            if (!textureReady) {
                var block = new MaterialPropertyBlock();
                block.SetTexture("_MainTex", artwork);
                preview.SetPropertyBlock(block);
                textureReady = true;
            }
            inVR = player.IsUserInVR();
            leftHand = grip.currentHand == VRC_Pickup.PickupHand.Left;
            viewing = true;
            PositionPrint(player);
            preview.gameObject.SetActive(true);
        }

        private void PositionPrint(VRCPlayerApi player)
        {
            var head = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
            var forward = head.rotation * Vector3.forward;
            var up = head.rotation * Vector3.up;
            float scale = Mathf.Clamp(player.GetAvatarEyeHeightAsMeters() / 1.6f, .70f, 1.4f);
            float distance = .78f * scale;
            float width = Mathf.Min(.87f, .57f * aspect) * scale;

            if (inVR) {
                var hand = player.GetTrackingData(leftHand ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand);
                var offset = hand.position + Vector3.up * (.10f * scale) - head.position;
                if (offset.sqrMagnitude > .0001f) forward = offset.normalized;
                // Keep the photo in comfortable stereo focus even if the hand touches the headset.
                distance = Mathf.Max(offset.magnitude, Mathf.Max(.45f, .49f * scale));
                if (Mathf.Abs(forward.y) < .97f) up = Vector3.up;
                width = Mathf.Min(.56f, .38f * aspect) * scale;
            }
            preview.transform.SetPositionAndRotation(head.position + forward * distance, Quaternion.LookRotation(forward, up));
            preview.transform.localScale = new Vector3(width, width / aspect, 1f);
        }

        public override void PostLateUpdate()
        {
            if (viewing && Utilities.IsValid(Networking.LocalPlayer)) PositionPrint(Networking.LocalPlayer);
        }

        public override void InputGrab(bool pressed, UdonInputEventArgs args)
        {
            if (!viewing || pressed || (args.handType == HandType.LEFT) != leftHand) return;
            grip.Drop();
        }

        public override void OnDrop()
        {
            viewing = false;
            preview.gameObject.SetActive(false);
            transform.SetPositionAndRotation(originalPrint.position, originalPrint.rotation);
        }

        public override void OnPlayerRespawn(VRCPlayerApi player)
        {
            if (player.isLocal && viewing) grip.Drop();
        }

        private void OnDisable()
        {
            viewing = false;
            if (Utilities.IsValid(preview)) preview.gameObject.SetActive(false);
        }
    }
}
