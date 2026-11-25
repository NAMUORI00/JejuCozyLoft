using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UdonSharpEditor;
using VRC.SDK3.Components;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void FitTouchSurface(RectTransform panel)
        {
            foreach (var t in panel.GetComponentsInChildren<Transform>(true))
                if(t.gameObject.layer==5){t.gameObject.layer=0;Record(t.gameObject);}
            if(!panel.GetComponent<GraphicRaycaster>()) panel.gameObject.AddComponent<GraphicRaycaster>();
            for(var t=(Transform)panel; t!=null; t=t.parent) {
                if(Mathf.Abs(t.localScale.z)>.000001f)continue;
                var s=t.localScale;s.z=s.y;t.localScale=s;Record(t);
            }
            var scale = panel.localScale;
            if (Mathf.Abs(scale.z) < .000001f) {
                scale.z = scale.y;
                panel.localScale = scale;
                Record(panel);
            }
            if (!panel.GetComponent<VRCUiShape>()) panel.gameObject.AddComponent<VRCUiShape>();
            var hit = panel.GetComponent<BoxCollider>();
            if(!hit)hit=panel.gameObject.AddComponent<BoxCollider>();
            // Keep the front of the hit surface on the graphic plane for desktop and VR pointers.
            float depth = .008f / Mathf.Abs(panel.lossyScale.z);
            hit.size = V(panel.rect.width, panel.rect.height, depth);
            hit.center = V(panel.rect.center.x, panel.rect.center.y, depth * .5f);
            hit.isTrigger = true;
            hit.enabled = true;
            Record(hit);
        }

        static bool FitUpperRoomInteraction()
        {
            if (root.Find("RidgeMediaConsoleBacking")) return false;
            var boundary = T("RidgeRoomBoundary");
            boundary.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            Record(boundary.gameObject);
            var television = T("HideoutTelevision");
            var controls = television.Find("ScreenUI");
            // A fixed touch console remains exposed when the TV surface is used as a mirror.
            controls.position = V(-1.379f, 6.57f, 1.046f);
            controls.localScale *= .76f;
            Record(controls);
            var panel = (RectTransform)controls.Find("Canvas");
            FitTouchSurface(panel);
            var backing = Shape("RidgeMediaConsoleBacking", V(-1.416f, 6.57f, 1.046f),
                V(.071f, .559f, .967f), M("Mat_VRGear_Dark"));
            backing.GetComponent<Renderer>().allowOcclusionWhenDynamic = false;
            FitTouchSurface((RectTransform)T("HideoutMirrorMenu"));
            FitTouchSurface((RectTransform)T("HideoutReturnPanel"));
            var bedside = (RectTransform)T("BedsideMirrorControl");
            // Mount the touch face in front of its supporting cabinet side.
            bedside.position = V(-.431f, 2.503f, -1.165f);
            Record(bedside);
            FitTouchSurface(bedside);

            foreach (int side in new[]{-1,1}) {
                var pull = T(side < 0 ? "RidgeSouthCurtainPull" : "RidgeNorthCurtainPull");
                var top = V(1.68f, 6.98f, side * 1.528f);
                var end = top + Vector3.down * .76f;
                pull.position = (top + end) * .5f;
                Record(pull);
                var cord = Shape(pull.name+"Cord", pull.position, V(.009f,.38f,.009f), M("Binding"), false, PrimitiveType.Cylinder);
                var weight = Shape(pull.name+"Weight", end, V(.036f,.042f,.036f), M("Mat_MetalBrass"), false, PrimitiveType.Capsule);
                cord.transform.SetParent(pull,true);
                weight.transform.SetParent(pull,true);
                var hit = pull.GetComponent<BoxCollider>();
                hit.size = V(.17f,.84f,.145f);
                Record(hit);
                var udon = UdonSharpEditorUtility.GetBackingUdonBehaviour(pull.GetComponent<JejuDoorController>());
                udon.proximity = 2.35f;
                Record(udon);
            }
            // The blackout rail keeps both grab handles. The existing bedside rocker also toggles it.
            var rail = T("LoftBlackoutRail");
            rail.position = T("BedsideToggle").GetComponent<Renderer>().bounds.center + Vector3.forward * .012f;
            Record(rail);
            var toggle = rail.gameObject.AddComponent<BoxCollider>();
            toggle.isTrigger = true;
            toggle.size = V(.078f,.092f,.032f);
            var door = rail.GetComponent<JejuDoorController>();
            door.openInteractionText = "암막 커튼 치기";
            door.closedInteractionText = "암막 커튼 열기";
            door.InteractionText = door.openInteractionText;
            Sync(door);
            var backingUdon = UdonSharpEditorUtility.GetBackingUdonBehaviour(door);
            backingUdon.DisableInteractive = false;
            backingUdon.proximity = 2.0f;
            Record(backingUdon);

            // Replace the suspended mattress boxes with a solid from the floor to the bedding.
            // Extend only into the narrow pockets behind the beds and the bedside pedestal.
            void Bed(string old, string name, Vector3 bottom, Vector3 top) {
                var before = T(old).GetComponent<BoxCollider>();
                before.enabled = false;
                Record(before);
                New(name,(bottom+top)*.5f).gameObject.AddComponent<BoxCollider>().size = top-bottom;
            }
            Bed("HideoutMattressSurface","RidgeBedBase",V(-1.49f,5.24f,-1.76f),V(.775f,5.486f,-.209f));
            Bed("PocketSpring","LoftBedBase",V(-1.93f,2.242f,-2.796f),V(.030f,2.549f,-1.336f));
            var bridge = New("BedsidePlinthReturn",V(-.26f,2.396f,-1.322f)).gameObject.AddComponent<BoxCollider>();
            bridge.size = V(.322f,.302f,.083f);
            return true;
        }
    }
}
