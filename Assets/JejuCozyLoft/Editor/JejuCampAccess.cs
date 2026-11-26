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
            if (envelope.Find("GateLaneFooting")) return false;
            var corners = new[] {
                new Vector2(8.44f, 1.48f), new Vector2(9.86f, 1.48f),
                new Vector2(9.86f, 10.82f), new Vector2(-.92f, 10.82f), new Vector2(-.92f, 2.86f)
            };
            for (int i = 0; i < corners.Length - 1; i++) {
                var edge = envelope.Find("Perimeter_" + (8+i)).GetComponent<BoxCollider>();
                var a = corners[i]; var b = corners[i+1];
                edge.transform.position = V((a.x+b.x)*.5f, edge.transform.position.y, (a.y+b.y)*.5f);
                edge.size = V(Mathf.Abs(a.x-b.x)+.16f, edge.size.y, Mathf.Abs(a.y-b.y)+.16f);
                Record(edge.transform); Record(edge);
            }
            Hide(T("RecessedGateStop"));
            // Withdraw the three poles into the left pier. Their free ends rest on a timber post.
            var wood = M("SpringTimber");
            Shape("JeongnangRest", V(.53f,.227f,6.62f), V(.12f,.735f,.16f), wood, true);
            for (int i = 0; i < 3; i++) {
                var rail = T("Court_Jeongnang_Rail_"+i);
                rail.position = V(1.23f,rail.position.y,6.62f); Record(rail);
            }
            var land = new GroundPatch(T("Jeju_Hillside_Terrain"));
            var road = new GroundPatch(T("SurveyedGateLane"));
            var street = new GroundPatch(T("Inland_Lane"));
            void Footing(string id, float left, float right, float back, float front) {
                var mesh = CampSurface(Mathf.CeilToInt((right-left)*2), Mathf.CeilToInt((front-back)*2), (u,v) => {
                    float x = Mathf.Lerp(left,right,u), z = Mathf.Lerp(back,front,v);
                    float top = road.Height(x,z,street.Height(x,z,land.Height(x,z,-.40f)));
                    return V(x,top-.003f,z);
                });
                var col = New(id,Vector3.zero,envelope).gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = SaveBlockMesh(mesh,id);
            }
            Footing("GateLaneFooting",-.99f,9.95f,6.90f,10.94f);
            Footing("EastWallFooting",8.48f,9.95f,1.44f,6.90f);
            return true;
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
