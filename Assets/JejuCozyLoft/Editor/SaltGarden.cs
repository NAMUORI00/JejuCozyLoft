using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using O=UnityEngine.Object;

// Fit to the finished terrain triangles. The world contains only meshes and
// the two existing seasonal materials, with no new scripts running in play.
public static class SaltGarden
{
    const string Folder="Assets/JejuCozyLoft/GuestFixtures/";
    const string Name="Sandwort and shore asters";
    const string Reeds="Set back marram";
    static Vector3 U=>Vector3.up;
    static Vector3 Radial(float a)=>new Vector3(Cos(a),0,Sin(a));
    static bool Old(MeshRenderer r)=>r.name.StartsWith("CC0_PhotoFlower_")||r.name.StartsWith("CC0_PhotoGrass_");
    static MeshFilter Filter(string name)=>GameObject.Find(name).GetComponent<MeshFilter>();

    sealed class Patch
    {
        struct Plane{
            public Vector3 p,q,r;public float inv;
            public float Height(Vector3 x){
                var d=x-p;
                float u=(d.x*r.z-d.z*r.x)*inv,v=(q.x*d.z-q.z*d.x)*inv;
                return Min(u,Min(v,1-u-v))<-.00007f?-999:p.y+q.y*u+r.y*v;
            }
        }
        readonly Dictionary<int,List<Plane>> tiles=new Dictionary<int,List<Plane>>();
        int Key(int x,int z)=>x+z*4096;
        public void Add(MeshFilter f){
            var v=f.sharedMesh.vertices;var ix=f.sharedMesh.triangles;
            var tr=f.transform.localToWorldMatrix;
            for(int j=0;j<v.Length;j++)v[j]=tr.MultiplyPoint3x4(v[j]);
            for(int t=0;t<ix.Length;t+=3){
                var a=v[ix[t]];var b=v[ix[t+1]];var c=v[ix[t+2]];
                var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
                if(lo.z>2||hi.z< -45||lo.x>42||hi.x< -42||lo.y>1.1f)continue;
                var d=b-a;var e=c-a;
                float det=d.x*e.z-d.z*e.x;if(Abs(det)<.000003f)continue;
                var face=new Plane{p=a,q=d,r=e,inv=1f/det};
                for(int z=FloorToInt(lo.z);z<=FloorToInt(hi.z);z++)
                for(int x=FloorToInt(lo.x);x<=FloorToInt(hi.x);x++){
                    int i=Key(x,z);
                    if(!tiles.TryGetValue(i,out var set)){set=new List<Plane>();tiles[i]=set;}
                    set.Add(face);
                }
            }
        }
        public float At(Vector3 p){
            if(!tiles.TryGetValue(Key(FloorToInt(p.x),FloorToInt(p.z)),out var tile))return -999;
            float h=-999;
            foreach(var face in tile)h=Max(h,face.Height(p));
            return h;
        }
    }

