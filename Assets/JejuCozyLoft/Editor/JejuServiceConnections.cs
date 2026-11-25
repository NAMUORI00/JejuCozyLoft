using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitDeskPower()
        {
            if (root.Find("PCSupplyFlex")) return false;
            var jacket = M("Mat_ObsidianBlack");
            Vector3 Center(string id) => T(id).GetComponent<Renderer>().bounds.center;
            Vector3 Top(string id) {
                var b=T(id).GetComponent<Renderer>().bounds;
                return V(b.center.x,b.max.y-.002f,b.center.z);
            }
            void Flex(string id,float radius,params Vector3[] knots) {
                var path=new List<Vector3>{knots[0]};
                // Round each change of direction without overshooting the appliance and plug endpoints.
                for(int i=1;i<knots.Length-1;i++){
                    var start=Vector3.Lerp(knots[i],knots[i-1],.24f);
                    var end=Vector3.Lerp(knots[i],knots[i+1],.24f);
                    for(int j=0;j<=5;j++){
                        float t=j/5f;
                        path.Add(Vector3.Lerp(Vector3.Lerp(start,knots[i],t),Vector3.Lerp(knots[i],end,t),t));
                    }
                }
                path.Add(knots[knots.Length-1]);
                RailTube(id,path.ToArray(),radius,jacket);
            }
            var rear=T("PC_Chassis_Rear").GetComponent<Renderer>().bounds;
            var inlet=V(rear.max.x,.112f,-2.395f);
            Shape("PSUMainsConnector",inlet+Vector3.right*.011f,V(.036f,.026f,.034f),jacket);
            Hide(T("Elec_Cord_PSUToStrip"));
            Hide(T("Elec_Cord_MonitorsToStrip"));
            Flex("PCSupplyFlex",.0047f,inlet+Vector3.right*.021f,V(4.47f,.109f,-2.395f),
                V(4.488f,.047f,-2.355f),V(4.484f,.037f,-2.232f),V(4.444f,.095f,-2.176f),Top("Elec_PowerStrip_PC6_PlugHead_1"));
            var hole=Center("Desk_CableGrommet_Slot");
            for(int i=0;i<2;i++){
                var bezel=T(i==0?"Monitor_Main_Bezel":"Monitor_Side_Bezel").GetComponent<Renderer>().bounds;
                var port=V(bezel.max.x-.008f,bezel.center.y-.050f,bezel.center.z);
                var pass=hole+Vector3.forward*(i==0?-.008f:.008f);
                var plug=Top("Elec_PowerStrip_PC6_PlugHead_"+(i==0?3:2));
                Flex(i==0?"MainMonitorFlex":"PortraitMonitorFlex",.0036f,port,port+Vector3.right*.026f,
                    V(4.50f,.783f,port.z),pass+Vector3.up*.011f,pass+Vector3.down*.062f,
                    V(4.511f,.46f,pass.z),V(4.503f,.152f,plug.z-.02f),plug+V(.025f,.030f,0),plug);
            }
            // The charger rack already includes its strip-to-wall cord. Complete the separate printer circuit
            // and remove decorative occupied plugs for which there is no attached appliance.
            var printer=T("Bambu_Frame_Back").GetComponent<Renderer>().bounds;
            var socket=V(printer.center.x,.830f,printer.min.z+.002f);
            Shape("PrinterMainsConnector",socket+Vector3.back*.011f,V(.034f,.028f,.031f),jacket);
            var grommet=Center("Workbench_GrommetHole_R");
            var wall=Center("Elec_Outlet_WBR_Plug_0");
            Hide(T("Elec_Cord_BambuToWall"));
            Flex("PrinterSupplyFlex",.0048f,socket+Vector3.back*.022f,V(1.40f,.792f,-2.688f),
                V(1.56f,.770f,-2.68f),grommet+Vector3.up*.004f,grommet+Vector3.down*.065f,
                V(1.64f,.53f,-2.681f),V(1.708f,.411f,-2.695f),wall+Vector3.forward*.015f);
            foreach(var name in new[]{"Elec_Outlet_WBR_Plug_1","Elec_Outlet_PCWall_Plug_1","Elec_PowerStrip_PC6_PlugHead_0","Elec_PowerStrip_PC6_PlugHead_4"}) Hide(T(name));
            return true;
        }

        static bool SeatBathroomFixture()
        {
            var body=T("toilet_body");
            var filter=body.GetComponent<MeshFilter>();
            if(filter.sharedMesh.name=="SkirtedToiletBody") return false;
            var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);
            var points=mesh.vertices.Select(body.TransformPoint).ToArray();
            // The imported ceramic contains two detached 24 mm bolt caps at the foot.
            bool Cap(Vector3 p) => Mathf.Abs(Mathf.Abs(p.x+4.53f)-.128f)<.013f &&
                Mathf.Abs(p.z-2.705f)<.013f && p.y<.025f;
            for(int sub=0;sub<mesh.subMeshCount;sub++){
                var faces=mesh.GetTriangles(sub);var keep=new List<int>(faces.Length);
                for(int k=0;k<faces.Length;k+=3)
                    if(!(Cap(points[faces[k]]) && Cap(points[faces[k+1]]) && Cap(points[faces[k+2]]))){
                        keep.Add(faces[k]);keep.Add(faces[k+1]);keep.Add(faces[k+2]);
                    }
                mesh.SetTriangles(keep,sub,false);
            }
            mesh.RecalculateBounds();
            filter.sharedMesh=SaveBlockMesh(mesh,"SkirtedToiletBody");Record(filter);
            var collider=body.GetComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;Record(collider);
            float floor=T("Bath_Floor_Tile").GetComponent<Renderer>().bounds.max.y;
            float dy=floor-.001f-body.GetComponent<Renderer>().bounds.min.y;
            var lid=T("LidHandle").GetComponent<JejuToiletControl>();
            var parts=new[]{body,T("seat_mesh"),lid.hinge,T("LidHandle"),T("FlushButton"),T("BowlWater")}.Distinct().ToArray();
            foreach(var part in parts.Where(p=>!parts.Any(parent=>parent!=p && p.IsChildOf(parent)))){
                part.position+=Vector3.up*dy;Record(part);
            }
            return true;
        }
    }
}
