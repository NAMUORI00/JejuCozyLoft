using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using O=UnityEngine.Object;
namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    // Resolve clearance at the moving track, glazing and picture frames
    // before subtracting coplanar faces from fixed architectural assemblies.
    public static void SeatReveals(){
        var sc=SceneManager.GetActiveScene();
        if(sc.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Expected the loft");
        original=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.Single(t=>t.name=="GuestHouseFixtures");
        var panes=T("Vista_Kit_VillageWindows").GetComponent<MeshFilter>();
        if(AssetDatabase.GetAssetPath(panes.sharedMesh).EndsWith("Glazing returns.asset"))return;
        var copy=O.Instantiate(panes.sharedMesh);
        var v=copy.vertices;
        if(v.Length!=576||copy.subMeshCount!=1)throw new Exception("Review village panes");
        var idx=copy.triangles;
        // Keep each 24-corner casing closed while lifting the full casing
        // towards the front elevation. The older shader also adds bevel relief.
        for(int block=0;block<v.Length;block+=24){
            var axis=Vector3.zero;
            for(int j=36*(block/24);j<36*(1+block/24);j+=3){
                if(idx[j]/24!=block/24)throw new Exception("Reordered window sides");
                var a=v[idx[j]];var b=v[idx[j+1]];var c=v[idx[j+2]];
                var normal=Vector3.Cross(b-a,c-a).normalized;
                if(normal.z>axis.z)axis=normal;
            }
            if(axis.z<.74f)throw new Exception("Check front axis");
            for(int j=block;j<block+24;j++)v[j]+=axis*.008f;
        }
        copy.vertices=v;KeepRoadMesh(panes,copy,"Glazing returns");
        var bus=new Frontage("WindbreakBusShelter",1160,"Bus straps");
        for(int i=0;i<4;i++){
            float x=i<2?5.230f:9.410f;
            bus.Map(2,36+i*12,12,p=>p+Vector3.right*(p.x<x?-.005f:.005f));
        }
        bus.Map(2,84,48,p=>p+Vector3.forward*(p.z<34.593f?-.005f:.004f));
        bus.End();
        var spring=new Frontage("CoastalSpringCourt",1068,"Spillway");
        for(int i=0;i<7;i++){
            float fall=-40.195f-.31f*i;
            float near=i==0?-39.88f:fall+.31f-.0125f;
            spring.Map(1,4+14*i,2,p=>V(p.x,p.y,p.z<fall+.14f?fall+.0125f:near));
        }
        spring.End();
        foreach(var art in original.Where(t=>t&&t.name=="OriginalIllustration"&&t.gameObject.activeInHierarchy)){
            var paper=art.parent.Find("PaperWindowMat");
            if(paper){paper.position-=art.forward*.0019f;Record(paper);}
            art.position-=art.forward*.0046f;Record(art);
        }
        foreach(string id in new[]{"RoofWindowSash","East sliding leaf"}){
            var leaf=T(id);var scale=leaf.localScale;
            var h=leaf.GetComponent<MeshRenderer>().bounds.size.y;
            if(Mathf.Abs(h-2.237f)>.004f)throw new Exception("Review sash channel");
            scale.y*=2.221f/h;leaf.localScale=scale;
            Record(leaf);
        }
        EditorSceneManager.MarkSceneDirty(sc);
    }
 }
}
