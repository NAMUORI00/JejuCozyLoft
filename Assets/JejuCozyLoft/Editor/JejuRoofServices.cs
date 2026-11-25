using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object=UnityEngine.Object;
namespace JejuCozyLoft.Editor{
public static partial class JejuGuestLayout{
    static float WingTop(float z){return 4.38f-Mathf.Abs(z+.58f)*(.74f/2.23f);}
    static void FitDaylightRoof(){
        Hide(T("Wing_Ceiling"));Hide(T("Wing_Roof"));
        var roof=SpringPrefab("DaylightRoof","DaylightRoof",Vector3.zero);roof.gameObject.AddComponent<MeshCollider>().sharedMesh=roof.GetComponent<MeshFilter>().sharedMesh;
        float slope=.74f/2.23f;float ang=Mathf.Atan(slope)*Mathf.Rad2Deg;
        var sky=Shape("KitchenSealedRooflight",V(7.06f,WingTop(.37f)+.014f,.37f),V(1.27f,.023f,.94f),M("Mat_GlassClear"),true);
        sky.transform.rotation=Quaternion.Euler(ang,0,0);sky.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="PVPanelFrame"||t.name=="PVSiliconCells"||t.name=="PVFoot")){
            var p=t.position;p.x+=.24f;
            // Repitch each complete table around its panel centre and keep both rows on the northern roof plane.
            float refZ=Mathf.Abs(p.z+.98f)<Mathf.Abs(p.z-.33f)?-.98f:.33f;
            float target=refZ<0?-2.05f:-.98f;float z=target+(p.z-refZ)*.79f;
            p.y=WingTop(z)+(t.name=="PVFoot"?.031f:t.name=="PVPanelFrame"?.076f:.108f);p.z=z;t.position=p;t.rotation=Quaternion.Euler(-ang,0,0);
            var s=t.localScale;s.z*=.79f/Mathf.Cos(ang*Mathf.Deg2Rad);t.localScale=s;Record(t);
        }
        var metal=M("Mat_MetalDark");
        foreach(string suffix in new[]{"0","1"}){
            var t=T("Kitchen_Island_Cord_"+suffix);var b=t.GetComponent<Renderer>().bounds;
            float end=WingTop(b.center.z)-.091f;SpringHeight(t,b.min.y,end);
            var canopy=root.GetComponentsInChildren<Transform>().Where(v=>v.name=="IslandPendantCanopy").OrderBy(v=>(new Vector2(v.position.x,v.position.z)-new Vector2(b.center.x,b.center.z)).sqrMagnitude).First();
            canopy.position=V(b.center.x,end-.012f,b.center.z);Record(canopy);
        }
        var flue=T("Kitchen_RangeHood_Flue");var f=flue.GetComponent<Renderer>().bounds;SpringHeight(flue,f.min.y,WingTop(f.center.z)-.066f);
        foreach(var id in new[]{"KitchenCeilingTrim","KitchenCeilingOpal"}){
            var t=T(id);var p=t.position;p.z=-.58f;p.y+=WingTop(-.58f)-.20f-3.48f;t.position=p;Record(t);
        }
        var l=root.GetComponentsInChildren<Light>().FirstOrDefault(v=>v.name.Contains("KitchenCeiling"));if(l){var p=l.transform.position;p.y+=.6f;l.transform.position=p;Record(l.transform);}
        var cable=M("SpringZinc");
        SpringRod("RoofPVRaceway",V(6.61f,WingTop(-1.02f)+.072f,-1.02f),V(6.61f,WingTop(-.58f)+.073f,-.58f),.028f,cable);
        SpringRod("RoofPVRaceway",V(6.61f,WingTop(-.58f)+.073f,-.58f),V(5.57f,WingTop(-.58f)+.073f,-.58f),.028f,cable);
        SpringRod("RoofPVRaceway",V(5.57f,WingTop(-.58f)+.073f,-.58f),V(5.57f,WingTop(1.60f)+.06f,1.60f),.028f,cable);
        SpringRod("RoofPVRaceway",V(5.57f,WingTop(1.60f)+.06f,1.60f),V(5.57f,3.53f,1.586f),.031f,cable);
    }
    static void FinishDeckShadows(){
        foreach(var r in root.gameObject.scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<MeshRenderer>(true))){
            var n=r.name;
            bool overlay=n.StartsWith("RainOn")||n.StartsWith("GlazingMirror")||n.StartsWith("VRCTerraceMirror")||n.StartsWith("TVFrontAvatar")||n.StartsWith("Terrace_CafeDoor_")&&n.EndsWith("_Glass")||n=="Loft_BackWin_Glass";
            if(overlay){r.shadowCastingMode=ShadowCastingMode.Off;Record(r);}
        }
        // Cap the reach of ambient occlusion in the thin doorway reveal, leaving contact shadows on opaque structure.
        foreach(string id in new[]{"Wall_Back_Left","Wall_Back_Right","Wall_Back_AboveDoor_L","Wall_Back_AboveDoor_R","Wall_Back_UnderLoftWin"}){
            var t=T(id);var mr=t.GetComponent<MeshRenderer>();Debug.Log("SPRING_DECK_LIGHTMAP "+id+" index="+mr.lightmapIndex);
            if(mr.lightmapIndex<0||mr.lightmapIndex>=LightmapSettings.lightmaps.Length)continue;
            var fresh=New("DeckPlaster_"+id,t.position,t);fresh.localPosition=Vector3.zero;fresh.localRotation=Quaternion.identity;fresh.localScale=Vector3.one;
            fresh.gameObject.AddComponent<MeshFilter>().sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;var r=fresh.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=mr.sharedMaterials;r.lightProbeUsage=LightProbeUsage.BlendProbes;
            mr.enabled=false;Record(mr);
        }
    }
    static void PlaceCondenser(){
        var t=T("CC0_Exterior_AC_Unit");var r=t.GetComponent<Renderer>();var prev=r.bounds;
        var ratio=V(.87f/prev.size.x,.80f/prev.size.y,.32f/prev.size.z);
        // This imported mesh has an FBX axis conversion. Apply dimensions in world axes through an unscaled parent.
        var group=New("LivingWallCondenser",prev.center);
        float AxisScale(Vector3 dir){dir=t.TransformDirection(dir).normalized;return Vector3.Scale(dir,ratio).magnitude;}
        t.localScale=Vector3.Scale(t.localScale,V(AxisScale(Vector3.right),AxisScale(Vector3.up),AxisScale(Vector3.forward)));
        var hill=new GroundPatch(T("Inland_Hallasan"));var land=new GroundPatch(T("Jeju_Hillside_Terrain"));
        float grade=hill.Height(-1.84f,3.26f,land.Height(-1.84f,3.26f,-1));
        var target=V(-1.84f,grade+.145f+.40f,3.27f);t.position+=target-r.bounds.center;group.position=target;Record(t);Record(group);
        Hide(T("CondenserPlinth"));Hide(T("RefrigerantDuct"));Hide(T("Ext_AC_Plinth"));
        Shape("CondenserFoundation",V(-1.84f,grade+.047f,3.27f),V(1.02f,.113f,.48f),M("ScannedPavement"),true);
        foreach(float x in new[]{-2.14f,-1.54f})Shape("CondenserFoot",V(x,grade+.124f,3.27f),V(.09f,.044f,.361f),M("Mat_MetalDark"));
        var duct=M("SpringEnclosure");Shape("LivingACWallSleeve",V(-1.10f,3.12f,2.87f),V(.093f,.073f,.23f),duct);
        Shape("LivingACLineCover",V(-1.223f,3.12f,2.964f),V(.33f,.065f,.056f),duct);
        Shape("LivingACLineDrop",V(-1.36f,(3.12f+grade+.37f)/2,2.965f),V(.077f,3.12f-grade-.37f,.057f),duct);
        for(int i=0;i<2;i++){float y=grade+.36f+i*.038f;SpringRod("LivingACInsulatedLine",V(-1.36f,y,2.968f),V(-1.36f,y,3.19f+i*.027f),.020f,duct);SpringRod("LivingACInsulatedLine",V(-1.36f,y,3.19f+i*.027f),V(-1.423f,y,3.19f+i*.027f),.020f,duct);}
    }
    static void FitDoorCloser(){
        var panel=T("Entry_Door_Panel");var d=panel.GetComponent<JejuDoorController>();Hide(T("Entry_Door_CloserBody"));Hide(T("Entry_Door_CloserArm"));
        var metal=M("SpringZinc");var dark=M("Mat_MetalDark");var b=panel.GetComponent<Renderer>().bounds;
        float hinge=d.pivotTransform.position.x;float handed=Mathf.Sign(b.center.x-hinge);
        var bodyPos=V(hinge+handed*.183f,2.004f,b.min.z-.033f);
        var body=Shape("HydraulicCloserHousing",bodyPos,V(.211f,.062f,.058f),dark);body.transform.SetParent(d.pivotTransform,true);
        var spindle=New("CloserSpindle",bodyPos+V(handed*.068f,.047f,-.003f),d.pivotTransform);
        var anchor=New("CloserFrameShoe",V(hinge+handed*.40f,2.054f,b.min.z-.093f));
        var bracket=Shape("CloserJambBracket",V(anchor.position.x,2.099f,2.767f),V(.073f,.049f,.151f),dark);
        SpringRod("CloserShoePin",anchor.position,V(anchor.position.x,2.10f,anchor.position.z),.018f,metal);
        var upper=Shape("CloserDriveArm",Vector3.zero,V(.019f,.015f,.264f),metal);
        var fore=Shape("CloserAdjustableArm",Vector3.zero,V(.015f,.012f,.285f),dark);
        var knuckle=Shape("CloserElbowPin",Vector3.zero,V(.030f,.016f,.030f),metal,false,PrimitiveType.Cylinder);
        d.closerSpindle=spindle;d.closerFrameShoe=anchor;d.closerDrive=upper.transform;d.closerForearm=fore.transform;d.closerHinge=knuckle.transform;d.closerDriveLength=.264f;d.closerRodLength=.285f;
        d.closerHandedness=handed;d.PoseCloser();Sync(d);
    }
}}

