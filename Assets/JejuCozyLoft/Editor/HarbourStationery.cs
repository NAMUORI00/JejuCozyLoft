using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using VRC.SDK3.Components;
using O=UnityEngine.Object;
using static UnityEngine.Mathf;

// Both desks contain an unsigned, two-sided contact print from the opposite shore.
// All dimensions below are in metres. The print is local to each reader.
public static class HarbourStationery
{
    const string Collection="From the other shore";
    static string folder;
    static bool tide;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);

    static T Save<T>(T value,string name) where T: UnityEngine.Object
    {
        string path=folder+name+(value is Material?".mat":".asset");
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        value.name=name;
        if(!existing){AssetDatabase.CreateAsset(value,path);return value;}
        EditorUtility.CopySerialized(value,existing);
        O.DestroyImmediate(value);
        EditorUtility.SetDirty(existing);
        return existing;
    }
    static Material Paint(string name)
    {
        var shader=Shader.Find("Coast/"+name);
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Surface missing "+name);
        return new Material(shader);
    }
    static Transform Make(Transform owner,string name,Vector3 p,Quaternion rotation)
    {
        var t=new GameObject(name).transform;t.SetParent(owner,false);
        t.SetPositionAndRotation(p,rotation);return t;
    }
    static Transform Form(Transform owner,string name,Mesh mesh,Material material,Vector3 p,Quaternion q,bool dynamic=false)
    {
        var t=Make(owner,name,p,q);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.allowOcclusionWhenDynamic=!dynamic;
        if(dynamic){renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;renderer.lightProbeUsage=LightProbeUsage.Off;}
        return t;
    }
    class Body
    {
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color> pigment=new List<Color>();
        readonly List<int> triangles=new List<int>();
        int Point(Vector3 p,float u,float v,Color color)
        {
            uv.Add(new Vector2(u,v));pigment.Add(color);points.Add(p);
            return points.Count-1;
        }
        void Pair(int a,int b,int c,int d){triangles.AddRange(new[]{a,b,c,a,c,d});}
        public void Print()
        {
            const int N=16;
            for(int side=0;side<2;side++){
                int s=side==0?1:-1,first=points.Count;
                for(int i=0;i<=N;i++){
                    float u=(float)i/N;
                    for(int j=0;j<=1;j++){
                        float tip=Max(0,(u-.72f)/.28f)*j;
                        float bend=tip*tip*.00144f+.00027f*Pow(2*u-1,4);
                        Point(P((u-.5f)*.176f,(j-.5f)*.118f,-bend-s*.000405f),s>0?u:1-u,j,new Color(side,1,0,1));
                    }
                    if(i==0)continue;
                    int a=first+2*(i-1);
                    if(s>0)Pair(a,a+1,a+3,a+2);
                    else Pair(a,a+2,a+3,a+1);
                }
            }
            // The two emulsion faces share a narrow cream cut edge.
            void Edge(int a,int b)
            {
                int q=points.Count;
                foreach(var k in new[]{a,b,b+34,a+34}) Point(points[k],0,0,Color.black);
                Pair(q,q+1,q+2,q+3);
            }
            for(int i=0;i<N;i++){Edge(2*i,2*i+2);Edge(2*i+3,2*i+1);}
            Edge(1,0);Edge(32,33);
        }
        public void Lathe(Vector3 center,Color color,params Vector2[] profile)
        {
            const int segments=44;
            int baseIndex=points.Count;
            for(int j=0;j<profile.Length;j++){
                for(int k=0;k<segments;k++){
                    float phi=(2*PI*k)/segments;
                    Vector2 p=profile[j];
                    Point(center+P(Cos(phi)*p.x,p.y,Sin(phi)*p.x),(float)k/segments,j,color);
                    if(j==0)continue;
                    int a=baseIndex+segments*(j-1)+k;
                    int b=baseIndex+segments*(j-1)+(k+1)%segments;
                    Pair(a,a+segments,b+segments,b);
                }
            }
        }
        public void Loop()
        {
            const int sides=10,arcs=24;
            int start=points.Count;
            for(int i=0;i<=arcs;i++){
                float t=PI*i/arcs;
                var p=P(.030f+.029f*Sin(t),.035f+.0209f*Cos(t),0);
                var outwards=P(.0209f*Sin(t),.029f*Cos(t),0).normalized;
                float width=.00398f+.00155f*Pow(Abs(Cos(t)),6);
                for(int j=0;j<sides;j++){
                    float a=2*PI*j/sides;
                    Point(p+width*(outwards*Cos(a)+Vector3.forward*Sin(a)),(float)i/arcs,(float)j/sides,Color.white);
                    if(i==0)continue;
                    int v=start+(i-1)*sides+j,w=start+(i-1)*sides+(j+1)%sides;
                    Pair(v,w,w+sides,v+sides);
                }
            }
        }
        public void Volume(Vector3 p,Vector3 size,Color tint)
        {
            var x=Vector3.right*size.x*.5f;
            var y=Vector3.up*size.y*.5f;
            var z=Vector3.forward*size.z*.5f;
            void Quad(Vector3 center,Vector3 r,Vector3 u)
            {
                var start=Point(center-r-u,0,0,tint);
                Point(center+r-u,1,0,tint);
                Point(center+r+u,1,1,tint);
                Point(center-r+u,0,1,tint);Pair(start,start+1,start+2,start+3);
            }
            Quad(p+x,y,z);Quad(p-x,z,y);Quad(p+y,z,x);Quad(p-y,x,z);Quad(p+z,x,y);Quad(p-z,y,x);
        }
        public Mesh Finish(string name)
        {
            var m=new Mesh();
            m.SetVertices(points);m.SetUVs(0,uv);m.SetColors(pigment);m.SetTriangles(triangles,0);
            m.RecalculateNormals();m.RecalculateBounds();return Save(m,name);
        }
    }
    static Vector2 Rim(float mm,float height)=>new Vector2(mm*.001f,height*.001f);
    static Material Glaze(Vector3 center,float scale,bool tea,string name)
    {
        var mat=Paint("Moon over slip");
        mat.SetVector("_Origin",new Vector4(center.x,center.y,center.z,scale));
        mat.SetFloat("_Moon",tide?1:0);mat.SetFloat("_Tea",tea?1:0);
        return Save(mat,name);
    }
    static Texture Photograph(string face)
    {
        var src=folder+"Other shore "+face+".jpg";
        var imp=(TextureImporter)AssetImporter.GetAtPath(src);
        if(!imp)throw new Exception("Missing print: "+face);
        if(imp.maxTextureSize!=1024||imp.wrapMode!=TextureWrapMode.Clamp||!imp.mipmapEnabled||imp.anisoLevel!=5){
            imp.sRGBTexture=true;imp.mipmapEnabled=true;imp.maxTextureSize=1024;
            imp.anisoLevel=5;imp.filterMode=FilterMode.Trilinear;
            imp.wrapMode=TextureWrapMode.Clamp;imp.textureCompression=TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(src);
    }
    static void Album(Transform host,Vector3 table,Quaternion angle,out Vector3 print)
    {
        Vector3 tea=table+angle*P(.049f,0,-.143f);
        Vector3 writing=table+angle*P(-.028f,0,.089f);
        var cream=new Color(.574f,.433f,.262f,.012f);
        var rust=new Color(.34f,.089f,.035f,.21f);
        var straw=new Color(.376f,.206f,.075f,.02f);
        var spine=new Color(.018f,.084f,.086f,.1f);
        var bronze=new Color(.516f,.341f,.142f,.73f);
        var cloth=Save(Paint("Clothbound"),"Woven trim");
        var collection=new Body();
        collection.Volume(P(0,.00155f,0),P(.182f,.0031f,.251f),spine);
        collection.Volume(P(-.004f,.01358f,0),P(.167f,.021f,.2415f),cream);
        collection.Volume(P(0,.02567f,0),P(.182f,.00315f,.251f),spine);
        collection.Volume(P(.087f,.0135f,0),P(.0081f,.026f,.251f),spine);
        collection.Volume(P(.072f,.02736f,0),P(.0023f,.00036f,.247f),bronze);
        collection.Volume(P(.0675f,.02734f,0),P(.0012f,.00035f,.247f),bronze);
        collection.Volume(P(-.035f,.0147f,.136f),P(.0115f,.0012f,.031f),rust);
        for(int i=0;i<4;i++){
            collection.Volume(P(-.0875f,.006f+i*.0049f,0),P(.00047f,.00044f,.236f),straw);
            collection.Volume(P(-.0032f,.006f+i*.0049f,.12092f),P(.162f,.00044f,.00048f),straw);
        }
        Form(host,"Field notes",collection.Finish("Threadbound book"),cloth,writing,angle*Quaternion.Euler(0,-8,0));
        print=writing+Vector3.up*.02791f;
        // Coir mat with a stitched border. The front colouring includes the
        // shadow of the foot ring and its recess, without a projector.
        var coaster=new Body();
        for(int i=0;i<8;i++){
            float a=i*8.4f;
            var dye=Color.Lerp(straw,bronze,i%2==0?.22f:.065f);
            if(i<5)dye*=.44f;
            coaster.Lathe(Vector3.zero,dye,Rim(a,.3f),Rim(a+8.35f,.4f),Rim(a+8.38f,3.34f),Rim(a+6.36f,3.98f),Rim(a+1.61f,4.1f),Rim(a,3.39f));
        }
        Form(host,"Wound coaster",coaster.Finish("Eight turns of cord"),cloth,tea,angle);
        tea+=Vector3.up*.00398f;
        var clay=new Body();
        clay.Lathe(Vector3.zero,Color.white,Rim(.16f,.16f),Rim(25,0),Rim(26,1.2f),Rim(26,3.5f),Rim(29,4.1f),
            Rim(31,7.1f),Rim(33,12),Rim(35.1f,29),Rim(35.8f,49),Rim(36,62),Rim(35.79f,66.4f),Rim(35,67.7f),
            Rim(34,68),Rim(32.8f,67.7f),Rim(32.1f,66.7f),Rim(32,59),Rim(31.8f,41),Rim(28,11),Rim(.08f,7.8f));
        clay.Loop();
        var mug=Form(host,"Moon and headland",clay.Finish("Hand thrown cup"),Glaze(tea,1.24f,false,"Terrace cup"),tea,angle*Quaternion.Euler(0,124,0));
        mug.localScale=Vector3.one*1.24f;
        var citrus=new Body();
        citrus.Lathe(Vector3.zero,Color.white,Rim(31.89f,53.4f),Rim(31.12f,52.4f),Rim(29,52),Rim(.025f,52));
        var pour=Form(host,"Citrus tea",citrus.Finish("Citrus tea"),Glaze(tea,1.24f,true,"Deck tea"),tea,angle);
        pour.localScale=Vector3.one*1.24f;
    }
    static Vector3 WindowDesk()
    {
        // Keep the cup and its handle in their original joined mesh. Switch
        // only the glaze and drink submeshes on this renderer, never all users of Binding.
        var table=GameObject.Find("RidgeWindowNook").GetComponent<MeshRenderer>();
        var surfaces=table.sharedMaterials;
        if(!(surfaces[12].name=="RidgeClayGlaze" || surfaces[12].name=="Sill cup")||
           !(surfaces[13].name=="Binding"||surfaces[13].name=="Sill tea"))throw new Exception("Nook geometry changed");
        var foot=P(2.376f,5.800f,-.69f);
        surfaces[12]=Glaze(foot,1,false,"Sill cup");surfaces[13]=Glaze(foot,1,true,"Sill tea");
        table.sharedMaterials=surfaces;
        PrefabUtility.RecordPrefabInstancePropertyModifications(table);
        EditorUtility.SetDirty(table);
        // The brass staples project through the cover. Leave both exposed.
        var model=table.GetComponent<MeshFilter>().sharedMesh;
        var points=model.vertices;
        float edge=model.GetIndices(0).Select(k=>table.transform.TransformPoint(points[k]))
            .Where(p=>p.y>5.8508f&&p.y<5.88f&&p.x>=2.034f&&p.x<2.228f&&p.z>-1.291f&&p.z<-1.049f)
            .Select(p=>p.x).DefaultIfEmpty(2.090f).Max();
        const float halfDepth=.0601f;
        float x=.5f*(edge+2.2255f);
        Debug.Log("PEARL_SEAM "+edge.ToString("F4")+" gap="+(x-halfDepth-edge).ToString("F4"));
        if(x-halfDepth<edge+.0006f)throw new Exception("Staple clearance");
        return P(x,5.8517f,-1.17f);
    }
    static void Mount(Transform host,Vector3 p,Quaternion q)
    {
        var stock=Paint("Two sided postcard");
        stock.SetTexture("_Shore",Photograph("obverse"));stock.SetTexture("_Garden",Photograph("reverse"));
        stock.SetFloat("_Moon",tide?1:0);
        var paper=new Body();paper.Print();
        var folded=Form(host,"Two shores",paper.Finish("Folded fibre paper"),Save(stock,"Both shores"),p,q,true);
        var zero=Make(host,"On the cover",p,q);
        var grip=Make(host,"풍경 엽서",p,q);
        grip.gameObject.layer=LayerMask.NameToLayer("Pickup");
        var collider=grip.gameObject.AddComponent<BoxCollider>();
        collider.isTrigger=true;collider.size=P(.181f,.123f,.02f);collider.center=Vector3.back*.0086f;
        var body=grip.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
        var pick=grip.gameObject.AddComponent<VRCPickup>();
        pick.version=VRCPickup.Version.Version_1_1;
        pick.AutoHold=VRCPickup.AutoHoldMode.Yes;pick.proximity=1.77f;
        pick.InteractionText="풍경 엽서 보기";pick.UseText="엽서 뒤집기";pick.allowManipulationWhenEquipped=false;
        var viewer=grip.gameObject.AddUdonSharpComponent<HarbourPostcard>();
        viewer.grip=pick;viewer.rest=zero;viewer.paper=folded;
        UdonSharpEditorUtility.CopyProxyToUdon(viewer);
    }
    public static void Arrange()
    {
        var scene=SceneManager.GetActiveScene();
        tide=scene.path=="Assets/TideHouse/Scenes/JejuTideHouse.unity";
        if(!tide && scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new Exception("Wrong scene");
        if(UdonSharp.UdonSharpProgramAsset.AnyUdonSharpScriptHasError())throw new Exception("Compile the reader first");
        folder=tide?"Assets/TideHouse/Materials/":"Assets/JejuCozyLoft/GuestFixtures/";
        var host=GameObject.Find(Collection);
        if(host){
            if(host.GetComponentsInChildren<HarbourPostcard>().Length!=1)throw new Exception("Unexpected decoration");
            O.DestroyImmediate(host);
        }
        var group=new GameObject(Collection).transform;
        Vector3 pos;
        if(tide){
            var top=O.FindObjectsOfType<MeshRenderer>().Single(o=>o.name=="CC0_Veranda_TeaTable" && o.bounds.max.y>3);
            if(Abs(top.bounds.max.y-3.8598f)>.002f)throw new Exception("Check table");
            Album(group,P(top.bounds.center.x,top.bounds.max.y,top.bounds.center.z),top.transform.rotation,out pos);
        }else pos=WindowDesk();
        var angle=Quaternion.Euler(0,tide?6:-.57f,0)*Quaternion.LookRotation(Vector3.down,Vector3.right);
        Mount(group,pos,angle);
        Physics.SyncTransforms();
        var key=group.GetComponentInChildren<VRCPickup>();var hit=key.GetComponent<BoxCollider>();
        var near=Physics.OverlapBox(hit.transform.TransformPoint(hit.center),hit.size*.52f,angle,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide)
            .Where(c=>c!=hit&&(c.GetComponent<VRCPickup>()||c.GetComponent<VRC.Udon.UdonBehaviour>()||c.GetComponent<VRCUiShape>())).ToArray();
        if(near.Length>0)throw new Exception("Overlapping grip "+string.Join(",",near.Select(c=>c.name)));
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("PEARL_STATIONERY "+pos.ToString("F4")+" tris="+group.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3));
    }
}

