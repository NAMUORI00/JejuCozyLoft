using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using Object=UnityEngine.Object;
namespace JejuCozyLoft.Editor {
public static partial class JejuGuestLayout {
    static void KitchenWall(string id,float z,float left,float right,float bottom,float top,float zmin,float zmax){
        float[] xs={4.786f,left,right,8.365f};float[] ys={-.124f,bottom,top,3.555f};
        var mesh=new Mesh();var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int i=v.Count;var normal=Vector3.Cross(b-a,c-a).normalized;
            foreach(var p in new[]{a,b,c,d}){v.Add(p);uv.Add(Mathf.Abs(normal.y)>.5f?new Vector2(p.x,p.z)*.72f:Mathf.Abs(normal.z)>.5f?new Vector2(p.x,p.y)*.72f:new Vector2(p.z,p.y)*.72f);}
            tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
        }
        for(int i=0;i<3;i++)for(int k=0;k<3;k++){
            if(i==1&&k==1)continue;float a=xs[i],b=xs[i+1],c=ys[k],d=ys[k+1];
            Quad(V(a,c,zmax),V(b,c,zmax),V(b,d,zmax),V(a,d,zmax));
            Quad(V(a,c,zmin),V(a,d,zmin),V(b,d,zmin),V(b,c,zmin));
        }
        Quad(V(left,bottom,zmin),V(left,bottom,zmax),V(right,bottom,zmax),V(right,bottom,zmin));
        Quad(V(left,top,zmin),V(right,top,zmin),V(right,top,zmax),V(left,top,zmax));
        Quad(V(left,bottom,zmin),V(left,top,zmin),V(left,top,zmax),V(left,bottom,zmax));
        Quad(V(right,bottom,zmin),V(right,bottom,zmax),V(right,top,zmax),V(right,top,zmin));
        mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
        var t=New(id,Vector3.zero);t.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,id);
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=M("Mat_PlasterWall");
        void Box(float x1,float x2,float y1,float y2){
            var c=t.gameObject.AddComponent<BoxCollider>();c.center=V((x1+x2)/2,(y1+y2)/2,z);c.size=V(x2-x1,y2-y1,zmax-zmin);
        }
        Box(xs[0],left,ys[0],ys[3]);Box(right,xs[3],ys[0],ys[3]);Box(left,right,ys[0],bottom);Box(left,right,top,ys[3]);
    }
    static void FitKitchenWindows(){
        foreach(var id in new[]{"Wing_Wall_N_Left","Wing_Wall_N_Right","Wing_Wall_N_Sill","Wing_Wall_N_Lintel","Wing_Wall_S"})Hide(T(id));
        KitchenWall("KitchenSeaWindowWall",-2.64f,5.80f,7.96f,1.17f,2.16f,-2.71f,-2.57f);
        KitchenWall("KitchenCourtWindowWall",1.48f,6.22f,7.77f,1.27f,2.29f,1.41f,1.55f);
        var frame=M("Mat_WalnutVeneer");
        foreach(float x in new[]{6.22f,7.77f})Shape("KitchenCourtJamb",V(x,1.78f,1.478f),V(.044f,1.064f,.161f),frame);
        foreach(float y in new[]{1.27f,2.29f})Shape("KitchenCourtRail",V(6.995f,y,1.478f),V(1.59f,.041f,.165f),frame);
        Shape("KitchenCourtWindow",V(6.995f,1.78f,1.479f),V(1.55f,1.02f,.012f),M("Mat_GlassClear"),true);
        Shape("KitchenCourtInteriorSill",V(6.995f,1.242f,1.442f),V(1.645f,.025f,.204f),frame);
        // Collision and pickup components follow the same world-space move as the island and its tableware.
        var delta=V(-.24f,0,-.68f);var move=new HashSet<Transform>();
        foreach(var t in original.Where(t=>t&&t.gameObject.activeInHierarchy)){
            if(t.name.StartsWith("Kitchen_Island_Stool")){Hide(t);continue;}
            if(t.name.StartsWith("Kitchen_Island_")||t.name.StartsWith("Prop_Tangerine")||t.name=="Prop_Teapot"||t.name=="LagerPickup"||t.name=="ChipsPickup")move.Add(t);
            var r=t.GetComponent<MeshRenderer>();if(!r)continue;
            var p=r.bounds.center;if(p.x>5.9f&&p.x<6.65f&&p.z>-1.13f&&p.z<.36f&&r.bounds.min.y>=.898f&&r.bounds.max.y<1.30f){
                var body=t.GetComponentInParent<Rigidbody>();move.Add(body?body.transform:t);
            }
        }
        foreach(var t in move.Where(t=>!move.Any(a=>a!=t&&t.IsChildOf(a)))){t.position+=delta;Record(t);}
        foreach(var c in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="IslandPendantCanopy"))c.position+=delta;
    }
    static void FinishGardenPlants(){
        foreach(var n in new[]{"CC0_Console_Plant","CC0_Mirror_Plant","CC0_TerraceCorner_Plant","CC0_Desk_ShelfPlant"})Hide(T(n));
        var tray=T("Home_ConsoleTray");var remote=T("Home_TVRemote");tray.position+=V(.54f,0,0);remote.position+=V(.54f,0,0);Record(tray);Record(remote);
        SpringPrefab("ParlorTree","LivingRoomPlanter",V(-2.15f,0,2.46f));
        SpringPrefab("TablePeperomia","ConsolePeperomia",V(.235f,.465f,2.49f));
        var shelf=SpringPrefab("TablePeperomia","StudyShelfPeperomia",V(4.535f,1.892f,-1.66f));shelf.localScale=Vector3.one*.84f;Record(shelf);
        var mat=Surface("SpringHonedConsoleStone",new Color(.77f,.74f,.68f),.21f);Skin(T("MediaConsole_Top"),mat);
    }
    static void TuneCoastMaterials(){
        var satin=Surface("SpringSatinAlloy",new Color(.48f,.50f,.51f),.41f,.44f);
        var lens=Surface("SpringParkedLens",new Color(.53f,.57f,.56f),.47f,.16f);
        foreach(var r in original.Where(t=>t).Select(t=>t.GetComponent<MeshRenderer>()).Where(r=>r&&r.enabled&&r.gameObject.activeInHierarchy)){
            string id=r.name;bool kit=id.StartsWith("Vista_Kit_"),car=id.StartsWith("JejuCar_")||id=="SportageInBay",shop=id.StartsWith("Vista_ShopKit_");
            if(!kit&&!car&&!shop)continue;
            var mats=r.sharedMaterials;bool changed=false;
            for(int k=0;k<mats.Length;k++){
                var old=mats[k];if(!old)continue;var n=old.name;
                if(n=="Mat_ChromeMirror"||n=="Mat_BambuAluminum")mats[k]=satin;
                else if(n=="Mat_FishingLampCool"&&(car||kit&&r.bounds.min.z>-36f))mats[k]=lens;
                else if(n.StartsWith("Clearcoat")||n.Contains("CarPaint")||n=="Mat_TruckBlue"){
                    var paint=Surface("SpringFinish_"+n,old.color,.49f,.20f);mats[k]=paint;
                }else continue;changed=true;
            }
            if(changed){r.sharedMaterials=mats;Record(r);}
        }
    }
    static void FitVanityMirror(Scene scene){
        var main=original.Where(t=>t).Select(t=>t.GetComponent<JejuMirrorController>()).First(c=>c&&c.televisionFeed);
        var b=T("Bath_Mirror_Glass").GetComponent<Renderer>().bounds;
        var v=Object.Instantiate(main.mirrorHQ,root);v.name="BathroomSilverMirror";v.transform.SetPositionAndRotation(V(b.center.x,b.center.y,b.max.z+.003f),Quaternion.Euler(0,180,0));v.transform.localScale=V(b.size.x,b.size.y,1);
        MirrorMode(v,false,512,null);var comp=v.GetComponents<Component>().First(c=>c.GetType().Name.Contains("MirrorReflection"));var so=new SerializedObject(comp);
        so.FindProperty("m_ReflectLayers").intValue=LayerMask.GetMask("Default","Environment","Pickup","PickupNoEnvironment","Interactive","Player","MirrorReflection","Walkthrough");so.ApplyModifiedPropertiesWithoutUndo();Record(comp);
        var shader=Shader.Find("Jeju/SilveredVanity");var mat=M("SpringVanityGlass");if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,F+"SpringVanityGlass.mat");}
        v.GetComponent<MeshRenderer>().sharedMaterial=mat;v.SetActive(false);main.vanityMirror=v;Sync(main);
        var zone=New("VanityApproach",V(-4.65f,1.10f,1.43f));var box=zone.gameObject.AddComponent<BoxCollider>();box.isTrigger=true;box.size=V(2.15f,2.22f,1.90f);
        var cc=zone.gameObject.AddUdonSharpComponent<JejuMirrorController>();cc.startEnabledLQ=false;cc.vanityOwner=main;Sync(cc);
    }
}}

