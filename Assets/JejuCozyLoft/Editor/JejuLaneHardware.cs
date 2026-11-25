using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{

    static bool ConnectStreetVisibility()
    {
        string path=F+"LaneSkyVisibility.png";
        var map=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!map)throw new System.InvalidOperationException("Missing baked street visibility "+path);
        bool changed=false;
        foreach(var name in new[]{"Road","Lane","Meadow","Turf","Pavement","Shoulder"}){
            var ground=M("Scanned"+name);
            if(ground.GetTexture("_StreetVisibility")==map)continue;
            ground.SetTexture("_StreetVisibility",map);Record(ground);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(ground);changed=true;
        }
        var lime=M("Inland_MineralRender");
        if(lime&&lime.GetFloat("_MineralFacade")<.5f){
            lime.SetFloat("_MineralFacade",1);
            lime.SetTexture("_FacadeGrain",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/wall_plaster_diff.jpg"));
            Record(lime);UnityEditor.AssetDatabase.SaveAssetIfDirty(lime);changed=true;
        }
        return changed;
    }
    static bool FinishStreetDetails(Scene scene)
    {
        if(root.Find("LaneDrainageIronwork"))return ConnectStreetVisibility();
        
        var lane=root.Find("SurveyedGateLane");
        var survey=new GroundPatch(lane);
        var terrain=new GroundPatch(T("Jeju_Hillside_Terrain"));
        Vector3 OnRoad(float x,float z,float rise=0){return V(x,survey.Height(x,z,-100)+rise,z);}
        // Both lamp heads and diffusers follow the pole and retain their night-time controls.
        var renderers=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
        var pole=renderers.First(r=>r.name.StartsWith("Inland_LampPole")&&r.bounds.center.x>5);
        float nextZ=9.15f+.04365f*pole.bounds.center.x+2.48f;
        float shift=nextZ-pole.bounds.center.z;
        float rise=terrain.Height(pole.bounds.center.x,nextZ,-.28f)-pole.bounds.min.y-.035f;
        foreach(var r in renderers){
            if((r.name.StartsWith("Inland_Lamp")||r.name.StartsWith("Inland_AlleyLight"))&&Mathf.Abs(r.bounds.center.x-pole.bounds.center.x)<.24f){
                r.transform.position+=V(0,rise,shift);Record(r.transform);
            }
            if(r.name.StartsWith("Inland_Kerb")){r.enabled=false;Record(r);}
        }
        // Place the hatchback on its tyres. The old parking transform used the lower body shell.
        var car=root.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="ParkedHatchback");
        var bay=root.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="ParkingBay");
        var bayMesh=new GroundPatch(bay.transform);float y=bayMesh.Height(car.bounds.center.x,car.bounds.center.z,-100);
        if(y> -90 && Mathf.Abs(car.bounds.min.y-y)>.007f){
            car.transform.position+=Vector3.up*(y+.003f-car.bounds.min.y);Record(car.transform);
        }
        var iron=Surface("CastStreetIron",new Color(.28f,.30f,.30f),.30f,.58f);
        var lip=Surface("CastStreetLip",new Color(.39f,.40f,.39f),.33f,.54f);
        var recess=Surface("DrainChannelInterior",new Color(.095f,.11f,.115f),.11f,.09f);
        var verts=new List<Vector3>();var indices=new[]{new List<int>(),new List<int>(),new List<int>()};
        void Quad(int slot,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int k=verts.Count;verts.AddRange(new[]{a,b,c,d});
            bool up=Vector3.Cross(b-a,c-a).y>=0;
            indices[slot].AddRange(up?new[]{k,k+1,k+2,k,k+2,k+3}:new[]{k,k+2,k+1,k,k+3,k+2});
        }
        const float cx=5.9f,cz=9.74f;
        Vector3 Polar(float r,float a,float h){return OnRoad(cx+Mathf.Cos(a)*r,cz+Mathf.Sin(a)*r,h);}
        void Ring(float r0,float r1,float h,int slot){
            for(int i=0;i<72;i++){float a=i*Mathf.PI/36,b=(i+1)*Mathf.PI/36;
                Quad(slot,Polar(r0,a,h),Polar(r1,a,h),Polar(r1,b,h),Polar(r0,b,h));}
        }
        Ring(0,.328f,.004f,0);Ring(.275f,.281f,.006f,1);Ring(.306f,.314f,.007f,2);Ring(.316f,.328f,.008f,1);
        for(int row=0;row<3;row++){
            int count=10+row*6;float r=.079f+row*.075f;
            for(int i=0;i<count;i++){
                float a=Mathf.PI*2*(i+row*.31f)/count,half=.98f/count;
                Quad(1,Polar(r-.015f,a,.007f),Polar(r,a-half,.007f),Polar(r+.015f,a,.007f),Polar(r,a+half,.007f));
            }
        }
        Ring(.031f,.036f,.007f,1);
        foreach(float x in new[]{-2.7f,7.74f,14.81f}){
            float z=9.15f+.04365f*x-1.89f;
            Vector3 Grate(float u,float v,float h)=>OnRoad(x+u-.04365f*v,z+v+.04365f*u,h);
            void Plate(float a,float b,float c,float d,float h,int slot){Quad(slot,Grate(a,c,h),Grate(a,d,h),Grate(b,d,h),Grate(b,c,h));}
            Plate(-.32f,.32f,-.14f,.14f,.004f,2);
            Plate(-.32f,.32f,-.14f,-.118f,.008f,1);Plate(-.32f,.32f,.118f,.14f,.008f,1);
            Plate(-.32f,-.30f,-.118f,.118f,.008f,1);Plate(.30f,.32f,-.118f,.118f,.008f,1);
            for(int i=0;i<12;i++)Plate(-.285f+i*.051f,-.265f+i*.051f,-.118f,.118f,.007f,0);
            Plate(-.30f,.30f,-.012f,.012f,.009f,1);
        }
        var mesh=new Mesh();mesh.SetVertices(verts);mesh.subMeshCount=3;
        for(int i=0;i<3;i++)mesh.SetTriangles(indices[i],i);
        mesh.SetUVs(0,verts.Select(p=>new Vector2(p.x,p.z)).ToList());mesh.RecalculateNormals();mesh.RecalculateTangents();
        var hardware=New("LaneDrainageIronwork",Vector3.zero);
        hardware.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,"LaneDrainageIronwork");
        hardware.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{iron,lip,recess};
        BakeStreetContact(scene);ConnectStreetVisibility();
        return true;
    }
}
}

