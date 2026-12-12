using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// A local souvenir, like the pictures in the studio. The paper is independent
// of the invisible grip so it can turn over without snapping the wrist in VR.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HarbourPostcard : UdonSharpBehaviour
{
    public VRC_Pickup grip;
    public Transform rest;
    public Transform paper;

    private bool held;
    private bool vr;
    private bool left;
    private bool reverse;
    private float angle;
    private float started;
    private float scale;

    public override void OnPickup()
    {
        var p = Networking.LocalPlayer;
        if (!Utilities.IsValid(p)) return;
        vr = p.IsUserInVR();
        left = grip.currentHand == VRC_Pickup.PickupHand.Left;
        scale = Mathf.Clamp(p.GetAvatarEyeHeightAsMeters() / 1.6f, .72f, 1.30f);
        angle = 0f;
        reverse = false;
        held = true;
        started = Time.time;
        Hold(p);
    }

    public override void OnPickupUseDown()
    {
        if (held) reverse = !reverse;
    }

    public override void PostLateUpdate()
    {
        if (!held) return;
        var p = Networking.LocalPlayer;
        if (!Utilities.IsValid(p)) return;
        angle = Mathf.MoveTowards(angle, reverse ? 180f : 0f, Time.deltaTime * 630f);
        Hold(p);
    }

    private void Hold(VRCPlayerApi p)
    {
        var head = p.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 forward = head.rotation * Vector3.forward;
        Vector3 up = head.rotation * Vector3.up;
        float distance = .71f * scale;
        float width = .46f * scale;
        if (vr)
        {
            var hand = p.GetTrackingData(left ? VRCPlayerApi.TrackingDataType.LeftHand : VRCPlayerApi.TrackingDataType.RightHand);
            var offset = hand.position + Vector3.up * (.091f * scale) - head.position;
            if (offset.sqrMagnitude > .001f) forward = offset.normalized;
            if (Mathf.Abs(forward.y) < .955f) up = Vector3.up;
            else up = head.rotation * (forward.y < 0f ? Vector3.forward : Vector3.back);
            distance = Mathf.Max(offset.magnitude, Mathf.Max(.447f, .49f * scale));
            width = Mathf.Min(.335f * scale, distance * .61f);
        }
        var pose = Quaternion.LookRotation(forward, up) * Quaternion.AngleAxis(angle, Vector3.up);
        var focus = head.position + forward * distance;
        float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - started) * 4.8f));
        paper.SetPositionAndRotation(Vector3.Lerp(rest.position, focus, lift), Quaternion.Slerp(rest.rotation, pose, lift));
        paper.localScale = Vector3.one * Mathf.Lerp(1f, width / .176f, lift);
    }

    public override void OnDrop()
    {
        held = false;
        reverse = false;
        angle = 0f;
        paper.SetPositionAndRotation(rest.position, rest.rotation);
        paper.localScale = Vector3.one;
        transform.SetPositionAndRotation(rest.position, rest.rotation);
    }

    public override void OnPlayerRespawn(VRCPlayerApi player)
    {
        if (held && player.isLocal) grip.Drop();
    }
}
