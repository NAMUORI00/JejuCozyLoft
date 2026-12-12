using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    public static void FitStreetJoinery(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Wrong street");
        var old=GameObject.Find("Seolchon doorways");
        if(old)Object.DestroyImmediate(old);
        var ground=new LaneHorizon();
        var surfaces=Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.enabled).ToArray();
        foreach(var r in surfaces.Where(r=>r.name=="Seolchon lanes"||r.name=="Jeju_Olle_CobbleLane"||r.name=="Inland_Hallasan"||r.name=="Jeju_Hillside_Terrain"))ground.Scan(r);
        var kit=new DoorwayKit(ground);
        var folder=new GameObject("Seolchon doorways").transform;
        folder.SetParent(GameObject.Find("GuestHouseFixtures").transform,false);
        var mats=surfaces.SelectMany(r=>r.sharedMaterials).Where(p=>p).Distinct().ToArray();
        var daylight=new Material(Shader.Find("Jeju/Street joinery")){name="Street joinery"};
        foreach(var supply in new[]{("SpringBasalt","_Stone"),("Mat_WoodDark","_Wood"),("DistrictLimeRender","_Lime")})
            daylight.SetTexture(supply.Item2,mats.Single(p=>p.name==supply.Item1).mainTexture);
        daylight=IslandDrive.Save(daylight,F+"Street joinery.mat");
        var garden=mats.Single(p=>p.name=="Inland_Evergreens");
        int homes=0,apartments=0;
        foreach(var name in new[]{"WestInlandHomes","EastInlandHomes","WestCoastHomes","EastCoastHomes"}){
            homes+=kit.BindCottages(surfaces.Single(q=>q.name==name));
        }
        foreach(var name in new[]{"EastBrickFlats","WestGardenFlats","WestThreeStoreyVilla","EastFourStoreyVilla","GateLaneResidence"}){
            kit.BindVillas(surfaces.Single(q=>q.name==name));apartments++;
        }
        if(homes!=20 || apartments!=5)throw new Exception("Check the village plots");
        kit.Terraces();
        kit.Save(folder,daylight,garden);
        Debug.Log("DOORWAYS fitted "+homes+" homes and "+apartments+" apartment buildings");
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // The stamped homes contain five twelve-triangle bevel rings per wall and pane.
    // Derive each plot from the installed mesh, following the rotated plots and cut slopes.
    sealed class DoorwayKit {
        readonly LaneHorizon grade;
        readonly System.Random random=new System.Random(222738);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        readonly Dictionary<string,Lot> districts=new Dictionary<string,Lot>();
        int number;
        Lot blocks;
        Vector3 origin,right,front;
        static readonly Vector3 up=Vector3.up;
        const int Stone=1,Wood=2,Zinc=3,Pot=4,Glass=5,Solar=6;
        const uint Coal=0x34363A,Slate=0x67645F,Lava=0x65665F,Rail=0x50514D,Clay=0xA87751,Oak=0xA37E57,Cedar=0x76513F,Milk=0xE0D9C7,Moss=0x61776A;
        struct Lot {
            public List<Vector3> v,n,leaf;
            public List<Color32> color,lc;
            public List<Vector2> uv;
            public List<int> tri,ltri;
            public static Lot Create()=>new Lot{v=new List<Vector3>(),n=new List<Vector3>(),color=new List<Color32>(),tri=new List<int>(),leaf=new List<Vector3>(),lc=new List<Color32>(),uv=new List<Vector2>(),ltri=new List<int>()};
        }
        public DoorwayKit(LaneHorizon ground){grade=ground;}
        public void Save(Transform folder,Material metal,Material plants){
            int cost=0;
            foreach(var pair in districts){
                var d=pair.Value;
                if(d.tri.Count>0){
                    string s="Village sills "+pair.Key;
                    var m=new Mesh{name=s,indexFormat=d.v.Count>=65534?IndexFormat.UInt32:IndexFormat.UInt16};
                    m.SetVertices(d.v);m.SetNormals(d.n);m.SetColors(d.color);m.SetTriangles(d.tri,0);m.RecalculateBounds();
                    IslandDrive.Model(s,folder,IslandDrive.Save(m,F+s+".asset"),metal);
                    cost+=d.tri.Count/3;
                }
                if(d.ltri.Count>0){
                    string s="Courtyard leaves "+pair.Key;
                    var m=new Mesh{name=s,indexFormat=d.leaf.Count>=65534?IndexFormat.UInt32:IndexFormat.UInt16};
                    m.SetVertices(d.leaf);m.SetUVs(0,d.uv);m.SetColors(d.lc);m.SetTriangles(d.ltri,0);m.RecalculateBounds();
                    var r=IslandDrive.Model(s,folder,IslandDrive.Save(m,F+s+".asset"),plants).GetComponent<MeshRenderer>();
                    r.shadowCastingMode=ShadowCastingMode.Off;
                    cost+=d.ltri.Count/3;
                }
            }
            Debug.Log("COURTYARD triangles="+cost+" sectors="+districts.Count);
        }
        static Color32 Paint(uint rgb,int finish,float ambient=1){
            Color c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            c=c.linear*ambient;c.a=finish*.125f;
            return (Color32)c;
        }
        Vector3 P(float u,float y,float d)=>origin+right*u+up*y+front*d;
        float G(float u,float d)=>grade.Ground(P(u,0,d));
        void Choose(string key){
            if(!districts.TryGetValue(key,out blocks))districts[key]=blocks=Lot.Create();
        }
        void Sheet(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,Color32 color){
            int first=blocks.v.Count;
            var N=Vector3.Cross(b-a,d-a).normalized;
            if(Vector3.Dot(N,normal)<0){var t=b;b=d;d=t;N=-N;}
            blocks.v.Add(a);blocks.v.Add(b);blocks.v.Add(c);blocks.v.Add(d);
            for(int i=0;i<4;i++){blocks.n.Add(N);blocks.color.Add(color);}
            blocks.tri.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
        }
        void Box(float u,float y,float d,float w,float h,float t,uint tone,int mat=0,float fall=0){
            if(w<=.001f || h<=.001f || t<=.001f)return;
            var p=P(u,y,d);var x=right*w*.5f;var z=(front*t-up*fall)*.5f;var a=up*h*.5f;
            var ink=Paint(tone,mat);
            Sheet(p+z-a-x,p+z-a+x,p+z+a+x,p+z+a-x,front,ink);
            Sheet(p-z-a-x,p-z-a+x,p-z+a+x,p-z+a-x,-front,ink);
            Sheet(p+x-a-z,p+x-a+z,p+x+a+z,p+x+a-z,right,ink);
            Sheet(p-x-a-z,p-x-a+z,p-x+a+z,p-x+a-z,-right,ink);
            Sheet(p+a-x-z,p+a+x-z,p+a+x+z,p+a-x+z,up,ink);
            Sheet(p-a-x-z,p-a+x-z,p-a+x+z,p-a-x+z,-up,Paint(tone,mat,.66f));
        }
        void Sleeve(float u,float y,float d,float low,float high,float h,uint rgb,int code,int count=8){
            var p=P(u,y,d);
            Vector3 Az(int i)=>right*Mathf.Cos(i*(2*Mathf.PI/count))+front*Mathf.Sin(i*(2*Mathf.PI/count));
            var ink=Paint(rgb,code);
            for(int i=0;i<count;i++){
                var a=Az(i);var b=Az(i+1);
                Sheet(p+low*a,p+low*b,p+up*h+b*high,p+up*h+a*high,a+b,ink);
            }
        }
        void Card(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u0,float u1,Color32 ink){
            int i=blocks.leaf.Count;
            blocks.leaf.AddRange(new[]{a,b,c,d});
            blocks.uv.AddRange(new[]{new Vector2(u0,.018f),new Vector2(u1,.018f),new Vector2(u1,.989f),new Vector2(u0,.989f)});
            for(int k=0;k<4;k++)blocks.lc.Add(ink);
            blocks.ltri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
        }
        void Tree(Vector3 pos,float w,float h,bool broad){
            float az=R(0f,3.14f);
            float u=broad?.51f:.012f;
            for(int n=0;n<3;n++){
                var a=(Mathf.Cos(az)*Vector3.right+Mathf.Sin(az)*Vector3.forward)*(w*.5f);
                Card(pos-a,pos+a,pos+a+up*h,pos-a+up*h,u,u+.478f,new Color32(255,255,255,255));
                az+=Mathf.PI/3;
            }
        }
        void Bush(float u,float y,float d,float scale,bool bloom){
            var p=P(u,y,d);
            int count=scale<.24f?17:35;
            float seed=R(0,6);
            for(int j=0;j<count;j++){
                float t=(j+.5f)/count,a=j*2.4f+seed;
                var v=right*Mathf.Cos(a)+front*Mathf.Sin(a);
                var axis=(v*R(.8f,1.15f)*Mathf.Sqrt(1-t)+up*(.31f+.82f*t))*scale;
                var leaf=Vector3.Cross(v,up)*R(.085f,.205f)*scale;
                var centre=p+axis*.69f+up*.086f*scale;
                var tip=p+axis;
                var green=Color.Lerp(new Color(.025f,.072f,.026f),new Color(.145f,.247f,.059f),t)*R(.7f,1.13f);
                Card(p+.12f*axis,centre+leaf,tip,centre-leaf,2,2.76f,green);
                if(bloom && j%8==2){
                    var cross=v*.031f;var petal=Vector3.Cross(v,up)*.031f;
                    var bud=tip+up*.009f;
                    var shade=(j%4==2?new Color(.536f,.419f,.224f):new Color(.382f,.119f,.074f));
                    Card(bud-cross,bud+petal+up*.015f,bud+cross,bud-petal-up*.015f,3,3.85f,shade);
                    Card(bud-cross,bud+up*.03f,bud+cross,bud-up*.03f,3,3.79f,shade);
                }
            }
        }
        void Jar(float u,float y,float d,float h,uint rgb){
            Sleeve(u,y,d,.27f*h,.412f*h,.67f*h,rgb,Pot,10);
            Sleeve(u,y+.67f*h,d,.412f*h,.293f*h,.26f*h,rgb,Pot,10);
            Sleeve(u,y+.93f*h,d,.318f*h,.315f*h,.058f*h,0x533728,Pot,10);
            Sleeve(u,y+.988f*h,d,.319f*h,0,.049f*h,0x644138,Pot,10);
        }
        Vector3[] Faces(MeshRenderer r,string id){
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;
            int ix=Array.FindIndex(r.sharedMaterials,m=>m&&m.name==id);
            var pos=mesh.vertices;
            var tx=r.transform.localToWorldMatrix;
            return mesh.GetTriangles(ix).Select(k=>tx.MultiplyPoint3x4(pos[k])).ToArray();
        }
        Bounds BoundsOf(IEnumerable<Vector3> pts){
            bool first=true;
            Bounds box=new Bounds();
            foreach(var p in pts){if(first)box=new Bounds(p,Vector3.zero);else box.Encapsulate(p);first=false;}
            return box;
        }
        Vector3 Local(Vector3 p)=>new Vector3(Vector3.Dot(p-origin,right),p.y,Vector3.Dot(p-origin,front));
        public int BindCottages(MeshRenderer r){
            var shell=Faces(r,"DistrictLimeRender");
            var window=Faces(r,"DistrictQuietGlass");
            var wood=Faces(r,"Mat_WoodDark");
            int count=shell.Length/180;
            if(window.Length!=468*count)throw new Exception("Pane layout "+r.name);
            var mf=r.GetComponent<MeshFilter>();
            var original=mf.sharedMesh;
            var copy=Object.Instantiate(original);
            var surfaces=r.sharedMaterials;
            var paneTriangles=copy.GetTriangles(Array.FindIndex(surfaces,m=>m.name=="DistrictQuietGlass"));
            var paneUV=copy.uv;
            for(int sub=0;sub<surfaces.Length;sub++){
                string material=surfaces[sub].name;
                // Replace the two old shelf-like steps and canopies. Work on a
                // private copy of this district, keeping the artist's source intact.
                bool cap=material.StartsWith("Mat_RoofTile_");
                bool step=material=="Mat_ConcreteTTP";
                if(!(cap||step))continue;
                var src=original.GetTriangles(sub);
                if((step&&src.Length!=count*1440)||(cap&&src.Length%360!=0))throw new Exception("Trim layout changed");
                var keep=new List<int>(src.Length);
                for(int t=0;t<src.Length;t+=180){
                    if(step ? t/180%8==3 : t/180%2==1) continue;
                    keep.AddRange(new ArraySegment<int>(src,t,180));
                }
                copy.SetTriangles(keep,sub);
            }
            for(int j=0;j<count;j++){
                var walls=shell.Skip(j*180).Take(180).ToArray();
                var w1=window.Skip(j*468).Take(180).ToArray();
                var w2=window.Skip(j*468+180).Take(180).ToArray();
                var c=BoundsOf(walls).center;
                origin=new Vector3(c.x,0,c.z);
                right=BoundsOf(w2).center-BoundsOf(w1).center;
                right.y=0;right.Normalize();
                front=Vector3.Cross(up,right);
                var shape=BoundsOf(walls.Select(Local));
                if(Vector3.Dot(BoundsOf(w1).center-c,front)<0)throw new Exception("Facing");
                origin+=front*shape.extents.z;
                var door=BoundsOf(wood.Select(Local).Where(p=>p.z>-.09f && p.z<.22f && p.x>.45f && p.x<shape.extents.x+.1f));
                if(door.size.x<.44f||door.size.x>1.35f||door.size.y<1.19f||door.size.y>3.45f)throw new Exception("Unexpected doorway "+c+" "+door);
                var near=BoundsOf(w1.Select(Local));var far=BoundsOf(w2.Select(Local));
                Choose((c.x<0?"W":"E")+(c.z<10?" coast":c.z<26?" court":" ridge"));
                for(int win=0;win<2;win++){
                    int unit=(number*3+win*2+number/4)%4;
                    bool lit=(number+win*2)%5<2;
                    var pane=win==0?near:far;
                    for(int ix=0;ix<180;ix++){
                        int offset=j*468+win*180+ix;
                        var p=Local(window[offset]);
                        float u=Mathf.InverseLerp(pane.min.x,pane.max.x,p.x);
                        float v=Mathf.InverseLerp(pane.min.y,pane.max.y,p.y);
                        paneUV[paneTriangles[offset]]=new Vector2(2+unit*2+u,(lit?2:0)+v);
                    }
                }
                Cottage(shape,door,near,far,++number);
            }
            copy.uv=paneUV;
            copy.name="Street frontage "+r.name;
            mf.sharedMesh=IslandDrive.Save(copy,F+copy.name+".asset");
            Record(mf);
            return count;
        }
        void Door(float x,float sill,float w,float h,int index,bool apartment=false){
            float r=w*.5f;
            // The sill and step noses stay on the landward edge of the pavement.
            float depth=apartment?1.03f:.754f;
            float earth=G(x,depth);
            if(earth < -6.5f) earth=sill-.2f;
            float drop=Mathf.Clamp(sill-earth,.015f,1.25f);
            int n=Mathf.Clamp(Mathf.CeilToInt(drop/.165f),1,6);
            float run=depth/n;
            for(int i=0;i<n;i++){
                float top=sill-(drop/n)*i-.015f;
                float bottom=Mathf.Min(earth-.28f,top-.27f);
                Box(x,(top+bottom)*.5f,run*(i+.5f),w+.31f+i*.037f,top-bottom,run+.003f,0x64615A,Stone);
                Box(x,top+.006f,run*(i+.5f)+.016f,w+.35f+i*.037f,.051f,run+.035f,0xA7A393);
                Box(x,top+.031f,run*(i+1)-.023f,w+.28f,.006f,.026f,Slate);
            }
            uint tone=index%3==0?0x394B45u:index%3==1?0x805740u:0x514B42u;
            foreach(int side in new[]{1,-1}) Box(x+side*(r+.033f),sill+h*.5f,.078f,.076f,h+.072f,.124f,tone,Wood);
            Box(x,sill+h+.045f,.082f,w+.166f,.091f,.14f,tone,Wood);
            if(!apartment){
                Box(x,sill+h*.5f,.108f,w,h,.056f,Coal);
                uint leafTone=index%4==0?0x6B7F79u:index%4==1?0x966E47u:index%4==2?0x646668u:0x956338u;
                int boards=index%2==0?7:5;
                for(int j=0;j<boards;j++){
                    float width=(w-.053f)/boards;
                    Box(x+(j-(boards-1)*.5f)*width,sill+h*.5f,.144f,width-.004f,h-.065f,.029f,leafTone,2);
                }
                Box(x-r*.71f,sill+h*.53f,.184f,.052f,.276f,.063f,0xB3A187,Zinc);
                Box(x,sill+.126f,.166f,w-.038f,.117f,.017f,0x8A775C,Zinc);
                Box(x,sill+h-.202f,.165f,w-.19f,.18f,.017f,0x434E4C,3);
                foreach(int loc in new[]{-1,1})Box(x+loc*w*.139f,sill+h-.202f,.18f,.027f,.191f,.025f,tone,Wood);
            }
            Box(x,sill+h+.223f,.371f,w+.70f,.088f,.81f,Coal,Zinc,.07f);
            Box(x,sill+h+.179f,.769f,w+.75f,.096f,.06f,0x765D4A,Wood);
            foreach(int k in new[]{-1,1}){
                Box(x+k*(r+.11f),sill+h+.11f,.32f,.059f,.085f,.68f,Slate,Zinc);
                Box(x+k*(r+.11f),sill+h-.005f,.111f,.06f,.29f,.079f,Slate,Zinc);
            }
            Box(x,sill+h+.136f,.408f,.29f,.032f,.096f,Milk,Glass);
            Box(x-r-.146f,sill+1.34f,.091f,.112f,.205f,.082f,Rail,Zinc);
            Box(x-r-.146f,sill+1.36f,.135f,.069f,.07f,.012f,0xB69C75,Zinc);
            // Enamel plot numbers. They are fictional local wayfinding details.
            float q=apartment?x-r-.355f:x+.046f,b=apartment?sill+1.704f:sill+h-.563f;
            float plate=apartment?.067f:.182f;
            Box(q,b,plate,.318f,.184f,.029f,0x27455E,Zinc);
            Box(q,b+.055f,plate+.016f,.233f,.009f,.005f,Milk);
            int[] digits={63,6,91,79,102,109,125,7,127,111};
            for(int j=0;j<2;j++){
                int bits=digits[j==0?(index+11)/10:(index+11)%10];float cx=q+(j-.5f)*.082f;
                for(int k=0;k<7;k++){
                    if((bits&(1<<k))==0) continue;
                    bool horiz=k==0||k==3||k==6;
                    float dx=horiz?0:k<=2?.029f:-.029f;
                    float dy=k==6?0:k==0?.046f:k==3?-.046f:k==1||k==5?.023f:-.023f;
                    Box(cx+dx,b-.017f+dy,plate+.017f,horiz?.059f:.012f,horiz?.011f:.049f,.004f,Milk);
                }
            }
        }
        void Spout(float x,float lo,float top,float d){
            float h=Mathf.Max(.42f,top-lo);
            Sleeve(x,lo,d,.041f,.041f,h,0x999690,Zinc);
            foreach(float y in new[]{lo+.22f,lo+h*.56f,top-.16f}){
                Sleeve(x,y,d,.051f,.051f,.036f,0x676660,Zinc);
                Box(x,y,d-.05f,.082f,.058f,.10f,Slate,Zinc);
            }
            Box(x,lo+.03f,d+.067f,.106f,.13f,.221f,Slate,Zinc);
            Box(x,lo+.02f,d+.18f,.073f,.071f,.011f,Coal);
            Box(x,top-.05f,d,.128f,.114f,.24f,Slate,Zinc);
        }
        void AirUnit(float x,float bottom,float d,bool facing){
            if(!facing)return;
            float h=bottom+.272f;
            Box(x,h,d,.776f,.54f,.348f,0xB9B8A9,Zinc);
            Box(x+.11f,h,d+.18f,.492f,.456f,.018f,0x505456,Zinc);
            for(int j=0;j<9;j++)Box(x+.11f,h-.201f+j*.05f,d+.198f,.491f,.023f,.031f,0x999B91,Zinc);
            Box(x-.232f,h+.116f,d+.175f,.108f,.046f,.016f,0x756D5A);
            foreach(float dx in new[]{-.25f,.25f})Box(x+dx,bottom-.042f,d,.059f,.09f,.453f,0x52564E,Zinc);
        }
        void Roof(float w,float dep,float level,int index,bool apartment=false){
            uint edge=index%4==0?0x758478u:index%4==1?0x795943u:index%4==2?0x595D60u:0x4B606Cu;
            Box(0,level-.028f,.11f,w+.55f,.156f,.178f,edge,Zinc);
            Box(0,level-.144f,.036f,w+.073f,.075f,.124f,Oak,Wood);
            if(index%5==2&&!apartment){
                for(int i=0;i<4;i++){
                    float a=-w*.2f+.82f*i;
                    Box(a,level+.31f,-dep*.63f,.801f,.082f,1.73f,0x354353,Solar,.46f);
                    Box(a-.36f,level+.209f,-dep*.88f,.064f,.527f,.056f,Rail,Zinc);
                }
            }else if(index%4!=0){
                float x=w*.221f;
                Box(x,level+.25f,-dep*.29f,.644f,.483f,.477f,0x8D897C);
                Box(x,level+.545f,-dep*.29f,.722f,.092f,.564f,Coal,Zinc);
                for(int i=0;i<3;i++)Box(x,level+.219f+i*.081f,-dep*.29f+.249f,.444f,.027f,.031f,Coal,Zinc);
            }
            if(index%3==1||apartment) AirUnit(-w*.292f,level+.121f,-dep*.21f,true);
            if(index%2==0){
                foreach(int k in new[]{-1,1}){
                    Box(k*(w*.5f-.036f),level+.071f,-dep*.5f,.127f,.174f,dep+.13f,0xA39F93);
                    Box(k*(w*.5f-.036f),level+.172f,-dep*.5f,.164f,.048f,dep+.177f,Slate,Zinc);
                }
            }
        }
        void Windows(Bounds panel,int index,int variant){
            float x=panel.center.x,w=panel.size.x,b=panel.min.y,t=panel.max.y,h=panel.size.y;
            float d=Mathf.Max(.096f,panel.max.z+.016f);
            uint frame=variant%3==0?0x948572u:variant%2==1?0x5D493Eu:0x444D4Fu;
            foreach(float u in new[]{x-w*.5f-.036f,x+w*.5f+.036f}){
                Box(u,(t+b)*.5f,d,.058f,h+.11f,.083f,frame,Zinc);
            }
            Box(x,t+.052f,d,w+.164f,.093f,.127f,frame,Zinc);
            Box(x,b-.058f,d+.022f,w+.21f,.094f,.27f,0x93948F);
            Box(x,b-.019f,d+.108f,w+.17f,.019f,.059f,frame,Zinc);
            if(index%4==0||index%5==3){
                uint fabric=variant%3==0?0x537169u:variant%3==1?0x7C5440u:0xA48964u;
                int n=11;float tw=(w+.326f)/n;
                for(int j=0;j<n;j++){
                    float u=x+tw*(j-5);
                    uint stripe=j%2==0?fabric:0xCEC7ADu;
                    Box(u,t+.13f,.41f,tw+.001f,.031f,.73f,stripe,0,.297f);
                    Box(u,t-.053f,.767f,tw,.098f,.028f,stripe);
                }
                foreach(float u in new[]{x-w*.5f,x+w*.5f})Box(u,t-.139f,.398f,.039f,.041f,.68f,Rail,Zinc,-.164f);
            }else{
                Box(x,t+.116f,.192f,w+.278f,.043f,.418f,variant%2==1?Cedar:Rail,Wood,.027f);
                if(index%3==1){
                    Box(x,b+.22f,d+.196f,w+.2f,.031f,.044f,Rail,Zinc);
                    for(int j=0;j<6;j++)Box(x+(j*.20f-.5f)*w,b+.107f,d+.194f,.016f,.241f,.024f,Rail,Zinc);
                }
            }
        }
        void Garden(float a,float b,float d,int variant){
            float span=b-a;
            if(span<.60f)return;
            float z=d;
            int n=Mathf.Max(2,Mathf.FloorToInt(span/.62f));
            for(int j=0;j<n;j++){
                float w=span/n;
                float u=a+(j+.5f)*w,ground=G(u,z);
                if(ground < -6 || grade.OnStreet(P(u,0,z+.06f)))continue;
                float top=ground+.244f+.028f*Mathf.Sin(u*1.58f);
                Box(u,top-.295f,z,w-.005f,.59f,.32f,Lava,Stone);
                Box(u,top,z,w-.012f,.056f,.36f,0x797665);
                Box(u,top+.019f,z,w-.083f,.054f,.236f,0x45372A);
                Bush(u,top+.017f,z,R(.236f,.353f),variant%3!=0);
            }
        }
        void Cottage(Bounds shape,Bounds door,Bounds window1,Bounds window2,int id){
            float w=shape.size.x,d=shape.size.z,e=w*.5f,h=shape.max.y,lo=shape.min.y;
            float sill=door.min.y+.026f;
            // Basalt is continuous below the shallow stamped slab, even on steep plots.
            float top=lo+.307f;
            float bed=lo-2.63f;
            Box(0,(bed+top)*.5f,-d*.5f,w+.216f,top-bed,d+.223f,Lava,Stone);
            Box(0,top+.04f,-d*.5f,w+.205f,.084f,d+.212f,0x797570);
            Box(0,top+.091f,-d*.5f,w+.092f,.026f,d+.12f,0x60645F);
            float u=door.center.x;
            Door(u,Mathf.Max(sill,top+.105f),door.size.x,door.size.y-.105f,id);
            Spout(-e+.103f,G(-e,.136f)+.073f,h,.15f);
            Windows(window1,id,id+1);Windows(window2,id+2,id+1);
            Roof(w,d,h+.094f,id);
            if(id%2==1){
                float dx=window1.min.x-.31f;
                if(dx>-e+.195f){
                    for(int j=0;j<4;j++)Box(dx+j*.063f,lo+1.78f,.087f,.035f,1.84f,.076f,Cedar,Wood);
                }
            }
            float aw=window2.max.x;
            if(door.min.x-aw>.623f&&id%5!=0){
                float dx=(door.min.x+aw)*.5f;
                for(int j=-2;j<=2;j++)Box(dx+j*.081f,(h+top)*.5f,.051f,.052f,h-top-.108f,.078f,id%3==1?Cedar:Oak,Wood);
            }
            Garden(window1.min.x-.14f,Mathf.Min(door.min.x-.23f,window2.max.x),.29f,id);
            float urnX=window1.min.x-.214f;
            if(!grade.OnStreet(P(urnX,0,.76f))){
                Jar(urnX,G(urnX,.654f),.654f,.424f,id%2==1?0x683B24u:0x704D37u);
                Jar(urnX+.353f,G(urnX+.353f,.668f),.668f,.308f,0x594034);
            }
            // Low walls turn the corner into the yard without extending across the walk.
            float s=(id%2==0?1:-1)*(e+.47f);
            for(int j=0;j<(id%3==1?3:5);j++){
                float z=-d+.53f+j*.65f;
                float g=G(s,z);
                if(g< -6||grade.OnStreet(P(s,0,z))) continue;
                Box(s,g+.074f,z,.306f,1.10f,.639f,Lava,Stone);
                Box(s,g+.633f,z,.344f,.095f,.647f,0x767566,Stone);
            }
            if(id%3!=1){
                var p=P(-e+.95f,0,-d-1.26f);
                if(!grade.OnStreet(p))Tree(p+up*(grade.Ground(p)-.11f),3.64f,R(3.72f,5.43f),id%4!=0);
            }
            float c=e+.532f;
            if(!grade.OnStreet(P(c,0,-d*.46f))){
                float level=G(c,-d*.46f);
                if(level>-5.9f)Bush(c,level-.052f,-d*.46f,.58f,true);
            }
        }

        public void BindVillas(MeshRenderer r){
            var a=Faces(r,"DistrictLimeRender").Take(36).ToArray();
            var b=Faces(r,"VillaClayBrick").Take(36).ToArray();
            var points=BoundsOf(a).size.x>BoundsOf(b).size.x?a:b;
            var centre=BoundsOf(points).center;
            origin=new Vector3(centre.x,0,centre.z);
            var axes=points.Select(p=>p-points[0]).Where(q=>Mathf.Abs(q.y)<.015f && q.sqrMagnitude>1)
                .OrderBy(q=>q.sqrMagnitude);
            var shortSide=axes.First().normalized;
            right=Vector3.Cross(up,shortSide);
            if(right.x<0) right=-right;
            front=Vector3.Cross(up,right);
            var bounds=BoundsOf(points.Select(Local));
            float w=bounds.size.x,d=bounds.size.z,e=w*.5f;
            if(w<5||d<4||w>10)throw new Exception("Villa size "+bounds);
            origin+=front*bounds.extents.z;
            Choose(centre.x<0?"W villas":"E villas");
            int index=++number;
            int levels=Mathf.RoundToInt(bounds.size.y/2.72f);
            float pitch=bounds.size.y/levels,baseY=bounds.min.y;
            float g=G(0,.85f);
            float cellar=Mathf.Min(g-.64f,baseY-1.8f);
            Box(0,(baseY+cellar)*.5f,-d*.5f,w+.205f,baseY-cellar,d+.201f,Lava,Stone);
            Box(0,baseY+.046f,-d*.5f,w+.24f,.113f,d+.245f,0x908E84);
            Roof(w,d,bounds.max.y+.083f,index,true);
            Door(0,baseY+.04f,pitch*.49f,pitch*.775f,index,true);
            Spout(e-.272f,G(e,.16f)+.07f,bounds.max.y,.14f);
            for(int j=0;j<levels;j++){
                float h=baseY+j*pitch;
                Box(0,h+pitch-.126f,.106f,w+.236f,.067f,.134f,index%2==0?0x999890u:0x534D4Au,Zinc);
                foreach(var s in new[]{1,-1}){
                    float x=s*w*.286f;
                    Box(x,h+pitch*.814f,.104f,w*.223f,.08f,.256f,0x8A8378);
                    if(j>0 && (j+s+index)%3!=0){
                        float dx=x+s*w*.072f;
                        float h1=h+.352f*pitch;
                        Box(dx,h1,.279f,.416f,.193f,.358f,0x7F5539,Pot);
                        Bush(dx,h1+.084f,.269f,.22f,(index+j)%2==0);
                    }
                }
                if(j>0 && j%2==1)AirUnit(e*.33f,h+.22f,.24f,true);
                // Narrow fins break up the stair bay and carry a slim return cornice.
                for(int k=0;k<4;k++)Box(-e+.13f+.124f*k,h+pitch*.5f,.169f,.06f,pitch-.21f,.106f,index%2==1?Cedar:0x99856Du,Wood);
            }
            foreach(int s in new[]{-1,1}){
                Garden(s<0?-e+.34f:1.43f,s<0?-1.46f:e-.34f,.445f,index+s);
                for(int j=0;j<3;j++){
                    var p=P(s*(1.72f+j*.68f),0,1.32f);
                    if(grade.Ground(p)>-5.8f&&!grade.OnStreet(p)){
                        if(j==2) Tree(p+up*(grade.Ground(p)-.125f),R(2.35f,3.36f),R(2.69f,4.39f),s<0);
                        else Bush(s*(1.72f+j*.68f),grade.Ground(p),1.32f,R(.32f,.54f),j==1);
                    }
                }
            }
        }
        public void Terraces(){
            var land=new GroundPatch(GameObject.Find("Inland_Hallasan").transform);
            right=Vector3.right;front=Vector3.forward;origin=Vector3.zero;
            float Level(float x,float z)=>land.Height(x,z,-9f);
            foreach(var site in new[]{new Vector2(-41,73),new Vector2(8,86),new Vector2(54,81),new Vector2(-68,91)}){
                Choose(site.x<0?"W ridge":"E ridge");
                for(int i=0;i<4;i++){
                    float x=site.x+(i%2)*8.6f,z=site.y+i/2*7.7f;
                    float y=Level(x,z);
                    Box(x,y-1.18f,z,4.51f+i%2*.33f,3.33f,3.78f,Lava,Stone);
                    Box(x,y+.48f,z,4.59f+i%2*.33f,.136f,3.85f,0x9A958A);
                    Box(x+.046f,y-.15f,z-2.11f,1.73f,1.23f,.51f,Lava,Stone);
                }
                for(int j=0;j<18;j++){
                    float x=site.x-4+j*.99f,z=site.y-4.238f;
                    float y=Level(x,z);
                    Box(x,y-.416f,z,.997f,1.20f,.50f,Lava,Stone);
                    if(j%5!=2){
                        float depth=z-R(.65f,1.71f);float h=R(1.79f,3.92f);
                        Tree(V(x,Level(x,depth)-.17f,depth),h*1.14f,h,j%4!=1);
                    }
                }
            }
            // Windswept fruit rows. Preserve the footpaths and some longer views inland.
            for(int n=0;n<10;n++){
                float x=-66+14.4f*n;
                Choose(x<0?"W orchards":"E orchards");
                float depth=R(59.42f,64.31f);
                for(int j=0;j<5;j++){
                    float a=x+j*2.18f,z=depth+R(-.86f,.67f);
                    float h=R(2.71f,5.12f),y=Level(a,z);
                    Tree(V(a,y-.142f,z),h*R(.85f,1.19f),h,n%4!=1);
                    float dz=z-1.21f;
                    Box(a,Level(a,dz)-.14f,dz,2.185f,1.44f,.41f,Lava,Stone);
                }
            }
        }
    }
 }
}

