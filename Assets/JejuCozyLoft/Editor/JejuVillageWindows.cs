using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool LightVillageWindows(Scene scene)
    {
        if(root.Find("GrillDiningWindow"))return false;
        var town=root.Find("SamyangVillageBlock");var restaurant=town.Find("DoldamCharcoalGrill");
        var weather=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        var shader=Shader.Find("Jeju/VillageWindows");
        var panels=new List<Material>();
        Material Adjust(Material mat,float fill){
            var map=mat.mainTexture;var tint=mat.color;mat.shader=shader;mat.mainTexture=map;mat.color=tint;mat.SetFloat("_Shade",fill);panels.Add(mat);Record(mat);return mat;
        }
        Adjust(weather.districtWarmGlass,.63f);Adjust(weather.districtQuietGlass,.55f);Adjust(weather.districtRoadLamp,.47f);
        Adjust(weather.grillSign,.65f);Adjust(M("DistrictLimeRender"),.49f);Adjust(M("VillaClayBrick"),.49f);
        var dining=Surface("GrillDiningInterior",Color.white,0,0,"GrillDiningView");Adjust(dining,.50f);
        weather.diningWindows=dining;weather.villageSurfaces=panels.ToArray();
        // This plane sits inside the extruded frames of each bay. Continuous UVs give each table a different view.
        var v=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();var yaw=Quaternion.Euler(0,3,0);
        var origin=V(2.85f,restaurant.GetComponent<Renderer>().bounds.max.y-4.37f,37.3f);
        for(int i=0;i<5;i++){
            float x=-3.25f+i*1.62f;float left=x-.701f,right=x+.701f,low=.61f,high=2.55f;int k=v.Count;
            foreach(var p in new[]{V(left,low,-3.046f),V(left,high,-3.046f),V(right,high,-3.046f),V(right,low,-3.046f)}){
                v.Add(origin+yaw*p);uv.Add(new Vector2((p.x+4.1f)/8.2f,(p.y-low)/(high-low)));}
            indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        var glass=New("GrillDiningWindow",Vector3.zero);glass.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,"GrillDiningWindow");
        glass.gameObject.AddComponent<MeshRenderer>().sharedMaterial=dining;
        Sync(weather);return true;
    }
}
}

