using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void BuildCoastalDrive(JejuTimeWeatherController wx,GroundPatch terrain)
        {
            // The two return bends meet the existing side lanes, leaving the pier and shop approach open.
            Vector3[] keys={
                V(-44.8f,-1.73f,-16),V(-44.38f,-2.36f,-21),V(-43.6f,-2.86f,-25.8f),
                V(-40.2f,-3.06f,-29.97f),V(-34.2f,-3.31f,-30.85f),V(-29.1f,-3.63f,-31.75f),
                V(-24.1f,-4.23f,-35.95f),V(-19.4f,-4.58f,-38.03f),V(-14.6f,-4.62f,-37.26f),
                V(-8.4f,-4.51f,-35.27f),V(-1.5f,-4.57f,-34.72f),V(5,-4.53f,-35.27f),
                V(10,-4.58f,-36.92f),V(15.4f,-4.55f,-37.52f),V(20.5f,-4.36f,-36.73f),
                V(26.6f,-3.74f,-32.55f),V(31.8f,-3.33f,-30.84f),V(38.1f,-3.07f,-30.62f),
                V(42.91f,-2.77f,-27.55f),V(44.88f,-2.14f,-22.36f),V(44.60f,-1.51f,-16)};
            var run=new List<Vector3>();
            for(int n=1;n<keys.Length;n++)
            {
                var a=keys[Mathf.Max(n-2,0)];var b=keys[n-1];var c=keys[n];var d=keys[Mathf.Min(n+1,keys.Length-1)];
                for(int j=0;j<12;j++)
                {
                    float t=j/12f;
                    run.Add(.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*(b-c)+d-a)*t*t*t));
                }
            }
            run.Add(keys.Last());
            var p=IslandDrive.Even(run.ToArray(),out _);
            for(int j=0;j<p.Length;j++)
            {
                float edge=Mathf.Abs(p[j].x);
                if(p[j].x<-40)p[j].y+=.142f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-27,-22.8f,p[j].z));
                p[j].y+=.34f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-21,-15,p[j].z));
                p[j].y+=.095f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(18,29,edge));
            }
            foreach(var id in new[]{"Jeju_Hill_Shrubs","Vista_Kit_FoliageGreen","Jeju_Reed_Cards",
                "Vista_Kit_WoodDark","Vista_Kit_OrangeAccent","Vista_Kit_JejuBasalt","Vista_Kit_CeramicWhite"})
            {
                var hedge=T(id);
                float clearance=id.Contains("Shrubs")||id.Contains("Reed")||id.Contains("Foliage")?4.08f:2.58f;
                var f=hedge.GetComponent<MeshFilter>();
                var shape=Object.Instantiate(f.sharedMesh);
                var v=shape.vertices;var ix=shape.triangles;
                int[] link=Enumerable.Range(0,v.Length).ToArray();
                int Find(int i){while(link[i]!=i){link[i]=link[link[i]];i=link[i];}return i;}
                var joined=new Dictionary<Vector3,int>();
                for(int j=0;j<v.Length;j++)if(joined.TryGetValue(v[j],out int q))link[j]=Find(q);else joined.Add(v[j],j);
                for(int j=0;j<ix.Length;j+=3){
                    int head=Find(ix[j]);link[Find(ix[j+1])]=head;link[Find(ix[j+2])]=head;
                }
                var cut=new HashSet<int>();
                for(int j=0;j<v.Length;j++){
                    var b=hedge.TransformPoint(v[j]);
                    if(b.z<-14 && p.Any(k=>(b.x-k.x)*(b.x-k.x)+(b.z-k.z)*(b.z-k.z)<clearance*clearance && b.y>k.y-.11f && b.y<k.y+2.55f))cut.Add(Find(j));
                }
                for(int j=0;j<shape.subMeshCount;j++){
                    int[] part=shape.GetTriangles(j);
                    shape.SetTriangles(part.Where(k=>!cut.Contains(Find(k))).ToArray(),j,false);
                }
                f.sharedMesh=SaveBlockMesh(shape,id+"_clearance");Record(f);
                UnityEditor.AssetDatabase.SaveAssetIfDirty(f.sharedMesh);
            }
            IslandDrive.Build(wx,root,F,T("CoastCasper").GetComponent<MeshFilter>().sharedMesh,p,false);
            // Retain the narrow access road from the hill. Replace the buried waterfront strip.
            var old=T("Jeju_Olle_CobbleLane");
            RemoveDetailFaces(old,"OlleHillAccess",(a,b,c)=>Mathf.Max(a.z,b.z,c.z)<-29.15f);
            var meshCol=old.GetComponent<MeshCollider>();
            if(meshCol){meshCol.sharedMesh=old.GetComponent<MeshFilter>().sharedMesh;Record(meshCol);}
            var rail=New("Gamsu seawall",Vector3.zero);
            var steel=M("SpringSatinAlloy");var stone=M("SpringBasalt");
            Vector3 Point(int i,float x,float y)=>p[i]+IslandDrive.Inland(p,i)*x+Vector3.up*y;
            for(int i=0;i+2<p.Length;i+=2)
            {
                int j=i+2;
                if(Mathf.Abs(p[i].x)>40 || Mathf.Abs(p[i].x)<27 ||
                    (Mathf.Abs(p[i].x)>28 && Mathf.Abs(p[i].x)<37))continue;
                Beam(rail,Point(i,-3.79f,.16f),Point(j,-3.79f,.16f),.24f,.20f,stone);
                Beam(rail,Point(i,-3.79f,.16f),Point(i,-3.79f,.98f),.053f,.058f,steel);
                foreach(float h in new[]{.42f,.64f,.95f})
                    Beam(rail,Point(i,-3.79f,h),Point(j,-3.79f,h),h>.9f?.05f:.024f,h>.9f?.05f:.024f,steel);
            }
            BuildBeachWalk(p,rail,steel,stone);
            foreach(string name in new[]{"JejuDoljip_Fnd_8","JejuPen_Fnd_3"})
            {
                var b=T(name).GetComponent<Renderer>().bounds;
                Detail(rail,"Basalt footing",V(b.center.x,b.max.y-1.55f,b.center.z),
                    V(b.size.x+.26f,3.04f,b.size.z+.19f),stone);
            }
            BakeDetailGroup(rail);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(rail.GetComponent<MeshFilter>().sharedMesh);
            rail.gameObject.AddComponent<MeshCollider>().sharedMesh=rail.GetComponent<MeshFilter>().sharedMesh;
            float[] sites={25.3f,16.7f,4.1f,-10.3f,-22.9f,-32.8f};
            for(int j=0;j<sites.Length;j++)
            {
                string suffix="_"+j.ToString("00");
                var b=T("CoastStreetLamp_Base"+suffix).GetComponent<Renderer>().bounds;
                int i=Enumerable.Range(0,p.Length).OrderBy(k=>Mathf.Abs(p[k].x-sites[j])).First();
                var delta=Point(i,2.86f,.068f)-V(b.center.x,b.min.y,b.center.z);
                foreach(var part in original.Where(t=>t&&t.name.StartsWith("CoastStreetLamp_")&&t.name.EndsWith(suffix)))
                {part.position+=delta;Record(part);}
            }
            // The low gravel shoulders at the ends of the return bends need clear sight lines.
            foreach(var t in original.Where(t=>t && t.name.StartsWith("CC0_PhotoGrass_")))
            {
                var r=t.GetComponent<Renderer>();if(!r)continue;
                var v=r.bounds.center;
                if(p.Any(q=>Mathf.Abs(v.x-q.x)<2.4f && Mathf.Abs(v.z-q.z)<2.4f))Hide(t);
            }
        }
    }
}
