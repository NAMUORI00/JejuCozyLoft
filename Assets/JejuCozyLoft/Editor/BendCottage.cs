using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

// Keep the four house parts and the parts packed into shared streetscape meshes
// in one local coordinate frame. The FBX and all other lots remain unchanged.
public static class BendCottage
{
    const string folder="Assets/JejuCozyLoft/GuestFixtures/Bend";
    static readonly Vector3 oldPivot=new Vector3(-19.9f,0,-31.9f);
    static readonly Vector3 newPivot=new Vector3(-20.43f,.428f,-30.66f);
    const float span=.854f;
    static readonly Quaternion inverse=Quaternion.Euler(0,-10,0);
    static readonly string[] shell={"BodyLow","BodyTop","Plinth","Roof"};
    static readonly Dictionary<string,int> details=new Dictionary<string,int> {
        {"CamelliaRed",24},{"ConcreteTTP",48},{"GlassClear",24},{"HanjiPaper",96},
        {"JejuBasalt",72},{"MetalDark",440},{"MultimeterYellow",48},{"OrangeAccent",48},
        {"RoofTile_Dark",24},{"RoofTile_Green",792},{"SolarBlue",72},{"StainlessSteel",240},
        {"TruckBlue",156},{"VillageWindows",48},{"WoodDark",32},{"WoodFloor",24}
    };
    static bool Inside(Vector3 w)
    {
        var p=inverse*(w-oldPivot);
        return p.x> -4.05f&&p.x<5.95f&&p.z> -2.65f&&p.z<3.2f&&p.y> -4.8f&&p.y<1.55f;
    }
    static Vector3 Refit(Vector3 w) => newPivot+Vector3.Scale(w-oldPivot,new Vector3(span,1,span));
    static void Require(bool ok,string msg){if(!ok)throw new Exception("Coast bend "+msg);}
    static void Keep(UnityEngine.Object o)
    {
        EditorUtility.SetDirty(o);
        if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }
    static Transform Find(string name)
    {
        return GameObject.Find("WorldRoot/Jeju_Neighborhood_Vista/"+name).transform;
    }
    static Mesh Build(MeshFilter filter,int expected,string path)
    {
        Require(Application.isBatchMode,"only generate a new variant offline");
        var tr=filter.transform;
        var result=UnityEngine.Object.Instantiate(filter.sharedMesh);
        var v=result.vertices;var n=result.normals;var t=result.tangents;
        var selected=v.Select(x=>Inside(tr.TransformPoint(x))).ToArray();
        Require(selected.Count(x=>x)==expected,filter.name+" count "+selected.Count(x=>x));
        var faces=result.triangles;
        for(int k=0;k<faces.Length;k+=3)
            Require(selected[faces[k]]==selected[faces[k+1]]&&selected[faces[k+1]]==selected[faces[k+2]],filter.name+" crosses parcel");
        for(int k=0;k<v.Length;k++)if(selected[k]){
            v[k]=tr.InverseTransformPoint(Refit(tr.TransformPoint(v[k])));
            if(n.Length==v.Length){
                var a=tr.TransformDirection(n[k]);
                n[k]=tr.InverseTransformDirection(new Vector3(a.x,a.y*span,a.z).normalized);
            }
            if(t.Length==v.Length){
                var u=tr.TransformDirection((Vector3)t[k]);
                u=tr.InverseTransformDirection(new Vector3(u.x*span,u.y,u.z*span).normalized);
                t[k]=new Vector4(u.x,u.y,u.z,t[k].w);
            }
        }
        result.name="Bend "+filter.sharedMesh.name;
        result.vertices=v;
        if(n.Length==v.Length)result.normals=n;
        if(t.Length==v.Length)result.tangents=t;
        result.RecalculateBounds();
        AssetDatabase.CreateAsset(result,path);
        return result;
    }
    public static void Fit()
    {
        if(!AssetDatabase.IsValidFolder(folder)){
            Require(Application.isBatchMode,"missing generated variants");
            AssetDatabase.CreateFolder("Assets/JejuCozyLoft/GuestFixtures","Bend");
        }
        foreach(string name in shell){
            var tr=Find("JejuRural_"+name+"_7");
            if(Mathf.Abs(tr.position.x-newPivot.x)<.0001f)continue;
            Require(Mathf.Abs(tr.position.x-oldPivot.x)<.0001f&&Mathf.Abs(tr.position.z-oldPivot.z)<.0001f,"unexpected location");
            tr.position=Refit(tr.position);
            tr.localScale=Vector3.Scale(tr.localScale,new Vector3(span,1,span));Keep(tr);
        }
        foreach(var item in details){
            var filter=Find("Vista_Kit_"+item.Key).GetComponent<MeshFilter>();
            var path=folder+"/"+item.Key+".asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)mesh=Build(filter,item.Value,path);
            Require(mesh.vertexCount==filter.sharedMesh.vertexCount&&mesh.subMeshCount==filter.sharedMesh.subMeshCount,item.Key);
            if(filter.sharedMesh==mesh)continue;
            filter.sharedMesh=mesh;Keep(filter);
        }
        EditorSceneManager.MarkSceneDirty(Find("JejuRural_Roof_7").gameObject.scene);
        Physics.SyncTransforms();
        Verify();
    }
    public static void Verify()
    {
        foreach(string name in shell){
            var tr=Find("JejuRural_"+name+"_7");
            Require(Mathf.Abs(tr.position.x-newPivot.x)<.0001f&&Mathf.Abs(tr.position.z-newPivot.z)<.0001f,name);
        }
        foreach(var item in details)
            Require(AssetDatabase.GetAssetPath(Find("Vista_Kit_"+item.Key).GetComponent<MeshFilter>().sharedMesh)==folder+"/"+item.Key+".asset",item.Key);
        var road=GameObject.Find("Gamsu coastal road").GetComponent<MeshCollider>();
        int check=0;
        var plinth=Find("JejuRural_Plinth_7");
        for(int i=0;i<=32;i++)for(int j=0;j<=24;j++){
            var p=newPivot+Quaternion.Euler(0,10,0)*new Vector3((i/16f-1)*(2.88f*span+.16f),0,(j/12f-1)*(2.08f*span+.16f));
            Require(!road.Raycast(new Ray(p+Vector3.up*2,Vector3.down),out _,12f),"walkway overlap "+p);
            check++;
        }
        Debug.Log("BEND_OK 4 house parts and 16 fixture groups, clear samples="+check);
    }
}
