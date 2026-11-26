using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEditor.Events;
using UdonSharpEditor;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitCampAccess()
        {
            var envelope = T("WalkableEnvelope");
            // Follow the widened basalt wall from the kitchen return to the front of the property.
            var corners = new[] {
                new Vector2(8.44f, 1.48f), new Vector2(8.70f, 1.48f),
                new Vector2(8.70f, 7.09f), new Vector2(-.92f, 7.09f), new Vector2(-.92f, 2.86f)
            };
            bool changed = false;
            for (int i = 0; i < corners.Length - 1; i++) {
                var edge = envelope.Find("Perimeter_" + (8+i)).GetComponent<BoxCollider>();
                var a = corners[i];
                var b = corners[i+1];
                var center = V((a.x+b.x)*.5f, edge.transform.position.y, (a.y+b.y)*.5f);
                var size = V(Mathf.Abs(a.x-b.x)+.16f, edge.size.y, Mathf.Abs(a.y-b.y)+.16f);
                if (edge.transform.position == center && edge.size == size) continue;
                edge.transform.position = center;
                edge.size = size;
                Record(edge.transform);
                Record(edge);
                changed = true;
            }

            // The three original timbers match the three different socket heights in the basalt piers.
            var left = T("Court_GatePier").GetComponent<Renderer>().bounds;
            var right = T("Court_GatePier.001").GetComponent<Renderer>().bounds;
            var sockets = (left.center + right.center) * .5f;
            for (int i = 0; i < 3; i++) {
                var rail = T("Court_Jeongnang_Rail_" + i);
                var center = V(sockets.x, rail.position.y, sockets.z);
                if (rail.position == center) continue;
                rail.position = center;
                Record(rail);
                changed = true;
            }
            var gateStop = T("RecessedGateStop").gameObject;
            if (!gateStop.activeSelf) {
                gateStop.SetActive(true);
                Record(gateStop);
                changed = true;
            }

            // Migrate scenes which had the poles put aside and walkable ground outside the wall.
            foreach (var obsolete in new[] {root.Find("JeongnangRest"), envelope.Find("GateLaneFooting"), envelope.Find("EastWallFooting")}) {
                if (!obsolete) continue;
                Object.DestroyImmediate(obsolete.gameObject);
                changed = true;
            }
            return changed;
        }

        static bool FitCampPortraitMirror()
        {
            var stand = T("CourtyardLookingGlass");
            if (stand.Find("CampMirrorControls")) return false;
            var range = T("CampMirrorRange").GetComponent<JejuCampMirror>();
            Object.DestroyImmediate(range.reflection);
            var wall = New("CampMirrorPlane",V(6.84f,CampGrade+.04f+1.0f,4.79f));
            var tv = original.Where(t => t).Select(t => t.GetComponent<JejuMirrorController>()).First(c => c && c.defaultFullLength);
            var terrace = T("JejuTerraceMirrorSystem").GetComponent<JejuMirrorController>();
            var controller = stand.gameObject.AddUdonSharpComponent<JejuMirrorController>();
            controller.startEnabledLQ = false;
            GameObject Mode(GameObject sample, GameObject surface, string label, bool active) {
                var o = Object.Instantiate(sample,wall);
                o.name = label; o.transform.localPosition = Vector3.zero;
                o.transform.localRotation = Quaternion.identity;
                var mesh = o.GetComponent<MeshFilter>().sharedMesh.bounds;
                o.transform.localScale = V(2.40f/mesh.size.x,2f/mesh.size.y,1f);
                o.transform.localPosition -= Vector3.Scale(mesh.center,o.transform.localScale);
                o.GetComponent<Renderer>().sharedMaterial = surface.GetComponent<Renderer>().sharedMaterial;
                foreach (var hit in o.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(hit);
                o.SetActive(active);
                return o;
            }
            controller.mirrorLQ = Mode(tv.tvWideLQ,terrace.mirrorLQ,"CampLQ",false);
            controller.mirrorHQ = Mode(tv.tvWideHQ,terrace.mirrorHQ,"CampHQ",false);
            controller.mirrorCutout = Mode(tv.tvWideTransparent,terrace.mirrorCutout,"CampAvatar",true);
            controller.adjustableViews = new[]{controller.mirrorLQ,controller.mirrorHQ,controller.mirrorCutout}.Select(o=>o.GetComponent<Renderer>()).ToArray();
            wall.gameObject.SetActive(false);
            range.reflection = wall.gameObject; Sync(range);
            var menu = Object.Instantiate((RectTransform)T("HideoutMirrorMenu"),stand);
            menu.name = "CampMirrorControls";
            menu.localRotation = Quaternion.identity;
            menu.localScale = Vector3.one * Mathf.Min(.695f/menu.rect.width,.982f/menu.rect.height);
            menu.localPosition = V(0,.625f,-.036f);
            menu.Find("MirrorTitle").GetComponent<Text>().text = "캠핑 거울";
            var status = menu.Find("MirrorSideLabel").GetComponent<Text>();
            status.text = "거울 · 아바타"; controller.mirrorStatusLabels = new[]{status};
            var target = UdonSharpEditorUtility.GetBackingUdonBehaviour(controller);
            foreach (var button in menu.GetComponentsInChildren<Button>(true)) {
                for (int i=button.onClick.GetPersistentEventCount()-1;i>=0;i--) UnityEventTools.RemovePersistentListener(button.onClick,i);
                UnityEventTools.AddStringPersistentListener(button.onClick,new UnityAction<string>(target.SendCustomEvent),button.name.Substring(4));
                Record(button);
            }
            controller.opacitySlider = menu.GetComponentInChildren<Slider>(true);
            controller.opacityReadout = menu.Find("OpacityReadout").GetComponent<Text>();
            var change = controller.opacitySlider.onValueChanged;
            for (int i=change.GetPersistentEventCount()-1;i>=0;i--) UnityEventTools.RemovePersistentListener(change,i);
            UnityEventTools.AddStringPersistentListener(change,new UnityAction<string>(target.SendCustomEvent),"ApplyMirrorOpacity");
            Record(controller.opacitySlider);
            FitTouchSurface(menu); Sync(controller);
            return true;
        }
    }
}
