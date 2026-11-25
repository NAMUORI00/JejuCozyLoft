using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
namespace JejuCozyLoft
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class JejuRailGrip : UdonSharpBehaviour
    {
        public JejuDoorController rail;
        public Vector3 closedPoint;
        public Vector3 openPoint;
        private bool held;
        private float initialValue;
        private Vector3 initialHand;
        public override void OnPickup()
        {
            if (!Utilities.IsValid(Networking.LocalPlayer)) return;
            Networking.SetOwner(Networking.LocalPlayer,rail.gameObject);
            held=true;initialValue=rail.OpenFraction();initialHand=transform.position;
        }
        private void LateUpdate()
        {
            Vector3 axis=openPoint-closedPoint;
            if (held) {
                if(!Networking.IsOwner(rail.gameObject)) return;
                float amount=Vector3.Dot(transform.position-initialHand,axis)/Mathf.Max(.001f,axis.sqrMagnitude);
                rail.DragTo(Mathf.Clamp01(initialValue+amount));
            } else transform.position=Vector3.Lerp(closedPoint,openPoint,rail.OpenFraction());
        }
        public override void OnDrop()
        {
            held=false;
            if (Networking.IsOwner(rail.gameObject)) rail.FinishDrag();
            transform.rotation=Quaternion.identity;
        }
    }
}
