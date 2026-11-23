using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace JejuCozyLoft
{
    /// <summary>
    /// Resets all pickupable props in the room back to their initial resting transforms.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuPickupRespawn : UdonSharpBehaviour
    {
        public Transform[] pickupObjects;
        private Vector3[] _initPositions;
        private Quaternion[] _initRotations;

        private void Start()
        {
            if (pickupObjects == null) return;
            int n = pickupObjects.Length;
            _initPositions = new Vector3[n];
            _initRotations = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                if (pickupObjects[i] != null)
                {
                    _initPositions[i] = pickupObjects[i].position;
                    _initRotations[i] = pickupObjects[i].rotation;
                }
            }
        }

        public void ResetPickups()
        {
            if (pickupObjects == null || _initPositions == null) return;
            VRCPlayerApi local = Networking.LocalPlayer;
            for (int i = 0; i < pickupObjects.Length; i++)
            {
                Transform t = pickupObjects[i];
                if (t == null) continue;
                if (local != null)
                {
                    Networking.SetOwner(local, t.gameObject);
                }
                Rigidbody rb = t.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                t.position = _initPositions[i];
                t.rotation = _initRotations[i];
            }
        }
    }
}
