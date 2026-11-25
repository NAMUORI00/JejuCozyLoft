using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static Texture2D ImportGroundMap(string surface, bool packed)
    {
        string path=F+"Ground"+surface+(packed?"Detail.png":"Color.jpg");
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(!importer)throw new InvalidOperationException("Missing scan "+path);
        importer.sRGBTexture=!packed;
        importer.alphaIsTransparency=false;
        importer.mipmapEnabled=true;
        importer.maxTextureSize=packed?1024:2048;
        importer.anisoLevel=8;
        importer.filterMode=FilterMode.Trilinear;
        importer.wrapMode=TextureWrapMode.Repeat;
        if(packed){
            var desktop=importer.GetPlatformTextureSettings("Standalone");
            desktop.overridden=true;desktop.format=TextureImporterFormat.BC7;
            desktop.maxTextureSize=1024;importer.SetPlatformTextureSettings(desktop);
        }
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material ScannedGround(string name,float meters,Color tint,float relief)
    {
        var shader=Shader.Find("Jeju/Scanned Ground");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Ground shader failed");
        string path=F+"Scanned"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}
        material.SetTexture("_MainTex",ImportGroundMap(name,false));
        material.SetTexture("_Detail",ImportGroundMap(name,true));
        material.SetFloat("_Meters",meters);
        material.SetFloat("_Relief",relief);
        material.SetColor("_Color",tint);
        Record(material);
        return material;
    }

    static bool FinishExteriorGround(Scene scene)
    {
        if(root.Find("SurveyedGateLane"))return false;
        var road=ScannedGround("Road",4.04f,new Color(.87f,.89f,.91f),.64f);
        var lane=ScannedGround("Lane",2f,new Color(.84f,.86f,.87f),.63f);
        var meadow=ScannedGround("Meadow",2.51f,new Color(.85f,.93f,.79f),.77f);
        var turf=ScannedGround("Turf",2f,new Color(.84f,.93f,.77f),.70f);
        var slab=ScannedGround("Pavement",2f,new Color(.88f,.88f,.85f),.60f);
        var gravel=ScannedGround("Shoulder",2f,new Color(.65f,.66f,.63f),.80f);
        meadow.SetTexture("_OtherColor",turf.mainTexture);meadow.SetFloat("_Vegetation",.73f);Record(meadow);
        var hillTransform=T("Inland_Hallasan");var hillMaterial=hillTransform.GetComponent<Renderer>().sharedMaterial;
        hillMaterial.SetTexture("_FieldGround",meadow.mainTexture);hillMaterial.SetFloat("_ScannedField",1);Record(hillMaterial);
        var weather=scene.GetRootGameObjects().SelectMany(obj=>obj.GetComponentsInChildren<JejuTimeWeatherController>(true)).Single();
        foreach(var renderer in scene.GetRootGameObjects().SelectMany(obj=>obj.GetComponentsInChildren<MeshRenderer>(true))){
            Material forced=null;
            switch(renderer.name){
                case "Inland_Lane":case "Inland_InnerLane":renderer.enabled=false;Record(renderer);continue;
                case "Jeju_Hillside_Terrain":forced=meadow;break;
                case "Court_PathPavers":case "Paver":forced=slab;break;
                case "Court_Floor":forced=gravel;break;
                case "Jeju_Olle_CobbleLane":forced=road;break;
                case "Vista_Kit_CobbleLane":forced=gravel;break;
            }
            var materials=renderer.sharedMaterials;
            bool changed=false;
            for(int i=0;i<materials.Length;i++){
                if(!materials[i])continue;
                Material replacement=forced;
                if(materials[i].name=="CoastAsphalt")replacement=renderer.name=="CrossVillageRoad"?road:lane;
                if(materials[i].name=="DistrictKerbstone")replacement=slab;
                if(replacement){materials[i]=replacement;changed=true;}
            }
            if(changed){renderer.sharedMaterials=materials;Record(renderer);}
        }
        var hill=new GroundPatch(hillTransform);
        var coast=new GroundPatch(T("Jeju_Hillside_Terrain"));
        float Grade(Vector2 p){return hill.Height(p.x,p.y,coast.Height(p.x,p.y,-.9f))+.105f;}
        var verts=new List<Vector3>();var triangles=new[]{new List<int>(),new List<int>()};
        // Sample the two verges and the crossfall separately. The terminal cross sections
        // match the neighbouring ribbon's two endpoints and its linear interpolation in Y.
        const int segments=64,widthSteps=8;
        const float half=2.15f;
        Vector2 Center(float f){return Vector2.Lerp(new Vector2(-19.7f,8.29f),new Vector2(19.7f,10.01f),f);}
        Vector2 Across(float f){
            var normal=new Vector2(-1.72f,39.4f).normalized;
            var west=new Vector2(-.69f,8.3f).normalized;
            var east=new Vector2(.01f,8.3f).normalized;
            if(f<.06f)return Vector2.Lerp(west,normal,f/.06f).normalized;
            return Vector2.Lerp(normal,east,Mathf.Clamp01((f-.94f)/.06f)).normalized;
        }
        void Strip(int length,int width,int sub,Func<int,int,Vector3> point)
        {
            int start=verts.Count;
            for(int i=0;i<=length;i++)for(int j=0;j<=width;j++)verts.Add(point(i,j));
            for(int i=0;i<length;i++)for(int j=0;j<width;j++){
                int a=start+i*(width+1)+j,b=a+width+1;
                var upward=Vector3.Cross(verts[a+1]-verts[a],verts[b]-verts[a]).y>0;
                triangles[sub].AddRange(upward?new[]{a,a+1,b,a+1,b+1,b}:new[]{a,b,a+1,a+1,b,b+1});
            }
        }
        Vector3 SurfacePoint(int i,float d){
            float t=i/(float)segments;var centre=Center(t);var side=Across(t);var p=centre+side*d;
            float straight=Mathf.Lerp(Grade(centre-side*half),Grade(centre+side*half),(d+half)/(2*half));
            float edgeCorrection=Mathf.Clamp01(Mathf.Min(i,segments-i)*.5f);
            float y=Mathf.Lerp(straight,Grade(p),edgeCorrection);
            return V(p.x,y,p.y);
        }
        Strip(segments,widthSteps,0,(i,j)=>SurfacePoint(i,Mathf.Lerp(-half,half,j/(float)widthSteps)));
        foreach(int side in new[]{-1,1}){
            // Leave a clear mouth where the lane turns behind the houses.
            for(int i=0;i<segments;i++){
                if(side>0 && Mathf.Abs(Center((i+.5f)/segments).x-4.4f)<1.68f)continue;
                int section=i;
                Strip(1,1,1,(k,j)=>{
                    int index=section+k;float t=index/(float)segments;
                    float shoulder=(.14f+.045f*Mathf.Sin(t*24+side))*Mathf.Clamp01(Mathf.Min(index,segments-index)*.5f);
                    var inner=SurfacePoint(index,side*half);var p=Center(t)+Across(t)*side*(half+j*shoulder);
                    return j==0?inner:V(p.x,Mathf.Min(inner.y,Grade(p))-.077f*Mathf.Clamp01(shoulder/.10f),p.y);
                });
            }
        }
        var innerStart=Center((4.4f+19.7f)/39.4f);
        var crossDir=Across(.6f);var junction=innerStart+crossDir*half;
        Vector2 alongMain=new Vector2(39.4f,1.72f).normalized;
        Vector2 linkDirection=new Vector2(.17f,(28.6f+2.15f*Mathf.Sin(5.4f*.044f)-3.22f-23.55f)/6).normalized;
        Vector2 linkWidth=new Vector2(linkDirection.y,-linkDirection.x);
        Strip(24,6,0,(i,j)=>{
            float t=i/24f,side=(j/6f*2-1)*1.23f;
            var start=junction+alongMain*side;var end=new Vector2(4.4f,23.55f)+linkWidth*side;
            var p=Vector2.Lerp(start,end,t);
            // Use the shared main-road edge profile at the T junction.
            float index=(start.x-(Center(0)+crossDir*half).x)/39.4f*segments;
            int k=Mathf.Clamp(Mathf.FloorToInt(index),0,segments-1);
            float seam=Mathf.Lerp(SurfacePoint(k,half).y,SurfacePoint(k+1,half).y,index-k);
            float endHeight=Mathf.Lerp(Grade(new Vector2(4.4f,23.55f)-linkWidth*1.23f),Grade(new Vector2(4.4f,23.55f)+linkWidth*1.23f),j/6f);
            float y=i==0?seam:i==24?endHeight:Grade(p);
            return V(p.x,y,p.y);
        });
        var mesh=new Mesh();mesh.SetVertices(verts);mesh.subMeshCount=2;
        for(int i=0;i<2;i++)mesh.SetTriangles(triangles[i],i);
        mesh.SetUVs(0,verts.Select(p=>new Vector2(p.x,p.z)).ToList());
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        var obj=New("SurveyedGateLane",Vector3.zero);
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,"SurveyedGateLane");
        obj.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{lane,gravel};
        weather.outdoorWeatherMaterials=weather.outdoorWeatherMaterials.Concat(new[]{road,lane,meadow,turf,slab,gravel}).Distinct().ToArray();
        Sync(weather);
        return true;
    }
}
}

