using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void FinishHouseJoints()
        {
            Hide(T("ServiceHatch"));
            var trim=New("ExteriorBaseAndReturn",Vector3.zero);
            var plaster=M("Mat_PlasterWall");var stone=M("SpringBasalt");
            // Return the finish across the exposed end of the bathroom wall at the step in the footprint.
            Detail(trim,"PlasterReturn",V(-3.387f,1.34f,3.073f),V(.026f,2.57f,.30f),plaster);
            Detail(trim,"LimeCorner",V(-3.427f,1.36f,3.215f),V(.102f,2.62f,.032f),plaster);
            Detail(trim,"ReturnFoot",V(-3.391f,-.165f,3.062f),V(.047f,.466f,.341f),stone);
            // Skirts continue below the terrain, but stop below all door thresholds.
            Detail(trim,"EntryFoundation",V(.635f,-.314f,2.902f),V(8.29f,.613f,.14f),stone);
            Detail(trim,"DeckFoundation",V(.64f,-.337f,-2.866f),V(8.28f,.585f,.151f),stone);
            Detail(trim,"WingFoundation",V(8.43f,-.363f,-.585f),V(.163f,.575f,4.28f),stone);
            Detail(trim,"AnnexSlabEdge",V(.72f,-.278f,2.943f),V(2.53f,.308f,.097f),M("ScannedShoulder"));
            Detail(trim,"DeskOutletBox",V(4.646f,.36f,-1.88f),V(.080f,.073f,.118f),M("Ivory"));
            Detail(trim,"BenchOutletBox",V(1.72f,.42f,-2.771f),V(.118f,.072f,.031f),M("Ivory"));
            BakeDetailGroup(trim);

            var rail=T("LoftWindowRail").GetComponent<JejuDoorController>();
            var cap=T("Loft_WinBlindBox");var b=cap.GetComponent<Renderer>().bounds;
            // Both opened and drawn leaves hang behind the face of the same cornice.
            var pelmet=Shape("LoftCornice",V(b.center.x,3.565f,-2.635f),V(1.415f,.092f,.038f),M("SpringThresholdWalnut"));
            for(int side=-1;side<=1;side+=2)
                Shape("LoftCorniceEnd",V(b.center.x+side*.70f,3.565f,-2.703f),V(.019f,.092f,.135f),M("SpringThresholdWalnut"));
            Hide(cap);
            for(int i=0;i<rail.additionalPanels.Length;i++){
                var p=rail.additionalPanels[i];float dy=3.564f-p.GetComponent<Renderer>().bounds.max.y;
                var d=p.parent.InverseTransformVector(Vector3.up*dy);
                rail.additionalClosedPosition[i]+=d;rail.additionalOpenPosition[i]+=d;
                p.localPosition+=d;Record(p);
            }
            Sync(rail);
            var nook=T("RidgeWindowNook");var f=nook.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);
            var verts=m.vertices;
            for(int i=0;i<verts.Length;i++){
                var p=nook.TransformPoint(verts[i]);
                if(p.x>=2.17f && p.x<=2.383f && p.z>.912f && p.z<1.185f && p.y>=5.698f && p.y<5.754f)
                    verts[i]+=nook.InverseTransformVector(V(-.145f,.101f,-2.219f));
            }
            m.vertices=verts;m.RecalculateBounds();f.sharedMesh=SaveBlockMesh(m,"WindowSeatWithClearCushions");Record(f);
            for(int j=0;j<2;j++){
                float h=.146f*(j+1);
                Shape("WindowSeatTread"+j,V(1.84f+j*.208f,5.25f+h/2,.49f),V(.216f,h,1.29f),M("CabinetOak"),true);
            }
            var hob=T("KitchenGasAndExtraction");f=hob.GetComponent<MeshFilter>();m=Object.Instantiate(f.sharedMesh);verts=m.vertices;
            for(int i=0;i<verts.Length;i++){
                var p=hob.TransformPoint(verts[i]);if(p.y>1.3f)continue;
                // Centre the hob on the worktop under extraction and leave clearance at the fridge end.
                p.x=8.072f+(p.x-8.02f)*1.055f;p.z=-.319f+(p.z+.35f)*.96f;
                // The original base intersected the counter top (0.895 m).
                p.y+=.0068f;verts[i]=hob.InverseTransformPoint(p);
            }
            m.vertices=verts;m.RecalculateBounds();f.sharedMesh=SaveBlockMesh(m,"FittedKitchenGasRange");Record(f);
        }
    }
}
