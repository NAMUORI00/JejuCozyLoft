using UnityEditor;
using UnityEngine;
using UdonSharpEditor;
using QvPen.UdonScript;
using System.Linq;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FurnishRidgeStudio()
        {
            bool glazingChanged=false;
            foreach(string name in new[]{"RidgePanorama-1","RidgePanorama1","RidgeSideLight-1","RidgeSideLight1"}){
                var pane=T(name).GetComponent<Renderer>();
                if(pane.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off)continue;
                pane.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Record(pane);glazingChanged=true;
            }
            if(root.Find("RidgeWindowNook"))return glazingChanged;
            var nook=SpringPrefab("RidgeWindowNook","RidgeWindowNook",Vector3.zero);
            SpringPrefab("RidgeBedTextiles","RidgeBedTextiles",Vector3.zero);
            void Support(string name,Vector3 center,Vector3 size){
                var box=New(name,center,nook).gameObject.AddComponent<BoxCollider>();
                box.size=size;
            }
            Support("RidgePenTabletop",V(2.255f,5.778f,-.94f),V(.535f,.044f,.782f));
            Support("RidgeWindowSeat",V(2.396f,5.470f,.49f),V(.495f,.430f,1.740f));
            AddRidgeCurtain(-1);
            AddRidgeCurtain(1);
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Packages/net.ureishi.qvpen/Prefab/PenManager.prefab");
            var station=((GameObject)PrefabUtility.InstantiatePrefab(source,nook)).transform;
            station.name="RidgeDrawingPen";
            station.SetPositionAndRotation(V(2.2124f,5.944f,-.79f),Quaternion.Euler(0,90,0));
            station.localScale=Vector3.one*.70f;
            Record(station);
            var manager=station.GetComponent<QvPen_PenManager>();
            var ink=new Gradient();
            ink.SetKeys(new[]{
                new GradientColorKey(new Color(.19f,.63f,.64f),0),
                new GradientColorKey(new Color(.53f,.79f,.83f),1)
            },new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
            manager.colorGradient=ink;
            Sync(manager);
            // The package's respawn and clear buttons sit on the front apron of the pen table.
            var config=new SerializedObject(manager);
            foreach(var field in new[]{"respawnButton","clearButton"}){
                var button=((GameObject)config.FindProperty(field).objectReferenceValue).transform;
                button.SetPositionAndRotation(V(1.977f,5.771f,field=="respawnButton"?-.805f:-.734f),Quaternion.Euler(0,90,0));
                Record(button);
            }
            var light=Lamp("RidgeTableLight",V(2.375f,6.045f,-1.158f),.58f,1.95f);
            light.color=new Color(1f,.83f,.65f);
            var weather=original.Select(t=>t?t.GetComponent<JejuComfortPanelController>():null).First(c=>c).timeWeatherController;
            var lights=new System.Collections.Generic.List<Light>(weather.interiorLights);
            lights.Add(light);weather.interiorLights=lights.ToArray();Sync(weather);
            return true;
        }

        static void AddRidgeCurtain(int side)
        {
            float z=side*1.62f;
            string end=side<0?"South":"North";
            var left=SpringPrefab("RidgeDrapery","Ridge"+end+"CurtainLeft",V(-1.158f,6.986f,z-.014f));
            var right=SpringPrefab("RidgeDrapery","Ridge"+end+"CurtainRight",V(2.418f,6.986f,z+.014f));
            Vector3 gathered=V(.224f,1,1);
            left.localScale=right.localScale=gathered;Record(left);Record(right);
            var pull=New("Ridge"+end+"CurtainPull",V(2.545f,6.44f,z-side*.064f));
            var hit=pull.gameObject.AddComponent<BoxCollider>();
            hit.size=V(.115f,.64f,.10f);hit.isTrigger=true;
            var ctrl=pull.gameObject.AddUdonSharpComponent<JejuDoorController>();
            ctrl.isSlidingDoor=true;ctrl.alsoScaleLeaves=true;ctrl.startOpen=true;
            ctrl.midOpenLocalPos=left.localPosition;ctrl.leadOpenLocalPos=right.localPosition;
            ctrl.midClosedLocalPos=left.parent.InverseTransformPoint(V(-.394f,6.986f,z-.014f));
            ctrl.leadClosedLocalPos=right.parent.InverseTransformPoint(V(1.654f,6.986f,z+.014f));
            ctrl.slideLeafMid=left;ctrl.slideLeafLead=right;
            ctrl.midOpenLocalScale=ctrl.leadOpenLocalScale=gathered;
            ctrl.midClosedLocalScale=ctrl.leadClosedLocalScale=Vector3.one;
            ctrl.closedInteractionText="다락 커튼 열기";ctrl.openInteractionText="다락 커튼 치기";
            ctrl.InteractionText=ctrl.openInteractionText;Sync(ctrl);
        }
    }
}
