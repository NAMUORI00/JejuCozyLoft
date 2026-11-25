using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool PlantLaneVerges(Scene scene)
    {
        if(root.Find("CafeLaneSedges"))return false;
        var coast=new GroundPatch(T("Jeju_Hillside_Terrain"));var hill=new GroundPatch(T("Inland_Hallasan"));
        float Ground(float x,float z){float y=hill.Height(x,z,coast.Height(x,z,-1000));return y< -990?-.28f:y;}
        var vs=new List<Vector3>();var ix=new[]{new List<int>(),new List<int>(),new List<int>()};var uvs=new List<Vector2>();
        var rng=new System.Random(41891);float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        void Tussock(float x,float z,float diameter,float height){
            int blades=rng.Next(12,22);var foot=V(x,Ground(x,z)-.018f,z);
            for(int blade=0;blade<blades;blade++){float ang=R(0,6.284f);var ray=V(Mathf.Cos(ang),0,Mathf.Sin(ang));var right=V(-ray.z,0,ray.x)*R(.014f,.030f);
                var start=foot+ray*R(.006f,diameter*.30f);float h=height*R(.56f,1.2f);
                var mid=start+ray*diameter*.19f+Vector3.up*h*.75f;var tip=start+ray*diameter*R(.38f,.84f)+Vector3.up*h;
                int k=vs.Count;vs.AddRange(new[]{start-right,start+right,mid-right*.66f,mid+right*.66f,tip});
                uvs.AddRange(new[]{Vector2.zero,Vector2.right,new Vector2(0,.55f),new Vector2(1,.55f),new Vector2(.5f,1)});
                var indices=ix[rng.NextDouble()<.18?2:rng.Next(2)];
                foreach(int index in new[]{0,2,1,1,2,3,2,4,3,1,2,0,3,2,1,3,4,2})indices.Add(k+index);
            }
        }
        var shrubs=new List<Vector3>();var su=new List<Vector2>();var si=new List<int>();
        void Shrub(float x,float z,float h){var basePoint=V(x,Ground(x,z)-.04f,z);var angle=R(0,160);
            for(int f=0;f<2;f++){var half=Quaternion.Euler(0,angle+83*f,0)*Vector3.right*h*R(.65f,.98f);var top=Vector3.up*h;int k=shrubs.Count;
                shrubs.AddRange(new[]{basePoint-half,basePoint+half,basePoint+half+top,basePoint-half+top});
                su.AddRange(new[]{new Vector2(.502f,0),new Vector2(.998f,0),new Vector2(.998f,1),new Vector2(.502f,1)});
                foreach(int i in new[]{0,2,1,0,3,2})si.Add(k+i);}
        }
        // Bed ends and three heights overlap gradually under the tree. Pavement and parked vehicles stay clear.
        foreach(var bed in new[]{V(9.15f,1.02f,4.72f),V(10.62f,1.30f,5.63f),V(12.37f,1.36f,5.21f),V(14.04f,1.42f,5.96f),V(15.73f,1.53f,4.82f),
            V(-7.0f,1.33f,5.33f),V(-8.9f,1.36f,5.83f),V(-10.48f,1.22f,5.14f)}){
            for(int i=0;i<94;i++){var az=R(0,6.284f);float r=Mathf.Sqrt(R(0,1));
                float x=bed.x+Mathf.Cos(az)*bed.y*1.36f*r,z=bed.z+Mathf.Sin(az)*bed.y*.77f*r;
                float h=R(.14f,.46f)*(1.14f-.40f*r);Tussock(x,z,R(.17f,.43f),h);
                if(i%16==0&&r<.85f)Shrub(x,z,R(.40f,.87f));}
        }
        Material Leaf(string n,Color color){var mat=new Material(Shader.Find("Jeju/VillageWindows"));var existing=M(n);
            if(existing){Object.DestroyImmediate(mat);mat=existing;}else AssetDatabase.CreateAsset(mat,F+n+".mat");
            mat.color=color;mat.SetFloat("_Shade",.60f);mat.SetColor("_EmissionColor",Color.black);Record(mat);return mat;}
        var mats=new[]{Leaf("LaneSedgeMoss",new Color(.39f,.46f,.23f)),Leaf("LaneSedgeOlive",new Color(.46f,.50f,.26f)),Leaf("LaneDryBlades",new Color(.58f,.53f,.33f))};
        var grass=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};grass.SetVertices(vs);grass.SetUVs(0,uvs);grass.subMeshCount=3;
        for(int i=0;i<3;i++)grass.SetTriangles(ix[i],i);grass.RecalculateNormals();var bedRoot=New("CafeLaneSedges",Vector3.zero);
        bedRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(grass,"CafeLaneSedges");
        var gr=bedRoot.gameObject.AddComponent<MeshRenderer>();gr.sharedMaterials=mats;gr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var sh=new Mesh();sh.SetVertices(shrubs);sh.SetUVs(0,su);sh.SetTriangles(si,0);sh.RecalculateNormals();
        var low=New("LaneCamelliaHedges",Vector3.zero,bedRoot);low.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(sh,"LaneCamellia");
        var sr=low.gameObject.AddComponent<MeshRenderer>();sr.sharedMaterial=M("Inland_Evergreens");sr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var weather=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        weather.villageSurfaces=weather.villageSurfaces.Concat(mats).ToArray();Sync(weather);
        return true;
    }
}
}

