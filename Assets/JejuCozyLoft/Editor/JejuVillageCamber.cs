using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    public static void FitVillageCamber(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Village road");
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=T("GuestHouseFixtures");
        if(T("Seolchon lanes").GetComponent<MeshFilter>().sharedMesh.name=="Village_Regraded lanes")return;
        var grade=new StreetLevel();
        grade.Repair();
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // Recover the centreline and signed crossfall of each surveyed section.
    // Shift both gutters in opposite directions. Blend each footway back to
    // its outer edge, keeping the original approaches and driveways attached.
    sealed class StreetLevel {
        readonly float[] changes=new float[101];
        readonly Vector3[] centres=new Vector3[101];
        readonly Vector3[] normals=new Vector3[101];
        public StreetLevel(){
            var route=T("CrossVillageRoad");
            var cross=route.GetComponent<MeshFilter>().sharedMesh.vertices.Select(route.TransformPoint).ToArray();
            if(cross.Length<400||Abs(cross[0].x+87.5f)>.46f||Abs(cross[399].x-87.5f)>.46f)throw new Exception("Village section count "+cross.Length);
            var raw=new float[101];
            for(int i=0;i<=100;i++){
                var n=i==100?398:i*4;var a=cross[n];var b=cross[n+1];
                centres[i]=(a+b)*.5f;
                normals[i]=Vector3.ProjectOnPlane(a-b,Vector3.up).normalized;
                raw[i]=Clamp((a.y-b.y-.151f)*.50f,0,.269f);
            }
            for(int i=0;i<=100;i++){
                float s=0;
                for(int j=-3;j<=3;j++)s+=raw[Clamp(i+j,0,100)]*(4-Abs(j));
                changes[i]=Lerp(raw[i],s/16f,.74f);
            }
        }
        public float Shift(Vector3 p,bool soil=false){
            if(p.z<18||p.z>40||Abs(p.x)>91)return 0;
            float k=Clamp((p.x+87.5f)/1.75f,0,100);
            int i=Min(99,FloorToInt(k));
            var n=Vector3.Lerp(normals[i],normals[i+1],k-i);
            float d=Vector3.Dot(p-Vector3.Lerp(centres[i],centres[i+1],k-i),n);
            k=Clamp((p.x-d*n.x+87.5f)/1.75f,0,100);
            i=Min(99,FloorToInt(k));
            n=Vector3.Lerp(normals[i],normals[i+1],k-i);
            d=Vector3.Dot(p-Vector3.Lerp(centres[i],centres[i+1],k-i),n);
            float amount=Lerp(changes[i],changes[i+1],k-i);
            float phase=InverseLerp(3.22f,d>0?5.30f:5.1f,Abs(d));
            if(soil){
                if(d<-.1f||d>6.47f)return 0;
                return -Min(.361f,amount+.077f)*SmoothStep(0,1,InverseLerp(-.1f,2.49f,d))*(1-SmoothStep(0,1,InverseLerp(3.48f,5.87f,d)));
            }
            return -Clamp(d/3.22f,-1,1)*amount*(1-phase);
        }
        void Refit(Transform t,string label,Func<Vector3,float> delta,bool solid=false){
            var filter=t.GetComponent<MeshFilter>();
            var colliders=t.GetComponents<MeshCollider>();
            var src=filter?filter.sharedMesh:colliders.First().sharedMesh;
            var v=src.vertices;
            int count=0;
            for(int i=0;i<v.Length;i++){
                Vector3 p=t.TransformPoint(v[i]);
                var dy=delta(p);
                if(Abs(dy)<.00003f)continue;
                p.y+=dy;count++;v[i]=t.InverseTransformPoint(p);
            }
            if(count==0)return;
            var result=O.Instantiate(src);result.vertices=v;
            result.RecalculateBounds();if(solid)result.RecalculateNormals();
            result=SaveBlockMesh(result,label);
            if(filter){filter.sharedMesh=result;Record(filter);}
            foreach(var c in colliders)if(c.sharedMesh==src){c.sharedMesh=result;Record(c);}
            Debug.Log("RESURFACED "+t.name+" "+count);
        }
        public void Repair(){
            var r=T("Seolchon lanes");
            var kerb=T("Village walk limits");
            Refit(r,"Regraded lanes",p=>Shift(p),true);
            if(!r.GetComponent<MeshCollider>()||r.GetComponent<MeshCollider>().sharedMesh!=r.GetComponent<MeshFilter>().sharedMesh)
                throw new Exception("Street walk surface");
            Refit(kerb,"Regraded edges",p=>Shift(p));
            Refit(T("Inland_Hallasan"),"Upland street bench",p=>Shift(p,true),true);
            Refit(T("Jeju_Hillside_Terrain"),"Lower street bench",p=>Shift(p,true),true);
            // Keep all signal optics registered. The pole foundations were
            // already buried deeply enough on the lower side of the street.
            float west=Shift(V(-.87f,0,31.618f)),east=Shift(V(.87f,0,25.582f));
            foreach(var t in original){
                if(!t)continue;
                bool a=t.name.StartsWith("CrossWestbound");
                bool b=t.name.StartsWith("CrossEastbound");
                if(!a&&!b)continue;
                t.position+=(a?west:east)*Vector3.up;Record(t);
            }
            Refit(T("ControlledCrossingLenses"),"Levelled signal glass",p=>p.y>2.5f?(p.z>28.6f?west:east):0);
            Refit(T("StreetFurniture"),"Seated streetlights",p=>p.y<2.1f?Min(0,Shift(p)):0);
            var shelter=T("WindbreakBusShelter");
            shelter.position+=Vector3.up*(Shift(V(7.32f,0,32.99f))*.90f);
            Record(shelter);
            Debug.Log("CAMBER 101 centre delta="+changes[50]+" shelter="+shelter.position+" west="+changes[0]);
        }
    }
 }
}
