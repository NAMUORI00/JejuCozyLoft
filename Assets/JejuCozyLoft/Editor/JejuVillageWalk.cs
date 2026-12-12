using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using System.Linq;
using System.Collections.Generic;
using SurfaceMesh=VillageSurface;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Link village streets")]
    public static void LinkVillageStreets(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")return;
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.First(t=>t.name=="GuestHouseFixtures");
        if(FitVillageStreets())EditorSceneManager.MarkSceneDirty(scene);
    }
    static bool FitVillageStreets(){
        if(root.Find("Seolchon village walk"))return false;
        var weather=Object.FindObjectOfType<JejuTimeWeatherController>();
        var area=New("Seolchon village walk",Vector3.zero);
        new StreetBuilder(area,weather).Build();
        Sync(weather);return true;
    }
    // Sections follow the actual surveyed crowns of the existing meshes. They
    // are read before replacing the renderers, so doors, driveways and tyres keep their heights.
    sealed class StreetBuilder{
        readonly Transform area;
        readonly JejuTimeWeatherController wx;
        readonly SurfaceMesh paving=new SurfaceMesh(), details=new SurfaceMesh(), bounds=new SurfaceMesh();
        readonly List<Vector3> loop=new List<Vector3>(),spur=new List<Vector3>(),upper=new List<Vector3>();
        readonly List<Vector3> pineSites=new List<Vector3>();
        readonly Vector3 up=Vector3.up;
        readonly Vector3[] shore;
        readonly Material mat;
        static Vector3[] Points(string id){
            var t=root.GetComponentsInChildren<Transform>(true).FirstOrDefault(q=>q.name==id)??T(id);
            return t.GetComponent<MeshFilter>().sharedMesh.vertices.Select(t.TransformPoint).ToArray();
        }
        public StreetBuilder(Transform t,JejuTimeWeatherController w){
            area=t;wx=w;mat=SurfaceMesh.Palette(w,F);shore=Points("Gamsu coastal road");
        }
        static void Off(string name){
            var t=T(name);
            var r=t.GetComponent<Renderer>();r.enabled=false;Record(r);
            foreach(var c in t.GetComponents<Collider>()){c.enabled=false;Record(c);}
        }
        void Guard(Vector3 a,Vector3 b){
            Vector3 travel=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized*.026f;
            a-=travel;b+=travel;
            Vector3 low=Vector3.down*.32f,high=Vector3.up*3.1f;
            bounds.Quad(a+low,a+high,b+high,b+low,0,0,1,0,1);
            bounds.Quad(b+low,b+high,a+high,a+low,0,0,1,0,1);
        }
        public void Build(){
            ExtendSeawall();
            VillageLoop();
            SeolchonRoad();
            ConnectGate();
            Alleys();
            Plant();
            StreetPlates();
            TrimPath();
            var guide=bounds.Make("Village walk limits",new List<Vector3>());
            var guard=New("Village walk limits",Vector3.zero,area);
            guard.gameObject.AddComponent<MeshCollider>().sharedMesh=IslandDrive.Save(guide,F+"Village walk limits.asset");
            var floor=paving.Build("Seolchon lanes",F,area,mat,details.lamps,true);
            details.Build("Basalt verges and lamps",F,area,mat,details.lamps);
            AddWayfinding();
            float length=0;
            for(int i=0;i<loop.Count;i++)length+=Vector3.Distance(loop[i],loop[(i+1)%loop.Count]);
            Debug.Log("VILLAGE circuit "+length+"m / "+loop.Count+" samples, "+floor.GetComponent<MeshFilter>().sharedMesh.vertexCount+" pavement vertices");
            CheckPath("loop",loop,true);CheckPath("spur",spur,false);CheckPath("upper",upper,false);CheckPath("stop",stop,false);CheckPath("zebra",zebra,false);
        }
        static void CheckPath(string label,List<Vector3> path,bool ring){
            // Export in the untracked Unity cache for repeatable editor walk-through tests.
            System.IO.File.WriteAllLines("Library/Seolchon-"+label+".csv",path.Select(p=>p.ToString("F4").Trim('(',')')));
        }
        void Wall(Vector3 a,Vector3 b,float h){
            var dir=b-a;
            int n=Mathf.Max(1,Mathf.RoundToInt(dir.magnitude/.63f));
            for(int row=0;row<3;row++){
                float prev=0;
                int count=n+(row%2);
                for(int i=1;i<=count;i++){
                    float t=i==count?1:(i+(row==1?-.33f:0))/count;
                    var p=a+dir*((t+prev)*.5f);
                    float var=Mathf.PerlinNoise(p.x*1.53f+row*6,p.z*2.15f+row*43);
                    float block=h/3f;
                    details.Block(p+up*(block*row-(row==0?.3f:0)),dir,dir.magnitude*(t-prev)+.006f,
                        .258f+.128f*var,block+(row==0?.316f:.01f)+(row==2?(var-.45f)*.12f:0),SurfaceMesh.Rock,.39f+.6f*var);
                    prev=t;
                }
            }
        }
        void ExtendSeawall(){
            var old=root.Find("Promenade bounds");if(old)Hide(old);
            var group=root.Find("Gamsu seawall");
            var filter=group.GetComponent<MeshFilter>();var m=Object.Instantiate(filter.sharedMesh);
            var v=m.vertices;
            // Keep the original benches, low kerb posts and both house foundations.
            for(int j=0;j<m.subMeshCount;j++){
                var ix=m.GetTriangles(j);var keep=new List<int>();
                for(int k=0;k<ix.Length;k+=3){
                    var q=(v[ix[k]]+v[ix[k+1]]+v[ix[k+2]])/3;
                    float x=Mathf.Abs(q.x);
                    if(x>20.9f && !(x>26 && q.z< -34.98f))continue;
                    keep.Add(ix[k]);keep.Add(ix[k+1]);keep.Add(ix[k+2]);
                }
                m.SetTriangles(keep,j,false);
            }
            filter.sharedMesh=IslandDrive.Save(m,F+"Open promenade trim.asset");Record(filter);
            var coll=group.GetComponent<MeshCollider>();coll.sharedMesh=filter.sharedMesh;Record(coll);
            // Traverse the waterfront east to west, then climb the west side lane.
            for(int k=shore.Length-10;k>=0;k-=10){
                var outer=shore[k+1];var inner=shore[k+2];
                var a=Vector3.MoveTowards(inner,outer,.12f);
                var b=Vector3.MoveTowards(outer,inner,Mathf.Abs(outer.x)<27?.20f:.03f);
                loop.Add(Vector3.Lerp(a,b,Mathf.Abs(outer.x)<29.85f&&Mathf.Abs(outer.x)>25?.337f:.51f));
                if(k==0)continue;
                Guard(a,Vector3.MoveTowards(shore[k-8],shore[k-9],.12f));
                Guard(b,Vector3.MoveTowards(shore[k-9],shore[k-8],Mathf.Abs(shore[k-9].x)<27?.20f:.03f));
                if(Mathf.Abs(outer.x)>27.55f&&!(Mathf.Abs(outer.x)<37.1f&&Mathf.Abs(outer.x)>30.4f)){
                    var u=(outer-inner).normalized*.153f;
                    Wall(outer+u,shore[k-9]+u,.54f);
                }
                if(k%40==0&&Mathf.Abs(outer.x)>26){
                    var o=Vector3.MoveTowards(inner,outer,.105f);
                    details.Block(o,outer-inner,.091f,.091f,.58f,SurfaceMesh.Metal);
                    details.Block(o+up*.495f,outer-inner,.096f,.096f,.032f,SurfaceMesh.White);
                }
            }
        }
        struct Row{
            public Vector3 inside,curb,outer;
            public float shade;
            public Row(Vector3 a,Vector3 b,Vector3 c,float t){inside=a;curb=b;outer=c;shade=t;}
            public Vector3 Mid=>Vector3.Lerp(curb,outer,.5f);
        }
        Row End(int i)=>new Row(shore[i+5],shore[i+2],shore[i+1],1);
        List<Row> Flank(int side){
            var v=Points(side<0?"WestLane":"EastLane");
            var rows=new List<Row>();
            for(int k=0;k<v.Length/3;k+=4){
                var a=v[k+(side>0?1:0)];var b=v[k+(side>0?0:1)];
                var dir=Vector3.ProjectOnPlane(b-a,up).normalized;
                float z=(a.z+b.z)*.5f;
                if(z< -12.8f)break;
                float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(19.7f,31,Mathf.Abs(b.x)));
                var gutter=Vector3.Lerp(a,b,.71f+.20f*t);
                var wall=b+dir*(.07f+1.05f*t);
                float raise=.056f+.035f*t;
                rows.Add(new Row(a,gutter+up*raise,wall+up*raise,t));
            }
            rows.Add(End(side<0?0:shore.Length-10));return rows;
        }
        void VillageLoop(){
            var rows=Flank(-1);rows.Reverse();rows.RemoveAt(rows.Count-1);
            var m=Points("SurveyedGateLane");
            for(int k=0;k<=576;k+=9){
                var a=m[k];var b=m[k+8];var dir=(b-a).normalized;
                float x=(a.x+b.x)*.5f;
                float lift=(x>2.8f&&x<5.7f)?.034f:.056f;
                rows.Add(new Row(a,Vector3.Lerp(a,b,.71f)+up*lift,b+dir*.07f+up*lift,0));
            }
            rows.AddRange(Flank(1).Skip(1));
            float s=0;
            for(int i=0;i<rows.Count;i++){
                var a=rows[i];
                if(i>0&&i<rows.Count-1)loop.Add(a.Mid);
                if(i+1==rows.Count)break;
                var b=rows[i+1];
                var dir=(a.outer-a.curb).normalized;
                var offset=(b.outer-b.curb).normalized;
                float e=s+Vector3.Distance(a.Mid,b.Mid);
                float x=(a.Mid.x+b.Mid.x)*.5f;
                float z=a.Mid.z;
                int kind=z< -6?SurfaceMesh.Promenade:Mathf.Abs(x)>21?SurfaceMesh.Town:SurfaceMesh.Alley;
                var c=a.curb-up*(i==0?.086f:.048f+.034f*a.shade);
                var d=b.curb-up*(i+2==rows.Count?.086f:.048f+.034f*b.shade);
                var g=Vector3.MoveTowards(c,a.inside,.168f);
                var h=Vector3.MoveTowards(d,b.inside,.168f);
                paving.Strip(a.inside,g,b.inside,h,SurfaceMesh.Lane,s,e,-1.6f,1.6f);
                if(Mathf.Abs(x)>23 && z<5){
                    var lift=up*.008f;
                    paving.Strip(Vector3.Lerp(a.inside,g,.945f)+lift,Vector3.Lerp(a.inside,g,.972f)+lift,
                        Vector3.Lerp(b.inside,h,.945f)+lift,Vector3.Lerp(b.inside,h,.972f)+lift,SurfaceMesh.Stripe,s,e,0,.09f);
                }
                paving.Strip(g,c,h,d,SurfaceMesh.Gutter,s,e,0,.168f);
                paving.Strip(a.inside,a.inside-up*.81f,b.inside,b.inside-up*.81f,SurfaceMesh.Rock,s,e,0,.81f);
                paving.Curb(a.curb,a.outer,b.curb,b.outer,s,e,Vector3.Distance(a.outer,a.curb),kind,.12f);
                Guard(a.curb,b.curb);
                if(x<3.05f||x>5.57f)Guard(a.outer,b.outer);
                if((Mathf.Abs(x)>29.6f&&z> -15&&!(z<3&&z> -1))||(x< -23&&x> -27)||(x>21&&x<24))
                    Wall(a.outer+dir*.206f,b.outer+offset*.206f,.56f+.12f*Mathf.Sin(s*.56f));
                if((x>11&&x<18)||(x< -8&&x> -12)||(x> -1&&x<1.6f))
                    Wall(a.outer+dir*.154f,b.outer+offset*.154f,.34f);
                s=e;
            }
            foreach(float x in new[]{-42,-31,-18,19,32,42}){
                var row=rows.OrderBy(r=>Mathf.Abs(r.Mid.x-x)).First();
                var normal=(row.outer-row.curb).normalized;
                details.Lamp(row.outer+normal*.18f,-normal,4.46f);
            }
            foreach(float x in new[]{-34,-26,26,36}){
                var row=rows.OrderBy(r=>Mathf.Abs(r.Mid.x-x)).First();
                pineSites.Add(row.outer+(row.outer-row.curb).normalized*.60f);
            }
            foreach(string id in new[]{"WestLane","EastLane","SurveyedGateLane","GateLaneLink"})Off(id);
            // The original lantern was centred in the new walking strip.
            foreach(var t in original.Where(q=>q&&(q.name.StartsWith("Inland_Lamp")||q.name.StartsWith("Inland_AlleyLight"))&&!q.name.Contains("."))){
                t.position+=Vector3.forward*.49f;Record(t);
            }
            details.lamps.Add(V(-4.2f,0,10.25f));details.lamps.Add(V(9.2f,0,11.31f));
        }

        readonly List<Vector3> stop=new List<Vector3>(),zebra=new List<Vector3>();
        readonly List<Row> south=new List<Row>();
        void SeolchonRoad(){
            var v=Points("CrossVillageRoad");
            Row Edge(int n,int side){
                int k=n==100?398:n*4;
                var q=v[k+(side<0?1:0)];
                var ctr=(v[k]+v[k+1])*.5f;
                var normal=Vector3.ProjectOnPlane(q-ctr,up).normalized;
                float ramp=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.04f,2.16f,Mathf.Abs(ctr.x)));
                if(side<0)ramp=Mathf.Min(ramp,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.15f,2.4f,Mathf.Abs(ctr.x-5))));
                var lip=q+up*(.025f+.091f*ramp);
                var shoulder=lip+normal*(side<0?1.88f:2.08f)+up*(side<0?-.028f:.073f);
                return new Row(q,lip,shoulder,ramp);
            }
            float metre=0;
            for(int j=0;j<100;j++){
                var left=Edge(j,-1);var right=Edge(j,1);var c=Edge(j+1,-1);var d=Edge(j+1,1);
                float e=metre+Vector3.Distance(left.inside,c.inside);
                paving.Strip(left.inside,right.inside,c.inside,d.inside,SurfaceMesh.Main,metre,e,-3.22f,3.22f);
                paving.Curb(left.curb,left.outer,c.curb,c.outer,metre,e,1.88f,SurfaceMesh.Town);
                paving.Curb(right.curb,right.outer,d.curb,d.outer,metre,e,2.08f,SurfaceMesh.Town);
                south.Add(left);
                if(j==99)south.Add(c);
                if(j>=36 && j<64){
                    if(j>36)upper.Add(left.Mid);
                    if(j<49||j>50)Guard(left.curb,c.curb);
                    if(j!=52 && j!=51)Guard(left.outer,c.outer);
                    if(j==36||j==63){
                        var endpoint=j==36?left:c;
                        Guard(endpoint.curb,endpoint.outer);
                        Wall(endpoint.curb,endpoint.outer,.46f);
                    }
                }
                if(j>=39 && j<61){
                    var foot=Vector3.Lerp(right.curb,right.outer,.42f);
                    if(j>39)stop.Add(foot);
                    Guard(right.outer,d.outer);
                    if(j<49||j>50)Guard(right.curb,d.curb);
                    if(j==39||j==60){
                        var endpoint=j==39?right:d;
                        Guard(endpoint.curb,endpoint.outer);
                        Wall(endpoint.curb,endpoint.outer,.46f);
                    }
                }
                if(j==50){
                    foreach(var q in new[]{left.Mid,left.inside,right.inside,right.Mid})zebra.Add(V(0,q.y,q.z));
                    foreach(int sign in new[]{-1,1}){
                        var a=Edge(50+sign,-1);var b=Edge(50+sign,1);
                        var shift=Vector3.right*(-sign*.55f);
                        Guard(a.curb,a.curb+shift);Guard(a.curb+shift,b.curb+shift);Guard(b.curb+shift,b.curb);
                    }
                }
                if(j%9==2&&Mathf.Abs(left.outer.x)>7)details.Lamp(left.outer+Vector3.back*.18f,Vector3.forward,4.72f);
                if(j%9==5&&Mathf.Abs(right.outer.x)>12)details.lamps.Add(right.Mid);
                if(j%7==0&&Mathf.Abs(right.outer.x)>11&&j>4&&j<96)
                    pineSites.Add(right.outer+Vector3.forward*.064f);
                if(j==40||j==46||j==58||j==63)pineSites.Add(left.outer-Vector3.forward*.45f);
                if(j%5<=2&&Mathf.Abs(left.outer.x)>14)Wall(left.outer+Vector3.back*.19f,c.outer+Vector3.back*.19f,.53f);
                metre=e;
            }
            // The crossing's white bars are now painted on the cambered surface.
            Off("CrossVillageRoad");Off("CoastZebraCrossing");
        }
        void ConnectGate(){
            var v=Points("SurveyedGateLane");
            var rows=new List<Vector3[]>();
            for(int i=1073;i<v.Length;i+=7){
                var a=v[i];var b=v[i+6];
                if(a.z>22.6f)break;
                rows.Add(new[]{a+up*.037f,b+up*.037f});
            }
            // This T enters the lowered section of the south pavement opposite the bus shelter.
            rows.Add(new[]{south[51].outer,south[53].outer});
            Guard(rows[0][0],V(2.73f,-.07f,11.49f));
            Guard(rows[0][1],V(5.85f,-.07f,11.63f));
            float s=0;
            for(int i=0;i<rows.Count-1;i++){
                var a=rows[i];var b=rows[i+1];float e=s+Vector3.Distance(a[0],b[0]);
                var l=Vector3.Lerp(a[0],a[1],.092f);var r=Vector3.Lerp(a[0],a[1],.91f);
                var l1=Vector3.Lerp(b[0],b[1],.092f);var r1=Vector3.Lerp(b[0],b[1],.91f);
                paving.Strip(l,r,l1,r1,SurfaceMesh.Lane,s,e,-1,1);
                paving.Strip(a[0],l,b[0],l1,SurfaceMesh.Gutter,s,e,0,.23f);
                paving.Strip(r,a[1],r1,b[1],SurfaceMesh.Brick,s,e,0,.23f);
                paving.Strip(a[0],a[0]-up*.48f,b[0],b[0]-up*.48f,SurfaceMesh.Rock,s,e,0,.48f);
                paving.Strip(a[1],a[1]-up*.48f,b[1],b[1]-up*.48f,SurfaceMesh.Rock,s,e,0,.48f);
                Guard(a[0],b[0]);Guard(a[1],b[1]);
                if(i>2 && (i<9||i>13))Wall(a[0]+Vector3.left*.138f,b[0]+Vector3.left*.138f,.58f);
                if(i>=15)Wall(a[1]+Vector3.right*.116f,b[1]+Vector3.right*.116f,.42f);
                if(i==11)details.Lamp(a[0]+Vector3.left*.09f,Vector3.right,3.51f);
                spur.Add((l+r)*.5f);
                s=e;
            }
            spur.Add(south[52].outer);spur.Add(south[52].Mid);
        }
        void Alleys(){
            foreach(var id in new[]{"WestPullOff","EastPullOff","ServiceDrive","CoastalParkingAprons","Jeju_Olle_CobbleLane","HarborLaybys"}){
                var t=T(id);var f=t.GetComponent<MeshFilter>();
                var mesh=Object.Instantiate(f.sharedMesh);var v=mesh.vertices;var colors=new Color[v.Length];var uv=new Vector2[v.Length];
                bool olle=id=="Jeju_Olle_CobbleLane";
                for(int i=0;i<v.Length;i++){
                    var p=t.TransformPoint(v[i]);uv[i]=new Vector2(p.x,p.z);
                    int type=olle?SurfaceMesh.Lane:SurfaceMesh.Alley;
                    colors[i]=new Color(type/16f,0,1);
                }
                foreach(int i in mesh.GetTriangles(0)){
                    if(olle&&i>=178)colors[i]=new Color(SurfaceMesh.Gutter/16f,0,1);
                }
                var rr=t.GetComponent<Renderer>();var mats=rr.sharedMaterials;
                mats[0]=mat;
                if(!olle&&mats.Length>1&&mats[1].name=="ResidentialConcrete"){
                    mats[1]=mat;
                    foreach(int i in mesh.GetTriangles(1))colors[i]=new Color(SurfaceMesh.Kerb/16f,0,1);
                }
                mesh.uv=uv;mesh.colors=colors;f.sharedMesh=IslandDrive.Save(mesh,F+"Seolchon "+id+".asset");
                rr.sharedMaterials=mats;Record(f);Record(rr);
            }
            var road=Points("Jeju_Olle_CobbleLane");
            float s=0;
            for(int i=0;i<32;i++){
                Vector3 North(int j)=>road[j==0?0:j*2+1];
                Vector3 South(int j)=>road[j==0?2:j==1?1:j*2];
                var a=North(i);var b=South(i);var c=North(i+1);var d=South(i+1);
                float e=s+Vector3.Distance(a,c);
                var edge=a+up*.074f;var far=c+up*.074f;
                var n=Vector3.ProjectOnPlane(a-b,up).normalized;var q=Vector3.ProjectOnPlane(c-d,up).normalized;
                if(i>13&&i<31){
                    paving.Curb(edge,edge+n*.89f,far,far+q*.89f,s,e,.89f,SurfaceMesh.Alley);
                    if(i>=16&&i<=21)Wall(edge+n*.996f,far+q*.996f,.421f);
                }
                s=e;
            }
            // Complete the missing few metres between the downhill lane and the harbour.
            var end1=road[65];var end2=road[64];
            var north=Enumerable.Range(0,shore.Length/10).Select(k=>shore[k*10+8]).Where(pt=>Mathf.Abs(pt.x+10)<2.75f).OrderBy(pt=>pt.x).ToArray();
            if(north.Length>=2){
                var end=north[north.Length/2];
                paving.Strip(end1,end2,end+Vector3.left*1.04f,end+Vector3.right*1.04f,SurfaceMesh.Lane,0,5,-1.04f,1.04f);
            }
        }
        void StreetPlates(){
            var font=AssetDatabase.LoadAssetAtPath<Font>(A+"Fonts/NanumGothic-Bold.ttf");
            void Plate(Vector3 foot,Vector3 facing,string label){
                var p=foot+up*2.22f;
                var axis=Vector3.Cross(up,facing);
                details.Block(foot-up*.17f,axis,.058f,.058f,2.51f,SurfaceMesh.Metal);
                details.Block(p-up*.128f,axis,1.16f,.054f,.256f,14);
                var go=New("Village direction",p+facing*.034f,area);
                go.rotation=Quaternion.LookRotation(-facing);
                var canvas=go.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                var rt=(RectTransform)canvas.transform;rt.sizeDelta=new Vector2(1100,250);rt.localScale=Vector3.one*.001f;
                var text=JejuWorldBuilder.MakeLabel(rt,font,"Street",label,Vector2.zero,rt.sizeDelta,118,FontStyle.Bold,new Color(.95f,.941f,.864f));
                text.resizeTextMaxSize=118;text.raycastTarget=false;
            }
            Plate(V(2.88f,-.13f,12.27f),Vector3.back,"↑  버스정류장");
            Plate(V(5.94f,-.11f,12.04f),Vector3.forward,"← 해안길 →");
            Plate(south[53].outer+Vector3.back*.37f,Vector3.forward,"마을안길");
            Plate(south[51].outer+Vector3.back*.25f,Vector3.back,"←  횡단보도");
        }
        void Plant(){
            var src=T("Pine_Inland_CoastalPine");
            var trees=New("Seolchon wind pines",Vector3.zero,area);
            int n=0;
            foreach(var p in pineSites){
                var o=New("Street pine",p,trees);
                o.gameObject.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
                var r=o.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=src.GetComponent<Renderer>().sharedMaterials;
                float scale=.72f+.17f*Mathf.Cos(n*2.3f);
                o.localScale=src.lossyScale*scale;
                o.rotation=Quaternion.Euler(0,137.508f*n,0)*src.rotation;
                var b=r.bounds;o.position+=p-V(b.center.x,b.min.y+.12f,b.center.z);
                details.Block(p-up*.20f,Vector3.right,.81f,.81f,.22f,SurfaceMesh.TreeBed);
                var lod=o.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[]{new LOD(.031f,new Renderer[]{r})});lod.RecalculateBounds();
                n++;
            }

        }
        void TrimPath(){
            // Move the west corner cottage, including its footing, away from the return bend.
            var house=T("WestCoastHomes").GetComponent<MeshFilter>();
            var cottage=Object.Instantiate(house.sharedMesh);
            var v=cottage.vertices;
            for(int i=0;i<v.Length;i++){
                var q=house.transform.TransformPoint(v[i]);
                if(q.x> -40.5f&&q.x< -27) v[i]+=house.transform.InverseTransformVector(V(2.26f,-.084f,-1.58f));
            }
            cottage.vertices=v; cottage.RecalculateBounds();
            house.sharedMesh=IslandDrive.Save(cottage,F+"West garden setback.asset");Record(house);
            // The reed and shrub clusters are single meshes. Remove whole connected plants.
            var shrub=T("Jeju_Hill_Shrubs").GetComponent<MeshFilter>();
            var m=Object.Instantiate(shrub.sharedMesh);
            var vtx=m.vertices;var tr=m.triangles;var parent=Enumerable.Range(0,vtx.Length).ToArray();
            int Find(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            var same=new Dictionary<Vector3,int>();
            for(int i=0;i<vtx.Length;i++)
                if(same.TryGetValue(vtx[i],out int j))parent[i]=Find(j);else same.Add(vtx[i],i);
            for(int i=0;i<tr.Length;i+=3){
                int h=Find(tr[i]);parent[Find(tr[i+1])]=h;parent[Find(tr[i+2])]=h;
            }
            var cut=new HashSet<int>();
            for(int i=0;i<vtx.Length;i++){
                var q=shrub.transform.TransformPoint(vtx[i]);
                if(loop.Any(p=>Mathf.Abs(q.x-p.x)<2.07f&&Mathf.Abs(q.z-p.z)<2.07f))cut.Add(Find(i));
            }
            m.triangles=tr.Where(i=>!cut.Contains(Find(i))).ToArray();
            shrub.sharedMesh=IslandDrive.Save(m,F+"Terrace hedges.asset");Record(shrub);
            foreach(string id in new[]{"NeighbourParcelWalls","VillageGardenWalls"}){
                var wall=T(id).GetComponent<MeshFilter>();
                var stones=Object.Instantiate(wall.sharedMesh);
                var w=stones.vertices;
                for(int i=0;i<w.Length;i++){
                    var q=wall.transform.TransformPoint(w[i]);
                    if(id=="NeighbourParcelWalls"?q.x>22&&q.x<41&&q.z<15&&q.z>6:
                        q.z>29&&q.z<35.75f&&q.x> -12&&q.x<5)
                        w[i]+=wall.transform.InverseTransformVector(Vector3.forward*(id=="VillageGardenWalls"?.93f:1.08f));
                }
                stones.vertices=w;stones.RecalculateBounds();stones.RecalculateNormals();
                wall.sharedMesh=IslandDrive.Save(stones,F+"Setback "+id+".asset");Record(wall);
            }
        }
        void AddWayfinding(){
            var old=Object.FindObjectsOfType<JejuShoreWalk>().First(x=>x.name=="Return to loft");
            void Add(Vector3 p,Vector3 direction){
                var sign=Object.Instantiate(old.gameObject,p+up*.954f,Quaternion.LookRotation(direction),area);
                sign.name="Village return to loft";
                var button=sign.GetComponent<JejuShoreWalk>();button.destination=old.destination;Sync(button);
                var ub=UdonSharpEditorUtility.GetBackingUdonBehaviour(button);ub.proximity=2.6f;Record(ub);
            }
            Add(V(.78f,-.056f,11.32f),Vector3.forward);
            Add(south[46].outer,Vector3.back);
            Add(stop[16]+Vector3.forward*1.08f,Vector3.forward);
            foreach(int sign in new[]{-1,1}){
                var pt=loop.Where(p=>p.x*sign>35).OrderBy(p=>Mathf.Abs(p.z+7)).First();
                Add(pt+Vector3.right*sign*.777f,Vector3.right*sign);
            }
        }
    }
 }
}
