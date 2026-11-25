using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool FitLoftTextiles()
    {
        var group=root.Find("LoftPercaleBedding");
        var throwRenderer=T("Loft_KnitThrow").GetComponent<MeshRenderer>();
        if(group&&!throwRenderer.enabled)return false;
        throwRenderer.enabled=false;Record(throwRenderer);
        if(!group)group=New("LoftPercaleBedding",Vector3.zero);
        var weave=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"PercaleWeave.jpg");
        Material Cotton(string name,Color tint){
            var m=Surface(name,tint,.16f);
            m.mainTexture=weave;
            m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/woven_fabric_norm.jpg"));
            m.SetFloat("_BumpScale",.21f);m.EnableKeyword("_NORMALMAP");Record(m);
            return m;
        }
        var sage=Cotton("PercaleSage",new Color(.54f,.61f,.53f));
        var ivory=Cotton("PercaleIvory",new Color(.86f,.83f,.74f));
        var cuff=Cotton("PercaleTurnback",new Color(.67f,.72f,.62f));
        foreach(string source in new[]{"Duvet","PillowNorth","PillowSouth"}){
            var old=T(source).GetComponent<MeshRenderer>();var b=old.bounds;bool cover=source=="Duvet";
            var vertices=new List<Vector3>();var uv=new List<Vector2>();
            var ix=new[]{new List<int>(),new List<int>()};
            int nx=cover?88:42,nz=cover?72:38;
            // A rectangular weave grid follows the rounded outline rather than converging at the centre.
            Vector3 Top(int i,int k){
                float u=i/(float)nx*2-1,v=k/(float)nz*2-1;
                float x=b.center.x+u*b.extents.x*Mathf.Sqrt(1-.12f*Mathf.Pow(Mathf.Abs(v),8));
                float z=b.center.z+v*b.extents.z*Mathf.Sqrt(1-.12f*Mathf.Pow(Mathf.Abs(u),8));
                float margin=Mathf.Max(0,Mathf.Min((1-Mathf.Abs(u))*b.extents.x,(1-Mathf.Abs(v))*b.extents.z));
                float lift=Mathf.Sin(.5f*Mathf.PI*Mathf.Clamp01(margin/(cover?.133f:.086f)));
                if(!cover)lift=Mathf.Pow(Mathf.Max(0,1-Mathf.Pow(u,4)),.46f)*Mathf.Pow(Mathf.Max(0,1-Mathf.Pow(v,4)),.46f);
                float h=b.min.y+b.size.y*(.22f+.75f*lift);
                if(cover){
                    // Small compression lines travel in from the hem and a softer fold runs beneath the turnback.
                    float bend=z+.071f*Mathf.Sin(4.1f*x)+.031f*Mathf.Sin(10*x+1);
                    h+=.0075f*Mathf.Sin(26*bend+2.8f*x)*(1-.61f*lift);
                    h+=.006f*Mathf.Sin(13*x+2*z+.85f*Mathf.Cos(5*z));
                    float width=.235f, seam=Mathf.Abs(Mathf.Repeat(x+.08f*Mathf.Sin(z*.9f),width)-width*.5f);
                    h-=.005f*Mathf.Exp(-seam*seam/.00012f)*lift;
                    h+=.019f*Mathf.Exp(-Mathf.Pow((u-.74f)*11,2));
                }else{
                    h+=.0038f*Mathf.Sin(39*z+8*x)*Mathf.Pow(Mathf.Abs(u),3);
                    h-=.0045f*Mathf.Exp(-Mathf.Pow((margin-.023f)/.006f,2));
                }
                return V(x,h,z);
            }
            for(int i=0;i<=nx;i++)for(int k=0;k<=nz;k++){
                var p=Top(i,k);vertices.Add(p);uv.Add(new Vector2(p.x/.30f,p.z/.30f));
            }
            for(int i=0;i<nx;i++)for(int k=0;k<nz;k++){
                int a=i*(nz+1)+k, next=a+nz+1;
                int sub=cover&&i>=nx*7/8?1:0;
                ix[sub].AddRange(new[]{a,a+1,next,a+1,next+1,next});
            }
            var edge=new List<int>();
            for(int k=0;k<=nz;k++)edge.Add(k);
            for(int i=1;i<=nx;i++)edge.Add(i*(nz+1)+nz);
            for(int k=nz-1;k>=0;k--)edge.Add(nx*(nz+1)+k);
            for(int i=nx-1;i>0;i--)edge.Add(i*(nz+1));
            int start=vertices.Count;
            foreach(var index in edge){var p=vertices[index];p.y=b.min.y+.001f;
                p.x=Mathf.Lerp(p.x,b.center.x,.016f);p.z=Mathf.Lerp(p.z,b.center.z,.016f);
                vertices.Add(p);uv.Add(uv[index]+Vector2.up*.045f);}
            for(int k=0;k<edge.Count;k++){int n=(k+1)%edge.Count;ix[0].AddRange(new[]{edge[k],start+k,edge[n],edge[n],start+k,start+n});}
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=cover?2:1;
            for(int i=0;i<mesh.subMeshCount;i++)mesh.SetTriangles(ix[i],i);
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            var cloth=group.Find(source+"Percale");
            if(!cloth){cloth=New(source+"Percale",Vector3.zero,group);cloth.gameObject.AddComponent<MeshFilter>();cloth.gameObject.AddComponent<MeshRenderer>();}
            var filter=cloth.GetComponent<MeshFilter>();filter.sharedMesh=SaveBlockMesh(mesh,source+"Percale");Record(filter);
            var renderer=cloth.GetComponent<MeshRenderer>();renderer.sharedMaterials=cover?new[]{sage,cuff}:new[]{ivory};Record(renderer);
            old.enabled=false;Record(old);
        }
        return true;
    }
}

}
