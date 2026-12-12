using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using VRC.SDKBase.Network;
using JejuCozyLoft;
using Station=VRC.SDK3.Components.VRCStation;
using O=UnityEngine.Object;
using static UnityEngine.Mathf;

// Fixed promenade fittings, in walking space measured from the actual saved kerb.
// Do not recreate the old street, shuffle its colliders or replace the baked UV2 data.
public static class JejuWaterfront
{
    const string Folder="Assets/JejuCozyLoft/GuestFixtures/";
    const string Name="Harbour rest stops";
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly Vector3 Up=Vector3.up;
    static void D(O o)=>EditorUtility.SetDirty(o);
    static Transform Node(Transform parent,string name,Vector3 p,Vector3 facing){
        var t=new GameObject(name).transform;t.SetParent(parent,false);
        t.SetPositionAndRotation(p,Quaternion.LookRotation(facing));return t;
    }
    const int Cedar=10,Metal=40,Stone=70,Lamp=100,Enamel=130,Fibre=160,Lower=190;
    static Color32 Colour(int rgb,byte finish)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,finish);
    internal sealed class Trim{
        public List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
        public List<Color32> paint=new List<Color32>();
        public List<Vector2> uv=new List<Vector2>();
        public List<int> ix=new List<int>();
        void Point(Vector3 p,Vector3 normal,Color32 c,float u,float w){
            v.Add(p);n.Add(normal);paint.Add(c);uv.Add(new Vector2(u,w));
        }
        void Index(int k,bool rev){
            if(rev){ix.Add(k);ix.Add(k+2);ix.Add(k+1);ix.Add(k);ix.Add(k+3);ix.Add(k+2);}
            else{ix.Add(k);ix.Add(k+1);ix.Add(k+2);ix.Add(k);ix.Add(k+2);ix.Add(k+3);}
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outwards,Color32 color,float id=0,float t=0){
            int k=v.Count;
            Vector3 normal=Vector3.Cross(b-a,d-a).normalized;
            bool flip=Vector3.Dot(normal,outwards)<0;if(flip)normal=-normal;
            float x=Vector3.Distance(a,b),y=Vector3.Distance(a,d);
            Point(a,normal,color,id,t);Point(b,normal,color,id+x,t);
            Point(c,normal,color,id+x,t+y);Point(d,normal,color,id,t+y);
            Index(k,flip);
        }
        // Long axis, up axis, width and thickness. Rounded boards take a softer edge light.
        public void Beam(Vector3 a,Vector3 b,Vector3 up,float w,float h,Color32 paint,float round=0,float id=0){
            var axis=(b-a).normalized;
            Vector3 f=Vector3.Cross(axis,up).normalized;up=Vector3.Cross(f,axis);
            float y=.5f*h,z=.5f*w,r=Min(round,Min(y,z)*.89f);
            Vector3 P(float yy,float zz)=>up*yy+f*zz;
            var edge=r==0?new[]{P(-y,-z),P(y,-z),P(y,z),P(-y,z)}:new[]{
                P(-y,-z+r),P(-y+r,-z),P(y-r,-z),P(y,-z+r),P(y,z-r),P(y-r,z),P(-y+r,z),P(-y,z-r)};
            float off=id;
            for(int j=0;j<edge.Length;j++){
                var u=edge[j];var q=edge[(j+1)%edge.Length];
                Quad(a+u,b+u,b+q,a+q,(u+q),paint,id,off);
                off+=Vector3.Distance(q,u);
            }
            foreach(int s in new[]{-1,1}){
                var end=s<0?a:b;
                int k=v.Count;
                foreach(var e in edge)Point(end+e,axis*s,paint,Vector3.Dot(e,up)+id,Vector3.Dot(e,f)+off);
                for(int j=2;j<edge.Length;j++){
                    ix.Add(k);ix.Add(k+j-(s==1?1:0));ix.Add(k+j-(s==-1?1:0));
                }
            }
        }
        public void Stud(Vector3 a,Vector3 b,float r0,float r1,Color32 color,int count=8,bool cover=true){
            Vector3 u=(b-a).normalized;
            Vector3 right=Vector3.Cross(u,Abs(u.y)>.84f?Vector3.forward:Up).normalized;
            Vector3 f=Vector3.Cross(u,right);
            int k=v.Count;
            for(int j=0;j<count;j++){
                float a0=PI*2*j/count,a1=PI*2*(j+1)/count;
                Vector3 from=Cos(a0)*right+Sin(a0)*f,to=Cos(a1)*right+Sin(a1)*f;
                Quad(a+from*r0,a+to*r0,b+to*r1,b+from*r1,from+to,color);
            }
            if(!cover)return;
            for(int j=0;j<count;j++)Point(v[k+4*j+3],u,color,0,0);
            k=v.Count-count;
            for(int j=2;j<count;j++){ix.Add(k);ix.Add(k+j-1);ix.Add(k+j);}
        }
        public void Loop(Vector3 centre,Vector3 face,float radius,float thickness,Color32 paint,bool tape=false){
            const int N=48,W=8;
            Vector3 lat=Vector3.Cross(Up,face).normalized;
            for(int j=0;j<N;j++){
                var tone=tape&&((j+2)%12)<4?Colour(0xf6e9ca,Fibre):paint;
                for(int l=0;l<W;l++){
                    int k=v.Count;
                    void Pt(int a,int b){
                        float angle=PI*2*a/N,cross=PI*2*b/W;
                        Vector3 dir=lat*Cos(angle)+Up*Sin(angle);
                        Vector3 normal=dir*Cos(cross)+face*Sin(cross);
                        Point(centre+radius*dir+normal*thickness,normal,tone,angle*radius,cross*thickness);
                    }
                    Pt(j,l);Pt(j+1,l);Pt(j+1,l+1);Pt(j,l+1);Index(k,false);
                }
            }
        }
        public Mesh Bake(string key){
            var m=new Mesh{name=key};
            if(v.Count>=65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetColors(paint);m.SetTriangles(ix,0);
            return IslandDrive.Save(m,Folder+key+".asset");
        }
    }


    sealed class WalkLight{
        const int W=2048,H=224;
        readonly Vector3[] p;
        readonly int count;
        public readonly List<Vector3> feet=new List<Vector3>(),brackets=new List<Vector3>(),wash=new List<Vector3>(),lamps=new List<Vector3>();
        public readonly List<(Vector3 centre,Vector3 forward)> seats=new List<(Vector3,Vector3)>();
        public readonly List<Vector3> signs=new List<Vector3>();
        public Vector3 At(int i,int j)=>p[10*i+j];
        public Vector3 Shore(int i)=>At(i,1);
        public Vector3 In(int i)=>(At(i,5)-At(i,4)).normalized;
        public int By(float x)=>Enumerable.Range(0,count).Where(i=>At(i,1).z< -30).OrderBy(i=>Abs(At(i,1).x-x)).First();
        public WalkLight(Mesh deck){
            p=deck.vertices;count=p.Length/10;
            if(p.Length%10!=0||count<130)throw new Exception("Road was regraded");
        }
        // Register road and parapet in one cross-section, including the arc of the bends.
        public void Map(Mesh m){
            var q=m.vertices;
            if(q.Length!=p.Length)throw new Exception("Unexpected shoreline");
            var uv=new Vector2[q.Length];
            for(int i=0;i<count;i++)for(int j=0;j<10;j++){
                int k=10*i+j;
                uv[k]=new Vector2(i/(float)(count-1),(Vector3.Dot(q[k]-At(i,4),In(i))+4.5f)/10.5f);
            }
            m.uv2=uv;D(m);AssetDatabase.SaveAssetIfDirty(m);
        }
        public void Bake(Material mat){
            foreach(var l in O.FindObjectsOfType<MeshRenderer>().Where(x=>x.name.StartsWith("CoastStreetLamp_Glow_")))lamps.Add(l.bounds.center);
            foreach(var h in O.FindObjectsOfType<JejuShoreWalk>().Where(x=>x.name=="Return to loft"))signs.Add(h.transform.position);
            if(lamps.Count!=6||signs.Count!=3)throw new Exception("Street light register "+lamps.Count+" and "+signs.Count);
            var data=new Color32[W*H];
            byte Pack(float x)=>(byte)RoundToInt(255*Clamp01(x));
            float Dist(Vector3 p0,Vector3 p1){
                float dx=p0.x-p1.x,dz=p0.z-p1.z;return dx*dx+dz*dz;
            }
            float Oval(float x)=>x>1?0:(1-x)*(1-x);
            // No runtime point lights or duplicate directional shadow casters on the pavement.
            System.Threading.Tasks.Parallel.For(0,W,x=>{
                float k=(x+.5f)*(count-1)/W;
                int a=Min(count-2,FloorToInt(k));float f=k-a;
                Vector3 edge=Vector3.Lerp(At(a,4),At(a+1,4),f);
                Vector3 across=Vector3.Lerp(In(a),In(a+1),f);
                float wall=Vector3.Dot(Vector3.Lerp(Shore(a),Shore(a+1),f)-edge,across);
                for(int y=0;y<H;y++){
                    float v=(y+.5f)/H*10.5f-4.5f;
                    Vector3 point=edge+across*v;
                    float occlusion=0,street=0,courtesy=0;
                    foreach(var o in feet){
                        float d=Dist(o,point);if(d>.48f)continue;
                        occlusion=Max(occlusion,.51f*Oval(d*33f)+.21f*Oval(d*5.4f));
                    }
                    foreach(var b in seats){
                        Vector3 q=point-b.centre;
                        float acrossSeat=Vector3.Dot(b.forward,q),along=q.x*b.forward.z-q.z*b.forward.x;
                        float z=Max(0,Abs(along)-.78f);
                        occlusion=Max(occlusion,.44f*Oval((z*z+acrossSeat*acrossSeat)*2.13f));
                        float foot=Abs(along)-.742f;
                        occlusion=Max(occlusion,.79f*Oval(foot*foot*27+Max(0,Abs(acrossSeat)-.17f)*Max(0,Abs(acrossSeat)-.17f)*45));
                    }
                    foreach(var s in signs)occlusion=Max(occlusion,.47f*Oval(Dist(s,point)*24));
                    foreach(var b in brackets)occlusion=Max(occlusion,.31f*Oval(Dist(b,point)*2.8f));
                    foreach(var c in wash){
                        float d=Dist(c,point);if(d>3.5f)continue;
                        float z=v-wall-.69f;
                        courtesy=Max(courtesy,(.75f*Oval(d*1.87f)+.25f*Oval(d*.31f))*(1-Clamp01(-z*3.65f)));
                    }
                    foreach(var l in lamps){
                        float d=Dist(l,point);
                        street+=.61f*Oval(d*.016f)+.39f*Oval(d*.057f);
                        occlusion=Max(occlusion,.46f*Oval(Dist(l+Vector3.forward*1.955f,point)*6));
                    }
                    // Environment occlusion, shielded LEDs, road lamp falloff and kerb reference.
                    data[x+y*W]=new Color32(Pack(1-occlusion),Pack(courtesy),Pack(street),Pack((v+4.5f)/10.5f));
                }
            });
            var t=new Texture2D(W,H,TextureFormat.RGBA32,true,true){name="Cove lamp footprints",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=2};
            t.SetPixels32(data);t.Apply(true,false);
            mat.SetTexture("_WalkField",IslandDrive.Save(t,Folder+t.name+".asset"));D(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }
    }
    static Bounds Box(Vector3[] v,int[] triangles,int first,int indices){
        var box=new Bounds(v[triangles[first]],Vector3.zero);
        for(int i=first+1;i<first+indices;i++)box.Encapsulate(v[triangles[i]]);
        return box;
    }
    static void PlaceSeat(Transform root,Vector3 at,Vector3 face,int number,MeshCollider floor){
        var seat=Node(root,"Bay seat "+number,at,face);
        var box=seat.gameObject.AddComponent<BoxCollider>();
        box.center=V(0,-.02f,.018f);box.size=V(.79f,.136f,.391f);box.isTrigger=true;
        var st=seat.gameObject.AddComponent<Station>();
        st.seated=true;st.disableStationExit=false;st.canUseStationFromStation=true;
        st.PlayerMobility=VRC.SDKBase.VRCStation.Mobility.Immobilize;
        st.stationEnterPlayerLocation=Node(seat,"Sit",at,face);
        Vector3 exit=at+face*.916f;
        if(!floor.Raycast(new Ray(exit+Up*.14f,-Up),out var ground,1.6f))throw new Exception("No safe exit for "+number);
        st.stationExitPlayerLocation=Node(seat,"Stand",ground.point+Up*.044f,face);
        var sit=seat.gameObject.AddUdonSharpComponent<JejuLocalSitStation>();sit.station=st;
        sit.InteractionText="바다 보며 앉기";
        UdonSharpEditorUtility.CopyProxyToUdon(sit);
        var udon=UdonSharpEditorUtility.GetBackingUdonBehaviour(sit);
        udon.InteractionText=sit.InteractionText;udon.proximity=1.58f;
        D(sit);D(udon);D(st);
    }
    static void Ids(){
        var desc=O.FindObjectOfType<VRC.SDK3.Components.VRCSceneDescriptor>();
        var prior=desc.NetworkIDCollection.Where(z=>z.gameObject).Select(z=>(z.gameObject,z.ID)).ToArray();
        var (_,added)=NetworkIDAssignment.ConfigureNetworkIDs(desc,out List<NetworkIDAssignment.SetErrorLocation> issues,NetworkIDAssignment.SetError.InvalidObject);
        foreach(var i in issues)throw new Exception("Unexpected network object "+i.location.ID+" "+i.error);
        foreach(var q in prior)if(!desc.NetworkIDCollection.Any(z=>z.gameObject==q.gameObject&&z.ID==q.ID))throw new Exception("Network ID changed");
        D(desc);
        Debug.Log("REST STOPS preserved "+prior.Length+" IDs, added "+added.Count());
    }

    static readonly Color32 bolt=Colour(0x929082,Metal),steel=Colour(0x535c5a,Metal),rubber=Colour(0x393b39,Lower);
    static void Benches(Trim t,Transform group,WalkLight field,MeshCollider floor){
        var rail=GameObject.Find("Gamsu seawall").GetComponent<MeshFilter>();
        var original=rail.sharedMesh;
        var mats=rail.GetComponent<MeshRenderer>().sharedMaterials;
        int Find(string key)=>Array.FindIndex(mats,m=>m.name==key);
        int wood=Find("Mat_WoodDark");
        var v=original.vertices.Select(rail.transform.TransformPoint).ToArray();
        var old=original.GetTriangles(wood);
        var sleeves=original.GetTriangles(Find("ResidentialConcrete"));
        if(sleeves.Length!=22*240||old.Length!=1560)throw new Exception("Keep the existing lookout seats");
        for(int j=0;j<sleeves.Length;j+=240){
            var box=Box(v,sleeves,j,240);
            var a=box.center-Up*.548f;
            if(Abs(box.size.y-.052f)>.004f)throw new Exception("Post collar changed");
            t.Stud(a-Up*.013f,a+Up*.027f,.089f,.077f,rubber,12);
            t.Stud(a+Up*.027f,a+Up*.067f,.075f,.057f,steel,12);
            t.Stud(a+Up*.619f,a+Up*.638f,.056f,.043f,steel,12);
            t.Stud(a+Up*.51f,a+Up*.518f,.056f,.056f,Colour(0xceb781,Enamel),12,false);
            field.feet.Add(a);
        }
        for(int station=0;station<2;station++){
            int index=old.Length-360+station*180;
            Vector3 Centre(int plank)=>Box(v,old,index+plank*36,36).center;
            var position=Centre(1);
            var land=(Centre(2)-Centre(0)).normalized;
            var axis=Vector3.Cross(Up,land);
            if(Abs(position.z+40.4f)>.1f||axis.x<.91f)throw new Exception("Check timber orientation");
            field.seats.Add((position,land));
            for(int k=0;k<5;k++){
                bool back=k>2;
                var c=Centre(k);
                var col=Colour(new[]{0x956249,0x88563d,0x99674a,0x8c5d42,0xa46d4d}[k],Cedar);
                t.Beam(c-axis*.97f,c+axis*.97f,Up,back?.054f:.152f,back?.127f:.058f,col,.009f,.624f*k);
                foreach(int sign in new[]{-1,1}){
                    Vector3 q=c+axis*(sign*.742f)+(back?-land*.026f:Up*.028f);
                    t.Stud(q,q+(back?-land:Up)*.0046f,.0123f,.0099f,bolt,8);
                }
            }
            foreach(int sign in new[]{-1,1}){
                var q=position+axis*(sign*.742f)-Up*.045f;
                t.Beam(q-land*.237f,q+land*.237f,Up,.151f,.037f,steel,.006f);
                var c=position+axis*.445f*sign+Up*.035f+land*.026f;
                PlaceSeat(group,c,-land,station*2+(sign<0?1:2),floor);
            }
        }
        // Only the timber faces change. Supports and seat collisions retain the original mesh.
        var rest=O.Instantiate(original);rest.name="Quay stanchions and seat supports";
        rest.SetTriangles(old.Take(old.Length-360).ToArray(),wood,true);
        rail.sharedMesh=IslandDrive.Save(rest,Folder+rest.name+".asset");D(rail);
    }
    static void Safety(Trim kit,WalkLight field,float x){
        int i=field.By(x);
        var n=field.In(i);
        var across=Vector3.Cross(Up,n);
        var q=field.Shore(i)+n*.693f+Up*.409f;
        var white=Colour(0xefe1c8,Fibre);var red=Colour(0xe65a20,Enamel);
        kit.Loop(q,n,.249f,.053f,red,true);
        kit.Loop(q+n*.013f,n,.326f,.0083f,white);
        for(int l=0;l<4;l++){
            float a=l*PI/2;
            var radial=across*Cos(a)+Up*Sin(a);
            var tangent=-across*Sin(a)+Up*Cos(a);
            kit.Beam(q+radial*.274f+n*.024f,q+radial*.329f+n*.024f,n,.024f,.017f,white,.004f);
            var plate=q+radial*.248f-n*.064f;
            kit.Beam(plate-tangent*.044f,plate+tangent*.044f,n,.084f,.035f,steel,.008f);
            kit.Stud(plate-n*.15f,plate,.018f,.018f,steel);
        }
        field.brackets.Add(q);
    }
    static void Wash(Trim kit,WalkLight field,float x){
        int i=field.By(x);
        var n=field.In(i);var across=Vector3.Cross(Up,n);
        var centre=field.Shore(i)+n*.598f+Up*.205f;
        kit.Beam(centre-across*.129f,centre+across*.129f,Up,.074f,.109f,Colour(0x4e5b58,Metal),.009f);
        var lamp=centre-Up*.016f+n*.035f;
        kit.Beam(lamp-across*.094f,lamp+across*.094f,Up,.008f,.032f,Colour(0xffd292,Lamp));
        var hood=centre+Up*.019f+n*.04f;
        kit.Beam(hood-across*.117f,hood+across*.117f,Up,.048f,.023f,steel,.005f);
        field.wash.Add(centre+n*.196f);
    }
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new Exception("Load the original street");
        if(GameObject.Find(Name))return;
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        if(wx.coastalRoad.shader.name!="Jeju/Waterside paving")throw new Exception("Road finish first");
        var lane=GameObject.Find("Gamsu coastal road");
        var track=lane.GetComponent<MeshCollider>();
        var road=lane.GetComponent<MeshFilter>().sharedMesh;
        var wall=GameObject.Find("Hamdeok wave parapet").GetComponent<MeshFilter>().sharedMesh;
        if(track.sharedMesh==road)throw new Exception("Protect collision mesh");
        var group=Node(lane.transform.parent,Name,Vector3.zero,Vector3.forward);
        var field=new WalkLight(road);field.Map(road);field.Map(wall);
        var kit=new Trim();
        Physics.SyncTransforms();
        Benches(kit,group,field,track);
        foreach(float x in new[]{-19.87f,19.55f})Safety(kit,field,x);
        foreach(float x in new[]{-22.37f,-16.9f,-11.24f,-5.52f,.12f,5.49f,10.85f,16.91f,22.4f})Wash(kit,field,x);
        var trim=new Material(Shader.Find("Jeju/Quayside fittings")){name="Salt washed cedar"};
        trim.SetTexture("_Fine",wx.coastalRoad.GetTexture("_Concrete"));
        trim=IslandDrive.Save(trim,Folder+trim.name+".mat");
        var details=kit.Bake("Hamdeok dock hardware");
        IslandDrive.Model("Walkway fittings",group,details,trim);
        field.Bake(wx.coastalRoad);
        wx.villageSurfaces=wx.villageSurfaces.Where(m=>m).Append(trim).Distinct().ToArray();
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Where(m=>m).Append(trim).Distinct().ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(wx);D(wx);D(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
        Ids();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("REST STOPS prepared "+kit.ix.Count/3+" triangles, "+field.wash.Count+" shielded lights");
    }
}
