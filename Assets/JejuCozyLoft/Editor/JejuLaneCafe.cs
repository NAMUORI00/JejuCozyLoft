using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool BuildLaneCafe(Scene scene)
    {
        if(root.Find("BaramgyeolCafe"))return false;
        var coast=new GroundPatch(T("Jeju_Hillside_Terrain"));var hill=new GroundPatch(T("Inland_Hallasan"));
        float Ground(float x,float z){float y=hill.Height(x,z,coast.Height(x,z,-1000));return y< -990?-.29f:y;}
        const float x0=20.0f,z0=5.55f,w=5.12f,d=2.95f;
        float y0=Ground(x0,z0),bottom=y0;
        foreach(float x in new[]{x0-w/2,x0+w/2})foreach(float z in new[]{z0-d/2,z0+d/2}){float y=Ground(x,z);y0=Mathf.Max(y0,y);bottom=Mathf.Min(bottom,y);}
        var cf=New("BaramgyeolCafe",V(x0,y0+.07f,z0));
        // Match the straight section of EastLane through (19.7,10.01) and (28,10.0).
        cf.rotation=Quaternion.Euler(0,Mathf.Atan2(.01f,8.3f)*Mathf.Rad2Deg,0);
        var renderer=cf.gameObject.AddComponent<MeshRenderer>();
        var plaster=M("DistrictLimeRender");var stone=M("Inland_Basalt");var edge=M("CourtyardSlate");var metal=M("Mat_MetalDark");var oak=M("Mat_WoodDeck");
        var trim=Surface("CafeBluegreenJoinery",new Color(.14f,.26f,.25f),.38f);
        var shader=Shader.Find("Jeju/VillageWindows");
        Material Glazing(string name,string image,float fill){var mat=M(name);
            if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,F+name+".mat");}
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(F+image+".png");mat.SetFloat("_Shade",fill);mat.color=Color.white;Record(mat);return mat;}
        var window=Glazing("CafeWindowView","BaramgyeolInterior",.54f);var sign=Glazing("CafeLettering","BaramgyeolSign",.74f);
        var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");var batches=new Dictionary<Material,List<CombineInstance>>();
        void Part(Material m,Mesh shape,Vector3 pos,Vector3 scale,float angle=0){
            if(!batches.TryGetValue(m,out var buffer))batches[m]=buffer=new List<CombineInstance>();
            buffer.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(pos,Quaternion.Euler(0,angle,0),scale)});
        }
        void Box(Material m,Vector3 p,Vector3 b){Part(m,cube,p,b);}
        float depth=y0-bottom+.26f;
        Box(stone,V(0,-depth/2+.12f,0),V(w+.10f,depth,d+.12f));
        Box(plaster,V(0,1.70f,0),V(w,3.14f,d));
        Box(plaster,V(0,3.35f,0),V(w+.10f,.30f,d+.10f));
        Box(metal,V(0,3.53f,0),V(w+.16f,.07f,d+.18f));
        // Windows are recessed between the structural jambs. The front has one continuous texture.
        Box(trim,V(0,1.52f,1.50f),V(4.68f,2.12f,.10f));
        Part(window,quad,V(0,1.53f,1.558f),V(4.54f,1.99f,1),180);
        foreach(float mullion in new[]{-1.44f,-.25f,1.06f})Box(trim,V(mullion,1.52f,1.582f),V(.037f,2.04f,.040f));
        Box(oak,V(1.13f,1.21f,1.615f),V(.024f,.31f,.046f));
        Box(stone,V(0,.34f,1.489f),V(w,.26f,.093f));
        Box(edge,V(0,.475f,1.544f),V(4.73f,.05f,.17f));
        Box(trim,V(-2.59f,1.42f,-.07f),V(.09f,1.65f,2.28f));
        Part(window,quad,V(-2.643f,1.42f,-.07f),V(2.17f,1.53f,1),90);
        Box(trim,V(-2.658f,1.44f,-.46f),V(.042f,1.58f,.036f));
        Box(metal,V(0,2.74f,1.72f),V(w+.06f,.080f,.65f));
        Part(sign,quad,V(0,3.06f,1.502f),V(2.60f,.47f,1),180);
        Part(sign,quad,V(-2.582f,2.72f,.03f),V(2.10f,.40f,1),90);
        // Straight apron follows the facade and stops against the lane-edge paving.
        Box(edge,V(0,.095f,1.96f),V(w+.18f,.14f,.85f));
        var list=new List<CombineInstance>();var tmp=new List<Mesh>();var mats=new List<Material>();
        foreach(var pair in batches){var mesh=new Mesh();mesh.CombineMeshes(pair.Value.ToArray(),true,true);tmp.Add(mesh);mats.Add(pair.Key);
            list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.identity});}
        var combined=new Mesh();combined.CombineMeshes(list.ToArray(),false,false);cf.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(combined,"BaramgyeolCafe");
        renderer.sharedMaterials=mats.ToArray();foreach(var part in tmp)Object.DestroyImmediate(part);
        var weather=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<JejuTimeWeatherController>(true)).First();
        weather.cafeWindows=window;weather.cafeSign=sign;
        weather.villageSurfaces=weather.villageSurfaces.Concat(new[]{window,sign}).ToArray();Sync(weather);return true;
    }
}
}

