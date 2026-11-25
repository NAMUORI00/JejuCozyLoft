using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FinishVillageRevision()
        {
            if(root.Find("HarborCapAndApproach"))return false;
            var weather=original.Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(c=>c);
            var land=new GroundPatch(T("Jeju_Hillside_Terrain"));var hill=new GroundPatch(T("Inland_Hallasan"));var rd=new GroundPatch(T("CrossVillageRoad"));
            float Ground(float x,float z)=>hill.Height(x,z,land.Height(x,z,-.7f));
            foreach(var t in original.Where(t=>t && (t.name.StartsWith("Inland_Planting")||t.name.StartsWith("Inland_RaisedBed")||
                t.name.StartsWith("Inland_GardenStake")||t.name=="Inland_Trellis"||t.name.StartsWith("Inland_Condenser"))))Hide(t);
            var yard=New("NeighbourRestPlatform",V(-2.64f,Ground(-2.64f,18.95f),18.95f));
            for(int i=0;i<9;i++)Detail(yard,"SeatSlat",V((i-4)*.122f,.351f,0),V(.116f,.049f,1.73f),M("SpringTimber"));
            foreach(int s in new[]{-1,1}){
                Detail(yard,"Apron",V(0,.298f,s*.72f),V(1.12f,.07f,.082f),M("CabinetOak"));
                foreach(int j in new[]{-1,1})Detail(yard,"Foot",V(j*.435f,.115f,s*.72f),V(.12f,.39f,.13f),M("SpringBasalt"));
            }
            BakeDetailGroup(yard);
            foreach(int side in new[]{-1,1}){
                float x=side<0?-7.4f:7.05f,z=side<0?12.10f:14.25f;var t=SpringPrefab("WallCondenser","LaneCondenser"+side,Vector3.zero);
                t.rotation=Quaternion.Euler(0,180,0);t.localScale=Vector3.one*.74f;var b=t.GetComponent<Renderer>().bounds;
                t.position+=V(x-b.center.x,.04f-b.min.y,z+.015f-b.max.z);Record(t);
            }
            foreach(var old in new[]{"CourtyardHouse","GardenHouse"}){
                var parts=original.Where(t=>t.name.StartsWith("Inland_Far_"+old+"_")).ToArray();
                var box=parts[0].GetComponent<Renderer>().bounds;foreach(var part in parts)box.Encapsulate(part.GetComponent<Renderer>().bounds);
                float x=old=="CourtyardHouse"?-18.8f:24f,z=old=="CourtyardHouse"?59:67;
                var delta=V(x-box.center.x,Ground(x,z)-box.min.y+.02f,z-box.center.z);
                foreach(var p in parts){p.position+=delta;Record(p);}
                Shape("TerracedStoneFooting",V(x,Ground(x,z)-.47f,z),V(box.size.x-.48f,1.53f,box.size.z-.49f),M("SpringBasalt"));
            }
            var concrete=M("ResidentialConcrete");
            var streets=new[]{"SurveyedGateLane","EastLane","WestLane","GateLaneLink","WestPullOff","EastPullOff","ServiceDrive","Jeju_Olle_CobbleLane","Vista_Kit_CobbleLane","CoastalParkingAprons"};
            foreach(string id in streets){
                var r=T(id).GetComponent<MeshRenderer>();var mats=r.sharedMaterials;var f=r.GetComponent<MeshFilter>();
                for(int i=0;i<mats.Length;i++){
                    if(mats[i].name=="WeatheredRoadPaint"){
                        var m=Object.Instantiate(f.sharedMesh);m.SetTriangles(new int[0],i);f.sharedMesh=SaveBlockMesh(m,id+"Unmarked");Record(f);
                    }else mats[i]=concrete;
                }
                r.sharedMaterials=mats;r.lightmapIndex=-1;r.realtimeLightmapIndex=-1;r.receiveShadows=true;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,GameObjectUtility.GetStaticEditorFlags(r.gameObject)&~StaticEditorFlags.ContributeGI);Record(r);Record(r.gameObject);
            }
            Hide(T("ResidentialLaneMarkings"));Hide(T("BusStopRoadPaint"));
            foreach(var t in original.Where(t=>t.name.StartsWith("Junction")&&t.GetComponent<MeshRenderer>()))Hide(t);
            PlaceStreetSignals(weather,(x,z)=>rd.Height(x,z,Ground(x,z))+.01f);
            var stripes=New("CoastZebraCrossing",Vector3.zero);
            for(int j=0;j<7;j++){
                float offset=(j-3)*.83f;
                var a=V(-1.22f,0,BusRoadZ(-1.22f)+offset);var b=V(1.22f,0,BusRoadZ(1.22f)+offset);
                a.y=rd.Height(a.x,a.z,-10)+.043f;b.y=rd.Height(b.x,b.z,-10)+.043f;
                Beam(stripes,a,b,.39f,.013f,M("WeatheredRoadPaint"));
            }
            BakeDetailGroup(stripes);
            var roofs=original.Where(t=>t.gameObject.activeInHierarchy&&t.GetComponent<Renderer>()&&
                (t.name.StartsWith("JejuRural_Roof_")||t.name.StartsWith("JejuCement_Roof_")||t.name=="JejuConvStore_Roof"||t.name=="JejuLocalMart_Roof"||t.name=="Inland_CourtyardHouse_RoofTile_Dark"))
                .Select(t=>t.GetComponent<Renderer>().bounds).ToArray();
            var poleShifts=new Dictionary<int,Vector3>();
            Vector3 Clearance(Vector3 p){
                bool Clear(Vector3 q)=>!roofs.Any(b=>q.x>b.min.x-.46f && q.x<b.max.x+.46f && q.z>b.min.z-.44f && q.z<b.max.z+.44f);
                if(Clear(p))return Vector3.zero;
                for(int n=1;n<=24;n++)foreach(var d in new[]{Vector3.back,Vector3.forward,Vector3.left,Vector3.right}){
                    var candidate=p+d*(n*.35f);if(!Clear(candidate))continue;
                    var shift=candidate-p;shift.y=land.Height(candidate.x,candidate.z,-6.9f)-land.Height(p.x,p.z,-6.9f);return shift;
                }return Vector3.zero;
            }
            foreach(var pole in original.Where(t=>t.name.StartsWith("CoastStreetLamp_Pole_") || (t.name.StartsWith("UtilityPole_")&&t.name.Length==14)||t.name=="Inland_LampPole")){
                var b=pole.GetComponent<Renderer>().bounds;var p=b.center;var delta=Clearance(p);
                bool power=pole.name.StartsWith("Utility");int idx=power?int.Parse(pole.name.Substring(12)):0;
                if(power)poleShifts[idx]=delta;
                if(delta.sqrMagnitude<.001f)continue;
                string suffix=pole.name.Substring(pole.name.Length-2);
                foreach(var t in original.Where(t=>t.GetComponent<Renderer>() &&
                    (power?(t.name.StartsWith("UtilityPole_")&&t.name.Split('_').Contains(suffix)):
                    pole.name=="Inland_LampPole"?(t.name.StartsWith("Inland_Lamp")||t.name=="Inland_AlleyLight")&&!t.name.Contains("."):
                    t.name.StartsWith("CoastStreetLamp_") && t.name.EndsWith(suffix)))){
                    t.position+=delta;Record(t);
                }
            }
            var lines=T("VillageOverheadLines");var lf=lines.GetComponent<MeshFilter>();var lm=Object.Instantiate(lf.sharedMesh);
            var lv=lm.vertices;float[] nodes={18.5f,8.5f,-14.5f,-25.5f};
            for(int i=0;i<lv.Length;i++){
                var p=lines.TransformPoint(lv[i]);if(p.z> -16)continue;
                int n=0;while(n<2&&p.x<nodes[n+1])n++;
                poleShifts.TryGetValue(n,out var a);poleShifts.TryGetValue(n+1,out var b);
                lv[i]+=lines.InverseTransformVector(Vector3.Lerp(a,b,Mathf.InverseLerp(nodes[n],nodes[n+1],p.x)));
            }
            lm.vertices=lv;lm.RecalculateBounds();lf.sharedMesh=SaveBlockMesh(lm,"CoastalServiceSpans");Record(lf);
            FinishHouseJoints();FinishDeskSurfaces();FitRouteTraffic(weather,rd);ShapeHorizon(weather);FitHarborWalk();Sync(weather);
            return true;
        }
    }
}
