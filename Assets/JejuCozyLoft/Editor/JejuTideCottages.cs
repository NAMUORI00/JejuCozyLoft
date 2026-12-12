using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using Trim=JejuWaterfront.Trim;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    public static void FitWaterfrontHomes(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Shore scene");
        if(GameObject.Find("Houses above the tide"))return;
        original=scene.GetRootGameObjects().SelectMany(q=>q.GetComponentsInChildren<Transform>(true)).ToArray();
        root=T("GuestHouseFixtures");
        new TideCottages().Fit();
        EditorSceneManager.MarkSceneDirty(scene);
    }

    // The lower two cottages were first planted on the beach terrain. Bring their
    // thresholds up to street height, keeping the heavy original footings in place.
    sealed class TideCottages {
        readonly Trim stone=new Trim(),windows=new Trim();
        static readonly Vector3 Y=Vector3.up;
        readonly Vector3 west=V(0,2.088f,-.23f),east=V(0,2.21f,-.94f);
        Transform group;
        static Color32 Tint(int hex,int kind=1){
            var color=new Color(((hex>>16)&255)/255f,((hex>>8)&255)/255f,(hex&255)/255f).linear;
            color.a=kind/16f;return color;
        }
        readonly Color32 sand=Tint(0x888379,12),lip=Tint(0x89847c,0),basalt=Tint(0x545454,12);
        readonly Color32 chestnut=Tint(0x986f4d,2),teak=Tint(0x815b42,2),slate=Tint(0x3e3936,2);
        readonly Color32 seam=Tint(0x423c38),frame=Tint(0x675b50),copper=Tint(0x856554);
        readonly Color32 dark=Tint(0x46433f),glass=Tint(0x586062),splinter=Tint(0xbc9567,2);
        Vector3 u,w,p0;
        Vector3 P(float x,float y,float z)=>p0+u*x+Y*y+w*z;
        void Set(Vector3 p,float yaw){
            p0=p;var rot=Quaternion.Euler(0,yaw,0);
            u=rot*Vector3.right;w=rot*Vector3.forward;
        }
        void Board(float x,float y,float z,float dx,float dy,float dz,Color32 tone,float edge=0){
            var c=P(x,y,z);
            stone.Beam(c-u*(dx*.5f),c+u*(dx*.5f),Y,dz,dy,tone,edge);
        }
        void Rail(float x,float y,float z,float dx,float dy,float dz,Color32 tone,float bevel=0){
            var c=P(x,y,z);
            stone.Beam(c-w*(dz*.5f),c+w*(dz*.5f),Y,dx,dy,tone,bevel);
        }
        void Post(float x,float y,float z,float dx,float dy,float dz,Color32 tone,float bevel=0){
            var c=P(x,y,z);
            stone.Beam(c-Y*(dy*.5f),c+Y*(dy*.5f),w,dx,dz,tone,bevel);
        }
        void Pipe(Vector3 start,Vector3 end,float r,Color32 color){
            stone.Stud(start,end,r,r,color,8);
        }
        void Restore(){
            // Resolve disconnected parts in the combined Blender meshes from
            // their authored centres. The old wall at the beach edge stays below
            // the path, as the reconstructed promenade now occupies that space.
            float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
            var parts=File.ReadAllLines(A+"Editor/CoastalHouseParts.csv")
                .Select(l=>l.Split(',')).Where(c=>c[1]=="8"||c[1]=="3")
                .GroupBy(c=>c[0]).ToDictionary(g=>g.Key,g=>g.Select(c=>{
                    bool stoneHome=c[1]=="8";
                    Vector3 author=V(F(c[2]),F(c[3]),F(c[4]));
                    var plot=stoneHome?V(-33.5f,-3.5594f,-36):V(28,-4.2891f,-38);
                    var anchor=T(stoneHome?"JejuDoljip_Wall_8":"JejuPen_Base_3").GetComponent<Renderer>().bounds.center;
                    bool keep=stoneHome&&Vector3.Dot(author-plot,Quaternion.Euler(0,14,0)*Vector3.forward)>3.02f;
                    return (at:anchor+(author-plot),move:keep?Vector3.zero:(stoneHome?west:east),side:stoneHome?0:1);
                }).ToArray());
            int[] counts={0,0};int blocks=0;
            foreach(var t in original){
                if(!t)continue;
                var name=t.name;
                bool p8=name.StartsWith("JejuDoljip_")&&name.EndsWith("_8");
                bool p3=name.StartsWith("JejuPen_")&&name.EndsWith("_3");
                if((p8||p3)&&!name.Contains("_Fnd_")){
                    t.position+=p8?west:east;Record(t);blocks++;
                }
                if(!name.StartsWith("Vista_Kit_")||!parts.TryGetValue(name.Substring(10),out var anchors))continue;
                var f=t.GetComponent<MeshFilter>();if(!f)continue;
                var src=f.sharedMesh;
                var v=src.vertices;
                var groups=Enumerable.Range(0,v.Length).ToArray();
                int Find(int i){while(groups[i]!=i){groups[i]=groups[groups[i]];i=groups[i];}return i;}
                var seen=new Dictionary<Vector3,int>();
                for(int i=0;i<v.Length;i++){
                    if(seen.TryGetValue(v[i],out int j))groups[i]=Find(j);
                    else seen.Add(v[i],i);
                }
                var triangles=src.triangles;
                for(int i=0;i<triangles.Length;i+=3){
                    int parent=Find(triangles[i]);
                    groups[Find(triangles[i+1])]=parent;groups[Find(triangles[i+2])]=parent;
                }
                int moved=0;
                foreach(var part in Enumerable.Range(0,v.Length).GroupBy(Find)){
                    var box=new Bounds(t.TransformPoint(v[part.First()]),Vector3.zero);
                    foreach(int i in part)box.Encapsulate(t.TransformPoint(v[i]));
                    int best=-1;float tolerance=.068f*.068f;
                    for(int j=0;j<anchors.Length;j++){
                        float distance=(box.center-anchors[j].at).sqrMagnitude;
                        if(distance<tolerance){best=j;tolerance=distance;}
                    }
                    if(best<0||anchors[best].move==Vector3.zero)continue;
                    var delta=t.InverseTransformVector(anchors[best].move);
                    foreach(int i in part)v[i]+=delta;
                    counts[anchors[best].side]++;moved++;
                }
                if(moved==0)continue;
                var mesh=O.Instantiate(src);mesh.vertices=v;mesh.RecalculateBounds();
                f.sharedMesh=SaveBlockMesh(mesh,"Quay_"+name.Substring(10));Record(f);
                var col=t.GetComponent<MeshCollider>();
                if(col&&col.sharedMesh==src){col.sharedMesh=f.sharedMesh;Record(col);}
            }
            Debug.Log("QUAY JOINTS west="+counts[0]+" east="+counts[1]+" shells="+blocks);
            if(counts[0]!=46||counts[1]!=46||blocks!=7)throw new Exception("Incomplete house");
        }

        // Shallow hardwood casements sit proud of the lava wall. A drip edge,
        // screen, latch and shaded head make them readable from oblique views.
        void Window(float x,float y,float face,float width,float height,bool shutter){
            var q=P(x,y,face);
            Board(x,y,face+.033f,width+.156f,height+.141f,.094f,seam);
            windows.Quad(q-u*(width*.5f)-Y*(height*.5f)+w*.093f,q+u*(width*.5f)-Y*(height*.5f)+w*.093f,
                q+u*(width*.5f)+Y*(height*.5f)+w*.093f,q-u*(width*.5f)+Y*(height*.5f)+w*.093f,w,glass);
            foreach(int k in new[]{-1,1}){
                Post(x+k*(width+.063f)*.5f,y,face+.089f,.084f,height+.178f,.119f,teak,.009f);
                Board(x,y+k*(height+.065f)*.5f,face+.12f,width+.16f,.069f,.11f,chestnut,.008f);
            }
            Post(x,y,face+.133f,.046f,height,.059f,slate,.004f);
            Board(x,y+height*.22f,face+.123f,width,.032f,.034f,frame);
            Board(x,y-height*.5f-.112f,face+.135f,width+.32f,.08f,.273f,lip,.012f);
            Board(x,y+height*.5f+.125f,face+.14f,width+.44f,.068f,.329f,slate,.009f);
            Board(x,y+height*.5f+.116f,face+.314f,width+.486f,.063f,.047f,copper,.006f);
            if(!shutter)return;
            foreach(int k in new[]{-1,1}){
                float axis=x+k*(width*.5f+.299f);
                Board(axis,y,face+.073f,.337f,height+.089f,.063f,slate);
                for(int i=0;i<8;i++)Board(axis,y+(i-3.5f)*height*.12f,face+.117f,.329f,.102f*height,.053f,chestnut,.011f);
                for(int j=-1;j<=1;j+=2){
                    Post(axis+.162f*j,y,face+.116f,.035f,height+.073f,.072f,teak);
                    Board(axis-.105f*k,y+j*height*.35f,face+.164f,.185f,.032f,.034f,dark);
                }
            }
        }
        void PipeRun(float x,float z,float top,float bottom){
            Pipe(P(x,top,z+.22f),P(x,top-.21f,z),.049f,frame);
            Pipe(P(x,top-.21f,z),P(x,bottom+.10f,z),.045f,frame);
            Pipe(P(x,bottom+.10f,z),P(x,bottom,z+.16f),.046f,frame);
            foreach(var y in new[]{top-.262f,bottom+.33f,(bottom+top)*.5f}){
                Pipe(P(x,y-.022f,z),P(x,y+.022f,z),.054f,dark);
                Board(x,y,z-.066f,.054f,.053f,.154f,seam);
            }
        }
        void Service(float x,float z){
            Board(x,1.05f,z+.077f,.588f,.62f,.145f,frame,.021f);
            Board(x,1.057f,z+.159f,.53f,.549f,.042f,Tint(0x8e8e80),.011f);
            Board(x-.128f,1.145f,z+.188f,.157f,.093f,.009f,seam);
            Board(x-.126f,1.143f,z+.197f,.124f,.051f,.011f,Tint(0x879c94));
            for(int j=0;j<3;j++)Board(x+.114f,1.208f-.046f*j,z+.182f,.14f,.014f,.014f,dark);
            for(int j=-1;j<=1;j+=2)Pipe(P(x+j*.148f,.113f,z+.064f),P(x+j*.148f,.804f,z+.064f),.018f,frame);
            Board(x,1.39f,z+.097f,.663f,.047f,.211f,slate,.007f);
        }
        // A low platform under each side window. The foot of every pot sits on
        // the same dry cap. The taller jars go against the wall and leave the
        // drip edge, sill and the paths outside the side wall clear.
        readonly Trim clay=new Trim();
        void Pantry(bool shore){
            float o=shore?0:.109f;
            Board(3.773f+o,.061f,.404f,1.047f,.064f,.91f,basalt,.009f);
            Board(3.773f+o,.093f,.404f,1.051f,.018f,.914f,sand,.006f);
            Jar(3.577f+o,.177f,.172f,shore?.462f:.408f,0x543327, .27f,true);
            Jar(3.564f+o,.613f,.166f,shore?.427f:.463f,0x392723,-.24f,true);
            Jar(4.028f+o,.646f,.132f,shore?.302f:.332f,0x694533,-.18f,false);
            Jar(4.048f+o,.217f,.157f,shore?.391f:.359f,0x4F342B,.43f,true);
        }
        void Jar(float x,float z,float r,float h,int glaze,float angle,bool grips){
            var centre=P(x,.1016f,z);
            var broad=u*Cos(angle)+w*Sin(angle);
            var side=-u*Sin(angle)+w*Cos(angle);
            Vector3 D(float a)=>broad*Cos(a)+side*Sin(a);
            const int sectors=18;
            Color32 Coat(float mult){
                var s=Tint(glaze,15);
                return new Color32((byte)Min(255,s.r*mult),(byte)Min(255,s.g*mult),(byte)Min(255,s.b*mult),s.a);
            }
            void Add(Vector3 p,Vector3 n,float a,float h0,float light){
                clay.v.Add(p);clay.n.Add(n);clay.paint.Add(Coat(light));clay.uv.Add(new Vector2(a,h0));
            }
            void Span(int a,int b,int c,int d){
                clay.ix.Add(a);clay.ix.Add(b);clay.ix.Add(c);
                clay.ix.Add(a);clay.ix.Add(c);clay.ix.Add(d);
            }
            // Relative height, radius and slip colour. The rolled lip has
            // a narrow shadow under a separate, shallow inverted bowl lid.
            var profile=new[]{
                V(0,.61f,.50f), V(.026f,.62f,.65f), V(.067f,.682f,.96f),
                V(.208f,.814f,1), V(.413f,.963f,1), V(.547f,1,1),
                V(.636f,.994f,1), V(.677f,.982f,1.34f), V(.689f,.991f,1.31f),
                V(.703f,.961f,.78f), V(.769f,.907f,1),V(.828f,.812f,1),
                V(.874f,.667f,.84f), V(.894f,.647f,.59f), V(.900f,.709f,1.13f),
                V(.918f,.721f,1.21f), V(.925f,.661f,.43f), V(.929f,.64f,.29f),
                V(.928f,.793f,.54f), V(.939f,.811f,1.08f), V(.953f,.784f,1.21f),
                V(.981f,.506f,1.08f), V(.997f,.321f,1), V(1,.288f,1.19f),
                V(.989f,.268f,.74f), V(.985f,.14f,.93f)
            };
            var bottom=clay.v.Count;
            for(int j=0;j<profile.Length;j++){
                var g=profile[j];
                var delta=profile[Min(profile.Length-1,j+1)]-profile[Max(0,j-1)];
                for(int k=0;k<sectors;k++){
                    float a=k*(PI*2/sectors);
                    var axis=D(a);
                    float warp=.006f*Sin(3*a+g.x*2.5f)+.004f*Sin(5*a+angle);
                    var n=(axis*(delta.x*h)-Y*(delta.y*r)).normalized;
                    Add(centre+axis*(g.y*r*(1+warp))+Y*(g.x*h),n,k/(float)sectors,g.x,g.z);
                    if(j==0)continue;
                    int at=bottom+j*sectors, i=at+k, next=at+(k+1)%sectors;
                    Span(i-sectors,i,next,next-sectors);
                }
            }
            int top=clay.v.Count;
            Add(centre+Y*(.984f*h),Y,.5f,.984f,.91f);
            for(int i=0;i<sectors;i++){
                clay.ix.Add(top);clay.ix.Add(top-sectors+(i+1)%sectors);clay.ix.Add(top-sectors+i);
            }
            if(!grips)return;
            // Pressed-on hanging ears, low enough to lift the lid past them.
            foreach(int sign in new[]{-1,1}){
                var face=side*sign;var along=broad*sign;
                const int rings=8, tube=6;
                var first=clay.v.Count;
                for(int s=0;s<=rings;s++){
                    float a=PI*s/rings;
                    var outward=face*.154f-Y*.121f;
                    var v=centre+face*(r*.911f)+Y*(h*.762f)+r*(along*Cos(a)*.286f+outward*Sin(a));
                    var path=(-along*(Sin(a)*.286f)+outward*Cos(a)).normalized;
                    var second=Vector3.Cross(-along,outward).normalized;
                    var across=Vector3.Cross(second,path);
                    for(int k=0;k<tube;k++){
                        float a0=2*PI*k/tube;
                        var n=across*Cos(a0)+second*Sin(a0);
                        Add(v+n*(r*.063f),n,s/(float)rings,.762f,1.07f);
                        if(s==0)continue;
                        int prev=first+(s-1)*tube,i=prev+k,next=prev+(k+1)%tube;
                        Span(i,next,next+tube,i+tube);
                    }
                }
            }
        }
        void InstallJars(Material film){
            var t=T("Vista_Kit_OnggiClay");
            var f=t.GetComponent<MeshFilter>();
            var former=f.sharedMesh;
            if(former.triangles.Length!=864)throw new Exception("Check pot count "+former.triangles.Length);
            var mesh=new Mesh();
            mesh.SetVertices(clay.v.Select(v=>t.InverseTransformPoint(v)).ToList());
            mesh.SetNormals(clay.n.Select(n=>t.localToWorldMatrix.transpose.MultiplyVector(n).normalized).ToList());
            if(t.localToWorldMatrix.determinant<0)clay.ix.Reverse();
            mesh.SetColors(clay.paint);mesh.SetUVs(0,clay.uv);mesh.SetTriangles(clay.ix,0);mesh.RecalculateBounds();
            f.sharedMesh=SaveBlockMesh(mesh,"Quay_OnggiClay");Record(f);
            var col=t.GetComponent<MeshCollider>();if(col&&col.sharedMesh==former){col.sharedMesh=f.sharedMesh;Record(col);}
            var renderer=t.GetComponent<MeshRenderer>();renderer.sharedMaterial=film;renderer.lightmapIndex=-1;
            var bits=GameObjectUtility.GetStaticEditorFlags(t.gameObject);
            GameObjectUtility.SetStaticEditorFlags(t.gameObject,bits&~StaticEditorFlags.ContributeGI);Record(renderer);Record(t.gameObject);
            Debug.Log("PANTRY eight jars, two shelves, tris="+clay.ix.Count/3);
        }
        void WestHouse(bool shore){
            var c=T("JejuDoljip_Wall_"+(shore?8:1)).GetComponent<Renderer>().bounds.center-Y*.885f;
            float yaw=shore?14:-8;
            Set(c,yaw+180);
            Window(shore?1.29f:-1.27f,1.177f,2.006f,1.368f,.784f,true);
            Window(shore?-1.16f:1.046f,1.289f,2.006f,.911f,.674f,false);
            Board(0,2.155f,2.417f,6.88f,.168f,.153f,teak,.017f);
            PipeRun(-2.706f,2.11f,2.12f,shore?-.32f:-.09f);
            Service(shore?-2.147f:2.22f,2.01f);
            // One gable has a smaller opening and rain-shedding timber screen.
            Set(c,yaw+(shore?90:-90));
            Window(-.117f,1.156f,3.101f,.978f,.811f,false);
            for(int j=-2;j<=2;j++)Post(j*.189f-.117f,1.155f,3.293f,.022f,.792f,.04f,teak);
            Set(c,yaw+(shore?-90:90));
            Window(.296f,1.18f,3.101f,1.129f,.709f,true);
            Set(c,yaw);
            Board(0,2.13f,2.513f,6.94f,.167f,.137f,teak,.018f);
            foreach(int d in new[]{-1,1}){
                Post(d*2.51f,1.024f,2.707f,.114f,2.071f,.114f,chestnut,.009f);
                Post(d*2.51f,.071f,2.707f,.175f,.155f,.175f,lip,.01f);
                stone.Beam(P(d*2.51f,1.643f,2.707f),P(d*2.155f,2.082f,2.707f),w,.076f,.124f,teak,.007f);
            }
            Board(0,2.068f,2.687f,5.795f,.134f,.141f,slate,.011f);
            Board(0,.117f,2.161f,1.32f,.24f,.353f,teak,.011f);
            Pantry(shore);
            if(!shore)return;
            Board(0,-1.48f,0,6.884f,2.832f,4.89f,basalt,.046f);
            Board(0,-.181f,.295f,6.814f,.194f,5.434f,lip,.028f);
            Board(0,-.376f,2.588f,5.439f,.346f,.877f,basalt,.026f);
            // Dry shelf under the original earthenware jars.
            Board(3.76f,-1.35f,.646f,1.257f,2.571f,2.277f,basalt,.015f);
            Board(3.76f,-.072f,.646f,1.298f,.137f,2.355f,lip,.013f);
            Rail(4.373f,.052f,.672f,.138f,.14f,2.405f,sand,.02f);
            // A pair of broad, shallow treads and a splayed landing lead to the pavement.
            Board(-.033f,-.422f,3.519f,2.106f,.301f,1.213f,basalt,.021f);
            Board(-.033f,-.359f,3.776f,2.12f,.126f,.711f,lip,.019f);
            Board(-.033f,-.249f,3.244f,2.09f,.169f,.493f,lip,.018f);
            Board(-.033f,-.14f,3.01f,2.108f,.055f,.104f,chestnut,.01f);
            foreach(int d in new[]{-1,1}){
                Rail(1.292f*d,-.61f,3.388f,.361f,.889f,.941f,basalt,.048f);
                Rail(1.292f*d,-.145f,3.388f,.401f,.102f,.942f,sand,.027f);
            }
        }

        void Inn(){
            var c=T("JejuPen_Base_3").GetComponent<Renderer>().bounds.center-Y*.7446f;
            Set(c,-12);
            Board(0,-1.71f,0,7.296f,3.274f,5.059f,basalt,.051f);
            Board(-.24f,-.934f,2.859f,6.805f,1.701f,1.44f,basalt,.044f);
            Board(-.234f,-.093f,2.999f,6.881f,.175f,1.267f,lip,.024f);
            for(int j=0;j<7;j++)Board(-.234f,.005f,2.454f+.167f*j,6.749f,.042f,.162f,j%3==0?teak:chestnut,.005f);
            for(int i=0;i<3;i++){
                float y=-.143f*(i+1);
                float z=3.784f+i*.346f;
                Board(-.287f,y-.413f,z,2.304f,.787f,.371f,basalt,.012f);
                Board(-.287f,y-.037f,z,2.397f,.081f,.381f,sand,.011f);
            }
            // Recessed entry on the sheltered side of the sliding glass.
            Board(-2.78f,1.01f,2.344f,1.07f,2.064f,.107f,seam);
            for(int j=0;j<6;j++)Post(-2.78f+(j-2.5f)*.148f,.984f,2.397f,.145f,1.901f,.042f,j%3==0?teak:chestnut,.004f);
            Board(-2.764f,1.346f,2.426f,.607f,.486f,.039f,frame);
            Board(-2.764f,1.346f,2.449f,.546f,.43f,.015f,glass);
            Pipe(P(-2.466f,.84f,2.509f),P(-2.466f,1.177f,2.509f),.015f,dark);
            foreach(var y in new[]{.856f,1.153f})Pipe(P(-2.466f,y,2.393f),P(-2.466f,y,2.509f),.015f,dark);
            foreach(int side in new[]{-1,1}){
                float x=-.45f+2.275f*side;
                Post(x,1.007f,3.548f,.112f,2.118f,.117f,dark,.014f);
                Post(x,.157f,3.548f,.207f,.288f,.207f,lip,.023f);
            }
            Board(.282f,1.005f,2.51f,.062f,1.741f,.064f,slate);
            Board(-.45f,1.992f,3.52f,4.932f,.112f,.139f,slate,.014f);
            PipeRun(3.122f,2.42f,2.046f,-.114f);
            for(int i=0;i<5;i++)Post(2.221f+i*.153f,1.092f,2.562f,.063f,2.112f,.082f,teak,.005f);
            Set(c,168);
            Window(-1.159f,1.263f,2.304f,1.362f,.791f,false);
            Window(1.287f,1.367f,2.304f,1.054f,.759f,false);
            Service(-2.804f,2.317f);
            Set(c,-102);
            Window(-.128f,1.184f,3.406f,1.491f,.853f,false);
            Set(c,78);
            Window(.15f,1.322f,3.406f,1.118f,.68f,false);
            c=T("JejuPen_2F_3").GetComponent<Renderer>().bounds.center-Y*1.325f;
            Set(c,168);
            Window(-1.429f,1.158f,2.448f,1.493f,1.142f,false);
            Window(1.027f,1.158f,2.448f,1.493f,1.142f,false);
            PipeRun(2.638f,2.55f,2.552f,-.22f);
            Set(c,-102);Window(0,1.222f,3.128f,1.693f,.871f,false);
        }
        public void Fit(){
            Restore();
            group=New("Houses above the tide",Vector3.zero);
            WestHouse(true);
            WestHouse(false);
            Inn();
            var m=M("Breeze through the cuttings");
            var gl=T("Vista_Kit_VillageWindows").GetComponent<MeshRenderer>().sharedMaterial;
            if(!m || !gl)throw new Exception("Shore finishes missing");
            InstallJars(m);
            var shell=IslandDrive.Model("Quay masonry and shutters",group,stone.Bake("Quay masonry"),m);
            IslandDrive.Model("Gable panes",group,windows.Bake("Casement reflections"),gl);
            Debug.Log("TIDAL THRESHOLDS detail="+stone.ix.Count/3+" glass="+windows.ix.Count/3);
        }
    }
 }
}

