using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using O=UnityEngine.Object;
using V=UnityEngine.Vector3;

// Constructive trimming of static, co-facing triangles. Source meshes,
// collider data, moving mechanisms and draw-call layout are preserved.
// The solver runs in the editor only. The world receives regular Unity meshes.
public static class CoastJoints
{
    const string SceneFile="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity";
    const string Folder="Assets/JejuCozyLoft/GuestFixtures/Joined";
    const float Depth=.00125f;
    const float Parallel=.999993f;
    const double MinArea=.0000075;
    const string Mark="_cj_";
    static string Label(Transform t)=>t.parent?Label(t.parent)+"/"+t.name:t.name;
    static Scene Active(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=SceneFile||!scene.isLoaded||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Select the expected edit-mode scene");
        return scene;
    }

    // Resolve a baked variant against the original local frame, not a scene
    // instance ID. Reopened copies of the same scene have different instance IDs.
    static string Key(MeshFilter mf,string primaryName=null){
        var m=mf.sharedMesh;
        string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m));
        var text=new StringBuilder(Label(mf.transform));
        text.Append('|').Append(guid).Append('|').Append(primaryName??m.name).Append('|').Append(m.vertexCount);
        var frame=mf.transform.localToWorldMatrix;
        for(int j=0;j<16;j++)text.Append('|').Append(Mathf.RoundToInt(frame[j]*10000f));
        // Same-named hardware may be nested under repeated prefab children.
        // A relative sibling ordinal disambiguates even coincident instances.
        for(var t=mf.transform; t && t.parent; t=t.parent){
            int ordinal=0;
            for(int k=0;k<t.GetSiblingIndex();k++)if(t.parent.GetChild(k).name==t.name)ordinal++;
            if(ordinal!=0)text.Append('|').Append(t.name).Append(ordinal);
        }
        return Hash128.Compute(text.ToString()).ToString().Substring(0,20);
    }
    static IEnumerable<MeshFilter> Objects(){
        return O.FindObjectsOfType<MeshRenderer>().Where(r=>r.enabled && r.gameObject.activeInHierarchy)
            .Select(r=>r.GetComponent<MeshFilter>()).Where(x=>x&&x.sharedMesh&&x.sharedMesh.vertexCount>0)
            .OrderBy(x=>Label(x.transform),StringComparer.Ordinal);
    }
    static void Bind(MeshFilter mf,Mesh variant){
        mf.sharedMesh=variant;EditorUtility.SetDirty(mf);
        if(PrefabUtility.IsPartOfPrefabInstance(mf))PrefabUtility.RecordPrefabInstancePropertyModifications(mf);
    }
    // Import a checked bake in another checkout without rerunning the solver.
    public static int ApplyBaked(){
        var scene=Active();
        var packed=new Dictionary<string,Mesh>();
        foreach(var file in Directory.GetFiles(Folder,"Course*.asset")){
            foreach(var m in AssetDatabase.LoadAllAssetsAtPath(file.Replace('\\','/')).OfType<Mesh>()){
                int at=m.name.LastIndexOf(Mark,StringComparison.Ordinal);
                if(at<0)throw new Exception("Missing surface stamp on "+m.name);
                packed.Add(m.name.Substring(at+Mark.Length),m);
            }
        }
        var plan=new Dictionary<MeshFilter,Mesh>();
        foreach(var f in Objects()){
            var old=f.sharedMesh;
            if(old.name.Contains(Mark)){
                if(packed.Remove(old.name.Substring(old.name.LastIndexOf(Mark,StringComparison.Ordinal)+Mark.Length)))continue;
                throw new Exception("Conflicting joint bake");
            }
            var k=Key(f);
            if(!packed.TryGetValue(k,out var m)){
                // Unity renames newly imported main assets after the file. Updating
                // the same asset via CopySerialized keeps its original mesh name.
                // Allow just this alias, preserving the GUID, frame and vertex count.
                if(!AssetDatabase.IsMainAsset(old))continue;
                string stem=Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(old));
                if(stem==old.name||!stem.EndsWith("_"+old.name,StringComparison.Ordinal))continue;
                k=Key(f,stem);
                if(!packed.TryGetValue(k,out m))continue;
            }
            if(old.subMeshCount!=m.subMeshCount||m.vertexCount<old.vertexCount)throw new Exception("Changed source: "+f.name);
            packed.Remove(k);
            plan.Add(f,m);
        }
        if(packed.Count>0)throw new Exception(packed.Count+" missing matches including "+packed.First().Value.name);
        foreach(var p in plan)Bind(p.Key,p.Value);
        if(plan.Count!=0)EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("JOINTS installed "+plan.Count+" local variants");
        return plan.Count;
    }

    sealed class Piece
    {
        public MeshFilter f;
        public Mesh m;
        public string key;
        public Transform moving;
        public bool separate;
        public Dictionary<int,Dictionary<int,List<int>>> trim=new Dictionary<int,Dictionary<int,List<int>>>();
        public void Add(int s,int t,int winner){
            if(!trim.TryGetValue(s,out var faces))trim.Add(s,faces=new Dictionary<int,List<int>>());
            if(!faces.TryGetValue(t,out var cuts))faces.Add(t,cuts=new List<int>(2));
            cuts.Add(winner);
        }
    }
    struct Face {
        public V a,b,c,n,lo,hi;
        public int model,sub,tri,layer;
        public float area;
    }
    struct Node {public V lo,hi;public int left,right,begin,end;}
    sealed class Scanner {
        readonly List<Piece> parts=new List<Piece>();
        readonly List<Node> tree=new List<Node>(175000);
        readonly HashSet<Transform> pivots=new HashSet<Transform>();
        Face[] faces;
        int[] order;
        int overlaps,loose,changes,quads,added,dropped;

        void Track(object value){
            if(value is Transform t && t)pivots.Add(t);
            if(value is GameObject g && g)pivots.Add(g.transform);
            if(value is Component c && c && (c is Renderer||c is Animator))pivots.Add(c.transform);
            if(value is Array a)foreach(var element in a)Track(element);
        }
        // A window can move as a complete unit but must never share a cut
        // with the fixed frame. Treat serialized movement targets as islands.
        void MovingRoots(){
            foreach(var b in O.FindObjectsOfType<MonoBehaviour>(true)){
                if(!b)continue;
                var type=b.GetType();
                if(type.Namespace!=null && (type.Namespace.StartsWith("Unity")||type.Namespace.StartsWith("VRC.")))continue;
                for(var x=type;x!=null&&x!=typeof(MonoBehaviour);x=x.BaseType){
                    foreach(var f in x.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)){
                        if(f.IsStatic || f.IsNotSerialized || !(f.IsPublic||f.IsDefined(typeof(SerializeField),false)))continue;
                        Type element=f.FieldType.IsArray?f.FieldType.GetElementType():f.FieldType;
                        if(element==typeof(Transform)||element==typeof(GameObject)||typeof(Renderer).IsAssignableFrom(element))Track(f.GetValue(b));
                    }
                }
            }
            foreach(var r in O.FindObjectsOfType<Rigidbody>())pivots.Add(r.transform);
            foreach(var a in O.FindObjectsOfType<Animator>())pivots.Add(a.transform);
            foreach(var a in O.FindObjectsOfType<Animation>())pivots.Add(a.transform);
        }
        static int Layer(Material mat,string name){
            if(!mat||!mat.shader)return -999;
            string shader=mat.shader.name;
            if(shader=="Tide House/Rain glass"||shader=="Jeju/CoastalSightline"||shader=="Coast/Shopfront glass")return -100;
            if(mat.renderQueue>2420)return -999;
            switch(shader){
                case "Standard":
                    if(mat.HasProperty("_Mode") && mat.GetFloat("_Mode")!=0)return -999;
                    break;
                case "Jeju/VillageWindows":
                case "Jeju/Street joinery":
                case "Jeju/Quayside fittings":
                case "Coast/Opal and paper":
                case "Coast/Shop plaster":
                case "Tide House/Celadon":
                case "Tide House/Gamsu terraces":
                case "Tide House/Interior finish":
                case "Tide House/Maritime finishes":
                case "Coast/Clothbound":
                case "Jeju/Coastal enamel":
                case "Harbour/Enamel and walnut":
                case "Jeju/Farmstead":
                case "Jeju/Outlying terraces":
                case "Jeju/Basalt headland":
                case "Custom/JejuOutdoorWeather":
                case "Jeju/LoftSurface":
                case "Jeju/Waterside paving":
                case "Jeju/Timed Junction Lens":
                case "Unlit/Texture":
                case "Jeju/Village Paving":
                case "Tide House/Mainland":
                case "Jeju/Scanned Ground":
                case "Jeju/InlandLandscape":break;
                default:return -999; // Animated, alpha-tested or displaced surfaces.
            }
            var key=(mat.name+" "+name).ToLowerInvariant();
            if(key.Contains("lettering")||key.Contains("sign")||key.Contains("enamel")||key.Contains("drainage"))return 40;
            if(key.Contains("window")||key.Contains("glass")||key.Contains("fitting")||key.Contains("rail")||key.Contains("trim"))return 25;
            if(key.Contains("joinery")||key.Contains("sill")||key.Contains("brass")||key.Contains("aluminium")||key.Contains("metal"))return 20;
            if(shader=="Jeju/InlandLandscape"||shader=="Jeju/Scanned Ground"||name.Contains("Basalt littoral"))return -15;
            if(shader=="Jeju/Village Paving")return -5;
            return 0;
        }
        void Read(){
            MovingRoots();
            var items=Objects().ToArray();
            var original=new HashSet<string>();
            var points=new List<Face>(850000);
            foreach(var mf in items){
                var mesh=mf.sharedMesh;
                if(mesh.name.Contains(Mark))throw new Exception("Rebuild from the uncut scene");
                if(mesh.blendShapeCount>0||mesh.HasVertexAttribute(VertexAttribute.BlendWeight))continue;
                var r=mf.GetComponent<MeshRenderer>();
                var mats=r.sharedMaterials;
                if(!mats.Any(m=>Layer(m,r.name)!=-999)||mats.Length!=mesh.subMeshCount)continue;
                var p=new Piece{f=mf,m=mesh,key=Key(mf),separate=mf.GetComponentInParent<LODGroup>()!=null};
                for(var t=mf.transform;t;t=t.parent)if(pivots.Contains(t)){p.moving=t;break;}
                if(mf.name=="EasternHamlets"||mf.name=="WesternHamlets"||mf.name=="Inland_Hallasan")
                    p.moving=null; // Surveyed static ground can also be a weather target.
                if(mf.name.Contains("Rocker")||mf.name.Contains("spindle"))p.separate=true;
                if(!original.Add(p.key))throw new Exception("Non-unique stage piece "+Label(mf.transform));
                int index=parts.Count;parts.Add(p);
                var v=mesh.vertices;var tr=mf.transform.localToWorldMatrix;
                var invert=tr.determinant<0;
                for(int j=0;j<v.Length;j++)v[j]=tr.MultiplyPoint3x4(v[j]);
                for(int s=0;s<mats.Length;s++){
                    int layer=Layer(mats[s],r.name);
                    if(layer==-999 ||mesh.GetTopology(s)!=MeshTopology.Triangles)continue;
                    var ix=mesh.GetTriangles(s);
                    for(int j=0;j<ix.Length;j+=3){
                        var a=v[ix[j]];var b=v[ix[j+1]];var c=v[ix[j+2]];
                        var norm=V.Cross(b-a,c-a);
                        float twice=norm.magnitude;
                        if(twice<=2*MinArea)continue;
                        points.Add(new Face{a=a,b=b,c=c,n=norm*((invert?-1:1)/twice),area=twice*.5f,model=index,tri=j/3,sub=s,layer=layer,
                            lo=V.Min(a,V.Min(b,c)),hi=V.Max(a,V.Max(b,c))});
                    }
                }
            }
            faces=points.ToArray();order=Enumerable.Range(0,faces.Length).ToArray();
            Debug.Log("JOINTS "+parts.Count+" objects, "+faces.Length+" non-trivial faces");
        }
        int Build(int start,int end){
            int here=tree.Count;tree.Add(default);
            V lo=V.positiveInfinity,hi=V.negativeInfinity;
            for(int k=start;k<end;k++){
                ref Face f=ref faces[order[k]];lo=V.Min(lo,f.lo);hi=V.Max(hi,f.hi);
            }
            var q=new Node{lo=lo,hi=hi,begin=start,end=end};
            if(end-start>10){
                V span=hi-lo;int axis=span.x>span.y?(span.x>span.z?0:2):(span.y>span.z?1:2);
                float half=hi[axis]+lo[axis];int boundary=start;
                for(int k=start;k<end;k++){
                    ref Face f=ref faces[order[k]];
                    if(f.lo[axis]+f.hi[axis]<half){
                        int x=order[boundary];order[boundary]=order[k];order[k]=x;boundary++;
                    }
                }
                if(boundary==start||boundary==end)boundary=(start+end)/2;
                q.left=Build(start,boundary);q.right=Build(boundary,end);
            }
            tree[here]=q;return here;
        }
        static bool Box(V a,V b,V c,V d){
            return a.x<=d.x+Depth&&b.x>=c.x-Depth &&a.y<=d.y+Depth&&b.y>=c.y-Depth &&a.z<=d.z+Depth&&b.z>=c.z-Depth;
        }
        void Walk(int x,int y){
            var a=tree[x];var b=tree[y];
            if(!Box(a.lo,a.hi,b.lo,b.hi))return;
            if(a.left==0&&b.left==0){
                for(int i=a.begin;i<a.end;i++)for(int j=x==y?i+1:b.begin;j<b.end;j++)Test(order[i],order[j]);
            }else if(x==y){Walk(a.left,a.left);Walk(a.left,a.right);Walk(a.right,a.right);}
            else if(a.left!=0&&(b.left==0||a.end-a.begin>=b.end-b.begin)){Walk(a.left,y);Walk(a.right,y);}
            else{Walk(x,b.left);Walk(x,b.right);}
        }
        // An inexpensive convex intersection first, before doing double precision
        // polygon difference on the small number of actual overlapping patches.
        V[] scratchA=new V[10],scratchB=new V[10];
        void Test(int i,int j){
            ref Face f=ref faces[i];ref Face g=ref faces[j];
            if(!Box(f.lo,f.hi,g.lo,g.hi)||V.Dot(f.n,g.n)<Parallel)return;
            if(f.layer==-100&&g.layer==-100)return;
            var p=parts[f.model];var q=parts[g.model];
            if(p!=q && (p.separate||q.separate||p.moving!=q.moving))return;
            float h0=V.Dot(f.n,g.a-f.a),h1=V.Dot(f.n,g.b-f.a),h2=V.Dot(f.n,g.c-f.a);
            if(Mathf.Abs(h0)>Depth||Mathf.Abs(h1)>Depth||Mathf.Abs(h2)>Depth)return;
            var a=scratchA;var b=scratchB;
            a[0]=f.a;a[1]=f.b;a[2]=f.c;int n=3;
            float winding=V.Dot(V.Cross(g.b-g.a,g.c-g.a),f.n)<0?-1:1;
            for(int edge=0;edge<3;edge++){
                var s=edge==0?g.a:edge==1?g.b:g.c;
                var e=edge==0?g.b:edge==1?g.c:g.a;
                var inward=V.Cross(f.n,e-s)*winding;
                int nn=0;
                V old=a[n-1];float h=V.Dot(old-s,inward);
                for(int k=0;k<n;k++){
                    var now=a[k];float nh=V.Dot(now-s,inward);
                    if((nh>=0)!=(h>=0))b[nn++]=old+(now-old)*(h/(h-nh));
                    if(nh>=0)b[nn++]=now;
                    h=nh;old=now;
                }
                if(nn<3)return;
                n=nn;var tmp=a;a=b;b=tmp;
            }
            float area=0;
            for(int k=1;k<n-1;k++)area+=Mathf.Abs(V.Dot(V.Cross(a[k]-a[0],a[k+1]-a[0]),f.n))*.5f;
            if(area<MinArea||area<Mathf.Min(f.area,g.area)*.00008f)return;
            float gap=V.Dot(f.n,g.a-a[0]);
            // Keep the front face. At an actual tie prefer hardware, then
            // small inlays, then the first authored face. A clear pane may
            // lose to an opaque frame, never the other way around.
            bool keepG;
            if(f.layer==-100||g.layer==-100)keepG=f.layer==-100;
            else if(Mathf.Abs(gap)>.000035f){keepG=gap>0;loose++;}
            else if(f.layer!=g.layer)keepG=g.layer>f.layer;
            else if(f.area!=g.area)keepG=g.area<f.area;
            else keepG=j<i;
            if(keepG)p.Add(f.sub,f.tri,j);else q.Add(g.sub,g.tri,i);
            overlaps++;
        }
        struct Point{
            public double x,y;
            public Point(double u,double v){x=u;y=v;}
            public static Point Mix(Point a,Point b,double t)=>new Point(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t);
            public static double Cross(Point a,Point b,Point c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        }
        static double Measure(List<Point> p){
            double area=0;
            for(int i=1;i+1<p.Count;i++)area+=Point.Cross(p[0],p[i],p[i+1]);
            return area;
        }
        struct Cut{
            public double x,y,c;
            public Cut(V a,V b,V o,V u,V v,V normal){
                var inward=V.Cross(normal,b-a);
                float scale=inward.magnitude;
                if(scale<.00000001f)throw new Exception("Zero clip edge");
                inward/=scale;
                x=Dot(inward,u);y=Dot(inward,v);c=Dot(inward,o-a);
            }
            static double Dot(V a,V b)=>(double)a.x*b.x+(double)a.y*b.y+(double)a.z*b.z;
            public double Height(Point p){
                double d=x*p.x+y*p.y+c;
                return Math.Abs(d)<.00000006?0:d;
            }
        }
        static void Difference(List<Point> patch,Cut[] edges,List<List<Point>> dst){
            var inside=patch;
            var remainder=new List<List<Point>>(3);
            for(int i=0;i<3;i++){
                var edge=edges[i];var a=new List<Point>(inside.Count+1);var b=new List<Point>(inside.Count+1);
                Point prior=inside[inside.Count-1];
                double h=edge.Height(prior);
                foreach(var p in inside){
                    double t=edge.Height(p);
                    if((h>0&&t<0)||(h<0&&t>0)){
                        Point cross=Point.Mix(prior,p,h/(h-t));a.Add(cross);b.Add(cross);
                    }
                    if(t>=0)a.Add(p);
                    if(t<=0)b.Add(p);
                    prior=p;h=t;
                }
                if(a.Count<3){dst.Add(patch);return;}
                if(b.Count>=3)remainder.Add(b);
                inside=a;
            }
            if(Measure(inside)<1e-10){dst.Add(patch);return;}
            dst.AddRange(remainder);
        }
        sealed class Vertices {
            public List<V> p,n;
            List<Vector4> tangents;
            List<Color> color;
            bool packed;
            Dictionary<int,List<Vector4>> uv=new Dictionary<int,List<Vector4>>();
            public Vertices(Mesh m){
                p=new List<V>(m.vertices);
                if(m.HasVertexAttribute(VertexAttribute.Normal))n=new List<V>(m.normals);
                if(m.HasVertexAttribute(VertexAttribute.Tangent))tangents=new List<Vector4>(m.tangents);
                if(m.HasVertexAttribute(VertexAttribute.Color)){
                    packed=m.GetVertexAttributeFormat(VertexAttribute.Color)==VertexAttributeFormat.UNorm8;
                    color=new List<Color>(m.colors);
                }
                for(int j=0;j<8;j++){
                    if(!m.HasVertexAttribute(VertexAttribute.TexCoord0+j))continue;
                    var data=new List<Vector4>();m.GetUVs(j,data);uv.Add(j,data);
                }
            }
            public int Corner(Point q,int a,int b,int c){
                if(Math.Abs(q.x)<1e-10&&Math.Abs(q.y)<1e-10)return a;
                if(Math.Abs(1-q.x)<1e-10&&Math.Abs(q.y)<1e-10)return b;
                if(Math.Abs(q.x)<1e-10&&Math.Abs(1-q.y)<1e-10)return c;
                float u=(float)q.x,v=(float)q.y;
                float w=1-u-v;
                int index=p.Count;
                p.Add(p[a]+(p[b]-p[a])*u+(p[c]-p[a])*v);
                if(n!=null){
                    var normal=n[a]*w+n[b]*u+n[c]*v;
                    n.Add(normal.sqrMagnitude>1e-9f?normal.normalized:n[a]);
                }
                if(tangents!=null){
                    var t=tangents[a]*w+tangents[b]*u+tangents[c]*v;
                    V axis=new V(t.x,t.y,t.z);
                    if(n!=null)axis=V.ProjectOnPlane(axis,n[index]);
                    if(axis.sqrMagnitude<1e-9f)axis=tangents[a];
                    axis.Normalize();
                    tangents.Add(new Vector4(axis.x,axis.y,axis.z,t.w>=0?1:-1));
                }
                if(color!=null)color.Add(color[a]*w+color[b]*u+color[c]*v);
                foreach(var data in uv.Values)data.Add(data[a]*w+data[b]*u+data[c]*v);
                return index;
            }
            public void Put(Mesh m,Mesh old){
                if(p.Count>=65535)m.indexFormat=IndexFormat.UInt32;
                m.SetVertices(p);
                if(n!=null)m.SetNormals(n);
                if(tangents!=null)m.SetTangents(tangents);
                if(color!=null){
                    if(packed)m.SetColors(color.Select(x=>(Color32)x).ToList());
                    else m.SetColors(color);
                }
                foreach(var e in uv){
                    switch(old.GetVertexAttributeDimension(VertexAttribute.TexCoord0+e.Key)){
                        case 2:m.SetUVs(e.Key,e.Value.Select(x=>(Vector2)x).ToList());break;
                        case 3:m.SetUVs(e.Key,e.Value.Select(x=>(V)x).ToList());break;
                        case 4:m.SetUVs(e.Key,e.Value);break;
                        default:throw new Exception("Unexpected UV width "+old.name);
                    }
                }
            }
        }
        Mesh Variant(Piece p){
            var m=p.m;var frame=p.f.transform.localToWorldMatrix;
            var v=new Vertices(m);
            var result=new List<int>[m.subMeshCount];
            int changed=0;
            for(int s=0;s<m.subMeshCount;s++){
                var indices=m.GetTriangles(s);var dst=result[s]=new List<int>(indices.Length);
                if(!p.trim.TryGetValue(s,out var mask)){dst.AddRange(indices);continue;}
                for(int k=0;k<indices.Length;k+=3){
                    int a=indices[k],b=indices[k+1],c=indices[k+2];
                    if(!mask.TryGetValue(k/3,out var cuts)){
                        dst.Add(a);dst.Add(b);dst.Add(c);continue;
                    }
                    var o=frame.MultiplyPoint3x4(v.p[a]);
                    var dx=frame.MultiplyPoint3x4(v.p[b])-o;var dy=frame.MultiplyPoint3x4(v.p[c])-o;
                    var cross=V.Cross(dx,dy);float area=cross.magnitude*.5f;
                    V normal=cross/(area*2);
                    var start=new List<Point>{new Point(0,0),new Point(1,0),new Point(0,1)};
                    var polygons=new List<List<Point>>{start};
                    foreach(int other in cuts.OrderByDescending(i=>faces[i].area).ThenBy(i=>i)){
                        ref Face g=ref faces[other];
                        V n=V.Dot(normal,V.Cross(g.b-g.a,g.c-g.a))>=0?normal:-normal;
                        var edges=new[]{new Cut(g.a,g.b,o,dx,dy,n),new Cut(g.b,g.c,o,dx,dy,n),new Cut(g.c,g.a,o,dx,dy,n)};
                        var next=new List<List<Point>>();
                        foreach(var poly in polygons)Difference(poly,edges,next);
                        polygons=next;
                        if(polygons.Count==0)break;
                        if(polygons.Count>3000)throw new Exception("Complex joint "+p.f.name);
                    }
                    if(polygons.Count==1&&polygons[0]==start){dst.Add(a);dst.Add(b);dst.Add(c);continue;}
                    if(polygons.Sum(Measure)>1.000001)throw new Exception("Overlapping cuts "+p.f.name);
                    int before=dst.Count;
                    foreach(var poly in polygons){
                        if(Measure(poly)*area<1e-8)continue;
                        int head=-1,prev=-1;
                        for(int j=2;j<poly.Count;j++){
                            if(Point.Cross(poly[0],poly[j-1],poly[j])*area<1e-8){prev=-1;continue;}
                            if(head<0)head=v.Corner(poly[0],a,b,c);
                            if(prev<0)prev=v.Corner(poly[j-1],a,b,c);
                            int tail=v.Corner(poly[j],a,b,c);
                            // Very small fragments can collapse after conversion
                            // back from world space to a float mesh at the horizon.
                            var areaVector=V.Cross(v.p[prev]-v.p[head],v.p[tail]-v.p[head]);
                            if(areaVector.sqrMagnitude>1.02e-16f){
                                dst.Add(head);dst.Add(prev);dst.Add(tail);
                            }
                            prev=tail;
                        }
                    }
                    if(dst.Count==before)dropped++;
                    else quads+=(dst.Count-before)/3-1;
                    changed++;
                }
            }
            if(changed==0)return null;
            changes+=changed;
            added+=v.p.Count-m.vertexCount;
            var copy=O.Instantiate(m);
            copy.name=m.name+Mark+p.key;
            v.Put(copy,m);
            copy.subMeshCount=m.subMeshCount;
            for(int s=0;s<result.Length;s++)copy.SetTriangles(result[s],s,false);
            copy.bounds=m.bounds;
            return copy;
        }
        public int Run(){
            Read();
            if(faces.Length==0)throw new Exception("No geometry");
            Build(0,order.Length);Walk(0,0);
            Debug.Log("JOINTS candidates="+overlaps+" close="+loose);
            var output=new Dictionary<MeshFilter,Mesh>();
            foreach(var p in parts.Where(p=>p.trim.Count>0)){
                var copy=Variant(p);
                if(copy)output.Add(p.f,copy);
            }
            Debug.Log("JOINTS variants="+output.Count+" affected="+changes+" eliminated="+dropped+" splitExtra="+quads+" newCorners="+added);
            if(output.Count==0)return 0;
            int bank=0,cost=0;
            if(!AssetDatabase.IsValidFolder(Folder)){
                int i=Folder.LastIndexOf('/');
                AssetDatabase.CreateFolder(Folder.Substring(0,i),Folder.Substring(i+1));
            }
            if(Directory.GetFiles(Folder,"Course*.asset").Length!=0)
                throw new Exception("Existing bake. Use ApplyBaked in the matching original scene.");
            AssetDatabase.StartAssetEditing();
            try{
                Mesh root=null;
                foreach(var p in output){
                    var copy=p.Value;
                    if(!root||cost+copy.vertexCount>62000){
                        root=copy;cost=0;
                        AssetDatabase.CreateAsset(copy,Folder+"/Course"+(bank++).ToString("D3")+Mark+Key(p.Key)+".asset");
                    }else AssetDatabase.AddObjectToAsset(copy,root);
                    cost+=copy.vertexCount;
                }
            }finally{AssetDatabase.StopAssetEditing();}
            AssetDatabase.SaveAssets();
            foreach(var p in output){
                if(!AssetDatabase.Contains(p.Value))throw new Exception("Variant not saved "+p.Key.name);
                Bind(p.Key,p.Value);
            }
            return output.Count;
        }
    }

    // Call only on an uncut source scene. Physical subassemblies that
    // subsequently change need their source geometry re-audited.
    public static int Bake(){
        var sc=Active();
        int created=new Scanner().Run();
        if(created>0)EditorSceneManager.MarkSceneDirty(sc);
        return created;
    }
}
