using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    // Boxes stop short of the gate returns and the letter slot. The same
    // dimensions drive the soil line, bushes, drainage skids and walkway edge.
    struct CourtBed
    {
        public Vector3 p;
        public float length;
        public bool side;
        public int count;
        public Vector3 Axis=>side?Vector3.forward:Vector3.right;
        public Vector3 Normal=>side?Vector3.right:Vector3.forward;
        public Vector3 Point(float along,float y,float face)=>p+Axis*along+Normal*face+Vector3.up*y;
    }
    static List<CourtBed> CourtBeds()
    {
        var beds=new List<CourtBed>();
        void Row(float a,float b,float t,int n,bool side){
            float span=(b-a)/n;
            for(int i=0;i<n;i++){
                float c=a+span*(i+.5f);
                var p=side?V(t,-.115f,c):V(c,-.112f,t);
                beds.Add(new CourtBed{p=p,length=span-.038f,side=side,count=span>1.395f&&i==0?3:2});
            }
        }
        Row(-1.074f,1.709f,7.493f,2,false);
        Row(4.908f,8.576f,7.493f,3,false);
        Row(2.829f,6.697f,9.114f,3,true);
        return beds;
    }
    const string BoxName="Cedar troughs and basalt feet";
    static float WalkStudHeight(int edge,float t)
    {
        // The asphalt crossfall runs in opposite directions across the crown.
        // These are the surveyed start and end levels of each of the two runs.
        return edge==0?Mathf.Lerp(-.1155f,-.1097f,t):Mathf.Lerp(-.1197f,-.1297f,t);
    }
    static void FitExistingStuds()
    {
        var fix=T("Jeongnang bronze and cedar").GetComponent<MeshFilter>();
        var m=fix.sharedMesh;
        if(!m.name.StartsWith("Jeongnang ironwork_cj_"))return;
        var vertices=m.vertices;
        for(int edge=0;edge<2;edge++)for(int row=0;row<6;row++){
            float t=row/5f;
            float x=edge==0?Mathf.Lerp(2.236f,1.91f,t):Mathf.Lerp(3.324f,3.543f,t);
            float z=7.72f+t*2.183f;
            var group=new List<int>();
            for(int k=0;k<vertices.Length;k++)
                if(Mathf.Abs(vertices[k].x-x)<.045f&&Mathf.Abs(vertices[k].z-z)<.045f)group.Add(k);
            if(group.Count!=74)throw new Exception("Inspect marker "+edge+"/"+row+" count="+group.Count);
            float delta=WalkStudHeight(edge,t)+.008f-group.Max(k=>vertices[k].y);
            if(Mathf.Abs(delta)>.026f)throw new Exception("Asphalt grade moved");
            foreach(int k in group)vertices[k].y+=delta;
        }
        m.vertices=vertices;m.RecalculateBounds();
        EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);
    }
    public static void BuildCourtBeds()
    {
        var sc=SceneManager.GetActiveScene();
        if(sc.path!=A+"Scenes/JejuCozyLoft.unity"||Application.isPlaying)throw new Exception("Expected the loft");
        original=sc.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.Single(t=>t.name=="GuestHouseFixtures");
        if(root.Find(BoxName))return;
        var wood=new Porch();
        var dark=Porch.Ink(0x31241B,10);
        var soil=Porch.Ink(0x352719,130);
        var washed=Porch.Ink(0x735143,10);
        var edge=Porch.Ink(0x79573E,10);
        var basalt=Porch.Ink(0x303436,130);
        var beds=CourtBeds();
        foreach(var t in beds){
            float h=t.length*.5f;
            Vector3 P(float a,float y,float z)=>t.Point(a,y,z);
            void Board(float a,float b,float y,float z,float depth,float height,Color32 tone){
                wood.Strut(P(a,y,z),P(b,y,z),depth,height,tone,.0031f);
            }
            void Across(float x,float y,float reach,float width,float height,Color32 tone){
                wood.Strut(P(x,y,-reach),P(x,y,reach),width,height,tone,.0026f);
            }
            for(int f=-1;f<=1;f+=2){
                float drop=t.side?.035f:(t.p.x>7.8f&&f==1?.096f:0f);
                Across(f*(h-.116f),.004f-drop*.5f,.169f,.107f,.068f+drop,basalt);
                Across(f*(h-.015f),.139f,.159f,.029f,.206f,dark);
                Across(f*(h-.017f),.248f,.151f,.049f,.028f,edge);
                Board(-h,h,.088f,f*.176f,.03f,.102f,washed);
                Board(-h,h,.189f,f*.176f,.03f,.099f,wood.oak);
                Board(-h-.008f,h+.008f,.249f,f*.176f,.047f,.028f,edge);
                for(int end=-1;end<=1;end+=2){
                    float x=end*(h-.089f);
                    var point=P(x,.136f,f*.194f);
                    wood.Upright(point.x,point.y,point.z,t.side?.012f:.041f,.194f,t.side?.041f:.012f,wood.iron,.0018f);
                    foreach(float y in new[]{.073f,.193f})
                        wood.Pin(P(x,y,f*.198f),P(x,y,f*.206f),.007f,wood.aged,8);
                }
            }
            Board(-h+.031f,h-.031f,.054f,0,.32f,.031f,dark);
            Board(-h+.024f,h-.024f,.202f,0,.326f,.028f,soil);
            // Small stones along the exposed edge. Keep the mulch below the lip.
            int pebbles=Mathf.CeilToInt(t.length*12);
            for(int i=0;i<pebbles;i++){
                float r=.014f+.007f*Mathf.Sin(2.397f*i+h);
                float x=Mathf.Lerp(-h+.068f,h-.068f,(i+.55f)/pebbles);
                float z=.112f*Mathf.Cos(1.439f*i+h);
                wood.Pin(P(x,.213f,z),P(x,.221f+.137f*r,z+.004f),r,i%3==2?wood.endgrain:basalt,6);
            }
        }
        foreach(int f in new[]{-1,1})foreach(float y in new[]{.065f,.325f,.59f})
            wood.BronzeSocket(f==1?2.185f:3.385f,f,y,y<.1f?.0645f:.0625f);
        FitExistingStuds();
        wood.Build(BoxName);
        var row=root.Find(BoxName).gameObject;
        foreach(var t in beds){
            var box=row.AddComponent<BoxCollider>();
            box.center=t.Point(0,.126f,0);
            box.size=t.side?V(.395f,.268f,t.length):V(t.length,.268f,.395f);
        }
        EditorSceneManager.MarkSceneDirty(sc);
    }
 }
}
