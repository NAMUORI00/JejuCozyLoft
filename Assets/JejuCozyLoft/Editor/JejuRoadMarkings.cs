using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor{
public static partial class JejuGuestLayout{
    static bool FitLanePines(Scene scene){
        if(root.Find("Pine_Inland_CoastalPine"))return false;
        foreach(string name in new[]{"Inland_CoastalPine","Inland_GardenPine","JejuGardenTree_06"}){
            var trunk=T(name).GetComponent<MeshRenderer>();if(!trunk.enabled||!trunk.gameObject.activeInHierarchy)continue;
            var b=trunk.bounds;var vertices=trunk.GetComponent<MeshFilter>().sharedMesh.vertices.Select(trunk.transform.TransformPoint).Where(v=>v.y<b.min.y+.12f).ToArray();
            var foot=vertices.Length==0?b.center:vertices.Aggregate(Vector3.zero,(sum,v)=>sum+v)/vertices.Length;
            var pine=SpringPrefab("SeaPine","Pine_"+name,V(foot.x,b.min.y+.05f,foot.z));
            pine.localScale=Vector3.one*(b.size.y/3.85f);pine.rotation=Quaternion.Euler(0,name=="Inland_CoastalPine"?37:name=="Inland_GardenPine"?128:244,0);Record(pine);
            pine.GetComponent<MeshRenderer>().allowOcclusionWhenDynamic=false;trunk.enabled=false;Record(trunk);
        }
        var weather=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        weather.outdoorWeatherMaterials=weather.outdoorWeatherMaterials.Concat(new[]{M("CoastalPineNeedles")}).Where(m=>m).Distinct().ToArray();Sync(weather);
        return true;
    }
    static bool FitLaneMarkingsAndLining(Scene scene){
        bool pinesChanged=FitLanePines(scene);
        if(root.Find("ResidentialLaneMarkings"))return pinesChanged;
        SpringPrefab("ContinuousKitchenLining","ContinuousKitchenLining",Vector3.zero);
        TrimRoofAtWing(T("Ceiling_Wood_Left").GetComponent<MeshRenderer>());
        var wx=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        var concrete=M("ResidentialConcrete");var reference=M("ScannedLane");var map=concrete.mainTexture;
        concrete.CopyPropertiesFromMaterial(reference);concrete.shader=reference.shader;concrete.CopyPropertiesFromMaterial(reference);concrete.mainTexture=map;
        concrete.SetColor("_Color",new Color(.79f,.81f,.82f));concrete.SetFloat("_Meters",2.45f);concrete.SetFloat("_Relief",.30f);Record(concrete);
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Concat(new[]{concrete,M("BusRouteAsphalt")}).Where(m=>m).Distinct().ToArray();Sync(wx);
        var mesh=T("SurveyedGateLane").GetComponent<MeshFilter>().sharedMesh;var pts=mesh.vertices;
        var verts=new List<Vector3>();var uv=new List<Vector2>();var sub=new[]{new List<int>(),new List<int>(),new List<int>()};
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int s,float above){
            int k=verts.Count;foreach(var q in new[]{a,b,c,d})verts.Add(q+Vector3.up*above);
            uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
            sub[s].AddRange(Vector3.Cross(b-a,c-a).y>0?new[]{k,k+1,k+2,k,k+2,k+3}:new[]{k,k+2,k+1,k,k+3,k+2});
        }
        // Shallow saw cuts follow the actual crowned surface, including its slope.
        for(int row=3;row<63;row+=6){
            float xx=pts[row*9+4].x;if(xx>2.4f&&xx<6.4f)continue;
            for(int j=0;j<8;j++){
                var a=pts[row*9+j];var b=pts[row*9+j+1];var advance=Vector3.right*.014f;
                Quad(a,b,b+advance,a+advance,0,.0035f);
            }
        }
        var grade=new GroundPatch(T("SurveyedGateLane"));
        Vector3 Pavement(float x,float z)=>V(x,grade.Height(x,z,-.51f),z);
        Quad(Pavement(3.68f,14.55f),Pavement(3.68f,15.74f),Pavement(5.09f,15.74f),Pavement(5.09f,14.55f),1,.009f);
        var link=new GroundPatch(T("GateLaneLink"));
        Vector3 Lip(float x,float z)=>V(x,link.Height(x,z,-.4f),z);
        for(int i=0;i<3;i++){float x=4.45f+i*.29f;float z=24.85f;Quad(Lip(x,z),Lip(x+.113f,z-.23f),Lip(x+.226f,z),Lip(x+.113f,z-.002f),2,.012f);}
        var geo=new Mesh();geo.SetVertices(verts);geo.SetUVs(0,uv);geo.subMeshCount=3;for(int i=0;i<3;i++)geo.SetTriangles(sub[i],i,false);geo.RecalculateBounds();geo.RecalculateNormals();
        var go=New("ResidentialLaneMarkings",Vector3.zero).gameObject;go.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(geo,"ResidentialLaneMarkings");
        var glyph=new Material(M("BusRoadStencil"));glyph.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"LaneSlowPaint.png");AssetDatabase.CreateAsset(glyph,F+"LocalSlowStencil.mat");
        var rr=go.AddComponent<MeshRenderer>();rr.sharedMaterials=new[]{Surface("ConcreteControlJoint",new Color(.31f,.31f,.295f),.06f),glyph,M("Paper")};rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return true;
    }
}}

