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
    // Reference the exact strip stations of the signed-off cambered street.
    // All transition faces share vertices with it, whichever way it slopes.
    sealed class VillageStreet
    {
        readonly Vector3[] lanes=InStreet("Seolchon lanes");
        public readonly Vector3[] south=new Vector3[101],north=new Vector3[101],rail=new Vector3[108];
        public readonly Vector3[] curb=new Vector3[108];
        public VillageStreet()
        {
            for(int j=0;j<=100;j++)
            {
                int k=3080+36*Min(j,99)+(j==100?1:0);
                north[j]=lanes[k+25];
                south[j]=lanes[k+9];
            }
            int n=0;
            for(int k=4;k<3080;k+=4)
            {
                if((lanes[k]-lanes[k+1]).magnitude<.31f || Abs(lanes[k].y-lanes[k+1].y)>.04f ||
                    Abs(lanes[k+4].y+.77f-lanes[k-4].y)>.002f || (lanes[k+4]-lanes[k-4]).magnitude>.81f)continue;
                curb[n]=lanes[k];rail[n++]=lanes[k+1];
            }
            if(n!=107||Abs(north[54].x-6.52f)>.01f)throw new Exception("Review the saved village stations");
            curb[107]=lanes[3071];rail[107]=lanes[3070];
        }
        public static Vector3 Flat(Vector3 p)=>V(p.x,0,p.z);
        public static Vector3 Along(Vector3[] points,int k)
            =>Flat(points[Min(k+1,points.Length-1)]-points[Max(k-1,0)]).normalized;
        public static float Project(Vector3 p,Vector3 a,Vector3 b)
        {
            var d=Flat(b-a);return Clamp01(Vector3.Dot(d,p-a)/Max(d.sqrMagnitude,.000001f));
        }
        public static Vector3 At(Vector3[] points,float k)
        {
            int o=Clamp(FloorToInt(k),0,points.Length-2);
            return Vector3.Lerp(points[o],points[o+1],k-o);
        }
        public static float Nearest(Vector3[] points,Vector3 p,int start=0,int stop=int.MaxValue)
        {
            float best=float.PositiveInfinity,index=0;
            for(int k=start;k<Min(points.Length-1,stop);k++)
            {
                float a=Project(p,points[k],points[k+1]);
                float d=Flat(Vector3.Lerp(points[k],points[k+1],a)-p).sqrMagnitude;
                if(d<best){best=d;index=k+a;}
            }
            return index;
        }
        public static void Fence(Trim filter,Vector3 a,Vector3 b,float height=2.84f)
        {
            var axis=Flat(b-a).normalized;
            var n=Vector3.Cross(axis,Vector3.up);
            Vector3 y=Vector3.up*height,p=Vector3.down*.28f;
            a-=axis*.011f;b+=axis*.011f;
            filter.Quad(a+p,b+p,b+y,a+y,n,Color.white);
            filter.Quad(a+p,b+p,b+y,a+y,-n,Color.white);
        }

        public void Windbreak()
        {
            var stand=StreetMesh("WindbreakBusShelter");
            var frame=stand.transform;
            if(stand.sharedMesh.subMeshCount!=6 || stand.sharedMesh.vertexCount!=1180)throw new Exception("Check clear windbreak");
            var along=Flat(north[56]-north[53]).normalized;
            var back=Vector3.Cross(along,Vector3.up);
            var y=Vector3.up;
            var middle=V(7.24f,.88f,36.22f);
            Vector3 P(float x,float h,float offset)=>middle+along*x+y*h+back*offset;
            frame.SetPositionAndRotation(middle-y*.135f,Quaternion.LookRotation(back,y));Record(frame);
            // Extend only the footing into the hillside, keeping every bench
            // tenon, glass panel and the level seat at their intended heights.
            var slab=O.Instantiate(stand.sharedMesh);
            var verts=slab.vertices;
            var baseIndices=slab.GetTriangles(0).Distinct().ToArray();
            if(baseIndices.Length!=24)throw new Exception("Shelter feet changed");
            foreach(int k in baseIndices)
            {
                var v=verts[k];
                v.y=v.y<0?-.574f:.135f;
                verts[k]=v;
            }
            slab.vertices=verts;
            slab.RecalculateBounds();
            BindRefit(stand,RefitMesh(slab,"Leeward shelter on solid plinth"));

            var guard=GameObject.Find("Village walk limits").GetComponent<MeshCollider>();
            int n=0;
            var shortened=RefitFaces(guard.sharedMesh,guard.transform,(s,a,b,c)=>{
                if(a.z<34||a.z>35.1f||a.x<4.6f||a.x>10.18f)return false;
                var q=(a+b+c)/3;
                var k=Nearest(north,q,53,56);
                if(Flat(q-At(north,k)).sqrMagnitude>.012f)return false;
                n++;return true;
            });
            if(n!=12)throw new Exception("Shelter entrance "+n);
            guard.sharedMesh=RefitMesh(shortened,"Windbreak recess");Record(guard);

            var bank=new GableWalk();
            var trim=bank.stone;
            var physics=bank.path;
            const float width=2.22f;
            Vector3 Rear(int idx)=>P(Lerp(-width,width,(idx-53)/3f),0,-.84f);
            for(int j=53;j<56;j++)
            {
                var a=north[j];var b=north[j+1];var c=Rear(j+1);var d=Rear(j);
                var x=Vector3.Lerp(a,d,.158f);
                var z=Vector3.Lerp(b,c,.158f);
                trim.Quad(a,b,z,x,y,bank.coping);
                trim.Quad(x,z,c,d,y,bank.ash);
                physics.Quad(a,b,c,d,y,bank.ash);
            }
            var minus=P(-width,0,.84f);
            var plus=P(width,0,.84f);
            physics.Quad(Rear(53),Rear(56),plus,minus,y,bank.stair);
            Fence(physics,P(-2.114f,0,.701f),P(2.114f,0,.701f));
            // The azimuth follows the kerb. The bench doesn't compete for
            // space with people walking past on the yellow guidance strip.
            foreach(int sign in new[]{-1,1})
            {
                int j=sign<0?53:56;
                var a=north[j];var b=Rear(j);
                trim.Quad(a,b,b-y*.633f,a-y*.633f,sign*along,bank.baseRock);
                Fence(physics,a,b);
                Fence(physics,b,P(sign*2.085f,0,-.641f));
                Fence(physics,P(sign*2.085f,0,-.641f),P(sign*2.085f,0,.701f));
                var side=P(sign*2.15f,-.019f,-.018f);
                trim.Beam(side-back*.809f,side+back*.823f,y,.125f,.048f,bank.coping,.008f);
            }
            // The signed-off window tint, night strips and hardware stay in
            // the shelter mesh. Only the entry apron carries new stone.
            var lip=IslandDrive.Model("Recessed bus shelter",stand.transform.parent,trim.Bake("Windscreen landing"),M("Breeze through the cuttings"));
            lip.position=Vector3.zero;lip.rotation=Quaternion.identity;lip.localScale=Vector3.one;
            if((lip.lossyScale-Vector3.one).sqrMagnitude>.0001f)throw new Exception("Landing scale");
            lip.gameObject.AddComponent<MeshCollider>().sharedMesh=physics.Bake("Sheltered footway");
            var seat=new GameObject("Waiting bench");seat.transform.SetParent(frame,false);
            seat.transform.localPosition=V(-1,.362f,.301f);
            seat.AddComponent<BoxCollider>().size=V(1.931f,.46f,.445f);
            Physics.SyncTransforms();
            int count=0;
            for(int j=0;j<=40;j++)
            {
                float t=j/40f;
                for(int k=0;k<22;k++)
                {
                    var a=At(north,53.40f+2.01f*t);
                    var b=P(-1.745f+3.49f*t,0,-.339f);
                    var q=Vector3.Lerp(a-back*.588f,b,k/21f);
                    if(!Physics.Raycast(q+y*.69f,-y,out var hit,1.25f,~0,QueryTriggerInteraction.Ignore)||hit.normal.y<.87f)
                        throw new Exception("Shelter landing "+q);
                    Vector3 foot=hit.point;
                    if(Physics.CheckCapsule(foot+y*.295f,foot+y*1.56f,.224f,~0,QueryTriggerInteraction.Ignore))
                        throw new Exception("Approach blocked at "+foot+" by "+string.Join("/",Physics.OverlapCapsule(foot+y*.295f,foot+y*1.56f,.224f,~0,QueryTriggerInteraction.Ignore).Select(a0=>a0.name)));
                    count++;
                }
            }
            Debug.Log("SEOLCHON_STOP "+count+" clear footfalls");
        }
    }

    public static void FitVillageShelter()
    {
        if(GameObject.Find("Recessed bus shelter"))return;
        new VillageStreet().Windbreak();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
