using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitHouseClocks()
        {
            var weather=original.Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(c=>c);
            if(weather.wallHourHand) return false;
            var bounds=T("CC0_WallClock").GetComponent<Renderer>().bounds;
            var center=V(bounds.center.x,bounds.center.y,bounds.max.z+.001f);
            var face=New("WorkingClockDial",center);face.rotation=Quaternion.Euler(0,180,0);
            var dial=Shape("ClockEnamel",center,V(.329f,.0009f,.329f),M("Ivory"),false,PrimitiveType.Cylinder);
            dial.transform.rotation=Quaternion.Euler(90,0,0);
            var ink=M("Mat_MetalDark");
            for(int i=0;i<12;i++){
                float angle=i*Mathf.PI/6;
                var mark=Shape("HourIndex"+i,face.TransformPoint(V(.145f*Mathf.Sin(angle),.145f*Mathf.Cos(angle),-.002f)),V(.0045f,i%3==0?.024f:.014f,.0015f),ink);
                mark.transform.rotation=face.rotation*Quaternion.Euler(0,0,-30*i);
            }
            Transform Hand(string id,float len,float width,float depth,Material material){
                var pivot=New(id,face.TransformPoint(V(0,0,-depth)),face);
                var bar=Shape("Blade",pivot.position,V(width,len+.018f,.0014f),material);
                bar.transform.SetParent(pivot,false);bar.transform.localRotation=Quaternion.identity;bar.transform.localPosition=Vector3.up*((len-.018f)*.5f);
                return pivot;
            }
            weather.wallHourHand=Hand("HourHand",.085f,.009f,.0045f,ink);
            weather.wallMinuteHand=Hand("MinuteHand",.126f,.006f,.007f,ink);
            weather.wallSecondHand=Hand("SecondHand",.138f,.003f,.010f,M("Mat_Terracotta"));
            var screen=T("Monitor_Main_Screen");
            var mesh=screen.GetComponent<MeshFilter>().sharedMesh;
            var points=mesh.vertices.Select(screen.TransformPoint).ToArray();var tris=mesh.triangles;
            var front=Vector3.Cross(points[tris[1]]-points[tris[0]],points[tris[2]]-points[tris[0]]).normalized;
            if(front.x>0)front=-front;
            var panel=new GameObject("DesktopTaskbarTime",typeof(RectTransform),typeof(Canvas),typeof(Image));
            var rt=(RectTransform)panel.transform;rt.SetParent(root,false);rt.rotation=Quaternion.LookRotation(-front,Vector3.up);
            var size=screen.GetComponent<Renderer>().bounds;
            rt.position=size.center+rt.right*(size.size.z*.5f-.048f)-rt.up*(size.size.y*.5f-.014f)+front*.0024f;
            rt.sizeDelta=new Vector2(122,30);rt.localScale=Vector3.one*.00066f;
            panel.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;panel.GetComponent<Image>().color=new Color(.043f,.052f,.058f);
            var font=T("HideoutMirrorMenu").GetComponentInChildren<Text>(true).font;
            weather.computerClock=JejuWorldBuilder.MakeLabel(rt,font,"Time","00:00",Vector2.zero,rt.sizeDelta,25,FontStyle.Normal,Color.white);
            weather.computerClock.raycastTarget=false;
            weather.globalTimeMode=true;Sync(weather);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(weather);backing.SyncMethod=VRC.SDKBase.Networking.SyncType.Manual;Record(backing);return true;
        }

        static bool FitDoorStay()
        {
            var old=T("FoldedDoorStay");var panel=old.parent;
            if(panel.Find("KickdownMount"))return false;
            Hide(old);
            var door=original.Select(t=>t.GetComponent<JejuDoorController>()).First(c=>c && c.pivotTransform==panel);
            var steel=M("SpringSatinAlloy");var rubber=M("Mat_MetalDark");
            var mount=New("KickdownMount",V(3.54f,.132f,2.800f),panel);
            var plate=Shape("StayMountingPlate",mount.position,V(.049f,.085f,.015f),steel);plate.transform.SetParent(mount,true);
            var pivot=New("StayHinge",V(3.54f,.130f,2.778f),mount);
            var hub=Shape("HingeBarrel",pivot.position,V(.022f,.029f,.022f),steel,false,PrimitiveType.Cylinder);
            hub.transform.rotation=Quaternion.Euler(0,0,90);hub.transform.SetParent(mount,true);
            const float length=.32f;
            var leg=Shape("FoldingStayArm",pivot.position+Vector3.up*length*.5f,V(.021f,length,.017f),steel);
            leg.transform.SetParent(pivot,true);
            var pad=Shape("StayRubberFoot",pivot.position+Vector3.up*length,V(.044f,.027f,.036f),rubber,false,PrimitiveType.Sphere);
            pad.transform.SetParent(pivot,true);
            door.stayPivot=pivot;door.stayLength=length;Sync(door);
            var hit=mount.gameObject.AddComponent<BoxCollider>();hit.center=V(0,.13f,-.053f);hit.size=V(.12f,.38f,.13f);hit.isTrigger=true;
            var toggle=mount.gameObject.AddUdonSharpComponent<JejuDoorController>();toggle.stayOwner=door;
            toggle.closedInteractionText="문 고정대 펴기 / 접기";toggle.InteractionText=toggle.closedInteractionText;Sync(toggle);return true;
        }
    }
}
