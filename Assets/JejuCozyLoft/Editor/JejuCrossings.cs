using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using JejuCozyLoft;
using Trim=JejuWaterfront.Trim;
using O=UnityEngine.Object;
using static UnityEngine.Mathf;

// Geometry, contact and environmental reflections for the view from the promenade.
public static class JejuCrossings{
 const string F="Assets/JejuCozyLoft/GuestFixtures/";
 static readonly Vector3 Up=Vector3.up;
 static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
 static Color32 Tint(int c,byte tag=10)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,tag);
 static void Mark(O o)=>EditorUtility.SetDirty(o);
 static void Vessel(Transform ship,bool freight,Material finish){
    var mf=ship.GetComponent<MeshFilter>();
    var mr=ship.GetComponent<MeshRenderer>();
    var source=mf.sharedMesh;
    var colors=new Dictionary<string,Color32>{
        {"LinerHull",Tint(freight?0x334653:0x273b4c,20)},{"LinerDeck",Tint(0xe2ddc9,40)},
        {"LinerCabinGlass",Tint(0x243a44,60)},{"LinerFunnel",Tint(freight?0xa35236:0xb04431,80)},
        {"Sage",Tint(0x697d74,80)},{"CourtyardSlate",Tint(0x566b77,80)}
    };
    var parts=new Trim();var current=mr.sharedMaterials;
    var vertices=source.vertices;
    for(int sub=0;sub<source.subMeshCount;sub++){
        var col=colors[current[sub].name];
        var indices=source.GetTriangles(sub);
        for(int k=0;k<indices.Length;k+=3){
            var a=vertices[indices[k]];var b=vertices[indices[k+1]];var c=vertices[indices[k+2]];
            Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
            foreach(var p in new[]{a,b,c}){
                parts.ix.Add(parts.v.Count);parts.v.Add(p);parts.n.Add(normal);parts.paint.Add(col);parts.uv.Add(new Vector2(p.x,p.y));
            }
        }
    }
    var bone=Tint(0xdfdbc9,40);var navy=Tint(0x263643);var deck=Tint(0x77827f);
    var orange=Tint(0xc3572e);var glass=Tint(0x36515b,60);
    void Rail(Vector3 a,Vector3 b,float height,int count){
        parts.Beam(a+Up*height,b+Up*height,Up,.044f,.049f,bone);
        for(int k=0;k<=count;k++){
            var p=Vector3.Lerp(a,b,k/(float)count);
            parts.Beam(p,p+Up*height,Vector3.right,.042f,.042f,bone);
        }
    }
    if(!freight){
        foreach(int side in new[]{-1,1}){
            Rail(P(-7.4f,4.047f,side*1.63f),P(5.62f,4.047f,side*1.63f),.31f,11);
            for(int j=0;j<2;j++){
                float x=-6.6f+j*2.8f;float z=side*2.098f;
                parts.Beam(P(x-.97f,3.07f,z),P(x+.97f,3.07f,z),Up,.466f,.405f,orange,.139f);
                foreach(int s in new[]{-1,1})parts.Beam(P(x+s*.77f,3.32f,z-.245f),P(x+s*.77f,3.32f,z+.246f),Up,.087f,.076f,bone);
            }
            parts.Beam(P(-12.3f,1.521f,side*2.105f),P(11.23f,1.521f,side*2.105f),Up,.06f,.08f,navy);
        }
        parts.Beam(P(4.13f,4.293f,0),P(6.74f,4.293f,0),Up,2.71f,.434f,bone);
        parts.Beam(P(4.68f,4.729f,0),P(6.85f,4.729f,0),Up,2.81f,.438f,glass);
        parts.Beam(P(4.51f,5.012f,0),P(7.014f,5.012f,0),Up,3.001f,.136f,bone);
        parts.Stud(P(3.21f,4.03f,0),P(3.21f,6.43f,0),.091f,.041f,navy);
        parts.Beam(P(3.21f,5.889f,-.98f),P(3.21f,5.889f,.98f),Up,.082f,.081f,deck);
        parts.Stud(P(.682f,4.01f,0),P(.682f,4.927f,0),.144f,.18f,bone);
        parts.Stud(P(.682f,4.903f,0),P(.682f,5.39f,0),.393f,.223f,bone,12);
        parts.Beam(P(-4.412f,5.007f,0),P(-1.578f,5.007f,0),Up,1.558f,.152f,bone);
    }else{
        foreach(float side in new[]{-1,1}){
            Rail(P(-13.36f,1.207f,side*2.117f),P(8.92f,1.217f,side*2.28f),.371f,15);
            Rail(P(8.92f,1.217f,side*2.28f),P(12.27f,1.245f,side*1.526f),.366f,3);
            parts.Beam(P(-12.42f,3.087f,side*1.921f),P(-8.864f,3.087f,side*1.921f),Up,.321f,.10f,bone);
            parts.Beam(P(-11,3.435f,side*1.914f),P(-9.36f,3.435f,side*1.914f),Up,.413f,.41f,orange,.11f);
        }
        parts.Stud(P(11.01f,1.161f,0),P(11.01f,4.594f,0),.108f,.041f,bone);
        parts.Beam(P(11.01f,3.744f,-1.02f),P(11.01f,3.744f,1.02f),Up,.07f,.072f,bone);
        parts.Stud(P(-12.18f,4.505f,.57f),P(-12.18f,4.868f,.57f),.26f,.251f,navy);
    }
    mf.sharedMesh=parts.Bake(freight?"Coastal freighter":"Island express");
    mr.sharedMaterials=new[]{finish};mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    Mark(mf);Mark(mr);
    ship.localScale=Vector3.one;ship.gameObject.SetActive(false);Mark(ship);Mark(ship.gameObject);
 }
 // Subdivide only where the eye sees wave silhouettes and the hull waterlines.
 // Keep the original corners and lightmap islands for the static environment mesh.
 static Mesh Swell(MeshFilter mf){
    var original=mf.sharedMesh;var corners=original.vertices;var idx=original.triangles;
    var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var uv2=new List<Vector2>();
    var tri=new List<int>();var previous=original.uv;var baked=original.uv2;
    if(idx.Length!=1886*3||corners.Length!=previous.Length)throw new Exception("Sea grid changed");
    // Model import can reorder triangles for the post-transform vertex cache.
    // Reconstruct the complete XZ lattice, never infer quads from adjacent triangles.
    var xAxis=corners.Select(p=>p.x).Distinct().OrderBy(t=>t).ToArray();
    var zAxis=corners.Select(p=>p.z).Distinct().OrderBy(t=>t).ToArray();
    if(xAxis.Length!=42||zAxis.Length!=24||corners.Length!=1008)throw new Exception("New sea profile");
    var cells=corners.Select((p,i)=>(p,i)).ToDictionary(d=>(d.p.x,d.p.z),d=>d.i);
    List<(int index,float t)> Subdivide(float[] line,bool across){
        var cuts=new List<(int,float)>();
        for(int k=0;k<line.Length-1;k++){
            float c=(line[k]+line[k+1])*.5f;
            int parts=across?(Abs(c)<33?8:Abs(c)<76?4:2):(c> -64?10:c> -99?5:3);
            for(int j=0;j<parts;j++)cuts.Add((k,j/(float)parts));
        }
        cuts.Add((line.Length-2,1));
        return cuts;
    }
    var xs=Subdivide(xAxis,true);
    var zs=Subdivide(zAxis,false);
    Vector2 Sample(Vector2[] p,int a,int b,int c,int d,float x,float z)=>Vector2.Lerp(Vector2.Lerp(p[a],p[b],x),Vector2.Lerp(p[c],p[d],x),z);
    int stride=xs.Count;
    foreach(var (j,t) in zs)foreach(var (i,u) in xs){
        int a=cells[(xAxis[i],zAxis[j])],b=cells[(xAxis[i+1],zAxis[j])];
        int c=cells[(xAxis[i],zAxis[j+1])],d=cells[(xAxis[i+1],zAxis[j+1])];
        v.Add(Vector3.Lerp(Vector3.Lerp(corners[a],corners[b],u),Vector3.Lerp(corners[c],corners[d],u),t));
        n.Add(Vector3.up);uv.Add(Sample(previous,a,b,c,d,u,t));
        if(baked.Length==corners.Length)uv2.Add(Sample(baked,a,b,c,d,u,t));
        int k=v.Count-1;
        if(k>=stride&&k%stride!=0)tri.AddRange(new[]{k-stride-1,k-1,k-stride,k-stride,k-1,k});
    }
    // Enter the inlet behind the western headland. Preserve the original lattice including
    // the near hull samples and add a continuous strip up to the dry side of the embankment.
    int last=v.Count-stride;
    if(Abs(v[last].z+36)>.003f)throw new Exception("Unexpected landward grid edge");
    for(int row=1;row<=7;row++)for(int col=0;col<stride;col++){
        int orig=last+col;
        float along=row*2f;
        v.Add(v[orig]+Vector3.forward*along);n.Add(Vector3.up);
        uv.Add(uv[orig]+(uv[orig]-uv[orig-stride])*(along/(v[orig].z-v[orig-stride].z)));
        if(baked.Length==corners.Length)uv2.Add(uv2[orig]);
        int k=v.Count-1;
        if(col>0)tri.AddRange(new[]{k-stride-1,k-1,k-stride,k-stride,k-1,k});
    }
    double surface=0;
    for(int i=0;i<tri.Count;i+=3){
        var a=v[tri[i]];var b=v[tri[i+1]];var c=v[tri[i+2]];
        float area=Vector3.Cross(b-a,c-a).y*.5f;
        if(area<=0)throw new Exception("Water winding");
        surface+=area;
    }
    if(System.Math.Abs(surface-330.0*198.0)>.1)throw new Exception("Missing water: "+surface);
    Debug.Log("WATER AREA "+surface+" m2 / 65340 m2");
    var mesh=new Mesh{name="Surface wave grid"};
    if(v.Count>=65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);if(uv2.Count==v.Count)mesh.SetUVs(1,uv2);mesh.SetTriangles(tri,0);
    var outer=mesh.bounds;outer.Expand(P(0,.64f,0));mesh.bounds=outer;
    Debug.Log("TIDAL SURFACE "+tri.Count/3+" faces on "+v.Count+" points");
    return IslandDrive.Save(mesh,F+mesh.name+".asset");
 }


 // Height and vegetation coverage. Sample the actual headland from both eyes
 // without a camera texture or a reflected scene render.
 static Texture2D Skyline(){
    const int W=1024,H=512;
    var pixels=new byte[W*H*2];
    var picks=new[]{"Oreum_Left","Oreum_Right","Oreum_FarLeft","Jeju_Offshore_Islet",
        "Basalt benches","Wave cut shelves","Woodland_Coastal windbreak","Woodland_Oreum_Left","Woodland_Oreum_FarLeft","Woodland_Oreum_Right",
        "Jeju_Breakwater","HarborCapAndApproach"};
    foreach(var id in picks){
        var mf=GameObject.Find(id).GetComponent<MeshFilter>();
        var mesh=mf.sharedMesh;
        var p=mesh.vertices.Select(v=>mf.transform.TransformPoint(v)).Select(w=>P((w.x+176)*W/352f-.5f,(w.y+6.8f)*8,(w.z+193)*H/176f-.5f)).ToArray();
        var tri=mesh.triangles;
        bool tree=id.StartsWith("Woodland_");
        void Point(int x,int z,float h){
            if(x<0||x>=W||z<0||z>=H||h<=0)return;
            int k=(z*W+x)*2;
            int y=Clamp(RoundToInt(h),1,255);
            if(pixels[k]<y){
                pixels[k]=(byte)y;pixels[k+1]=(byte)(tree?247:id.StartsWith("Oreum_")?125:21);
            }
        }
        // Foliage uses standing cutout cards. Include their crown footprints.
        if(tree)foreach(var a in p){
            int u=RoundToInt(a.x),v=RoundToInt(a.z);
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)if(i*i+j*j<7)Point(u+i,v+j,a.y-.44f*(i*i+j*j));
        }
        for(int t=0;t<tri.Length;t+=3){
            Vector3 a=p[tri[t]],b=p[tri[t+1]],c=p[tri[t+2]];
            Vector3 d=b-a,e=c-a;
            float det=d.x*e.z-d.z*e.x;
            if(Abs(det)<.00001f)continue;
            int left=CeilToInt(Min(a.x,Min(b.x,c.x))),right=FloorToInt(Max(a.x,Max(b.x,c.x)));
            int back=CeilToInt(Min(a.z,Min(b.z,c.z))),front=FloorToInt(Max(a.z,Max(b.z,c.z)));
            for(int z=back;z<=front;z++)for(int x=left;x<=right;x++){
                float u=((x-a.x)*e.z-(z-a.z)*e.x)/det;
                float v=((z-a.z)*d.x-(x-a.x)*d.z)/det;
                if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                Point(x,z,a.y+u*d.y+v*e.y);
            }
        }
    }
    var tex=new Texture2D(W,H,TextureFormat.RG16,true,true){name="Oreum reflection heights",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
    tex.SetPixelData(pixels,0);tex.Apply(true,false);
    return IslandDrive.Save(tex,F+tex.name+".asset");
 }
 static void Offshore(Transform root,JejuTimeWeatherController weather){
    var fit=new Trim();
    var safety=Tint(0xca872b);var rail=Tint(0xdab96f);var wet=Tint(0x394343);var steel=Tint(0x778282);
    foreach(var id in new[]{1,2}){
        var basePos=GameObject.Find("Jeju_WindTowerBase_"+id).transform.position;
        Vector3 at=P(basePos.x,-6.8f,basePos.z);
        fit.Stud(at-Up*.36f,at+Up*.49f,1.712f,1.505f,wet,20);
        fit.Stud(at+Up*.463f,at+Up*.821f,1.432f,1.389f,safety,20);
        fit.Stud(at+Up*3.193f,at+Up*3.49f,1.943f,1.997f,steel,20);
        for(int j=0;j<14;j++){
            Vector3 Outer(int k,float h)=>at+P(Cos(k*PI/7)*1.91f,h,Sin(k*PI/7)*1.91f);
            fit.Stud(Outer(j,3.48f),Outer(j,4.31f),.033f,.033f,rail,5);
            fit.Beam(Outer(j,4.31f),Outer(j+1,4.31f),Up,.063f,.06f,rail);
            if(j%2==0)fit.Stud(Outer(j,3.18f)+(at-Outer(j,0))*.349f,Outer(j,3.49f),.128f,.073f,wet,5);
        }
        for(int side=-1;side<=1;side+=2){
            var foot=at+P(.32f*side,0,1.624f);
            fit.Stud(foot+Up*.676f,foot+Up*3.48f,.072f,.072f,safety,6);
        }
        for(int k=0;k<8;k++){
            var rung=at+P(-.32f,.82f+k*.327f,1.65f);
            fit.Beam(rung,rung+P(.64f,0,0),Up,.059f,.053f,rail);
        }
    }
    var metal=GameObject.Find("Walkway fittings").GetComponent<MeshRenderer>().sharedMaterial;
    var frame=IslandDrive.Model("Offshore landing decks",root,fit.Bake("Tower service access"),metal);
    frame.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
 }
 public static void Fit(){
    var s=SceneManager.GetActiveScene();
    if(s.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new Exception("Open the island");
    var wax=O.FindObjectOfType<JejuTimeWeatherController>();
    if(wax.channelSurface)return;
    var sea=GameObject.Find("Jeju_Sea_Far");
    var mat=sea.GetComponent<MeshRenderer>().sharedMaterial;
    if(!mat.HasProperty("_Passage")||!mat.HasProperty("_Relief")||!mat.GetTexture("_ReefDistance"))throw new Exception("Headland water expected");
    var copy=new Material(mat){name="Strait water"};copy.SetTexture("_Relief",Skyline());
    var wet=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"Inlet foam contour.asset");
    if(!wet)throw new Exception("Complete the tidal margins before fitting the shipping channel");
    copy.SetTexture("_ReefDistance",wet);
    wax.channelSurface=IslandDrive.Save(copy,F+"Strait water.mat");
    wax.channelShips=IslandDrive.Save(new Material(Shader.Find("Jeju/Channel crossing")){name="Sea crossing enamel"},F+"Sea crossing enamel.mat");
    wax.outdoorWeatherMaterials=wax.outdoorWeatherMaterials.Select(m=>m==mat?wax.channelSurface:m).Append(wax.channelShips).Distinct().ToArray();
    var water=sea.GetComponent<MeshFilter>();
    water.sharedMesh=Swell(water);
    var mr=sea.GetComponent<MeshRenderer>();
    mr.sharedMaterial=wax.channelSurface;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    Mark(mr);Mark(water);
    Vessel(wax.cruiseLiner,false,wax.channelShips);
    Vessel(wax.cargoCoaster,true,wax.channelShips);
    Offshore(GameObject.Find("Harbour rest stops").transform,wax);
    UdonSharpEditorUtility.CopyProxyToUdon(wax);Mark(wax);Mark(UdonSharpEditorUtility.GetBackingUdonBehaviour(wax));
    EditorSceneManager.MarkSceneDirty(s);
 }
}
