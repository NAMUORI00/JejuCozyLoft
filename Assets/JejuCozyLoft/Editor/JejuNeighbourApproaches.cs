using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void SeatOlleRoad(Func<float,float,float> grade)
        {
            var lane=T("Jeju_Olle_CobbleLane");
            var filter=lane.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(filter.sharedMesh);
            var verts=mesh.vertices.ToList(); var uv=mesh.uv.ToList();
            var faces=mesh.triangles.ToList();
            var edges=new Dictionary<(Vector3,Vector3),(int a,int b)>();
            var worldNormal=lane.localToWorldMatrix.inverse.transpose;
            void Edge(int a,int b) {
                if(!edges.Remove((verts[b],verts[a]))) edges[(verts[a],verts[b])]=(a,b);
            }
            for(int i=0;i<faces.Count;i+=3) {
                int a=faces[i],b=faces[i+1],c=faces[i+2];
                if(worldNormal.MultiplyVector(Vector3.Cross(verts[b]-verts[a],verts[c]-verts[a])).y<0){
                    faces[i+1]=c;faces[i+2]=b;(b,c)=(c,b);
                }
                Edge(a,b);Edge(b,c);Edge(c,a);
            }
            foreach(var e in edges.Values) {
                int start=verts.Count;
                foreach(int i in new[]{e.a,e.b}) {
                    var p=lane.TransformPoint(verts[i]);
                    float bottom=Mathf.Min(p.y-.055f,grade(p.x,p.z)-.04f);
                    verts.Add(verts[i]);uv.Add(uv[i]);
                    verts.Add(lane.InverseTransformPoint(V(p.x,bottom,p.z)));
                    uv.Add(uv[i]+Vector2.up*(p.y-bottom));
                }
                faces.AddRange(new[]{start+2,start,start+1,start+2,start+1,start+3});
            }
            mesh.SetVertices(verts); mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();
            filter.sharedMesh=SaveBlockMesh(mesh,"SeatedOlleLane");Record(filter);
            var collider=lane.GetComponent<MeshCollider>();
            if(collider){collider.sharedMesh=filter.sharedMesh;Record(collider);}
        }

        static void ClearPassageStones(GroundPatch paths)
        {
            var wall=T("Village_AlleyStoneWalls");
            var filter=wall.GetComponent<MeshFilter>();var mesh=Object.Instantiate(filter.sharedMesh);
            var v=mesh.vertices.Select(wall.TransformPoint).ToArray();var tris=mesh.triangles;
            var parent=Enumerable.Range(0,v.Length).ToArray();
            int RootOf(int i) { while(parent[i]!=i){parent[i]=parent[parent[i]]; i=parent[i];}return i; }
            var welded=new Dictionary<Vector3Int,int>();
            for(int i=0;i<v.Length;i++) {
                var key=Vector3Int.RoundToInt(v[i]*10000f);
                if(welded.TryGetValue(key,out int other))parent[i]=other;else welded[key]=i;
            }
            for(int k=0;k<tris.Length;k+=3) {
                int a=RootOf(tris[k]);parent[RootOf(tris[k+1])]=a;parent[RootOf(tris[k+2])]=a;
            }
            var blocked=new HashSet<int>();
            for(int i=0;i<v.Length;i++)if(paths.Height(v[i].x,v[i].z,-100)>-90)blocked.Add(RootOf(i));
            if(blocked.Count==0){Object.DestroyImmediate(mesh);return;}
            for(int sub=0;sub<mesh.subMeshCount;sub++){
                var old=mesh.GetTriangles(sub);var kept=new List<int>();
                for(int k=0;k<old.Length;k+=3)if(!blocked.Contains(RootOf(old[k]))){
                    kept.Add(old[k]);kept.Add(old[k+1]);kept.Add(old[k+2]);
                }
                mesh.SetTriangles(kept,sub);
            }
            filter.sharedMesh=SaveBlockMesh(mesh,"OlleGateStones");Record(filter);
        }

        static bool GradeNeighbourApproaches()
        {
            if (root.Find("CoastalShopWalks")) return false;
            var ground = new GroundPatch(T("Jeju_Hillside_Terrain"));
            var upland = new GroundPatch(T("Inland_Hallasan"));
            float Grade(float x,float z) => upland.Height(x,z,ground.Height(x,z,-100));
            SeatOlleRoad(Grade);
            var road = new GroundPatch(T("Jeju_Olle_CobbleLane"));
            var apron = new GroundPatch(T("CoastalParkingAprons"));
            var group = New("CoastalShopWalks",Vector3.zero);
            var concrete = M("ResidentialConcrete");
            // The two old flat slabs were the aprons of previous shop layouts.
            Hide(T("Vista_Kit_CobbleLane"));
            // Find the actual boundary of the adjoining tarmac for each strip, across its width.
            Vector3 Edge(GroundPatch surface,Vector3 outer,Vector3 inner)
            {
                if (surface.Height(inner.x,inner.z,-100) < -90 || surface.Height(outer.x,outer.z,-100) > -90)
                    throw new InvalidOperationException("Missing paved edge at "+inner+" from "+outer);
                for(int i=0;i<20;i++){
                    var mid=(inner+outer)*.5f;
                    if(surface.Height(mid.x,mid.z,-100)>-90)inner=mid;else outer=mid;
                }
                inner.y=surface.Height(inner.x,inner.z,-100);
                return inner;
            }
            void Walk(Func<float,Vector3> first,Func<float,Vector3> last,Vector3 bend)
            {
                // rows are shared across surface and buried shoulders, leaving no daylight under the edge.
                var rows=new Vector3[9,33];
                var from=Enumerable.Range(0,9).Select(i=>first(i/8f)).ToArray();
                var to=Enumerable.Range(0,9).Select(i=>last(i/8f)).ToArray();
                for(int i=0;i<=8;i++)for(int j=0;j<=32;j++){
                    float v=j/32f;var a=from[i];var b=to[i];var p=Vector3.Lerp(a,b,v)+bend*(4*v*(1-v));
                    float da=a.y-Grade(a.x,a.z),db=b.y-Grade(b.x,b.z);
                    p.y=Grade(p.x,p.z)+.018f+(da-.018f)*Mathf.Pow(1-v,5)+(db-.018f)*Mathf.Pow(v,5);
                    rows[i,j]=p;
                }
                var top=CampSurface(8,32,(u,v)=>rows[Mathf.RoundToInt(u*8),Mathf.RoundToInt(v*32)]);
                if(top.normals[0].y<0)ArrayReverseTriangles(top);
                top.uv=top.vertices.Select(p=>new Vector2(p.x,p.z)*.66f).ToArray();top.RecalculateNormals();top.RecalculateTangents();
                CampPart(group,"Broom-finished path",top,concrete);
                foreach(int edge in new[]{0,8}){
                    var side=CampSurface(1,32,(u,v)=>{
                        var p=rows[edge,Mathf.RoundToInt(v*32)];
                        p.y=Mathf.Lerp(p.y,Mathf.Min(p.y-.055f,Grade(p.x,p.z)-.035f),u);return p;
                    },true);
                    CampPart(group,"Buried edge",side,concrete);
                }
            }
            var front=T("DongbaekShopfront");
            Walk(u=>Edge(road,V(9.6f+u*1.39f,0,-18.7f),V(9.6f+u*1.39f,0,-16)),
                u=>front.TransformPoint(V(Mathf.Lerp(-.56f,.56f,u),.007f,2.170f)),V(-.27f,0,0));
            Walk(u=>Edge(road,V(-8.5f+u*1.42f,0,-23),V(-8.5f+u*1.42f,0,-26)),
                u=>Edge(apron,V(-11.5f,0,-20.9f+u*1.65f),V(-14,0,-20.9f+u*1.65f)),V(-.62f,0,-.23f));
            var porch=T("JejuModVilla_Deck_0").GetComponent<Renderer>().bounds;
            Walk(u=>Edge(road,V(8.9f+u*1.12f,0,-12),V(8.9f+u*1.12f,0,-16)),
                u=>V(Mathf.Lerp(12.963f,13.236f,u),porch.max.y-.105f,Mathf.Lerp(-12.340f,-13.407f,u)),V(.16f,0,.55f));
            BakeDetailGroup(group);
            ClearPassageStones(new GroundPatch(group));
            var support=New("VillageDoorFoundations",Vector3.zero);
            void Foundation(float x0,float x1,float z0,float z1,float top){
                float bottom=10;
                for(int i=0;i<=6;i++)for(int j=0;j<=6;j++)
                    bottom=Mathf.Min(bottom,Grade(Mathf.Lerp(x0,x1,i/6f),Mathf.Lerp(z0,z1,j/6f))-.06f);
                if(bottom>=top)return;
                Detail(support,"Footing",V((x0+x1)/2,(top+bottom)/2,(z0+z1)/2),V(x1-x0,top-bottom,z1-z0),M("CourtyardSlate"));
            }
            // The two front-door landings have narrow trim around the structural concrete.
            Foundation(5.735f,13.465f,14.195f,20.105f,-.279f);
            Foundation(-10.314f,-3.486f,12.045f,17.255f,-.279f);
            Foundation(11.893f,13.281f,13.620f,14.198f,-.169f);
            Foundation(12.134f,13.586f,13.574f,14.185f,-.114f);
            Foundation(-4.961f,-3.573f,11.471f,12.043f,-.169f);
            for(int i=0;i<2;i++){
                string suffix=i==0?"":".001";
                var bin=T("Inland_Bin"+suffix);var b=bin.GetComponent<Renderer>().bounds;
                var shift=Vector3.up*(Grade(b.center.x,b.center.z)-.006f-b.min.y);
                foreach(var part in new[]{bin,T("Inland_BinLid"+suffix)}){part.position+=shift;Record(part);}
            }
            BakeDetailGroup(support);
            // Meadow cards span sloping ground. Seat each root vertex at its own sample and
            // translate the tips with the clump, keeping its growth direction and wind weights.
            foreach(var t in original.Where(t=>t && t.name.StartsWith("SideMeadow") && t.GetComponent<MeshFilter>())){
                var mf=t.GetComponent<MeshFilter>();var mesh=Object.Instantiate(mf.sharedMesh);var v=mesh.vertices;
                for(int i=0;i+6<v.Length;i+=7){
                    float min=10;for(int k=0;k<7;k++)min=Mathf.Min(min,t.TransformPoint(v[i+k]).y);
                    var low=Enumerable.Range(i,7).Select(k=>t.TransformPoint(v[k])).Where(p=>p.y<min+.025f).ToArray();
                    float offset=low.Average(p=>Grade(p.x,p.z)-p.y)-.015f;
                    for(int k=0;k<7;k++){var p=t.TransformPoint(v[i+k]);p.y=p.y<min+.025f?Grade(p.x,p.z)-.015f:p.y+offset;v[i+k]=t.InverseTransformPoint(p);}
                }
                mesh.vertices=v;mesh.RecalculateBounds();mesh.RecalculateNormals();mf.sharedMesh=SaveBlockMesh(mesh,t.name+"Rooted");Record(mf);
            }
            return true;
        }
    }
}
