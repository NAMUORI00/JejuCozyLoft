using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool FillInlandBlock()
    {
        if(root.Find("SamyangVillageBlock"))return false;
        var block=New("SamyangVillageBlock",Vector3.zero,root);
        var coast=new GroundPatch(T("Jeju_Hillside_Terrain"));var hill=new GroundPatch(T("Inland_Hallasan"));
        float Ground(float x,float z){float y=hill.Height(x,z,coast.Height(x,z,-10000));return y < -9990f ? -.29f:y;}
        var weather=original.Select(t=>t?t.GetComponent<JejuTimeWeatherController>():null).First(c=>c);
        var white=M("DistrictLimeRender");var granite=M("CourtyardSlate");var basalt=M("Inland_Basalt");var metal=M("Mat_MetalDark");var wood=M("Mat_WoodDeck");
        var warm=weather.districtWarmGlass;var cool=weather.districtQuietGlass;
        var closed=Surface("SmokedResidentialGlass",new Color(.13f,.20f,.23f),.58f);
        var brick=Surface("VillaClayBrick",new Color(.53f,.39f,.33f),.18f);
        var shade=Surface("GrillCanvas",new Color(.33f,.28f,.22f),.17f);
        var fascia=Surface("GrillExteriorSign",Color.white,.21f,0,"DoldamGrillSign");
        var menu=Surface("GrillMenu",Color.white,.18f,0,"GrillMenuBoard");
        fascia.EnableKeyword("_EMISSION");fascia.SetTexture("_EmissionMap",fascia.mainTexture);Record(fascia);
        var pv=Surface("SolarCarportGlass",Color.white,.65f,.17f,"CarportPVCells");var silver=M("Mat_BambuAluminum");
        var opal=M("LaneOpal");var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");var pipe=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        var front=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var batches=new Dictionary<string,Dictionary<Material,List<CombineInstance>>>();
        Vector3 origin=Vector3.zero;Quaternion yaw=Quaternion.identity;string zone="";
        void Part(Mesh mesh,Vector3 pos,Vector3 size,Material mat,Quaternion local){
            if(!batches.TryGetValue(zone,out var layer))batches[zone]=layer=new Dictionary<Material,List<CombineInstance>>();
            if(!layer.TryGetValue(mat,out var members))layer[mat]=members=new List<CombineInstance>();
            members.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(origin+yaw*pos,yaw*local,size)});
        }
        void Box(Vector3 pos,Vector3 size,Material mat,float pitch=0){Part(cube,pos,size,mat,Quaternion.Euler(pitch,0,0));}
        void Cylinder(Vector3 pos,float dia,float h,Material mat){Part(pipe,pos,V(dia,h*.5f,dia),mat,Quaternion.identity);}
        void Sign(Vector3 pos,float w,float h,Material mat){Part(front,pos,V(w,h,1),mat,Quaternion.identity);}
        void Site(string name,float x,float z,float angle){origin=V(x,Ground(x,z),z);yaw=Quaternion.Euler(0,angle,0);zone=name;}
        void Foot(float width,float depth){
            float low=origin.y, high=low;
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
                var c=origin+yaw*V(i*width*.5f,0,j*depth*.5f);float y=Ground(c.x,c.z);low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
            origin.y=high+.05f;float h=high-low+.32f;
            Box(V(0,.10f-h*.5f,0),V(width,h,depth),granite);
        }
        void Bay(Vector3 p,float width,float ht,int index,bool balcony){
            var pane=index%5==1||index%5==4?warm:index%5==0?closed:cool;
            Box(p,V(width+.13f,ht+.13f,.095f),metal);
            Box(p+V(0,0,-.066f),V(width,ht,.053f),pane);
            Box(p+V(width*.13f,0,-.102f),V(.055f,ht,.04f),metal);
            Box(p+V(0,-ht/2-.082f,-.065f),V(width+.23f,.092f,.28f),granite);
            if(balcony){
                Box(p+V(0,-ht/2-.08f,-.38f),V(width+.44f,.135f,.87f),white);
                Box(p+V(0,-ht/2+.60f,-.78f),V(width+.31f,.053f,.052f),metal);
                for(int j=0;j<6;j++)Box(p+V((j-2.5f)*(width+.24f)/5f,-ht/2+.25f,-.78f),V(.038f,.68f,.039f),metal);
            }
        }
        void Villa(string name,float x,float z,int floors,float w,float dep,float angle,int seed){
            Site(name,x,z,angle);Foot(w+.19f,dep+.18f);
            float h=floors*2.72f,frontZ=-.5f*dep,edge=w*.5f;
            Box(V(0,h*.5f+.10f,0),V(w,h,dep),seed%2==0?white:brick);
            Box(V(-edge+.43f,h*.5f+.10f,frontZ-.07f),V(.79f,h,.15f),seed%2==0?brick:white);
            for(int floor=0;floor<floors;floor++){
                float level=.10f+floor*2.72f;
                Box(V(0,level+2.70f,0),V(w+.28f,.145f,dep+.25f),granite);
                for(int i=0;i<3;i++){
                    float xx=(i-1)*w*.286f;
                    if(floor==0&&i==1){Box(V(xx,1.17f,frontZ-.066f),V(1.37f,2.12f,.11f),metal);
                        Box(V(xx,1.38f,frontZ-.14f),V(1.08f,1.39f,.05f),cool);
                        Box(V(xx,2.35f,frontZ-.35f),V(1.92f,.14f,.83f),metal);}
                    else Bay(V(xx,level+1.55f,frontZ-.04f),w*.195f,1.26f,seed+i+floor*3,floor>0&&i!=1&&(seed+i+floor)%3!=0);
                }
                foreach(int side in new[]{-1,1})foreach(int k in new[]{-1,1}){
                    Box(V(side*(edge+.041f),level+1.5f,k*dep*.237f),V(.090f,1.36f,1.53f),metal);
                    Box(V(side*(edge+.097f),level+1.5f,k*dep*.237f),V(.045f,1.18f,1.35f),(seed+floor+k)%3==0?warm:cool);
                }
            }
            Box(V(-w*.22f,h+.83f,dep*.17f),V(2.63f,1.50f,2.41f),white);
            Box(V(-w*.22f,h+1.62f,dep*.17f),V(2.78f,.13f,2.56f),metal);
            Cylinder(V(w*.30f,h+.61f,dep*.26f),1.25f,1.12f,granite);
        }
        Villa("WestThreeStoreyVilla",-5.9f,47,3,8.15f,6.65f,8,2);
        Villa("EastFourStoreyVilla",12.9f,53,4,8.80f,7.40f,-12,1);
        Villa("WestGardenFlats",-29,47,2,7.45f,5.8f,19,0);
        Villa("EastBrickFlats",33,48,3,7.9f,6.5f,-19,3);
        // Glass-fronted dining room, dark awning, exhaust stacks and a low stone terrace.
        Site("DoldamCharcoalGrill",2.85f,37.3f,3);const float width=8.40f,dep=5.70f;Foot(width+.28f,dep+.33f);
        Box(V(0,1.71f,.16f),V(width,3.22f,dep-.32f),white);
        float facade=-dep*.5f;
        Box(V(0,.38f,facade-.04f),V(width,.62f,.23f),basalt);
        for(int i=0;i<5;i++){
            float x=-3.25f+i*1.62f;Box(V(x,1.55f,facade-.073f),V(1.57f,2.15f,.14f),metal);
            Box(V(x,1.58f,facade-.161f),V(1.42f,1.97f,.06f),i==4?cool:warm);
            Box(V(x,1.90f,facade-.207f),V(1.46f,.051f,.033f),metal);
            if(i<4){
                Box(V(x,1.50f,facade-.211f),V(.065f,.92f,.031f),metal);
                Box(V(x,1.06f,facade-.231f),V(.93f,.08f,.04f),wood);
                Box(V(x,2.29f,facade-.21f),V(.13f,.43f,.075f),silver);
            }
        }
        Box(V(0,2.68f,facade-.39f),V(width+.48f,.105f,.85f),shade,-10);
        Box(V(0,3.02f,facade-.095f),V(width+.15f,.71f,.19f),metal);
        Sign(V(0,3.02f,facade-.198f),4.91f,.70f,fascia);
        Box(V(0,3.41f,0),V(width+.35f,.19f,dep+.32f),metal);
        foreach(float x in new[]{-2.47f,-.55f}){Cylinder(V(x,3.87f,.99f),.27f,.83f,silver);Cylinder(V(x,4.31f,.99f),.46f,.12f,metal);}
        Box(V(3.79f,1.45f,facade-.275f),V(.64f,.67f,.075f),wood);Sign(V(3.79f,1.45f,facade-.319f),.63f,.61f,menu);
        for(int i=0;i<3;i++){Box(V(-3.15f+i*3.10f,2.69f,facade-.75f),V(.24f,.065f,.12f),opal);}
        Box(V(0,.035f,facade-.69f),V(width+.34f,.18f,1.51f),granite);
        Site("SolarCarport",.73f,15.75f,-4);Foot(3.30f,4.85f);
        for(int i=0;i<2;i++)for(int k=0;k<2;k++){
            float x=(i-.5f)*2.87f,z=(k-.5f)*4.25f;float h=2.56f-z*.111f;Box(V(x,h*.5f+.10f,z),V(.10f,h,.10f),metal);}
        Box(V(0,2.72f,0),V(3.38f,.085f,4.89f),metal,6.35f);
        for(int i=0;i<3;i++)for(int k=0;k<4;k++){
            float x=(i-1)*1.11f,z=(k-1.5f)*1.19f;Box(V(x,2.777f-z*.111f,z),V(1.075f,.035f,1.165f),pv,6.35f);}
        // Basalt walls return around courtyards, leaving driveway and alley mouths open.
        void GardenWall(float x,float z,float len,float angle,float h){
            Site("VillageGardenWalls",x,z,angle);
            int n=Mathf.Max(1,Mathf.RoundToInt(len/.83f));
            for(int i=0;i<n;i++){float along=((i+.5f)/n-.5f)*len;var p=origin+yaw*V(along,0,0);float y=Ground(p.x,p.z)-origin.y;
                Box(V(along,y+h*.46f,0),V(len/n-.012f,h+.11f,.38f),basalt);
                Box(V(along+.01f,y+h+.035f,.005f),V(len/n-.026f,.09f,.43f),granite);}
        }
        GardenWall(-.13f,12.35f,2.58f,-4,.63f);GardenWall(-1.29f,16.63f,5.3f,86,.69f);
        GardenWall(17.9f,24.1f,6.6f,-13,.80f);GardenWall(-3.61f,33.12f,4.55f,5,.73f);
        GardenWall(13.7f,46.82f,6.33f,-11,.86f);
        // Give displaced garden trees space beside the carport while preserving the atlas, UVs and tree heights.
        var grove=original.FirstOrDefault(t=>t&&t.name=="InlandGardenTrees");
        if(grove){
            var filter=grove.GetComponent<MeshFilter>();var src=filter.sharedMesh;var vv=src.vertices;
            if(vv.Length%8!=0)throw new InvalidOperationException("Unexpected garden tree mesh layout");
            bool changed=false;
            for(int i=0;i<vv.Length;i+=8){var foot=grove.TransformPoint((vv[i]+vv[i+1])*.5f);
                if(foot.x < -1.8f||foot.x>2.88f||foot.z<12.3f||foot.z>19.2f)continue;
                float targetX=foot.x-3.45f,targetZ=foot.z+3.15f;
                var d=grove.InverseTransformVector(V(targetX-foot.x,Ground(targetX,targetZ)-foot.y-.03f,targetZ-foot.z));
                for(int j=0;j<8;j++)vv[i+j]+=d;changed=true;}
            if(changed){var mesh=Object.Instantiate(src);mesh.vertices=vv;mesh.RecalculateBounds();
                filter.sharedMesh=SaveBlockMesh(mesh,"GardenTreesByCarport");Record(filter);}
        }
        foreach(var row in batches){
            var parts=row.Value.OrderBy(x=>x.Key.name).ToArray();
            var temp=new List<Mesh>();var joined=new List<CombineInstance>();
            foreach(var part in parts){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(part.Value.ToArray(),true,true);temp.Add(m);joined.Add(new CombineInstance{mesh=m,transform=Matrix4x4.identity});}
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(joined.ToArray(),false,false);
            var obj=New(row.Key,Vector3.zero,block);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,row.Key);
            obj.gameObject.AddComponent<MeshRenderer>().sharedMaterials=parts.Select(x=>x.Key).ToArray();
            foreach(var m in temp)Object.DestroyImmediate(m);
        }
        weather.grillSign=fascia;Sync(weather);return true;
    }
    static Mesh SaveBlockMesh(Mesh mesh,string name){
        mesh.name=name;var path=F+"Village_"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!saved){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);Record(saved);return saved;
    }
}
}

