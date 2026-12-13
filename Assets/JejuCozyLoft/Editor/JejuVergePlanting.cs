using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    sealed class RoadGarden
    {
        static readonly Vector3 up=Vector3.up;
        readonly VillageStreet street=new VillageStreet();
        readonly GableWalk garden=new GableWalk();
        readonly GroundPatch slope=new GroundPatch(StreetMesh("Jeju_Hillside_Terrain").transform);
        readonly GroundPatch hill=new GroundPatch(StreetMesh("Inland_Hallasan").transform);
        float Ground(Vector3 p)=>Max(slope.Height(p.x,p.z,-100),hill.Height(p.x,p.z,-100));
        static Vector3 Flat(Vector3 p)=>VillageStreet.Flat(p);
        static Vector3 At(Vector3[] line,float t)=>VillageStreet.At(line,t);
        static float Nearest(Vector3[] line,Vector3 p)=>VillageStreet.Nearest(line,p);
        static Vector3 Out(Vector3[] line,int k,int sign=1)=>Vector3.Cross(VillageStreet.Along(line,k),up)*sign;

        // Test the entire crossed card (or a complete flower at a sill), not
        // just its centre. A broad tree can span the path with all four
        // corners outside the white box drawn by Unity.
        int ClearCluster(string label,bool small)
        {
            var mf=StreetMesh(label);
            var f=mf.sharedMesh;
            var v=InStreet(label);
            var active=new HashSet<int>(f.triangles);
            if(f.subMeshCount!=1||v.Length%4!=0)throw new Exception("Cluster packing "+label);
            var exclude=new HashSet<int>();
            int treated=0;
            for(int k=0;k<v.Length;)
            {
                var p=Vector3.zero;
                for(int j=0;j<4;j++)p+=v[k+j]*.25f;
                int end=k+4;
                if(!small)while(end<v.Length)
                {
                    var m=(v[end]+v[end+1]+v[end+2]+v[end+3])*.25f;
                    if(Abs(m.y-p.y)>.012f||Flat(m-p).sqrMagnitude>.101f)break;
                    end+=4;
                }
                if(active.Contains(k)||active.Contains(k+1)||active.Contains(k+2)||active.Contains(k+3))
                {
                    if(Abs(p.x)<54&&p.z<41&&p.z> -24)
                    {
                        Vector3[] line=street.rail;
                        int sign=1;
                        if(p.z>29)line=street.north;
                        else if(p.z>19){line=street.south;sign=-1;}
                        var t=Nearest(line,p);
                        if(line==street.rail || t>=33&&t<=66)
                        {
                            var a=At(line,t);
                            var normal=Out(line,RoundToInt(t),sign);
                            float depth=Vector3.Dot(p-a,normal),radius=0,lowest=100,highest=-100;
                            for(int j=k;j<end;j++)
                            {
                                radius=Max(radius,Abs(Vector3.Dot(v[j]-p,normal)));
                                lowest=Min(lowest,v[j].y);
                                highest=Max(highest,v[j].y);
                            }
                            float wanted=small?.093f:.38f;
                            float retreat=wanted+radius-depth;
                            if(retreat>0&&depth+radius> -2.3f&&lowest<a.y+2.54f&&highest>a.y-.12f&&
                                Flat(a-p).magnitude<radius+2.89f)
                            {
                                // Recess only land-side patches. Road-side
                                // remnants are removed in whole pairs.
                                if(!small && (depth<.08f || retreat>1.49f))
                                    for(int j=k;j<end;j++)exclude.Add(j);
                                else
                                {
                                    Vector3 delta=normal*retreat;
                                    if(!small)
                                    {
                                        float y=Ground(p+delta);
                                        if(y> -50)delta.y=y-.072f-lowest;
                                    }
                                    for(int j=k;j<end;j++)v[j]+=delta;
                                }
                                treated++;
                            }
                        }
                    }
                }
                k=end;
            }
            if(treated==0)return 0;
            var mesh=WithoutParts(f,(s,a,b,c)=>exclude.Contains(a)||exclude.Contains(b)||exclude.Contains(c));
            mesh.vertices=v.Select(mf.transform.InverseTransformPoint).ToArray();
            mesh.RecalculateBounds();var box=mesh.bounds;box.Expand(.34f);mesh.bounds=box;
            BindRefit(mf,RefitMesh(mesh,"Sheltered "+label));
            Debug.Log("OLLE_RECESS "+label+" patches "+treated+" removed "+exclude.Count/4);
            return treated;
        }

        void Arbor(Vector3 p,Vector3 dir,float radius,int seed)
        {
            var u=Vector3.Cross(up,dir);
            var stone=garden.stone;
            // Match each bed to terrain down to the toe, with sloping
            // masonry below the lip and a single recessed earth surface.
            const int count=12;
            Vector3 R(int j,float rad,float y)
            {
                float a=j*2*PI/count;
                return p+u*(Cos(a)*rad*1.141f)+dir*(Sin(a)*rad)+up*y;
            }
            for(int j=0;j<count;j++)
            {
                var normal=R(j,1,0)-p;
                var a=R(j,radius,.035f);var b=R(j+1,radius,.035f);
                var c=R(j+1,radius-.012f,.064f);var d=R(j,radius-.012f,.064f);
                var h=R(j,radius-.074f,.064f);var k=R(j+1,radius-.074f,.064f);
                stone.Quad(a-up*.714f,b-up*.714f,b,a,normal,garden.baseRock);
                stone.Quad(a,b,c,d,normal,garden.ash);
                stone.Quad(d,c,k,h,up,garden.coping);
                stone.Quad(h,k,k-up*.042f,h-up*.042f,-normal,garden.lava);
                stone.Quad(h-up*.042f,k-up*.042f,R(j+1,.016f,.019f),R(j,.016f,.019f),up,garden.peat);
                if((j+seed)%3==0)
                    garden.Grass(R(j,.55f*radius,.006f),.124f+.036f*Sin(j),seed+j);
            }
        }

        // Grow the trunks up to their crowns and train the lowest branches
        // inland. The same pruned mesh is instanced at all close verges.
        void Pines()
        {
            var pines=O.FindObjectsOfType<MeshFilter>().Where(t=>t.name=="Street pine").OrderBy(t=>t.transform.position.x).ToArray();
            if(pines.Length!=19 || pines.Any(t=>t.sharedMesh!=pines[0].sharedMesh))
                throw new Exception("Review the avenue");
            var source=pines[0].sharedMesh;
            var pruned=O.Instantiate(source);
            var verts=pruned.vertices;
            for(int j=0;j<verts.Length;j++)
            {
                var q=verts[j];
                float h=SmoothStep(0,1,InverseLerp(2.94f,4.01f,q.y));
                float lim=.468f+1.72f*h;
                if(q.z>lim)q.z=lim+.088f*(q.z-lim);
                q.y+=.42f*SmoothStep(0,1,InverseLerp(.25f,1.82f,q.y));
                verts[j]=q;
            }
            pruned.vertices=verts;pruned.RecalculateBounds();
            pruned=RefitMesh(pruned,"Avenue pine raised skirt");
            int tested=0;
            for(int i=0;i<pines.Length;i++)
            {
                var f=pines[i];var t=f.transform;
                var ctr=f.GetComponent<Renderer>().bounds.center;
                bool upper=ctr.z>29,lower=ctr.z>19&&!upper;
                Vector3[] line=upper?street.north:lower?street.south:street.rail;
                int k=RoundToInt(Nearest(line,ctr));
                var dir=Out(line,k,lower?-1:1);
                var from=line[k];
                bool close=(!upper||k>=33&&k<=65);
                var radius=upper?.358f:lower?.378f:.427f;
                var target=from+dir*(upper?.575f:lower?.556f:.817f);
                if(upper&&k==42)target-=VillageStreet.Along(line,k)*1.117f;
                if(lower&&k==40)target+=VillageStreet.Along(line,k)*.688f;
                if(lower&&k==63)target-=VillageStreet.Along(line,k)*.986f;
                if(lower&&k==58)target-=VillageStreet.Along(line,k)*.67f;
                target.y=Max(from.y+.009f,Ground(target)+.061f);
                if(close)
                {
                    BindRefit(f,pruned);
                    t.rotation=Quaternion.LookRotation(-dir,up)*Quaternion.Euler(0,Sin(i*1.73f)*5.5f,0);
                    t.localScale=Vector3.one*(.815f+.065f*Sin(i*4.65f));
                }
                t.position=target;
                var b=f.GetComponent<MeshRenderer>().bounds;
                t.position+=up*(target.y-.164f-b.min.y);
                Record(t);
                var lod=t.GetComponent<LODGroup>();if(lod){lod.RecalculateBounds();Record(lod);}
                Arbor(target,dir,radius,i);
                if(close)
                {
                    float gap=100;
                    foreach(var pt in verts)
                    {
                        var a=t.TransformPoint(pt);
                        if(a.y-from.y>2.35f)continue;
                        gap=Min(gap,Vector3.Dot(dir,a-from));
                    }
                    if(gap<-.01f)throw new Exception("Pine at "+target+" reaches "+gap);
                    tested++;
                }
            }
            Debug.Log("OLLE_PINES grounded "+pines.Length+" checked "+tested);
        }
        void OldEdging()
        {
            var detail=StreetMesh("Basalt verges and lamps");
            var f=detail.sharedMesh;var v=InStreet(detail.name);var c=f.colors;
            int beds=0,blocks=0;
            var m=WithoutParts(f,(slot,a,b,d)=>{
                int tag=RoundToInt(c[a].r*16);
                if(tag==12){beds++;return true;}
                if(tag!=7)return false;
                var p=(v[a]+v[b]+v[d])/3;
                if(p.z<14.63f && p.z> -16.8f)
                {
                    float d2=Flat(p-At(street.rail,Nearest(street.rail,p))).sqrMagnitude;
                    if(d2>.94f && !(p.x>22&&p.x<35&&d2<2.96f))return false;
                    blocks++;return true;
                }
                if(p.z>18&&p.z<28&&Abs(p.x)<26.48f)
                {
                    if(Flat(p-At(street.south,Nearest(street.south,p))).sqrMagnitude>.83f)return false;
                    // Leave transverse end walls and the spur's two gateposts intact.
                    if(p.x>1.48f&&p.x<6.49f)return false;
                    blocks++;return true;
                }
                return false;
            });
            if(beds<114||blocks<350)throw new Exception("Verify original verge groups "+beds+" "+blocks);
            BindRefit(detail,RefitMesh(m,"Lamp stems and lane returns"));
        }

        void FenceLine(Vector3[] line,int start,int end,int sign,float h0,float h1,float width=.246f,Func<int,float> profile=null)
        {
            var p=new List<Vector3>();var n=new List<Vector3>();var h=new List<float>();
            for(int j=start;j<=end;j++)
            {
                var d=Out(line,j,sign);
                if(line==street.rail&&(j==0||j==107))
                    d=garden.Sea(j==0?0:172);
                p.Add(line[j]);n.Add(d);
                h.Add((profile==null?SmoothStep(h0,h1,(j-start)/(float)(end-start)):profile(j))+.034f*Sin(1.52f*j));
            }
            garden.Wall(p.ToArray(),n.ToArray(),h.ToArray(),width,1.45f);
        }

        void Verge()
        {
            var line=street.rail;
            FenceLine(line,0,19,1,.51f,.39f,.246f,k=>k<14?SmoothStep(.512f,.47f,k/14f):
                k<17?SmoothStep(.47f,.201f,(k-14)/3f):SmoothStep(.201f,.39f,(k-17)/2f));
            FenceLine(line,34,40,1,.358f,.286f);
            FenceLine(line,51,55,1,.285f,.302f);
            FenceLine(line,71,82,1,.329f,.399f);
            FenceLine(line,86,107,1,.33f,.512f,.246f,k=>k<90?SmoothStep(.33f,.47f,(k-86)/4f):SmoothStep(.47f,.512f,(k-90)/17f));
            foreach(float x in new[]{-42,-31,-18,19,32,42})
            {
                var idx=Enumerable.Range(0,108).OrderBy(k=>Abs((street.curb[k].x+line[k].x)*.5f-x)).First();
                var p=line[idx]+(line[idx]-street.curb[idx]).normalized*.18f;
                garden.stone.Stud(p-up*.436f,p+up*.419f,.155f,.125f,garden.baseRock);
                garden.stone.Stud(p+up*.4f,p+up*.467f,.13f,.108f,garden.coping);
            }
            // Plinth beneath light standards. A continuous cap follows the
            // inclined pavement rather than stepping around individual blocks.
            for(int j=36;j<64;j++)
            {
                if(j%9==2&&Abs(street.south[j].x)>7)
                {
                    var p=street.south[j]+Vector3.back*.18f;
                    garden.stone.Stud(p-up*.626f,p+up*.412f,.148f,.103f,garden.baseRock);
                }
            }
        }

        public void Plant()
        {
            int treated=0;
            foreach(string id in new[]{"Eastern camellia glens","Western pine glens","VillageShelterbelts","WestWindbreak",
                "EastWindbreak","InlandGardenTrees","Woodland_Coastal windbreak"})
                treated+=ClearCluster(id,false);
            foreach(string id in new[]{"Courtyard leaves E court","Courtyard leaves E villas","Courtyard leaves W ridge"})
                treated+=ClearCluster(id,true);
            OldEdging();Verge();Pines();
            var owner=GameObject.Find("Quay masonry and shutters").transform.parent;
            IslandDrive.Model("Roadside gardens",owner,garden.stone.Bake("Tree wells and verge returns"),M("Breeze through the cuttings"));
            Debug.Log("OLLE_LANDSCAPE "+treated+" foliage patches, "+garden.stone.ix.Count/3+" triangles");
        }
    }

    // The corner house is already registered to its downpipe, sill and
    // orchard wall. Ease the outside of the bend before setting out the
    // verges, preserving both those fixtures and the opposite carriageway.
    static void EaseBend()
    {
        Vector3 Bend(Vector3 p)
        {
            if(p.z<7.98f||p.z>13.14f||p.x<22||p.x>35)return p;
            float a=SmoothStep(0,1,InverseLerp(22.62f,28.76f,p.x));
            float b=SmoothStep(0,1,InverseLerp(34.35f,29.1f,p.x));
            float edge=SmoothStep(0,1,InverseLerp(7.98f,10.44f,p.z));
            return p+Vector3.back*(1.01f*a*b*edge);
        }
        Mesh Change(Component frame,Mesh original,string key)
        {
            var m=O.Instantiate(original);
            var t=frame.transform;
            var v=m.vertices;
            int changed=0;
            for(int j=0;j<v.Length;j++)
            {
                var a=t.TransformPoint(v[j]);
                var b=Bend(a);
                if(a==b)continue;
                v[j]=t.InverseTransformPoint(b);
                changed++;
            }
            if(changed<8)throw new Exception("Check eastern bend "+key);
            m.vertices=v;m.RecalculateBounds();
            return RefitMesh(m,key);
        }
        var rd=StreetMesh("Seolchon lanes");
        BindRefit(rd,Change(rd,rd.sharedMesh,"Seolchon orchard curve"));
        var guard=GameObject.Find("Village walk limits").GetComponent<MeshCollider>();
        guard.sharedMesh=Change(guard,guard.sharedMesh,"East orchard rail");Record(guard);
        Physics.SyncTransforms();
    }

    public static void FitVergeGardens()
    {
        if(GameObject.Find("Roadside gardens"))return;
        EaseBend();
        new RoadGarden().Plant();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
