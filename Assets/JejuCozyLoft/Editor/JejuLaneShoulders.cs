using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Trim=JejuWaterfront.Trim;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    sealed partial class LaneBays
    {
        // Join the low road side to the sloping ground. The apron starts
        // exactly on the asphalt edge, below the concrete at the two corners.
        readonly Color32 grog=GableWalk.Swatch(0x726f69,5),
            ashBed=GableWalk.Swatch(0x584f44,6),
            shingle=GableWalk.Swatch(0x544e43,6),
            edging=GableWalk.Swatch(0x575954,5);
        void TableDrain(Vector3[] from,Vector3[] to,bool last,bool grate,int section)
        {
            Color32 gravel=Sin(section*.59f)<0?shingle:ashBed;
            for(int i=1;i<from.Length;i++){
                Color32 tone=i<=1?edging:i==2?grog:i==3?edging:i==4?edging:i==5?shingle:gravel;
                t.Quad(from[i-1],to[i-1],to[i],from[i],y,tone);
            }
            // The seafront has a raised red walk. Close the side of
            // its transition with a sloping kerb rather than a vertical hole.
            if(section==-1 || section==107){
                var tangent=(to[0]-from[0]).normalized;
                var returnSide=Vector3.Cross(tangent,y);
                var sit=returnSide.normalized*.009f;
                t.Quad(from[0],to[0],to[0]-y*.092f+sit,from[0]-y*.092f+sit,returnSide,edging);
                t.Quad(from[6],to[6],to[6]-y*.81f,from[6]-y*.81f,-returnSide,ashBed);
            }
            // Tie the physics surface straight across the shallow wash and
            // keep the slots decorative. Any small avatar can walk across it.
            paving.Quad(from[0],to[0],to[3],from[3],y,edging);
            paving.Quad(from[3],to[3],to[5],from[5],y,edging);
            paving.Quad(from[5],to[5],to[6],from[6],y,edging);
            if(last){
                var end=section>60?from:to;
                var normal=(to[0]-from[0]).normalized*(section>60?-1:1);
                for(int n=1;n<end.Length;n++){
                    var q=end[n-1];var r=end[n];
                    t.Quad(q,r,r-y*.32f,q-y*.32f,normal,g.ash);
                }
            }
            var a=(from[1]+from[2])*.5f;
            var b=(to[1]+to[2])*.5f;
            if(grate){
                var mid=Vector3.Lerp(a,b,.49f);
                var d=(b-a).normalized*Min(.221f,(b-a).magnitude*.36f);
                Drain(mid-d,mid+d,.16f);
            }
            if(!last && section>=0 && section<106 && (section<32||section%3==1)){
                Vector3 across=(to[0]-from[0]).normalized;
                var q=from[1];
                t.Quad(q+y*.0032f,from[2]+y*.0032f,from[2]+y*.0032f+across*.011f,q+y*.0032f+across*.011f,y,edging);
            }
        }
        public void Verges()
        {
            var road=InStreet("Seolchon lanes");
            var points=new List<Vector3>();
            int found=-1;
            for(int i=0;i<3080;i+=4){
                if((road[i+1]-road[i]+.81f*y).sqrMagnitude>.000001f)continue;
                if(found>=0 && (road[found+3]-road[i]).magnitude>.001f)
                    throw new InvalidOperationException("Break in lane station "+i);
                points.Add(road[i]);found=i;
            }
            if(found!=3060 || points.Count!=107)throw new InvalidOperationException("Review asphalt verge");
            points.Add(road[found+3]);
            Vector3[] station(int i,int start,int end){
                var centre=points[i];
                bool join=i==0||i==107;
                var axis=(points[Min(107,i+1)]-points[Max(0,i-1)]).normalized;
                var inward=Vector3.Cross(y,axis).normalized;
                float cut=1;
                if(join){
                    var coast=InStreet("Gamsu coastal road");
                    int seam=i==0?0:1720;
                    if((coast[seam+5]-centre).magnitude>.001f)throw new InvalidOperationException("Review quay seam");
                    var move=coast[seam+8]-centre;
                    var u=new Vector3(move.x,0,move.z);
                    cut=u.magnitude/.61f;
                    inward=u.normalized;
                }
                float taper=((i==start||i==end)&&!join)?.37f:1;
                Vector3 point(float w,float lift)=>centre+inward*(w*cut*taper)+y*lift;
                var tip=point(.61f,0);
                var toe=point(.407f,0);
                float level=soil.Height(tip.x,tip.z,-20);
                float ankle=soil.Height(toe.x,toe.z,-20);
                if(Min(level,ankle)< -10)throw new InvalidOperationException("Off terrain at "+i);
                toe.y=Max(ankle+.035f,centre.y-.053f);
                tip.y=Min(centre.y-.064f,level-.047f);
                if(join){
                    return new[]{point(0,.07f),point(.045f,.07f),point(.229f,.07f),
                        point(.271f,.07f),point(.308f,.07f),point(.407f,.07f),point(.61f,.07f)};
                }
                return new[]{centre,point(.045f,-.015f),point(.229f,-.018f),
                    point(.271f,.001f),point(.308f,-.011f),toe,tip};
            }
            void Run(int start,int stop)
            {
                var head=station(start,start,stop);
                float travelled=0;
                for(int k=start;k<stop;k++){
                    var tail=station(k+1,start,stop);
                    travelled+=Vector3.Distance(head[0],tail[0]);
                    bool grate=travelled>7.8f && k>start && k+1<stop;
                    if(k==0||k==106){
                        var stationInside=new Vector3[7];
                        for(int n=0;n<7;n++){
                            var mix=Vector3.Lerp(head[n],tail[n],k==0?.18f:.82f);
                            var edge=Vector3.Lerp(points[k],points[k+1],k==0?.18f:.82f);
                            var interior=k==0?tail:head;
                            mix.y=edge.y+interior[n].y-interior[0].y;
                            stationInside[n]=mix;
                        }
                        if(k==0)TableDrain(head,stationInside,false,false,-1);
                        else TableDrain(stationInside,tail,false,false,107);
                        if(k==0)head=stationInside;else tail=stationInside;
                    }
                    TableDrain(head,tail,(k==start&&start!=0)||(k+1==stop&&stop!=107),grate,k);
                    if(grate)travelled=0;
                    head=tail;
                }
            }
            Run(0,44); Run(90,107);
            var root=GameObject.Find("Quay masonry and shutters").transform.parent;
            var apron=IslandDrive.Model("Cast channels and gravel shoulders",root,t.Bake("Lane shoulder stones"),M("Breeze through the cuttings"));
            apron.gameObject.AddComponent<MeshCollider>().sharedMesh=RefitMesh(paving.Bake("Lane shoulder surface"),"Lane shoulder surface");
            Debug.Log("LANE_EDGE two coastal returns, "+paving.ix.Count/3+" contact triangles");
        }
    }

    public static void FitLaneShoulders()
    {
        if(GameObject.Find("Cast channels and gravel shoulders"))return;
        new LaneBays().Verges();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
