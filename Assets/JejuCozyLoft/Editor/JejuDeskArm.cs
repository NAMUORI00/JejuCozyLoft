using System.Linq;
using UnityEngine;
namespace JejuCozyLoft.Editor{
public static partial class JejuGuestLayout{
    static bool FitParkedMic(){
        bool booksAdded=!root.Find("EncyclopediaBookend");
        if(booksAdded){
            var books=T("CC0_Desk_Books");
            var shelf=T("Desk_WallShelf").GetComponent<Renderer>().bounds;
            books.rotation=Quaternion.AngleAxis(-90f,Vector3.up)*books.rotation;
            books.localScale*=1.47f;
            var bounds=books.GetComponent<Renderer>().bounds;
            books.position+=V(shelf.min.x+.031f-bounds.min.x,shelf.max.y-bounds.min.y,-2.463f-bounds.min.z);
            Record(books);
            bounds=books.GetComponent<Renderer>().bounds;
            var bookendSteel=M("Mat_MetalDark");
            foreach(var side in new[]{-1f,1f}){
                var end=side<0?bounds.min.z:bounds.max.z;
                Shape("EncyclopediaBookend",V(bounds.center.x,shelf.max.y+.039f,end+side*.0025f),V(.095f,.078f,.0032f),bookendSteel);
                Shape("BookendFoot",V(bounds.center.x,shelf.max.y+.001f,end+side*.009f),V(.095f,.002f,.017f),bookendSteel);
            }
        }
        bool panelAdded=FitEntryDisplay();
        bool gradeAdded=FitTelevisionGrade();
        bool basketAdded=!root.Find("ThreeEntryUmbrellas");
        if(basketAdded){
            Hide(T("FoldedUmbrella"));var basket=SpringPrefab("UmbrellaBasket","ThreeEntryUmbrellas",V(2.455f,-.060f,2.54f));
            var c=basket.gameObject.AddComponent<CapsuleCollider>();c.radius=.12f;c.height=.41f;c.center=V(0,.205f,0);
        }
        bool fitted=!root.Find("DeskFootrest");
        if(fitted){
            SpringPrefab("DeskFootrest","DeskFootrest",Vector3.zero);
            var top=T("Workbench_Return_Top").GetComponent<Renderer>().bounds;
            var metalPart=M("Mat_MetalDark");var x1=top.min.x+.066f;var x2=top.max.x-.066f;
            foreach(var id in new[]{"Workbench_LegBack","Workbench_LegFront","Workbench_LegFoot"}){
                var t=T(id);t.position+=Vector3.right*(x1-t.GetComponent<Renderer>().bounds.center.x);Record(t);
            }
            foreach(float z in new[]{top.min.z+.063f,top.max.z-.063f}){
                Shape("WorkbenchFarLeg",V(x2,top.min.y/2,z),V(.042f,top.min.y,.042f),metalPart,true);
                Shape("WorkbenchMountingRail",V((x1+x2)/2,top.min.y-.017f,z),V(x2-x1+.038f,.034f,.032f),metalPart);
            }
        }
        if(root.Find("DeskRearClampSpine"))return fitted||basketAdded||panelAdded||gradeAdded||booksAdded;
        var items=original.Where(t=>t&&t.name.StartsWith("BoomMic_")).ToArray();
        var parts=items.Where(t=>!items.Any(g=>g!=t&&t.IsChildOf(g))).ToArray();
        var old=T("BoomMic_Clamp").GetComponent<Renderer>().bounds.center;var target=V(4.55f,.778f,-2.641f);
        var q=Quaternion.Euler(0,-48,0);
        foreach(var part in parts){part.position=target+q*(part.position-old);part.rotation=q*part.rotation;Record(part);}
        var metal=M("Mat_MetalDark");
        Shape("DeskRearClampSpine",V(4.572f,.743f,-2.641f),V(.017f,.091f,.046f),metal);
        Shape("DeskRearClampJaw",V(4.552f,.705f,-2.641f),V(.053f,.010f,.044f),metal);
        SpringRod("ClampScrew",V(4.54f,.688f,-2.641f),V(4.54f,.720f,-2.641f),.009f,M("SpringZinc"));
        var mic=T("BoomMic_SM7B_Body").GetComponent<Renderer>().bounds.center;
        var elbow=T("BoomMic_ElbowKnuckle").GetComponent<Renderer>().bounds.center;
        Vector3[] pts={mic+V(.025f,-.006f,-.012f),mic+V(.044f,-.020f,-.014f),mic+V(.053f,.008f,-.020f),elbow+V(.014f,-.015f,0),target+V(.017f,.020f,0),V(4.585f,.733f,-2.642f),V(4.575f,.644f,-2.646f),V(4.51f,.627f,-2.661f)};
        for(int i=1;i<pts.Length;i++)SpringRod("DeskMicrophoneCable",pts[i-1],pts[i],.004f,metal);
        return true;
    }
}}



