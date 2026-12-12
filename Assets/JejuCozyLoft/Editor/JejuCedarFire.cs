using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    public static void FitCedarHearth(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")throw new Exception("Wrong courtyard");
        var f=Object.FindObjectOfType<JejuCourtyardFire>();
        if(!f||!f.embers||!f.flames||!f.glow)throw new Exception("Missing hearth controls");
        if(f.splitLogs)return;
        var body=f.GetComponent<MeshFilter>();
        var sectors=f.GetComponent<MeshRenderer>();
        var src=body.sharedMesh;
        var old=sectors.sharedMaterials;
        var prune=new HashSet<string>{"Mat_WoodDark","SpringTimber","CampChar"};
        var keep=Enumerable.Range(0,old.Length).Where(j=>!prune.Contains(old[j].name)).ToArray();
        if(keep.Length!=3 || src.subMeshCount!=6)throw new Exception("Review the bowl mesh");
        var baseBowl=Object.Instantiate(src);
        baseBowl.name="Hearth stone and steel";
        baseBowl.subMeshCount=keep.Length;
        for(int j=0;j<keep.Length;j++)baseBowl.SetTriangles(src.GetTriangles(keep[j]),j);
        var steel=new Material(Shader.Find("Jeju/Hearth steel")){name="Hearth steel"};
        steel.SetVector("_HearthOrigin",f.transform.position);
        steel.SetTexture("_Pores",AssetDatabase.LoadAssetAtPath<Material>(F+"SpringBasalt.mat").mainTexture);
        f.spunSteel=IslandDrive.Save(steel,F+steel.name+".mat");
        var fill=baseBowl.vertices;
        // Extend each radial paver into the centre, retaining the narrow mortar joints.
        foreach(int ix in src.GetTriangles(Array.FindIndex(old,x=>x.name=="ScannedPavement")).Distinct()){
            Vector3 v=fill[ix];
            if(v.x*v.x+v.z*v.z < .095f)fill[ix]=new Vector3(v.x*.009f,v.y,v.z*.009f);
        }
        baseBowl.vertices=fill;
        sectors.sharedMaterials=keep.Select(ix=>old[ix].name=="CampBlackenedSteel"?f.spunSteel:old[ix]).ToArray();
        body.sharedMesh=IslandDrive.Save(baseBowl,F+baseBowl.name+".asset");
        var log=f.transform.Find("Charred log ends").GetComponent<MeshRenderer>();
        log.enabled=false;Record(log);Record(body);Record(sectors);

        var wood=new Material(Shader.Find("Jeju/Split cedar")){name="Firewood and char"};
        wood.SetTexture("_Wood",old.First(m=>m.name=="Mat_WoodDark").mainTexture);
        wood.SetTexture("_Ash",AssetDatabase.LoadAssetAtPath<Material>(F+"SpringBasalt.mat").mainTexture);
        var sculpt=new ResinWood();
        var logs=sculpt.Wood();
        var frame=IslandDrive.Model("Split cedar",f.transform,IslandDrive.Save(logs,F+logs.name+".asset"),
            IslandDrive.Save(wood,F+"Firewood and char.mat"));
        f.splitLogs=frame.GetComponent<MeshRenderer>();
        var hot=f.embers.GetComponent<MeshFilter>();
        var embers=sculpt.Coals();
        hot.sharedMesh=IslandDrive.Save(embers,F+embers.name+".asset");
        var tongues=f.flames.GetComponent<MeshFilter>();
        var floating=sculpt.Sparks(tongues.sharedMesh);
        tongues.sharedMesh=IslandDrive.Save(floating,F+floating.name+".asset");
        Record(hot);Record(tongues);
        Sync(f);EditorSceneManager.MarkSceneDirty(scene);
    }

    sealed class ResinWood {
        readonly List<Vector3> p=new List<Vector3>();
        readonly List<int> idx=new List<int>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> ink=new List<Color32>();
        readonly System.Random rng=new System.Random(6112);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        Vector3 Ring(float angle,float r,float y)=>new Vector3(r*Cos(angle),y,r*Sin(angle));
        Mesh Finish(string key){
            var m=new Mesh{name=key};
            m.SetVertices(p);m.SetTriangles(idx,0);m.SetUVs(0,uv);m.SetColors(ink);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            p.Clear();uv.Clear();idx.Clear();ink.Clear();
            return m;
        }
        void Sheet(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color32 color,float s0,float s1,float t0,float t1){
            int i=p.Count;
            p.AddRange(new[]{a,b,c,d});
            uv.AddRange(new[]{new Vector2(s0,t0),new Vector2(s1,t0),new Vector2(s1,t1),new Vector2(s0,t1)});
            for(int k=0;k<4;k++)ink.Add(color);
            idx.AddRange(Vector3.Dot(Vector3.Cross(b-a,d-a),n)>0?new[]{i,i+1,i+2,i,i+2,i+3}:new[]{i,i+2,i+1,i,i+3,i+2});
        }
        void Chamfer(Vector3 start,Vector3 end,float thick,int j){
            var axis=(end-start).normalized;
            var across=Vector3.Cross(axis,Vector3.up).normalized;
            var up=Vector3.Cross(across,axis);
            var a=new[]{new Vector2(-.80f,-.68f),new Vector2(.77f,-.64f),new Vector2(1.07f,-.08f),new Vector2(.77f,.63f),new Vector2(.33f,.91f),new Vector2(-.14f,.77f),new Vector2(-.67f,.94f),new Vector2(-.98f,.35f),new Vector2(-1.03f,-.26f)};
            var color=new Color32((byte)(j*47%245),0,0,255);
            Vector3 Ed(int i,float u){
                int s=i%a.Length;
                var centre=Vector3.Lerp(start,end,u);
                var ring=across*a[s].x+up*a[s].y;
                float warp=1+.065f*Sin(s*2.91f+j+u*4)-.114f*u;
                return centre+thick*warp*ring+axis*(.009f*Sin(s*8+j+u*13));
            }
            for(int k=0;k<a.Length;k++){
                for(int t=0;t<4;t++){
                    float s=t*.25f;
                    var q=Ed(k,s);var b=Ed(k+1,s);
                    Sheet(q,b,Ed(k+1,s+.25f),Ed(k,s+.25f),q+b-2*Vector3.Lerp(start,end,s),color,k/9f,(k+1)/9f,s,s+.25f);
                }
                var endTone=new Color32(color.r,(byte)(91+j*11),0,255);
                for(int z=0;z<2;z++){
                    var o=z==0?start:end;
                    var b=Ed(k,z);var c=Ed(k+1,z);
                    Sheet(Vector3.Lerp(o,b,.002f),Vector3.Lerp(o,c,.002f),c,b,z==0?-axis:axis,endTone,k/9f,(k+1)/9f,.01f,1);
                }
            }
        }
        void Coal(Vector3 c,float r,int seed){
            var col=new Color32((byte)(seed*23%242),0,255,255);
            int sides=7;
            Vector3 Tip(int i,int j){
                float offset=2*PI/sides*(i%sides)+seed*.63f;
                float w=(j==0||j==3)?.035f:(j==2?.76f:1);
                return c+Ring(offset,w*r*(1+.16f*Sin(6*offset+seed)),r*((j-1.5f)*.40f+.097f*Sin(offset*3+seed)));
            }
            for(int i=0;i<sides;i++)for(int k=0;k<3;k++){
                var a=Tip(i,k);var b=Tip(i+1,k);
                Sheet(a,b,Tip(i+1,k+1),Tip(i,k+1),a+b-2*c,col,i/7f,(i+1)/7f,k/3f,(k+1)/3f);
            }
        }
        public Mesh Wood(){
            for(int j=0;j<4;j++){
                float h=.191f+(j%2)*.021f;
                float a=.32f+j*1.43f;
                Chamfer(Ring(a,.224f,h),Ring(a+2.71f,.24f,h+.044f),.041f+j*.0016f,j);
            }
            for(int j=0;j<5;j++){
                float a=j*2.396f;
                Chamfer(Ring(a,.227f,.225f),Ring(a+2.74f,.061f,.312f+.013f*(j%3)),.031f+j*.0016f,4+j);
            }
            for(int k=0;k<43;k++){
                float a=2.397f*k,r=.227f*Sqrt((k+.5f)/43f);
                Coal(Ring(a,r,.190f+R(-.012f,.023f)),R(.016f,.035f),k);
            }
            return Finish("Banked cedar");
        }
        public Mesh Coals(){
            for(int k=0;k<29;k++){
                float a=2.391f*k,r=.227f*Sqrt((k+.5f)/29f);
                Coal(Ring(a,r,.373f+R(0,.036f)),R(.009f,.021f),k);
            }
            return Finish("Small hot coals");
        }
        public Mesh Sparks(Mesh src){
            p.AddRange(src.vertices);idx.AddRange(src.triangles);uv.AddRange(src.uv);ink.AddRange(src.colors32);
            for(int n=0;n<12;n++){
                var centre=Ring(n*2.4f,R(.014f,.137f),.524f);
                var col=new Color32((byte)(21*n),0,(byte)(n*91%256),255);
                float r=R(.00124f,.00232f);
                for(int k=0;k<4;k++){
                    float a=k*PI*.5f;
                    var side=Ring(a,r,0);
                    var u=Vector3.up*r*2.41f;
                    var q=Ring(a+PI*.5f,r,0);
                    Sheet(centre-q-u,centre+q-u,centre+q+u,centre-q+u,side,col,.01f,.9f,.01f,.99f);
                }
            }
            var m=Finish("Hearth cinders");
            m.bounds=new Bounds(new Vector3(0,.722f,0),new Vector3(.86f,1.08f,.86f));
            return m;
        }
    }
 }
}

