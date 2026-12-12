using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Linq;
using System.Collections.Generic;
using JejuCozyLoft;
using UdonSharpEditor;
using O=UnityEngine.Object;
using static UnityEngine.Mathf;

public static class JejuShopBay{
    const string F="Assets/JejuCozyLoft/GuestFixtures/";
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly Vector3 centre=P(-15.2039f,-1.4144f,-19.9059f);
    static bool Within(Vector3 q){
        var d=q-centre;
        return Abs(d.x)<2.31f && Abs(d.y)<1.11f && Abs(d.z)<1.66f;
    }
    static void D(Component c){
        EditorUtility.SetDirty(c);
        if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
    }
    // The old windows and wheels have been batched by material across the entire
    // town. Remove only complete faces of this car. Retained vertices, UV2 and
    // renderer-specific lightmap scale and offset stay in their original order.
    static void Retire(){
        var shell=GameObject.Find("GuestHouseFixtures/BodyPanels/JejuCar_ChevySpark_Blue_Body");
        if(!shell)throw new Exception("Check the shop body shell");
        var r=shell.GetComponent<MeshRenderer>();
        if(!Within(r.bounds.center)||!r.enabled)throw new Exception("Unexpected shop vehicle");
        var bits=new Dictionary<string,int>{
            {"TruckBlue",36},{"ObsidianBlack",708},{"MultimeterYellow",12},{"MetalDark",144},
            {"LensGloss",84},{"FishingLampCool",24},{"ChromeMirror",220},
            {"CeramicWhite",48},{"CamelliaRed",24},{"BambuAluminum",48}
        };
        var root=GameObject.Find("WorldRoot/Jeju_Neighborhood_Vista").transform;
        foreach(var entry in bits){
            string key=entry.Key;
            var node=root.Find("Vista_Kit_"+key);
            var f=node.GetComponent<MeshFilter>();var previous=f.sharedMesh;
            if(previous.subMeshCount!=1)throw new Exception("Expected single atlas "+key);
            var v=previous.vertices.Select(node.TransformPoint).ToArray();
            var t=previous.triangles;var keep=new List<int>();
            for(int i=0;i<t.Length;i+=3){
                bool a=Within(v[t[i]]),b=Within(v[t[i+1]]),c=Within(v[t[i+2]]);
                if((a||b||c)&&!(a&&b&&c))throw new Exception("Mixed surface in cut "+key);
                if(a)continue;
                keep.Add(t[i]);keep.Add(t[i+1]);keep.Add(t[i+2]);
            }
            int count=(t.Length-keep.Count)/3;
            if(count!=entry.Value)throw new Exception("Unexpected number of removed faces "+key+" "+count);
            if(keep.Count==0){
                var old=node.GetComponent<MeshRenderer>();old.enabled=false;D(old);
            }else{
                var clean=O.Instantiate(previous);
                clean.name="Shop yard "+key;clean.SetTriangles(keep,0,false);
                var bounds=new Bounds(previous.vertices[keep[0]],Vector3.zero);var data=clean.vertices;
                foreach(int k in keep)bounds.Encapsulate(data[k]);
                clean.bounds=bounds;
                f.sharedMesh=IslandDrive.Save(clean,F+clean.name+".asset");D(f);
            }
        }
        r.enabled=false;D(r);
        Debug.Log("BLUE BAY removed "+bits.Values.Sum()+" vehicle details; all other atlas faces retained.");
    }
    static void Platform(Transform bay,Mesh mesh,Material body){
        // A two percent fall to the seaward drain. The rear approach follows the
        // previous paving instead of leaving a step where it meets the shop path.
        var t=new JejuWaterfront.Trim();
        var baseColor=new Color32(121,119,109,70);
        var stone=new Color32(68,70,66,70);
        var iron=new Color32(62,66,65,40);
        var paint=new Color32(197,192,170,130);
        var stop=new Color32(39,39,35,160);
        var amber=new Color32(202,152,51,130);
        const float X=1.39f,Z=2.31f;
        float Elevation(float x,float z){
            float entry=1-SmoothStep(0,1,InverseLerp(-2.31f,-1.496f,z));
            return -entry*Clamp(.209f-.139f*x,.001f,.412f);
        }
        Vector3 Q(float x,float z)=>P(x,Elevation(x,z),z);
        Color32 Concrete(float x,float z){
            float side=1-SmoothStep(0,1,InverseLerp(.523f,1.12f,Abs(x)));
            float ends=1-SmoothStep(0,1,InverseLerp(1.19f,2.031f,Abs(z)));
            float tyre=Exp(-34*(Pow(Abs(x)-.735f,2)+Pow(Abs(z)-1.198f,2)));
            float shade=1-.37f*side*ends-.24f*tyre;
            byte Tone(float b)=>(byte)Clamp(b*shade,0,255);
            return new Color32(Tone(127),Tone(124),Tone(111),70);
        }
        float[] xs={-X,-1.14f,-.93f,-.734f,-.563f,0,.563f,.734f,.93f,1.14f,X};
        float[] zs={-Z,-2.06f,-1.84f,-1.512f,-1.329f,-1.195f,-1.02f,-.68f,0,.69f,1.024f,1.198f,1.361f,1.85f,2.04f,Z};
        for(int i=1;i<xs.Length;i++)for(int j=1;j<zs.Length;j++){
            float x0=xs[i-1],x1=xs[i],z0=zs[j-1],z1=zs[j];
            int k=t.paint.Count;
            t.Quad(Q(x0,z0),Q(x1,z0),Q(x1,z1),Q(x0,z1),Vector3.up,baseColor,x0,z0);
            t.paint[k]=Concrete(x0,z0);t.paint[k+1]=Concrete(x1,z0);
            t.paint[k+2]=Concrete(x1,z1);t.paint[k+3]=Concrete(x0,z1);
        }
        void Side(Vector3 a,Vector3 b,Vector3 d){
            t.Quad(a,b,b-Vector3.up*.537f,a-Vector3.up*.537f,d,stone);
        }
        for(int i=1;i<zs.Length;i++)foreach(int sign in new[]{-1,1})
            Side(Q(sign*X,zs[i-1]),Q(sign*X,zs[i]),Vector3.right*sign);
        Side(Q(-X,Z),Q(X,Z),Vector3.forward);
        var up=Vector3.up;
        foreach(int s in new[]{-1,1}){
            float x=s*.739f;
            t.Beam(P(x-.354f,.068f,1.563f),P(x+.354f,.068f,1.563f),up,.151f,.14f,stop,.036f);
            for(int j=-1;j<=1;j++){
                float xx=x+j*.191f;
                t.Beam(P(xx-.049f,.072f,1.563f),P(xx+.049f,.072f,1.563f),up,.156f,.142f,amber,.036f);
            }
            t.Beam(P(s*1.104f,.004f,-1.472f),P(s*1.104f,.004f,1.937f),up,.063f,.006f,paint);
            t.Beam(P(s*1.21f,.004f,1.939f),P(s*.163f,.004f,1.939f),up,.063f,.006f,paint);
        }
        t.Beam(P(-1.288f,.004f,-1.47f),P(-1.288f,.004f,2.28f),up,.142f,.008f,stop);
        for(int i=0;i<56;i++){
            float z=-1.421f+i*.0665f;
            t.Beam(P(-1.215f,.014f,z),P(-1.361f,.014f,z),up,.026f,.021f,iron);
        }
        var trim=GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
        var apron=IslandDrive.Model("Third parking space",bay,t.Bake("Volcanic concrete slab"),trim);
        var road=apron.gameObject.AddComponent<MeshCollider>();road.sharedMesh=apron.GetComponent<MeshFilter>().sharedMesh;
        var car=IslandDrive.Model("Harbour blue hatchback",bay,mesh,body);
        var c0=car.gameObject.AddComponent<BoxCollider>();c0.center=P(0,.545f,0);c0.size=P(1.669f,.81f,3.456f);
        var c1=car.gameObject.AddComponent<BoxCollider>();c1.center=P(0,1.15f,-.211f);c1.size=P(1.439f,.604f,2.13f);
        Physics.SyncTransforms();
        foreach(float x in new[]{-.731f,.731f})foreach(float z in new[]{-1.198f,1.198f}){
            var start=bay.TransformPoint(P(x,.127f,z));
            if(!road.Raycast(new Ray(start,-bay.up),out var h,.32f)||Abs(h.distance-.127f)>.003f)
                throw new Exception("Shop parking contact");
        }
    }
    public static void Fit(){
        if(GameObject.Find("Shop parking pad"))return;
        if(SceneManager.GetActiveScene().path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new Exception("Expected Loft");
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        if(!wx||!wx.eastCompact||wx.eastBody.shader.name!="Jeju/Coastal enamel")throw new Exception("Missing coachwork");
        Retire();
        var tint=new Material(Shader.Find("Jeju/Coastal enamel")){name="Deep strait pearl"};
        tint.SetColor("_Color",new Color(.149f,.327f,.483f));tint.SetFloat("_Parked",1);
        tint=IslandDrive.Save(tint,F+"Deep strait pearl.mat");
        wx.villageSurfaces=wx.villageSurfaces.Append(tint).Distinct().ToArray();
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(tint).Distinct().ToArray();
        var parent=GameObject.Find("Harbour rest stops").transform;
        var bay=new GameObject("Shop parking pad").transform;bay.SetParent(parent,false);
        var forward=P(-.978148f,.033f,.207911f);
        var side=P(.207911f,.032f,.978148f);
        bay.SetPositionAndRotation(P(-15.204f,-1.938f,-19.906f),Quaternion.LookRotation(forward,Vector3.Cross(forward,side)));
        if(Vector3.Dot(bay.up,Vector3.up)<.995f)throw new Exception("Apron normal");
        Platform(bay,wx.eastCompact.GetComponent<MeshFilter>().sharedMesh,tint);
        UdonSharpEditorUtility.CopyProxyToUdon(wx);D(wx);D(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
        EditorSceneManager.MarkSceneDirty(bay.gameObject.scene);
    }
}
