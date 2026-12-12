using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Shape volcanic coast")]
    public static void FitHeadlands(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity"||GameObject.Find("Northern lava fingers"))return;
        original=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
        root=original.First(t=>t.name=="GuestHouseFixtures");
        new Headlands().Make();
        EditorSceneManager.MarkSceneDirty(scene);
    }
    // World-space, opaque outcrops. Only the water material draws the broken band of foam.
    sealed partial class Headlands {
        const float Sea=-6.80f;
        const int Width=2048,Height=1024;
        const float Span=352f,Texel=Span/Width;
        readonly System.Random rng=new System.Random(411725);
        readonly List<Vector3> pos=new List<Vector3>();
        readonly List<int> tri=new List<int>();
        readonly List<Color32> shade=new List<Color32>();
        readonly float[] shelf=Enumerable.Repeat(12f,Width*Height).ToArray();
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color32 ca,Color32 cb,Color32 cc){
            int n=pos.Count;pos.Add(a);pos.Add(b);pos.Add(c);shade.Add(ca);shade.Add(cb);shade.Add(cc);
            tri.Add(n);tri.Add(n+1);tri.Add(n+2);
        }
        void Outline(Vector3 pivot,float radius){
            float px=(pivot.x+176f)/Texel-.5f,pz=(pivot.z+193f)/Texel-.5f;
            int m=Mathf.CeilToInt((radius+12)/Texel);
            int x0=Mathf.Max(0,(int)px-m),x1=Mathf.Min(Width-1,(int)px+m);
            for(int z=Mathf.Max(0,(int)pz-m);z<=Mathf.Min(Height-1,(int)pz+m);z++){
                float dz=(z-pz)*Texel;
                for(int x=x0;x<=x1;x++){
                    float dx=(x-px)*Texel;
                    int j=z*Width+x;
                    float d=Mathf.Sqrt(dx*dx+dz*dz)-radius;
                    if(d<shelf[j])shelf[j]=d;
                }
            }
        }
        void Rock(Vector3 center,float width,float depth,float top,float heading,float seed,int sides=6) {
            var right=V(Mathf.Cos(heading),0,Mathf.Sin(heading));
            var forward=V(-right.z,0,right.x);
            float tip=R(-.32f,.32f),cross=R(-.27f,.27f),slip=R(-.35f,.35f)*width;
            var lower=new Vector3[sides];var shoulder=new Vector3[sides];var crest=new Vector3[sides];
            float cut=Mathf.Min(.32f,top*.22f);
            for(int j=0;j<sides;j++){
                float a=6.283185f*j/sides+R(-.17f,.17f);
                var off=right*Mathf.Cos(a)*width*R(.82f,1.13f)+forward*Mathf.Sin(a)*depth*R(.84f,1.09f);
                lower[j]=center+off*1.15f-Vector3.up*1.58f;
                float y=top+off.x*tip+off.z*cross;
                shoulder[j]=center+off+right*slip+Vector3.up*(y-cut);
                crest[j]=center+off*R(.72f,.92f)+right*slip+Vector3.up*y;
            }
            Color32 ColorAt(float occlusion,float moss)=>new Color(occlusion,seed,moss,1);
            var bottom=ColorAt(.36f,0);var upper=ColorAt(.9f,.12f);
            var peak=ColorAt(1f,.84f);
            for(int j=0;j<sides;j++){
                int k=(j+1)%sides;
                Triangle(lower[j],shoulder[j],lower[k],bottom,upper,bottom);
                Triangle(lower[k],shoulder[j],shoulder[k],bottom,upper,upper);
                Triangle(shoulder[j],crest[j],shoulder[k],upper,peak,upper);
                Triangle(shoulder[k],crest[j],crest[k],upper,peak,peak);
                Triangle(crest[j],center+right*slip+Vector3.up*top,crest[k],peak,peak,peak);
            }
            Outline(center,Mathf.Min(width,depth)*1.03f);
        }
        // A closed hill can contain a cap below the sea in addition to its upper surface.
        // Spatial bins allow repeated highest-hit queries without a collider on the live scene.
        public sealed class TopPatch {
            readonly Vector3[] v;
            readonly int[] ix;
            readonly Dictionary<Vector2Int,List<int>> bins=new Dictionary<Vector2Int,List<int>>();
            static int Cell(float x)=>Mathf.FloorToInt(x*.5f);
            public TopPatch(Transform t,int subMesh=-1){
                var m=t.GetComponent<MeshFilter>().sharedMesh;
                v=m.vertices.Select(t.TransformPoint).ToArray();
                ix=subMesh<0?m.triangles:m.GetTriangles(subMesh);
                for(int i=0;i<ix.Length;i+=3){
                    var a=v[ix[i]];var b=v[ix[i+1]];var c=v[ix[i+2]];
                    var lo=Vector3.Min(Vector3.Min(a,b),c);var hi=Vector3.Max(Vector3.Max(a,b),c);
                    for(int x=Cell(lo.x);x<=Cell(hi.x);x++)for(int z=Cell(lo.z);z<=Cell(hi.z);z++){
                        var id=new Vector2Int(x,z);
                        if(!bins.TryGetValue(id,out var items))bins[id]=items=new List<int>();
                        items.Add(i);
                    }
                }
            }
            public float Height(float x,float z,float fallback){
                if(!bins.TryGetValue(new Vector2Int(Cell(x),Cell(z)),out var items))return fallback;
                float y=fallback;
                foreach(int i in items){
                    var a=v[ix[i]];var u=v[ix[i+1]]-a;var w=v[ix[i+2]]-a;
                    float dx=x-a.x,dz=z-a.z,det=u.x*w.z-u.z*w.x;
                    if(Mathf.Abs(det)<1e-7f)continue;
                    float f=(dx*w.z-dz*w.x)/det,g=(dz*u.x-dx*u.z)/det;
                    if(f<-.0002f||g<-.0002f||f+g>1.0002f)continue;
                    y=Mathf.Max(y,a.y+f*u.y+g*w.y);
                }
                return y;
            }
        }
        void Intertidal(){
            var patches=new List<TopPatch>();
            for(int i=0;i<8;i++){
                var rock=T("CC0_CoastRock_"+i.ToString("D2"));patches.Add(new TopPatch(rock));
                var r=rock.GetComponent<MeshRenderer>();r.enabled=false;Record(r);
            }
            // Resurface the original intersecting scans as one continuous rock skin.
            const int nx=338,nz=88;const float spacing=.25f;
            var points=new Vector3[nx,nz];var wet=new Color32[nx,nz];var y=new float[nx,nz];
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
                float x=-42+i*spacing,z=-51.5f+j*spacing;
                float h=Sea-1.0f;
                foreach(var patch in patches)h=patch.Height(x,z,h);
                y[i,j]=h;
            }
            // Close only sub-metre cracks and soften the boundaries of the shoal.
            for(int pass=0;pass<3;pass++){
                var copy=(float[,])y.Clone();
                for(int i=1;i<nx-1;i++)for(int j=1;j<nz-1;j++){
                    float h=y[i,j],sum=0;int n=0;
                    for(int x=i-1;x<=i+1;x++)for(int z=j-1;z<=j+1;z++)
                        if(y[x,z]>Sea-.4f){sum+=y[x,z];n++;}
                    if(h<Sea-.4f && n>=4)copy[i,j]=sum/n-.036f;
                    if(h>Sea-.38f&&n>0)copy[i,j]=Mathf.Lerp(h,sum/n,.25f);
                }
                y=copy;
            }
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
                float x=-42+i*spacing+R(-.058f,.058f),z=-51.5f+j*spacing+R(-.058f,.058f);
                float h=y[i,j];
                float fracture=Mathf.PerlinNoise(x*1.23f+z*.61f+11,z*1.74f+43);
                float lip=Mathf.PerlinNoise(x*.45f+11,z*.48f-21);
                float ridge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.61f,lip));
                float crag=fracture*.17f+.234f*ridge-.202f;
                h+=crag-.13f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.34f,fracture)));
                h=Mathf.Min(h,Mathf.Lerp(Sea-1.2f,-5.27f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-47.7f,-45.4f,z))));
                // Keep both sides of the working slip clear.
                float cut=Mathf.InverseLerp(1.72f,2.45f,Mathf.Abs(x+1.8f));
                if(z< -39.7f)h=Mathf.Lerp(Sea-1.08f,h,cut);
                points[i,j]=V(x,h,z);
                wet[i,j]=new Color(.56f+.38f*fracture,.20f+.60f*lip,.05f);
                if(h>Sea+.02f){
                    int u=Mathf.FloorToInt((x+176)/Texel),v=Mathf.FloorToInt((z+193)/Texel);
                    shelf[u+v*Width]=0;
                }
            }
            int start=pos.Count;
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){pos.Add(points[i,j]);shade.Add(wet[i,j]);}
            for(int i=0;i<nx-1;i++)for(int j=0;j<nz-1;j++){
                if(Mathf.Max(Mathf.Max(points[i,j].y,points[i+1,j].y),Mathf.Max(points[i,j+1].y,points[i+1,j+1].y))<Sea-.36f)continue;
                int a=start+i*nz+j,b=a+nz;
                if((i+j)%2==0)tri.AddRange(new[]{a,a+1,b+1,a,b+1,b});
                else tri.AddRange(new[]{a,a+1,b,b,a+1,b+1});
            }
            // A chamfer pass converts the skerries to the same distance units as the offshore shoals.
            for(int k=0;k<2;k++){
                int dir=k==0?1:-1;
                for(int j=1;j<Height-1;j++)for(int i=1;i<Width-1;i++){
                    int idx=(k==0?j:Height-1-j)*Width+(k==0?i:Width-1-i);
                    int prev=idx-dir*Width;
                    float straight=Mathf.Min(shelf[idx-dir],shelf[prev])+Texel;
                    float diagonal=Mathf.Min(shelf[prev-dir],shelf[prev+dir])+Texel*1.4142f;
                    shelf[idx]=Mathf.Min(shelf[idx],Mathf.Min(straight,diagonal));
                }
            }
        }


        void Shore(Transform t,Material material){
            var r=t.GetComponent<Renderer>();var b=r.bounds;var patch=new TopPatch(t);
            r.sharedMaterial=material;Record(r);
            // Sample the waterline of the authored terrain, preserving the old headland and beacon.
            int sections=Mathf.CeilToInt((b.size.x+b.size.z)*1.04f);
            for(int i=0;i<sections;i++){
                float a=i*6.283185f/sections;
                var center=V(b.center.x,Sea,b.center.z);
                var side=V(Mathf.Cos(a)*b.extents.x,0,Mathf.Sin(a)*b.extents.z);
                float low=.28f,high=1.15f;
                for(int j=0;j<11;j++){
                    float u=(low+high)*.5f;
                    var q=center+side*u;
                    if(patch.Height(q.x,q.z,-20)>Sea+.13f)low=u;else high=u;
                }
                var coast=center+side*low;
                var normal=V(Mathf.Cos(a)/b.extents.x,0,Mathf.Sin(a)/b.extents.z).normalized;
                float field=Mathf.PerlinNoise(coast.x*.048f+4,coast.z*.048f+21);
                float weather=Mathf.PerlinNoise(coast.x*.117f+32,coast.z*.117f+12);
                float exposure=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.23f,.76f,field));
                float shelfWidth=.82f+exposure*3.8f+weather*1.8f;
                float height=.84f+weather*2.14f+exposure*3.9f;
                float stoneAngle=a+1.35f+R(-.34f,.31f);
                Rock(coast-normal*R(.32f,1.71f),R(1.28f,2.48f),R(1.48f,2.31f),
                    height*R(.67f,1.18f),stoneAngle,R(.21f,.84f),R(0,1)<.5f?5:7);
                Rock(coast+normal*shelfWidth*R(.15f,.63f),R(1.08f,2.30f),R(.88f,2.41f),
                    height*R(.17f,.55f),stoneAngle-.87f,R(.09f,.97f),5);
                if(R(0,1)<.82f){
                    var q=coast+normal*shelfWidth*R(.66f,1.7f);
                    float w=R(.38f,1.42f);
                    Rock(q,w,w*R(.66f,1.26f),R(.18f,.96f)*w,stoneAngle,R(0,1),5);
                }
                if(exposure>.67f&&R(0,1)<.28f){
                    Rock(coast+normal*R(8,13),R(.56f,1.42f),R(.74f,1.65f),R(.18f,1.06f),stoneAngle,R(.03f,.77f),5);
                }
            }
        }
        void Grove(string id) {
            var t=T("Woodland_"+id);
            var f=t.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(f.sharedMesh);
            var v=mesh.vertices;var u=mesh.uv;var c=new Color32[v.Length];var indices=new List<int>();
            var patch=new TopPatch(T(id));
            if(id=="Oreum_Right"){
                int n=v.Length;
                System.Array.Resize(ref v,n+655*8);
                System.Array.Resize(ref c,v.Length);System.Array.Resize(ref u,v.Length);
                for(int i=n;i<v.Length;i+=8){
                    float x=R(-98,-69),z=R(-79,-40);
                    v[i]=v[i+1]=t.InverseTransformPoint(V(x,0,z));
                }
            }
            for(int i=0;i+7<v.Length;i+=8){
                var foot=t.TransformPoint((v[i]+v[i+1])*.5f);
                foot.y=patch.Height(foot.x,foot.z,-10);
                float shore=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.25f,7.1f,foot.y-Sea));
                float field=Mathf.PerlinNoise(foot.x*.132f+43,foot.z*.139f+58);
                float shadeValue=Mathf.PerlinNoise(foot.x*.052f+200,foot.z*.052f+32);
                float dry=R(0,1),wind=R(.39f,.81f);
                if(shore<.08f||shore+field*.82f<dry*.61f+.41f)continue;
                float sc=R(.63f,1.19f)*(.59f+.42f*shore)*(.78f+.34f*field);
                float h=(1.0f+shore*1.81f+field*1.21f)*sc;
                float w=R(.83f,1.72f)*sc*(1.05f+field*1.42f);
                bool pine=R(0,1)<.75f-.46f*field+.15f*(1-shore);
                float start=pine?.003f:.503f;
                var dir=Quaternion.Euler(0,R(-90,90),0)*Vector3.right;
                foot.y-=Mathf.Min(.48f,h*.17f);
                for(int card=0;card<2;card++){
                    var axis=card==0?dir:Vector3.Cross(Vector3.up,dir);
                    var lean=V(.17f*(1.34f-shore)+.047f,.013f,-.077f)*h;
                    for(int j=0;j<4;j++){
                        float side=j==0||j==3?-1:1;
                        int k=i+4*card+j;
                        bool high=j>=2;
                        v[k]=t.InverseTransformPoint(foot+axis*side*w*.53f+(high?lean+Vector3.up*h:Vector3.zero));
                        u[k]=new Vector2(start+(side>0?.493f:0f),high?1:0);
                        c[k]=new Color(.14f+.86f*field,.18f+.81f*shadeValue,wind,dry);
                    }
                    int p=i+4*card;
                    indices.AddRange(new[]{p,p+2,p+1,p,p+3,p+2});
                }
            }
            mesh.vertices=v;mesh.uv=u;mesh.colors32=c;mesh.triangles=indices.ToArray();
            mesh.RecalculateBounds();f.sharedMesh=IslandDrive.Save(mesh,F+"Maritime "+id+".asset");Record(f);
        }
        public void Make(){
            var root2=New("Northern lava fingers",Vector3.zero);
            Material Facies(string id,float ledge){
                var m=new Material(Shader.Find("Jeju/Basalt headland")){name=id};
                m.SetTexture("_Basalt",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/jeju_basalt_diff.jpg"));
                m.SetTexture("_Forest",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/hallasan_forest.png"));
                m.SetFloat("_Cliff",ledge);
                return IslandDrive.Save(m,F+id+".mat");
            }
            var stone=Facies("Tidal seams",1);
            var soil=Facies("Oreum scoria",0);
            foreach(var id in new[]{"Oreum_Left","Oreum_Right","Oreum_FarLeft"}){
                Shore(T(id),soil);Grove(id);
            }
            Intertidal();
            // The secondary islet sits beyond the navigable shore.
            var outlier=T("Jeju_Offshore_Islet").GetComponent<Renderer>();
            outlier.sharedMaterial=soil;Record(outlier);
            var model=new Mesh{name="Volcanic benches",indexFormat=IndexFormat.UInt32};
            model.SetVertices(pos);model.SetColors(shade);model.SetTriangles(tri,0);model.RecalculateNormals();model.RecalculateBounds();
            var edge=IslandDrive.Model("Basalt benches",root2,IslandDrive.Save(model,F+"Volcanic benches.asset"),stone);
            edge.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            var distance=new Texture2D(Width,Height,TextureFormat.R8,true,true){name="Lava waterline",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            byte[] data=new byte[shelf.Length];
            for(int i=0;i<data.Length;i++)data[i]=(byte)Mathf.Clamp(Mathf.RoundToInt(shelf[i]*(255f/12)),0,255);
            distance.SetPixelData(data,0);distance.Apply(true);
            var water=T("Jeju_Sea_Far").GetComponent<Renderer>();
            var old=water.sharedMaterial;
            var sea=new Material(old){name="Headland water"};
            sea.SetTexture("_ReefDistance",IslandDrive.Save(distance,F+"Lava waterline.asset"));
            var waves=IslandDrive.Save(sea,F+"Headland water.mat");water.sharedMaterial=waves;Record(water);
            var weather=Object.FindObjectOfType<JejuTimeWeatherController>();
            weather.outdoorWeatherMaterials=weather.outdoorWeatherMaterials.Select(m=>m==old?waves:m)
                .Concat(new[]{stone,soil,waves}).Distinct().ToArray();
            Sync(weather);
            Debug.Log("HEADLAND ledges "+tri.Count/3+" faces, waterline "+Width+"x"+Height);
        }
    }
 }
}

