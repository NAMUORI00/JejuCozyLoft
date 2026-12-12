using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// The stationary collider stays on the base. Only the cap and its indicator move.
// Local only. No per-frame loop on idle keys or dependence on avatar bones.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HarbourSwitch : UdonSharpBehaviour
{
    public JejuCozyLoft.JejuComfortPanelController room;
    public int circuit;
    public Transform cap;
    public MeshRenderer enamel;
    public Material live, idle;
    public bool rotary;
    public float travel;
    public bool isOn = true;
    public int stop;
    private bool moving;
    private float begun;
    private Quaternion startAngle, targetAngle;

    public override void Interact()
    {
        if (room == null) return;
        Vector3 p = transform.position;
        room.TurnFitting(circuit, p);

        // Distant pointer clicks stay silent in the hands. The short detent is
        // only felt by the controller physically near this key, never its twin.
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me) || !me.IsUserInVR()) return;
        float left = (me.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position - p).sqrMagnitude;
        float right = (me.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position - p).sqrMagnitude;
        if (Mathf.Min(left, right) > .165f * .165f) return;
        me.PlayHapticEventInHand(left < right ? VRC_Pickup.PickupHand.Left : VRC_Pickup.PickupHand.Right,
            rotary ? .017f : .024f, rotary ? .085f : .116f, .44f);
    }

    public void SetPosition(bool on, int step)
    {
        if (cap == null || (on == isOn && stop == step)) return;
        isOn = on;
        stop = step;
        if (enamel != null) enamel.sharedMaterial = on ? live : idle;
        float angle = circuit == 19 ? step * 38f : on ? travel : -travel;
        startAngle = cap.localRotation;
        targetAngle = rotary ? Quaternion.Euler(0, 0, angle) : Quaternion.Euler(angle, 0, 0);
        begun = Time.unscaledTime;
        if (moving) return;
        moving = true;
        _SeatKey();
    }

    public void _SeatKey()
    {
        if (!moving || cap == null) return;
        float t = (Time.unscaledTime - begun) / (rotary ? .155f : .115f);
        if (t >= 1f)
        {
            cap.localRotation = targetAngle;
            moving = false;
            return;
        }
        // Spring tumbler with a small return at the stop. The shaft turns smoothly.
        float s = 1f - t;
        float f = rotary ? t*t*(3f-2f*t) : 1f - s*s*(2.2f*s - 1.2f);
        cap.localRotation = Quaternion.SlerpUnclamped(startAngle, targetAngle, f);
        SendCustomEventDelayedFrames(nameof(_SeatKey), 1);
    }
}
