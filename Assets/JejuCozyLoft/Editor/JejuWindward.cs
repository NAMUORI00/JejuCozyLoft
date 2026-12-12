using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using JejuCozyLoft;
using O=UnityEngine.Object;
using Trim=JejuWaterfront.Trim;
using static UnityEngine.Mathf;

public static class JejuWindward{
    const string F="Assets/JejuCozyLoft/GuestFixtures/";
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector2 Flat(Vector3 p)=>new Vector2(p.x,p.z);
    static void D(O o)=>EditorUtility.SetDirty(o);
    static readonly Vector3 up=Vector3.up;
    static float Noise(float x,float z)=>Clamp01(PerlinNoise(x+370.31f,z+216.78f));
    static float ClearHeight(Vector3 p,Vector3 lens){
        float ceiling=110;
        // A low observer and a standing one share the same view through a gap in the trees.
        for(int j=0;j<=13;j++){
            Vector3 from=j==13?P(1,1.23f,-4.1f):P(-21+3.5f*j,-3.89f,-41f);
            Vector2 ray=Flat(lens-from),to=Flat(p-from);
            float t=Vector2.Dot(ray,to)/ray.sqrMagnitude;
            if(t<=0||t>1.08f)continue;
            float separation=(to-ray*t).magnitude;
            if(separation>5.62f)continue;
            float s=SmoothStep(0,1,InverseLerp(2.05f,5.62f,separation));
            ceiling=Min(ceiling,Lerp(from.y,lens.y,t)-1.52f+10*s);
        }
        return ceiling-p.y;
    }
    static void Tower(Transform parent,JejuTimeWeatherController wx){
        const float dh=4.624f;
        var b=GameObject.Find("OffshoreSectorBeacon");
        var f=b.GetComponent<MeshFilter>();
        if(!wx.marineBeam||!wx.marineLens||Abs(wx.marineBeam.position.x-46)>.1f||Abs(wx.marineBeam.position.y-16.635f)>.1f)
            throw new Exception("Check the marine signal");
        var mesh=O.Instantiate(f.sharedMesh);
        var data=mesh.vertices;
        for(int i=0;i<data.Length;i++)if(data[i].y>10.9f)data[i]+=up*dh;
        mesh.vertices=data;mesh.RecalculateBounds();mesh.name="Pine hill signal";
        f.sharedMesh=IslandDrive.Save(mesh,F+mesh.name+".asset");D(f);
        // The original Standard lens loses its emission keyword when saved in daylight.
        // Keep the driver's emission property independent of any keyword or lightmap.
        var lens=new Material(Shader.Find("Jeju/Signal lens")){name="Upper Fresnel lens"};
        lens=IslandDrive.Save(lens,F+lens.name+".mat");
        var mr=b.GetComponent<MeshRenderer>();
        if(!mr.sharedMaterials.Contains(wx.marineLens))throw new Exception("Lens missing");
        mr.sharedMaterials=mr.sharedMaterials.Select(m=>m==wx.marineLens?lens:m).ToArray();D(mr);wx.marineLens=lens;
        wx.marineBeam.position+=up*dh;D(wx.marineBeam);
        Vector3 pt=wx.marineBeam.position;
        var centre=pt-up*.03f;
        lens.SetVector("_Origin",new Vector4(centre.x,centre.y,centre.z,1));D(lens);AssetDatabase.SaveAssetIfDirty(lens);
        var rail=new Trim();
        var steel=new Color32(68,77,75,40);var red=new Color32(163,48,39,130);
        rail.Stud(pt-up*4.83f,pt-up*2.86f,1.015f,1.015f,red,20,false);
        for(int j=0;j<10;j++){
            Vector3 Q(int k,float h)=>pt+P(1.206f*Cos(k*PI/5),h,1.206f*Sin(k*PI/5));
            rail.Stud(Q(j,-.548f),Q(j,.284f),.021f,.021f,steel,5,false);
            rail.Beam(Q(j,.287f),Q(j+1,.287f),up,.044f,.047f,steel);
        }
        rail.Stud(pt+up*.675f,pt+up*1.13f,.88f,.117f,red,18);
        rail.Stud(pt+up*1.05f,pt+up*1.789f,.043f,.031f,steel,6);
        var metal=GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
        var crown=IslandDrive.Model("Offshore gallery rails",parent,rail.Bake("Signal station trim"),metal);
        crown.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    sealed class Stand{
        readonly List<Vector3> p=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Vector2> direction=new List<Vector2>();
        readonly List<Color32> tints=new List<Color32>();
        readonly List<int> tris=new List<int>();
        readonly System.Random seed;
        readonly IslandOrchard deciduous;
        readonly List<Vector3> blooming=new List<Vector3>();
        readonly List<Vector3> pines=new List<Vector3>();
        readonly Vector3 lens;
        readonly int zone;
        float Rand(float a=0,float b=1)=>Lerp(a,b,(float)seed.NextDouble());
        public Stand(int id,Vector3 lamp,IslandOrchard seasonal){zone=id;seed=new System.Random(13690+id*493);lens=lamp;deciduous=seasonal;}
        void Foliage(Vector3 q,float height,float width,bool pine,Vector3 bow,Color tint,float rotation){
            Vector3 first=P(Cos(rotation),0,Sin(rotation));
            float start=pine?.004f:.504f;

            for(int j=0;j<2;j++){
                Vector3 across=j==0?first:Vector3.Cross(up,first);
                var end=q+bow+up*height;
                float w=width*(j==0?.5f:.436f);
                int k=p.Count;
                float dist=Rand(-.067f,.067f)*height;
                p.Add(q-across*w);p.Add(q+across*w);
                p.Add(end+across*w+up*dist);p.Add(end-across*w-up*dist);
                uv.Add(new Vector2(start,.003f));uv.Add(new Vector2(start+.492f,.003f));
                uv.Add(new Vector2(start+.492f,.997f));uv.Add(new Vector2(start,.997f));
                for(int l=0;l<4;l++){tints.Add(tint);direction.Add(Flat(across));}
                tris.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});
            }
        }
        public void Shape(string name,Material mat){
            var go=GameObject.Find("Woodland_"+name);
            var mf=go.GetComponent<MeshFilter>();var src=mf.sharedMesh;
            var v=src.vertices;var transform=mf.transform;
            var keep=new HashSet<int>(src.triangles.Select(i=>i/8));
            var trees=keep.OrderBy(i=>i).Select(k=>{
                int j=k*8;
                var foot=transform.TransformPoint((v[j]+v[j+1])*.5f);
                float height=transform.TransformPoint(v[j+2]).y-foot.y;
                foot.y+=Min(.48f,.17f*height);
                return (foot,height,order:Rand());
            }).OrderBy(e=>e.order).ToList();
            int broad=0,krummholz=0,pineCount=0;
            foreach(var e in trees){
                var q=e.foot;
                float x=q.x,z=q.z,alt=q.y+6.8f;
                float sea=1-SmoothStep(0,1,InverseLerp(1.22f,8.7f,alt));
                float patch=Noise(x*.093f,z*.108f);
                float field=Noise(x*.047f+56,z*.054f-22);
                float open=Noise(x*.147f,z*.096f+18);
                float exposure=Clamp01((field-.4f)*1.78f+.527f*sea);
                float over=ClearHeight(q,lens);
                if(alt<1.04f||over<.53f||Vector2.Distance(Flat(q),Flat(lens))<3.31f||
                   Vector2.Distance(Flat(q),new Vector2(74,-144))<4.23f)continue;
                // Thickets and quiet openings follow contours on the shoreward slope.
                float n=Rand();
                if(n<.082f+.415f*SmoothStep(0,1,InverseLerp(.56f,.81f,open))+.182f*sea)continue;
                bool front=zone==2?(x>-102&&z< -42):(z> -101&&x<75);
                bool flowering=front&&alt>4.63f&&alt<16.86f&&over>4.95f&&
                    Rand()<.169f&&patch>.503f&&field<.576f&&blooming.Count<(zone==2?8:zone==1?0:13);
                if(flowering&&!blooming.Any(t=>(t-q).sqrMagnitude<16)){
                    int species=blooming.Count%5==0?1:blooming.Count%2==0?2:0;
                    deciduous.Tree(q-up*.118f,Min(Rand(3.52f,5.12f),over*.87f),species);blooming.Add(q);continue;
                }
                if(blooming.Any(t=>(t-q).sqrMagnitude<2.91f))continue;
                float branch=Noise(x*.191f+9,z*.183f);
                bool pine=Rand()<Clamp(.51f+.93f*(field-.48f)+sea*.30f,.23f,.94f);
                bool low=Rand()<Clamp(.17f+.55f*sea+.49f*(open-.42f),.08f,.82f);
                bool landmark=!low&&pine&&patch>.38f&&Rand()<.145f&&!pines.Any(t=>(t-q).sqrMagnitude<29);
                float h=landmark?Rand(4.73f,6.11f):low?Rand(.73f,1.61f):Rand(2.1f,4.02f);
                h*=Lerp(.78f,1.19f,patch)*Lerp(1.046f,.74f,sea);
                h=Min(h,over*.92f);
                bool shrub=low||h<1.65f;
                if(landmark&&h>3.98f)pines.Add(q);
                if(shrub){pine=Rand()<.33f;krummholz++;}
                else if(pine)pineCount++;else broad++;
                float ratio=shrub?Rand(1.46f,2.61f):pine?Rand(.863f,1.43f):Rand(.763f,1.33f);
                float width=h*ratio;
                float density=Clamp01(.51f*patch+.31f*branch+.18f*Rand());
                float variation=Rand();
                var tint=new Color(density,Clamp01(field*.68f+variation*.32f),shrub?.21f:landmark?.86f:.52f,variation);
                float bearing=-.53f+.61f*(field-.49f)+Rand(-.31f,.31f);
                var drift=P(Cos(bearing),0,Sin(bearing))*h*(.033f+.235f*exposure+(landmark?.067f:0));
                Foliage(q-up*Min(.31f,.102f*h),h,width,pine,drift,tint,Rand(0,PI*2));
                if(!shrub&&Rand()<.225f){
                    float small=Rand(.49f,1.21f);
                    tint.b=.16f;
                    Foliage(q-up*.131f,small,small*Rand(1.51f,2.53f),false,drift*.19f,tint,Rand(0,PI*2));
                }
            }
            for(int i=0;i<p.Count;i++)p[i]=transform.InverseTransformPoint(p[i]);
            var m=new Mesh{name="Lee side "+name};
            m.SetVertices(p);m.SetUVs(0,uv);m.SetUVs(1,direction);m.SetColors(tints);m.SetTriangles(tris,0);
            var b=m.bounds;b.Expand(.26f);m.bounds=b;
            mf.sharedMesh=IslandDrive.Save(m,F+m.name+".asset");
            var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=mat;D(mf);D(mr);
            Debug.Log("CROWN "+name+" old="+keep.Count+" pine="+pineCount+" evergreen="+broad+" scrub="+krummholz+" canopy="+pines.Count+" flowering="+blooming.Count);
        }
    }
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new Exception("Village required");
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        if(wx.islandWoodland)return;
        var root=GameObject.Find("Northern lava fingers").transform;
        Tower(root,wx);
        var old=GameObject.Find("Woodland_Oreum_Left").GetComponent<MeshRenderer>().sharedMaterial;
        var living=new Material(Shader.Find("Jeju/Maritime woodland")){name="Black pine and camellia",mainTexture=old.mainTexture};
        if(!living.mainTexture)throw new Exception("Missing coastal foliage");
        wx.islandWoodland=IslandDrive.Save(living,F+living.name+".mat");
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(wx.islandWoodland).Distinct().ToArray();
        var orchard=new IslandOrchard(true){coastalSprays=true};
        int zone=0;
        foreach(string id in new[]{"Oreum_Left","Oreum_FarLeft","Oreum_Right"})new Stand(zone++,wx.marineBeam.position,orchard).Shape(id,wx.islandWoodland);
        var sprigs=orchard.CanopyMesh();sprigs.name="Lee cherry and mountain maple";
        if(sprigs.vertexCount<20)throw new Exception("No spring foliage");
        var tree=IslandDrive.Model("Mountain cherry and maples",root,IslandDrive.Save(sprigs,F+sprigs.name+".asset"),wx.seasonalCrown);
        tree.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        UdonSharpEditorUtility.CopyProxyToUdon(wx);D(wx);D(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
