using System.Linq;
using UdonSharpEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEngine.SceneManagement;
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

        // Convert the living-room player's pose relative to its glass into the upstairs screen's frame.
        // The same ScreenUI prefab contains the playlist, transport and pointer surface.
        internal static bool MatchTelevisionControls(Transform living, Transform attic)
        {
            var reference = living.Find("Screen");
            var screen = attic.Find("Screen");
            var source = living.Find("ScreenUI");
            var controls = attic.Find("ScreenUI");
            float DisplayWidth(Transform t) => t.TransformVector(Vector3.right *
                t.GetComponent<MeshFilter>().sharedMesh.bounds.size.x).magnitude;
            float ratio = DisplayWidth(screen) / DisplayWidth(reference);
            Quaternion basis = screen.rotation * Quaternion.Inverse(reference.rotation);
            Vector3 position = screen.position + basis * (source.position - reference.position) * ratio;
            Quaternion rotation = basis * source.rotation;
            Vector3 size = source.lossyScale * ratio;
            Vector3 parent = controls.parent.lossyScale;
            Vector3 scale = new Vector3(size.x / parent.x, size.y / parent.y, size.z / parent.z);
            if (Vector3.Distance(controls.position, position) < .00001f &&
                Quaternion.Angle(controls.rotation, rotation) < .001f &&
                Vector3.Distance(controls.localScale, scale) < .00001f) return false;

            controls.SetPositionAndRotation(position, rotation);
            controls.localScale = scale;
            Record(controls);
            FitTouchSurface((RectTransform)controls.Find("Canvas"));
            return true;
        }

        static bool FitRidgeControlStation()
        {
            var unit = T("HideoutTelevision");
            bool moved = MatchTelevisionControls(T("VideoPlayer_Projector"), unit);
            if (root.Find("RidgeHouseMenu")) return moved;

            var screen = unit.Find("Screen");
            var controls = unit.Find("ScreenUI");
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

    // Older open scenes can still carry the separate side-panel override into Play or an SDK build.
    internal sealed class JejuTelevisionBuildLayout : IProcessSceneWithReport
    {
        public int callbackOrder => -100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            var roots = scene.GetRootGameObjects();
            var living = roots.FirstOrDefault(go => go.name == "VideoPlayer_Projector");
            if (!living) return;
            foreach (var branch in roots)
            foreach (var surface in branch.GetComponentsInChildren<Yamadev.YamaStream.YamaPlayerScreen>(true))
            {
                var unit = surface.transform.parent;
                if (unit && unit.name == "HideoutTelevision")
                {
                    JejuGuestLayout.MatchTelevisionControls(living.transform, unit);
                    return;
                }
            }
        }
    }

}
