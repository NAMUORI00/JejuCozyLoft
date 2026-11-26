using System.Linq;
using UdonSharpEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitReadingDeskPrint()
        {
            return FitStandingPicture("AtticReadingDeskPrint", "AtticFriendsIllustration", "AtticFriendsPrint",
                V(2.407f, 5.8f, -.915f), Quaternion.Euler(0, 86, 0), .211f, .008f);
        }

        static bool FitRidgeControlStation()
        {
            if (root.Find("RidgeHouseMenu")) return false;

            var unit = T("HideoutTelevision");
            var screen = unit.Find("Screen");
            var controls = unit.Find("ScreenUI");
            var mediaPanel = (RectTransform)controls.Find("Canvas");
            float panelWidth = mediaPanel.rect.width * Mathf.Abs(mediaPanel.lossyScale.x);
            controls.localScale *= screen.localScale.x / panelWidth;
            controls.SetPositionAndRotation(screen.position - screen.forward * .002f, screen.rotation);
            Record(controls);
            FitTouchSurface(mediaPanel);
            var mirror = T("HideoutMirrorSystem").GetComponent<JejuMirrorController>();
            mirror.videoControls = controls.gameObject;
            Sync(mirror);

            // Reuse the oak cabinet's existing tablet mount beside the TV.
            var back = T("RidgeMediaConsoleBacking").GetComponent<Renderer>().bounds;
            var source = (RectTransform)T("Spawn_ControlPanel_Canvas");
            var panel = Object.Instantiate(source, root, false);
            panel.name = "RidgeHouseMenu";
            panel.SetPositionAndRotation(V(back.max.x + .002f, back.center.y, back.center.z), screen.rotation);
            panel.localScale = Vector3.one * ((back.size.z - .020f) / panel.rect.width);
            FitTouchSurface(panel);
            var comfort = T("JejuSystems").GetComponent<JejuComfortPanelController>();
            comfort.upstairsBrightness = panel.Find("RoomBrightness").GetComponent<Slider>();
            var evt = comfort.upstairsBrightness.onValueChanged;
            for (int i=evt.GetPersistentEventCount()-1;i>=0;i--) UnityEventTools.RemovePersistentListener(evt,i);
            UnityEventTools.AddStringPersistentListener(evt,
                new UnityAction<string>(UdonSharpEditorUtility.GetBackingUdonBehaviour(comfort).SendCustomEvent),
                nameof(JejuComfortPanelController.ApplyUpstairsBrightness));
            Record(comfort.upstairsBrightness);
            comfort.downstairsReadouts = source.GetComponentsInChildren<Text>(true);
            comfort.upstairsReadouts = comfort.downstairsReadouts.Select(label =>
                panel.Find(UnityEditor.AnimationUtility.CalculateTransformPath(label.transform, source)).GetComponent<Text>()).ToArray();
            Sync(comfort);
            foreach (var access in original.Select(t=>t.GetComponent<JejuAtticAccess>()).Where(a=>a))
            {
                var behaviour=UdonSharpEditorUtility.GetBackingUdonBehaviour(access);
                behaviour.SyncMethod=VRC.SDKBase.Networking.SyncType.Manual;
                Record(behaviour);
            }
            return true;
        }
    }
}