    sealed class Bank
    {
        readonly Patch terrain=new Patch(),hard=new Patch();
        readonly List<Vector3> v=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<Vector2> tex=new List<Vector2>(),vein=new List<Vector2>();
        readonly List<int> tris=new List<int>();
        readonly System.Random rng=new System.Random(73027);
        readonly List<Vector3> plants=new List<Vector3>();
        float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
        int aster,grass;
        public Bank(){
            terrain.Add(Filter("Jeju_Hillside_Terrain"));
            var lots=new HashSet<string>(new[]{"CoastalParkingAprons","CoastalShopWalks","Seolchon lanes",
                "Gamsu coastal road","Basalt verges and lamps","HarborLaybys","Jeju_Olle_CobbleLane",
                "Village_AlleyStoneWalls","BondedDoldam","Vista_Kit_JejuBasalt","Quay masonry and shutters",
                "Bay crossover","Hamdeok wave parapet","Vista_ShopKit_JejuBasalt"});
            foreach(var f in O.FindObjectsOfType<MeshFilter>()){
                if(!f.sharedMesh||!(lots.Contains(f.name)||f.name.Contains("_Plinth")||f.name.Contains("_FloorSlab")))continue;
                var m=f.GetComponent<Renderer>();
                if(m&&m.enabled)hard.Add(f);
            }
        }
        bool Clear(Vector3 root,float radius){
            if(hard.At(root)>root.y-.045f)return false;
            for(int k=0;k<6;k++){
                var p=root+Radial(k*1.04719755f)*radius;
                if(hard.At(p)>root.y-.067f||Abs(terrain.At(p)-root.y)>.139f)return false;
            }
            return true;
        }
        int V(Vector3 p,Color c,float w,float part,float phase,float across=0,float along=0){
            int i=v.Count;v.Add(p);c.a=phase;colors.Add(c);
            tex.Add(new Vector2(part,w));vein.Add(new Vector2(across,along));return i;
        }
        void T(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
        void Leaf(Vector3 p,Vector3 d,float reach,float rise,float width,float bend,Color tone,float flex){
            var side=Vector3.Cross(U,d);
            float seed=R(.04f,.94f),roll=R(-.45f,.45f);
            int root=V(p,tone*.44f,flex,2.17f,seed,0,0);
            for(int j=1;j<4;j++){
                float t=.25f*j;
                float w=width*(j==3?.66f:1);
                var middle=p+d*(reach*t*t)+U*(rise*t+bend*t*(1-t))+side*(roll*t*t*reach*.52f);
                var axis=(side+U*(roll*t)).normalized;
                int lo=V(middle-axis*w,tone*(.51f+.38f*t),flex+t*.48f,2.17f,seed,-1,t);
                V(middle+U*w*.47f,tone*(.71f+.47f*t),flex+t*.48f,2.17f,seed,0,t);
                V(middle+axis*w,tone*(.54f+.51f*t),flex+t*.48f,2.17f,seed,1,t);
                if(j==1){T(root,lo,lo+1);T(root,lo+1,lo+2);}
                else for(int x=0;x<2;x++){T(lo+x-3,lo+x,lo+x+1);T(lo+x-3,lo+x+1,lo+x-2);}
            }
            int tip=V(p+d*reach+U*rise+side*(roll*reach*.52f),tone*1.07f,flex+.48f,2.17f,seed,0,1);
            T(tip-3,tip,tip-2);T(tip-2,tip,tip-1);
        }
        void Stem(Vector3 p,Vector3 q,Color tint){
            for(int j=0;j<3;j++){
                var a=Radial(j*2.0944f)*.0035f;
                var b=Radial((j+1)*2.0944f)*.0035f;
                int k=V(p+a,tint*.64f,0,2.54f,0);
                V(p+b,tint*.74f,0,2.54f,0);
                V(q+b*.68f,tint,.83f,2.54f,0);
                V(q+a*.68f,tint,.83f,2.54f,0);
                T(k,k+1,k+2);T(k,k+2,k+3);
            }
        }
        void Flower(Vector3 p,Vector3 d,Color tone){
            var up=(U+R(.25f,.88f)*d).normalized;
            var x=Vector3.Cross(up,d).normalized;var y=Vector3.Cross(x,up);
            float r=R(.024f,.041f),seed=R(.015f,.88f),az=R(-1,1);
            int n=V(p,new Color(.73f,.38f,.045f),.83f,3,seed);
            const int edges=24;
            for(int j=0;j<edges;j++){
                float a=az+2*PI*j/edges;
                float f=j%3==0?.286f:R(.84f,1.02f);
                var petal=x*Cos(a)+y*Sin(a);
                var q=p+r*(petal*f+up*(f*.19f+R(-.038f,.088f)));
                V(q,tone*(.94f+.17f*petal.y),.83f,3+f,seed,f*Cos(a),f*Sin(a));
                T(n,n+1+j,n+1+(j+1)%edges);
            }
        }
        public Mesh Grow(MeshRenderer[] source){
            foreach(var r in source){
                bool blooms=r.name.StartsWith("CC0_PhotoFlower_");
                var t=r.transform;
                int quota=blooms?7:15,remaining=quota;
                float phase=R(0,6.28f);
                for(int attempt=0;attempt<4*quota && remaining>0;attempt++){
                    float reach=blooms?.118f:.155f;
                    float x=R(-1,1),z=R(-1,1);
                    if(blooms && x*x+z*z>1)continue;
                    var p=t.TransformPoint(new Vector3(x*(blooms?1.03f:3.54f),0,z*(blooms?.611f:.332f)));
                    float y=terrain.At(p);if(y< -7||Abs(y-p.y)>.81f)continue;
                    p.y=y;
                    if(!Clear(p,reach)||plants.Any(q=>(p-q).sqrMagnitude<.029f))continue;
                    plants.Add(p);p.y-=.029f;
                    remaining--;
                    var tint=Color.Lerp(new Color(.043f,.097f,.028f),new Color(.161f,.214f,.067f),R(0,1));
                    float length=R(.72f,1.11f);
                    int leaves=blooms?5:7;
                    for(int j=0;j<leaves;j++){
                        var d=Radial(phase+2.39996f*j+R(-.18f,.18f)+attempt);
                        float lean=R(.26f,1);
                        Leaf(p,d,lean*reach*length,length*(.281f-.161f*lean),
                             R(.0091f,.016f),R(.045f,.201f),tint*R(.72f,1.08f),0);
                    }
                    if(!blooms){grass++;continue;}
                    var petal=Color.Lerp(new Color(.184f,.265f,.527f),new Color(.449f,.259f,.526f),R(.05f,.94f));
                    if(aster%5==3)petal=new Color(.692f,.628f,.446f);
                    int stalks=aster%3==0?3:2;
                    for(int k=0;k<stalks;k++){
                        var d=Radial(phase+attempt*1.481f+2.39f*k);
                        var q=p+U*(length*R(.254f,.374f))+d*R(.044f,.103f);
                        Stem(p,q,tint);
                        for(int j=1;j<3;j++){
                            float fraction=.229f*j;
                            Leaf(Vector3.Lerp(p,q,fraction),Radial(phase+2.39996f*(k*3+j)),.073f,.061f,.012f,.033f,tint*1.16f,.83f*fraction);
                        }
                        Flower(q,d,petal*R(.91f,1.043f));
                    }
                    aster++;
                }
            }
            if(grass<68||aster<17||v.Count>=60000)
                throw new InvalidOperationException("Check shore plants "+grass+" "+aster+" "+v.Count);
            var mesh=new Mesh{name=Name};
            mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.SetUVs(0,tex);mesh.SetUVs(1,vein);
            mesh.SetColors(colors);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var b=mesh.bounds;b.Expand(.05f);mesh.bounds=b;
            Debug.Log("BANK_BLOOMS flowers="+aster+" clumps="+grass+" vertices="+v.Count+" triangles="+tris.Count/3);
            return IslandDrive.Save(mesh,Folder+Name+".asset");
        }

        // A tuft is several cards sharing at least one point. Remove a complete
        // tuft or pull its tips back towards the root. Never cut off the blades.
        public Mesh ClearPavement(MeshFilter reeds){
            var src=reeds.sharedMesh;
            if(src.subMeshCount!=1||src.vertexCount!=25789)throw new InvalidOperationException("Expected marram strip");
            var pos=src.vertices;var ix=src.triangles;
            int[] parent=Enumerable.Range(0,pos.Length).ToArray();
            int Find(int k){while(parent[k]!=k){parent[k]=parent[parent[k]];k=parent[k];}return k;}
            var first=new Dictionary<Vector3Int,int>();
            for(int i=0;i<pos.Length;i++){
                var pt=Vector3Int.RoundToInt(pos[i]*25000);
                if(first.TryGetValue(pt,out int j))parent[i]=j;else first[pt]=i;
            }
            for(int i=0;i<ix.Length;i+=3){
                int a=Find(ix[i]);parent[Find(ix[i+1])]=a;parent[Find(ix[i+2])]=a;
            }
            var skip=new HashSet<int>();
            int tucked=0;
            foreach(var group in ix.Distinct().GroupBy(Find)){
                var ids=group.ToArray();
                var b=new Bounds(pos[ids[0]],Vector3.zero);
                foreach(int i in ids)b.Encapsulate(pos[i]);
                var root=b.center;root.y=b.min.y;
                var centre=reeds.transform.TransformPoint(root);
                if(centre.z>-.7f||centre.z< -39)continue;
                if(hard.At(centre)>centre.y-.03f){skip.Add(group.Key);continue;}
                bool Free(float factor){
                    foreach(int i in ids){
                        var q=reeds.transform.TransformPoint(Vector3.Lerp(root,pos[i],factor));
                        if(hard.At(q)>centre.y-.081f)return false;
                    }
                    return true;
                }
                if(Free(.94f))continue;
                float f=Free(.725f)?.696f:Free(.531f)?.509f:0;
                if(f==0){skip.Add(group.Key);continue;}
                foreach(int i in ids){
                    var q=pos[i]-root;
                    pos[i]=root+new Vector3(q.x*f,q.y*Lerp(.48f,1,f),q.z*f);
                }
                tucked++;
            }
            var copy=O.Instantiate(src);copy.name=Reeds;
            var keep=new List<int>();
            for(int i=0;i<ix.Length;i+=3){
                if(skip.Contains(Find(ix[i])))continue;
                keep.Add(ix[i]);keep.Add(ix[i+1]);keep.Add(ix[i+2]);
            }
            if(keep.Count<ix.Length*.6f)throw new InvalidOperationException("Check wall face coverage "+keep.Count+"/"+ix.Length);
            copy.vertices=pos;copy.SetTriangles(keep,0);copy.RecalculateBounds();
            Debug.Log("BANK_REEDS set back="+tucked+" clear="+skip.Count+" removed triangles="+(ix.Length-keep.Count)/3);
            return IslandDrive.Save(copy,Folder+Reeds+".asset");
        }
    }

    [MenuItem("Jeju/Loft/Seed the slopes along the footway")]
    public static void Fit(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity"||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open the loft");
        if(GameObject.Find(Name))return;
        var source=O.FindObjectsOfType<MeshRenderer>().Where(r=>r.enabled&&Old(r)).OrderBy(r=>r.name,StringComparer.Ordinal).ToArray();
        if(source.Length!=23)throw new InvalidOperationException("Expected 23 sets of cards, got "+source.Length);
        var bed=Filter("SeawardHydrangeas");
        var bank=new Bank();
        var reeds=Filter("Jeju_Reed_Cards");
        if(reeds.GetComponent<Collider>())throw new InvalidOperationException("Reed collider");
        var grass=bank.ClearPavement(reeds);
        var flowers=bank.Grow(source);
        var part=IslandDrive.Model(Name,bed.transform.parent,flowers,bed.GetComponent<Renderer>().sharedMaterial);
        var renderer=part.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        reeds.sharedMesh=grass;EditorUtility.SetDirty(reeds);
        foreach(var r in source){
            r.enabled=false;EditorUtility.SetDirty(r);
            if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }
}
