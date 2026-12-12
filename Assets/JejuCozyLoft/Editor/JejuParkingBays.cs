using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Restore parking bays and sedges")]
    public static void BaySurfaces(){
        var sc=SceneManager.GetActiveScene();
        if(sc.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Expected the loft");
        original=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.Single(t=>t.name=="GuestHouseFixtures");
        if(root.Find("Slip road alloy and tyres"))return;
        foreach(string name in new[]{"EastPullOff","WestPullOff"})RefaceBay(name);
        var mf=T("CafeLaneSedges").GetComponent<MeshFilter>();
        var leaves=O.Instantiate(mf.sharedMesh);
        var v=leaves.vertices;var n=leaves.normals;
        if(v.Length!=62280||n.Length!=v.Length)throw new Exception("Unknown sedge section");
        // The fronts and backs of these five-vertex blades share indices.
        // Recalculating normals across coincident opposite faces cancelled them.
        for(int j=0;j<v.Length;j+=5){
            var a=(v[j]+v[j+1])*.5f;var m=(v[j+2]+v[j+3])*.5f;
            var r=Vector3.ProjectOnPlane(m-a,Vector3.up).normalized;
            var tip=Vector3.ProjectOnPlane(v[j+4]-m,Vector3.up).normalized;
            n[j]=n[j+1]=(Vector3.up+r*.63f).normalized;
            n[j+2]=n[j+3]=(Vector3.up+r*.407f).normalized;
            n[j+4]=(Vector3.up+tip*.23f).normalized;
        }
        leaves.normals=n;
        KeepRoadMesh(mf,leaves,"Sedge normals");
        SeatWheels();
        EditorSceneManager.MarkSceneDirty(sc);
    }
    static void KeepRoadMesh(MeshFilter mf,Mesh m,string key){
        m.RecalculateBounds();
        mf.sharedMesh=SaveBlockMesh(m,key);
        AssetDatabase.SaveAssetIfDirty(mf.sharedMesh);
        Record(mf);
    }
    static void RefaceBay(string name){
        var mf=T(name).GetComponent<MeshFilter>();
        var m=O.Instantiate(mf.sharedMesh);
        var v=m.vertices;
        // The last piece of the eastern kerb dipped through the bank.
        if(name=="EastPullOff"){
            for(int j=0;j<v.Length;j++){
                if(v[j].x>27.06f && v[j].x<27.46f && v[j].y<-.285f)
                    v[j].y+=Mathf.Min(.037f,(-.285f-v[j].y)*.84f);
            }
            m.vertices=v;
        }
        int collapsed=0;
        // Both fan-shaped end caps were extruded as zero-width quads.
        // Retain the actual triangle and form a continuous tread normal.
        var packed=new Dictionary<Vector3Int,Vector3>();
        Vector3Int Key(int i)=>Vector3Int.RoundToInt(v[i]*20000f);
        var normals=m.normals;
        for(int slot=0;slot<m.subMeshCount;slot++){
            packed.Clear();
            var active=new List<int>();var tris=m.GetTriangles(slot);
            for(int j=0;j<tris.Length;j+=3){
                int a=tris[j],b=tris[j+1],c=tris[j+2];
                var s=Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                if(s.sqrMagnitude<1e-14f){collapsed++;continue;}
                if(s.y<-.00002f){
                    if(name!="WestPullOff"||slot!=0||j/3<240)throw new Exception("Inverted paving "+name);
                    tris[j+1]=c;tris[j+2]=b;s=-s;
                }
                for(int k=j;k<j+3;k++){
                    var key=Key(tris[k]);
                    packed.TryGetValue(key,out var prior);
                    packed[key]=prior+s;
                    active.Add(tris[k]);
                }
            }
            foreach(int i in active){
                normals[i]=packed[Key(i)].normalized;
                if(normals[i].sqrMagnitude<.96f)throw new Exception("Missing kerb normal");
            }
            m.SetTriangles(active,slot,false);
        }
        if(collapsed!=16)throw new Exception("Unexpected fan count at "+name);
        for(int j=0;j<normals.Length;j++)if(normals[j].sqrMagnitude<.5f)normals[j]=Vector3.up;
        m.normals=normals;
        m.RecalculateTangents();
        KeepRoadMesh(mf,m,"Footway "+name);
    }

    static void SeatWheels(){
        var car=T("SportageInBay");
        var source=car.GetComponent<MeshFilter>();
        if(source.sharedMesh.vertexCount!=5290)throw new Exception("Review vehicle footprint");
        var m=O.Instantiate(source.sharedMesh);
        // Replace the faceted wheels, their hubs and circular covers only.
        foreach(int slot in new[]{5,8,9}){
            var tris=m.GetTriangles(slot);
            var keep=new List<int>();
            for(int j=0;j<tris.Length;j+=3){
                int face=j/3;
                int pair=(face-92)%160;
                bool onTyre=face>=92 && face<732 && ((pair<48 && pair%4>=2) ||
                    (pair>=74 && pair<76) || (pair>=78 && pair<94) ||
                    (pair>=118 && pair<120) || (pair>=122 && pair<138));
                if(slot!=9 || onTyre)continue;
                keep.Add(tris[j]);keep.Add(tris[j+1]);keep.Add(tris[j+2]);
            }
            if(slot==9&&tris.Length-keep.Count!=720)throw new Exception("Review wheel arches");
            m.SetTriangles(keep,slot);
        }
        KeepRoadMesh(source,m,"Cafe body");
        var trim=new JejuWaterfront.Trim();
        Vector3 front=V(23.7125f,.1035f,6.0027f),rear=V(26.4716f,.039f,6.0020f);
        var road=(rear-front).normalized;
        var outward=Vector3.ProjectOnPlane(V(.00055f,.0133f,1),road).normalized;
        var normal=Vector3.Cross(outward,road).normalized;
        Color32 alloy=Porch.Ink(0xA4A7A5),smoke=Porch.Ink(0x42484B),brushed=Porch.Ink(0x707978);
        Color32 tyre=Porch.Ink(0x272729,160),rubber=Porch.Ink(0x1A1B1D,160),trimBlack=Porch.Ink(0x202328,130);
        Color32 white=Porch.Ink(0xDEE3DD,130),coral=Porch.Ink(0x9C3428,130);
        Vector3 P(float u,float h,float z)=>front+u*road+h*normal+z*outward;
        foreach(int sign in new[]{-1,1}){
            var axle=sign*outward;
            foreach(var point in new[]{front,rear}){
                var c=point+.853f*axle;
                Vector3 Z(float t)=>c+axle*t;
                Vector3 R(float a)=>Mathf.Cos(a)*road+Mathf.Sin(a)*normal;
                void Disc(float from,float to,float r,float e,Color32 col,bool capped=true,int steps=28){
                    trim.Stud(Z(from),Z(to),r,e,col,steps,capped);
                }
                Disc(-.119f,-.096f,.333f,.367f,rubber);
                Disc(-.096f,.09f,.367f,.367f,tyre,false);
                Disc(.09f,.12f,.367f,.346f,rubber,false);
                Disc(.12f,.128f,.346f,.308f,tyre);
                Disc(.128f,.131f,.284f,.281f,rubber);
                Disc(.131f,.137f,.243f,.238f,brushed);
                Disc(.137f,.14f,.226f,.22f,trimBlack);
                Disc(.14f,.143f,.178f,.172f,smoke);
                Disc(.143f,.145f,.142f,.142f,trimBlack);
                for(int j=0;j<5;j++){
                    float angle=(j*.4f+.038f)*Mathf.PI;
                    var inner=Z(.152f)+R(angle)*.048f;
                    foreach(float bend in new[]{-.172f,.172f}){
                        var outer=Z(.143f)+R(angle+bend)*.233f;
                        trim.Beam(inner,outer,axle,.031f,.022f,alloy,.005f);
                    }
                    var nut=Z(.165f)+R(angle)*.053f;
                    trim.Stud(nut,nut+axle*.012f,.009f,.008f,rubber,6);
                }
                Disc(.142f,.164f,.078f,.071f,brushed,true,16);
                Disc(.164f,.174f,.04f,.038f,trimBlack,true,16);
                Disc(.174f,.177f,.021f,.02f,alloy,true,14);
            }
        }
        // Body accents follow the true wheelbase instead of world axes.
        void Strip(float x,float y,float z,float width,float depth,float height,Color32 col){
            trim.Beam(P(x,y,z-width*.5f),P(x,y,z+width*.5f),normal,depth,height,col,.004f);
        }
        foreach(int s in new[]{-1,1}){
            // Three unlit projector lenses seated in each dark lamp housing.
            Strip(-.961f,.278f,s*.707f,.321f,.044f,.133f,trimBlack);
            Strip(-.987f,.333f,s*.703f,.303f,.017f,.023f,white);
            Strip(-.983f,.268f,s*.846f,.024f,.019f,.101f,white);
            Strip(-.980f,.013f,s*.709f,.213f,.046f,.109f,smoke);
            Strip(-1.008f,.016f,s*.703f,.166f,.025f,.041f,brushed);
            for(int j=0;j<3;j++){
                float z=s*(.615f+j*.082f);
                trim.Stud(P(-.981f,.263f,z),P(-1.002f,.263f,z),.038f,.032f,brushed,12);
                trim.Stud(P(-1.002f,.263f,z),P(-1.008f,.263f,z),.027f,.022f,white,12);
            }
            Strip(3.721f,.479f,s*.68f,.26f,.077f,.102f,trimBlack);
            Strip(3.758f,.498f,s*.678f,.245f,.025f,.071f,coral);
            Strip(3.761f,.453f,s*.669f,.18f,.024f,.021f,white);
            Strip(3.664f,.034f,s*.694f,.235f,.105f,.075f,trimBlack);
            Strip(3.715f,.034f,s*.694f,.174f,.018f,.041f,coral);
            trim.Beam(P(.389f,-.1f,s*.907f),P(2.367f,-.1f,s*.907f),normal,.048f,.03f,brushed,.005f);

        }
        Strip(-.968f,.183f,0,1.06f,.018f,.201f,trimBlack);
        for(int i=0;i<4;i++)Strip(-.982f,.115f+i*.049f,0,1.036f,.013f,.018f,smoke);
        Strip(-.968f,-.029f,0,1.17f,.051f,.066f,trimBlack);
        Strip(-.984f,-.056f,0,.92f,.029f,.024f,alloy);
        Strip(3.726f,.501f,0,1.129f,.055f,.07f,trimBlack);
        Strip(3.756f,.501f,0,1.131f,.018f,.034f,coral);
        Strip(3.715f,.219f,0,.57f,.077f,.177f,trimBlack);
        Strip(3.755f,.221f,0,.501f,.014f,.11f,white);
        Strip(-.975f,.067f,0,.533f,.048f,.14f,trimBlack);
        Strip(-1.005f,.066f,0,.51f,.019f,.112f,white);
        foreach(int j in new[]{-1,1}){
            trim.Stud(P(-1.012f,.069f,j*.212f),P(-1.018f,.069f,j*.212f),.008f,.008f,smoke,8);
            trim.Stud(P(3.763f,.221f,j*.212f),P(3.768f,.221f,j*.212f),.008f,.008f,smoke,8);
        }
        const string name="Slip road alloy and tyres";
        var rig=IslandDrive.Model(name,root,trim.Bake(name),T("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial);
        Record(rig);
    }
 }
}
