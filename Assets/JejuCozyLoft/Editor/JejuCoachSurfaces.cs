using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using O=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    // Keep the immutable joined imports as sources. Store only the meshes
    // used here and retain their GUIDs when the fit is repeated.
    static Mesh RefitMesh(Mesh mesh,string label)
    {
        mesh.name=label;
        var path=F+label+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!old) { AssetDatabase.CreateAsset(mesh,path);return mesh; }
        if(old!=mesh){EditorUtility.CopySerialized(mesh,old);O.DestroyImmediate(mesh);}
        Record(old);
        return old;
    }

    static void BindRefit(MeshFilter mf,Mesh mesh)
    {
        var previous=mf.sharedMesh;
        mf.sharedMesh=mesh;
        Record(mf);
        foreach(var c in mf.GetComponents<MeshCollider>())
            if(c.sharedMesh==previous) {c.sharedMesh=mesh;Record(c);}
    }

    // The two halves of this import have consistent winding but opposite
    // normal polarity. Wheels and glass were mirrored on different axes.
    // Check against each vertex fan, preserving hard splits and authored UVs.
    static int CoachNormals(Mesh mesh)
    {
        var p=mesh.vertices;
        var n=mesh.normals;
        var t=mesh.tangents;
        var average=new Vector3[p.Length];
        var groups=new Dictionary<(int,int,int),HashSet<int>>();
        var triangles=mesh.triangles;
        for(int i=0;i<triangles.Length;i+=3)
        {
            int a=triangles[i], b=triangles[i+1], c=triangles[i+2];
            var f=Vector3.Cross(p[b]-p[a],p[c]-p[a]);
            float len=f.magnitude;
            if(len<1e-10f)continue;
            f/=len;
            average[a]+=f*Vector3.Angle(p[b]-p[a],p[c]-p[a]);
            average[b]+=f*Vector3.Angle(p[c]-p[b],p[a]-p[b]);
            average[c]+=f*Vector3.Angle(p[a]-p[c],p[b]-p[c]);
        }
        int flipped=0;
        for(int i=0;i<n.Length;i++)
        {
            if(average[i].sqrMagnitude<1e-10f) continue;
            var f=average[i].normalized;
            if(Vector3.Dot(f,n[i])<0)
            {
                n[i]=-n[i];
                if(t.Length==n.Length)t[i].w=-t[i].w;
                flipped++;
            }
            if(Vector3.Dot(f,n[i])<.44f)n[i]=f;
        }
        for(int m=0;m<mesh.subMeshCount;m++)
        foreach(int i in mesh.GetTriangles(m))
        {
            if(Math.Abs(p[i].x)>.00005f)continue;
            var key=(m,Mathf.RoundToInt(p[i].y*20000),Mathf.RoundToInt(p[i].z*20000));
            if(!groups.TryGetValue(key,out var group))groups[key]=group=new HashSet<int>();
            group.Add(i);
        }
        var before=(Vector3[])n.Clone();
        foreach(var group in groups.Values)
        foreach(int i in group)
        {
            var sum=Vector3.zero;
            foreach(int k in group)if(Vector3.Dot(before[k],before[i])>.92f)sum+=before[k];
            if(sum.sqrMagnitude>.1f)n[i]=sum.normalized;
            if(t.Length!=n.Length) continue;
            var x=Vector3.ProjectOnPlane(t[i],n[i]).normalized;
            if(x.sqrMagnitude>.1f)t[i]=new Vector4(x.x,x.y,x.z,t[i].w);
        }
        mesh.normals=n;
        if(t.Length==n.Length)mesh.tangents=t;
        return flipped;
    }
    // Use two compact rows on the short plates. They are cut into the same
    // ink mesh as the trim, without a region label or a runtime canvas.
    static void ShortPlate(Mesh mesh,string code)
    {
        var v=mesh.vertices.ToList();var n=mesh.normals.ToList();
        var t=mesh.tangents.ToList();var uv=mesh.uv.ToList();
        var indices=Enumerable.Range(0,mesh.subMeshCount).Select(i=>mesh.GetTriangles(i).ToList()).ToArray();
        foreach(int side in new[]{-1,1})
        {
            var origin=side<0?V(-.00116f,.77594f,-1.63589f):V(-.00116f,.41501f,1.78412f);
            var front=side<0?V(0,.0732f,-.99732f):Vector3.forward;
            var x=-Vector3.right*side;
            var up=Vector3.Cross(x,front);
            void Line(float x1,float y1,float x2,float y2,float width,int slot=2)
            {
                Vector3 a=origin+x*x1+up*y1+front*.0016f;
                Vector3 b=origin+x*x2+up*y2+front*.0016f;
                Vector3 w=Vector3.Cross(b-a,front).normalized*(width*.5f);
                int start=v.Count;
                v.Add(a-w);v.Add(a+w);v.Add(b+w);v.Add(b-w);
                for(int i=0;i<4;i++){n.Add(front);uv.Add(Vector2.zero);t.Add(new Vector4(x.x,0,0,-1));}
                indices[slot].AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            void Number(char ch,float x0,float y0,float h)
            {
                int bits=new[]{63,6,91,79,102,109,125,7,127,111}[ch-'0'];
                float w=h*.277f,hh=h*.5f,r=h*.152f;
                void Bar(int b,float x1,float y1,float x2,float y2)
                {
                    if((bits&(1<<b))==0)return;
                    Line(x0+x1,y0+y1,x0+x2,y0+y2,r);
                }
                Bar(0,-w,hh,w,hh);Bar(1,w,hh,w,0);Bar(2,w,0,w,-hh);
                Bar(3,-w,-hh,w,-hh);Bar(4,-w,-hh,-w,0);Bar(5,-w,0,-w,hh);Bar(6,-w,0,w,0);
            }
            Number(code[0],-.041f,.030f,.033f);Number(code[1],-.011f,.030f,.033f);
            Line(.014f,.044f,.014f,.02f,.0053f);Line(.0115f,.02f,.032f,.02f,.0053f);
            Line(.040f,.048f,.040f,.012f,.0053f);Line(.040f,.030f,.052f,.030f,.0053f);
            for(int i=0;i<4;i++)Number(code[2+i],(i-1.5f)*.047f,-.026f,.044f);
            foreach(int bolt in new[]{-1,1})Line(.113f*bolt,.036f,.113f*bolt,.045f,.009f,6);
        }
        mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTangents(t);
        for(int k=0;k<indices.Length;k++)mesh.SetTriangles(indices[k],k,false);
        mesh.RecalculateBounds();
    }

    public static void FitParkedPaint()
    {
        foreach(bool home in new[]{true,false})
        {
            var mf=GameObject.Find(home?"HouseSpark2016":"LaneSpark2016").GetComponent<MeshFilter>();
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(F+"Joined/"+(home?
                "Course008_cj_899dcca64e589f816236":"Course010_cj_5f9b614307d128b4848a")+".asset");
            if(!source || source.subMeshCount!=19 || source.vertexCount!=41962)
                throw new InvalidOperationException("Compact source changed");
            var result=O.Instantiate(source);
            int count=CoachNormals(result);
            if(count<17000 || count>25000)throw new InvalidOperationException("Check imported normals "+count);
            ShortPlate(result,home?"385416":"287263");
            BindRefit(mf,RefitMesh(result,home?"Pearl compact":"Dusk compact"));
            Debug.Log("COACH_SURFACE "+mf.name+" corrected "+count);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }
}
}
