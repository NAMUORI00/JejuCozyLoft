using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        // Survey the actual projected road and roof triangles. A bounding box alone also covers the
        // garden inside a bent road or the fields between several houses in a batched mesh.
        sealed class PlantingExclusions
        {
            const int Columns=640, Rows=500;
            const float Left=-80, South=-55, Cell=.25f;
            readonly bool[,] taken=new bool[Columns,Rows];
            int X(float x)=>Mathf.Clamp(Mathf.FloorToInt((x-Left)/Cell),0,Columns-1);
            int Z(float z)=>Mathf.Clamp(Mathf.FloorToInt((z-South)/Cell),0,Rows-1);
            public void Mark(Bounds b){
                for(int x=X(b.min.x);x<=X(b.max.x);x++) for(int z=Z(b.min.z);z<=Z(b.max.z);z++) taken[x,z]=true;
            }
            public bool Overlaps(Bounds b,float margin){
                if(b.max.x<Left||b.min.x>Left+Columns*Cell||b.max.z<South||b.min.z>South+Rows*Cell)return false;
                for(int x=X(b.min.x-margin);x<=X(b.max.x+margin);x++)
                    for(int z=Z(b.min.z-margin);z<=Z(b.max.z+margin);z++) if(taken[x,z])return true;
                return false;
            }
            public void Project(MeshFilter mf,int sub){
                var vs=mf.sharedMesh.vertices;var tr=mf.sharedMesh.GetTriangles(sub);
                for(int i=0;i<vs.Length;i++)vs[i]=mf.transform.TransformPoint(vs[i]);
                for(int k=0;k<tr.Length;k+=3){
                    Vector3 a=vs[tr[k]],u=vs[tr[k+1]]-a,v=vs[tr[k+2]]-a;
                    float det=u.x*v.z-u.z*v.x;if(Mathf.Abs(det)<.0001f)continue;
                    int x0=X(a.x+Mathf.Min(0,u.x,v.x)),x1=X(a.x+Mathf.Max(0,u.x,v.x));
                    int z0=Z(a.z+Mathf.Min(0,u.z,v.z)),z1=Z(a.z+Mathf.Max(0,u.z,v.z));
                    for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){
                        float dx=Left+(x+.5f)*Cell-a.x,dz=South+(z+.5f)*Cell-a.z;
                        float s=(dx*v.z-dz*v.x)/det,t=(u.x*dz-u.z*dx)/det;
                        if(s>=0&&t>=0&&s+t<=1)taken[x,z]=true;
                    }
                }
            }
        }
        internal static bool FitExteriorServices(Scene scene)
        {
            var ts=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            root=ts.Single(t=>t.name=="GuestHouseFixtures");
            bool frontageAdded=!root.Find("LanesideStoneWorkshop");
            if(frontageAdded){
                foreach(var name in new[]{"LanesideStoneWorkshop","LanesideGardenHouse","LanesideClayStudio"})
                    SpringPrefab(name,name,Vector3.zero);
                Skin(ts.Single(t=>t.name=="Inland_CourtyardHouse_PlasterWall"),M("DistrictLimeRender"));
                Skin(ts.Single(t=>t.name=="Inland_Studio_PlasterWall"),M("VillaClayBrick"));
            }
            if(root.Find("CourtyardServiceCondenser"))return frontageAdded;
            Transform Find(string name)=>ts.First(t=>t.name==name);
            foreach(var t in ts.Where(t=>t.name=="CC0_Exterior_AC_Unit"||t.name=="CondenserFoundation"||t.name=="CondenserFoot"||
                t.name=="LivingACLineCover"||t.name=="LivingACLineDrop"||t.name=="LivingACInsulatedLine"))Hide(t);
            var ac=SpringPrefab("WallCondenser","CourtyardServiceCondenser",Vector3.zero);
            var renderer=ac.GetComponent<Renderer>();renderer.allowOcclusionWhenDynamic=false;Record(renderer);
            var body=ac.gameObject.AddComponent<BoxCollider>();body.center=V(-2.91f,1.29f,3.24f);body.size=V(1.028f,.786f,.396f);
            var enclosure=M("SpringEnclosure");
            Shape("ACServiceHeader",V(-1.75f,3.12f,2.965f),V(1.33f,.065f,.058f),enclosure);
            Shape("ACServiceRiser",V(-2.389f,2.107f,2.965f),V(.071f,2.021f,.058f),enclosure);
            for(int i=0;i<2;i++){
                float y=1.08f+i*.045f,z=3.14f+i*.035f;
                SpringRod("ACServiceInsulation",V(-2.389f,y,2.96f),V(-2.389f,y,z),.025f,enclosure);
            }
            var gate=ts.Where(t=>t.name.StartsWith("Court_GatePier")||t.name.StartsWith("Court_Jeongnang_Rail")).ToArray();
            foreach(var t in gate){t.position+=Vector3.back*.48f;Record(t);}
            foreach(float x in new[]{2.02f,3.54f})
                Shape("RecessedGateReturn",V(x,.223f,6.90f),V(.25f,.747f,.54f),M("Inland_Basalt"),true);
            var gateStop=New("RecessedGateStop",V(2.787f,2.25f,6.62f)).gameObject.AddComponent<BoxCollider>();gateStop.size=V(1.67f,5.4f,.15f);
            var grid=new PlantingExclusions();
            foreach(var t in ts){
                var mf=t.GetComponent<MeshFilter>();var r=t.GetComponent<MeshRenderer>();if(!r||!r.enabled||!t.gameObject.activeInHierarchy||!mf||!mf.sharedMesh)continue;
                var n=t.name.ToLowerInvariant();var b=r.bounds;
                if(n=="solarcarport"||n=="coastalspringcourt"||n=="busshelter"||n=="service drive"||n=="servicedrive"||
                   n=="courtyardservicecondenser"||n=="housespark2016"||n=="lanespark2016"||n=="sportageinbay"){
                    b.Expand(new Vector3(.6f,0,.6f));grid.Mark(b);continue;
                }
                if(n=="roof"||t.parent?.name=="CourtyardAnnex" && n=="roofsheet" || (n.Contains("roof")&&!n.Contains("rooflight"))){
                    if(b.size.x<25&&b.size.z<24&&b.center.y<15)grid.Mark(b);continue;
                }
                var mats=r.sharedMaterials;
                for(int sub=0;sub<mats.Length&&sub<mf.sharedMesh.subMeshCount;sub++){
                    string m=mats[sub]?mats[sub].name:"";
                    if(m=="ScannedLane"||m=="ScannedRoad"||m=="ScannedPavement"||m.StartsWith("Mat_RoofTile"))grid.Project(mf,sub);
                }
            }
            grid.Mark(new Bounds(V(.72f,0,4.73f),V(2.75f,1,3.91f)));
            grid.Mark(new Bounds(V(10.67f,0,4.67f),V(4.8f,1,6.7f)));
            grid.Mark(new Bounds(V(-14.11f,0,11.85f),V(8.1f,1,3.65f)));
            var land=new GroundPatch(Find("Jeju_Hillside_Terrain"));var hill=new GroundPatch(Find("Inland_Hallasan"));
            float Grade(float x,float z)=>Mathf.Max(land.Height(x,z,-100),hill.Height(x,z,-100));
            var garden = ts.Where(t => t.name.StartsWith("Inland_Planting") || t.name.StartsWith("Inland_GardenStake")).ToArray();
            if(garden.Length>0){
                Bounds bed=garden[0].GetComponent<Renderer>().bounds;
                foreach(var part in garden)bed.Encapsulate(part.GetComponent<Renderer>().bounds);
                if(grid.Overlaps(bed,.12f)){
                    bool placed=false;
                    for(int ring=1;ring<=14&&!placed;ring++)for(int k=0;k<24&&!placed;k++){
                        var d=V(Mathf.Cos(k*Mathf.PI/12)*ring,0,Mathf.Sin(k*Mathf.PI/12)*ring);
                        var patch=bed;patch.center+=d;
                        if(grid.Overlaps(patch,.3f))continue;
                        float grade=Grade(patch.center.x,patch.center.z);if(grade< -2)continue;
                        d.y=grade-bed.min.y;foreach(var part in garden){part.position+=d;Record(part);}
                        grid.Mark(patch);placed=true;
                    }
                }
            }
            var shifts=new List<KeyValuePair<Bounds,Vector3>>();int moved=0,removed=0;
            foreach(var t in ts.Where(t=>t.gameObject.activeInHierarchy&&(t.name.StartsWith("JejuGardenTree_")||t.name.StartsWith("Inland_Evergreen")||
                        t.name.StartsWith("CC0_CoastalPine_")||t.name=="Inland_CoastalPine"||t.name=="Inland_GardenPine")).OrderBy(t=>t.name)){
                var r=t.GetComponent<Renderer>();if(!r)continue;
                var old=r.bounds;if(!grid.Overlaps(old,.15f))continue;
                bool found=false;
                for(int ring=1;ring<=11&&!found;ring++){
                    for(int k=0;k<24&&!found;k++){
                        float angle=(k+.41f*ring)*Mathf.PI/12;Vector3 d=V(Mathf.Cos(angle)*ring*1.4f,0,Mathf.Sin(angle)*ring*1.4f);
                        var candidate=old;candidate.center+=d;
                        if(grid.Overlaps(candidate,.27f))continue;
                        if(candidate.min.x<8.6f&&candidate.max.x> -6.3f&&candidate.min.z<7.5f&&candidate.max.z> -5.3f)continue;
                        float grade=Grade(candidate.center.x,candidate.center.z);if(grade< -5.7f)continue;
                        d.y=grade-old.min.y-.025f;t.position+=d;Record(t);grid.Mark(candidate);found=true;moved++;
                        if(t.name.StartsWith("JejuGardenTree_")&&!t.name.EndsWith("Understory"))shifts.Add(new KeyValuePair<Bounds,Vector3>(old,d));
                    }
                }
                if(!found){Hide(t);removed++;}
            }
            int removedGroups=0;
            foreach(var t in ts.Where(t=>t.gameObject.activeInHierarchy)){
                string n=t.name;int stride=n=="CafeLaneSedges"?5:n.StartsWith("SideMeadow")?7:
                    n=="InlandGardenTrees"||n=="WestWindbreak"||n=="EastWindbreak"||n=="LaneCamelliaHedges"||n=="VillageShelterbelts"?8:0;
                if(stride==0 && n!="CoastalGardenCanopies")continue;
                var mf=t.GetComponent<MeshFilter>();if(!mf)continue;
                var src=mf.sharedMesh;var vs=src.vertices;var tri=src.triangles;
                var ids=Enumerable.Range(0,vs.Length).ToArray();
                int Owner(int i){while(ids[i]!=i){ids[i]=ids[ids[i]];i=ids[i];}return i;}
                if(stride>0){if(vs.Length%stride!=0)throw new Exception(n+" unexpected foliage topology");for(int i=0;i<vs.Length;i++)ids[i]=i/stride;}
                else{
                    for(int j=0;j<tri.Length;j+=3){int a=Owner(tri[j]);ids[Owner(tri[j+1])]=a;ids[Owner(tri[j+2])]=a;}
                    for(int i=0;i<ids.Length;i++)ids[i]=Owner(i);
                }
                var bounds=new Dictionary<int,Bounds>();
                for(int i=0;i<vs.Length;i++){int id=ids[i];var p=t.TransformPoint(vs[i]);if(!bounds.TryGetValue(id,out var b))b=new Bounds(p,Vector3.zero);else b.Encapsulate(p);bounds[id]=b;}
                var skip=new HashSet<int>();var delta=new Dictionary<int,Vector3>();
                foreach(var entry in bounds){
                    var b=entry.Value;
                    if(n=="CoastalGardenCanopies"){
                        foreach(var pair in shifts){var old=pair.Key;old.Expand(.45f);if(old.Contains(b.center)){delta[entry.Key]=t.InverseTransformVector(pair.Value);b.center+=pair.Value;break;}}
                        if(delta.ContainsKey(entry.Key))continue;
                    }
                    if(grid.Overlaps(b,.08f))skip.Add(entry.Key);
                }
                if(skip.Count==0 && delta.Count==0)continue;
                var copy=UnityEngine.Object.Instantiate(src);
                for(int i=0;i<vs.Length;i++)if(delta.TryGetValue(ids[i],out var d))vs[i]+=d;
                copy.vertices=vs;
                for(int s=0;s<src.subMeshCount;s++){
                    var ix=src.GetTriangles(s);var kept=new List<int>(ix.Length);
                    for(int i=0;i<ix.Length;i+=3)if(!skip.Contains(ids[ix[i]])){kept.Add(ix[i]);kept.Add(ix[i+1]);kept.Add(ix[i+2]);}
                    copy.SetTriangles(kept,s,false);
                }
                copy.RecalculateBounds();mf.sharedMesh=SaveBlockMesh(copy,"Clearance_"+n);Record(mf);removedGroups+=skip.Count;
            }
            Debug.Log("SITE_CLEARANCE moved="+moved+" excluded="+removed+" foliagePieces="+removedGroups);
            return true;
        }
    }
}

