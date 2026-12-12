using System.Collections.Generic;
using System.Linq;
using JejuCozyLoft;
using UnityEngine;
using UnityEditor;

// Both shores use the same lane cross section, local compact and travel clock.
public static class IslandDrive
{
    public static T Save<T>(T data,string path) where T:UnityEngine.Object
    {
        var asset=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!asset){AssetDatabase.CreateAsset(data,path);return data;}
        EditorUtility.CopySerialized(data,asset);EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);UnityEngine.Object.DestroyImmediate(data);
        return asset;
    }
    public static Transform Model(string id,Transform parent,Mesh mesh,Material mat)
    {
        var go=new GameObject(id);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        return go.transform;
    }
    public static Vector3[] Even(Vector3[] q,out float length)
    {
        float[] d=new float[q.Length];
        for(int i=1;i<d.Length;i++)d[i]=d[i-1]+Vector3.Distance(q[i-1],q[i]);
        length=d.Last();
        int count=Mathf.CeilToInt(length/.68f);
        var line=new Vector3[count+1];
        int k=1;
        for(int i=0;i<=count;i++)
        {
            float u=length*i/count;
            while(k<d.Length-1 && d[k]<u)k++;
            line[i]=Vector3.Lerp(q[k-1],q[k],Mathf.InverseLerp(d[k-1],d[k],u));
        }
        return line;
    }
    public static Vector3 Inland(Vector3[] p,int j)
    {
        return Vector3.Cross(p[Mathf.Min(j+1,p.Length-1)]-p[Mathf.Max(0,j-1)],Vector3.up).normalized;
    }
    // Distance from the centre line to the seaward parapet. The return bends
    // taper to fit between the older cottages, leaving a wide walk by the pier.
    public static float OuterEdge(Vector3 point,bool offshore)
    {
        return offshore ? 6.12f : Mathf.Lerp(6.25f,3.75f,
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(18,28,Mathf.Abs(point.x))));
    }
    public const float Kerb=2.28f;
    static Mesh Compact(Mesh original)
    {
        var mesh=UnityEngine.Object.Instantiate(original);
        mesh.name="Coastal compact";
        var colors=new[]{new Color(.036f,.039f,.04f,.04f),new Color(1,1,1,1),new Color(.032f,.051f,.067f,.28f),
            new Color(.34f,.36f,.38f,.12f),new Color(.52f,.026f,.012f,.7f),new Color(.74f,.73f,.58f,.5f)};
        var v=mesh.vertices;var c=new Color[v.Length];var uv=new Vector2[v.Length];
        var tris=new List<int>();
        for(int m=0;m<mesh.subMeshCount;m++)
        {
            var idx=mesh.GetTriangles(m);tris.AddRange(idx);
            foreach(int i in idx)
            {
                var p=v[i];
                var d=new Vector2(p.y-.292f,Mathf.Abs(p.z)-1.198f);
                if((m==0||m==3) && d.magnitude<.305f && Mathf.Abs(p.x)>.618f)
                    uv[i].x=Mathf.Sign(p.z)*1.198f;
                c[i]=m==5 && p.y<.49f ? new Color(.75f,.73f,.68f,.1f):colors[m];
            }
        }
        mesh.subMeshCount=1;mesh.SetTriangles(tris,0);mesh.colors=c;mesh.uv2=uv;
        return mesh;
    }
    // A solid sloping wave parapet with a projecting light concrete cap.
    // The observer sees the coping and sky first, then the near water when standing.
    static Mesh Breakwater(Vector3[] p,bool offshore)
    {
        var v=new List<Vector3>();var col=new List<Color>();var tri=new List<int>();
        // Duplicate adjacent corners to preserve the hard arrises and the separate cap.
        float[] x={-.18f,.045f,.045f,.04f,.04f,.48f,.48f,.505f,.505f,.62f};
        float[] y={-2.31f,.786f,.786f,.868f,.868f,.868f,.868f,.786f,.786f,.02f};
        float[] layer={.18f,.18f,.30f,.30f,.30f,.30f,.30f,.30f,.18f,.18f};
        for(int j=0;j<p.Length;j++)
        {
            Vector3 side=Inland(p,j);
            var front=p[j]-side*OuterEdge(p[j],offshore);
            for(int k=0;k<x.Length;k++)
            {
                int i=v.Count;
                v.Add(front+side*x[k]+Vector3.up*y[k]);
                col.Add(new Color(Mathf.Clamp01((y[k]-.08f)/.71f),layer[k],1,k<=1?0:1));
                if(j>0 && k%2==1 && (offshore ? Mathf.Abs(p[j].x+53)>4 : Mathf.Abs(p[j].x)<27)){
                    int b=i-x.Length;
                    tri.AddRange(new[]{b-1,b,i,i,i-1,b-1});
                }
            }
        }
        var mesh=new Mesh{name="Hamdeok concrete sea wall"};
        mesh.SetVertices(v);mesh.SetColors(col);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();return mesh;
    }
    public static void Build(JejuTimeWeatherController wx,Transform parent,string folder,Mesh source,Vector3[] axis,bool distant)
    {
        var p=Even(axis,out _);
        var east=new Vector3[p.Length];var west=new Vector3[p.Length];
        var v=new List<Vector3>();var col=new List<Color>();var tri=new List<int>();
        var grey=new Color(0,.62f,0);
        var brick=new Color(0,.81f,0);
        var span=new[]{0f,0f,-Kerb,-Kerb,-Kerb,Kerb,Kerb,Kerb,3.08f,3.08f};
        float[] rise={-2.3f,.086f,.086f,0,0,0,0,.07f,.07f,-1.25f};
        for(int j=0;j<p.Length;j++)
        {
            var left=Inland(p,j);
            span[0]=span[1]=-OuterEdge(p[j],distant);
            east[j]=p[j]-left*1.11f+Vector3.up*.013f;
            west[p.Length-1-j]=p[j]+left*1.11f+Vector3.up*.013f;
            for(int k=0;k<span.Length;k++)
            {
                int i=v.Count;
                v.Add(p[j]+left*span[k]+Vector3.up*rise[k]);
                col.Add(k==4?Color.black:k==5?Color.red:k==1?new Color(1,1,0):k==2?new Color(0,1,0):k==7||k==8?brick:grey);
                if(j>0 && k>0 && k!=4 && k!=6)
                {
                    int b=i-span.Length;
                    tri.AddRange(new[]{b-1,b,i,i,b-1+span.Length,b-1});
                }
            }
        }
        var deck=new Mesh{name="Samyang promenade"};
        deck.SetVertices(v);deck.SetColors(col);deck.SetTriangles(tri,0);deck.RecalculateNormals();
        Material Finish(string shader,string name,Color paint)
        {
            var mat=new Material(Shader.Find(shader)){name=name};
            mat.SetFloat("_Distant",distant?1:0);
            if(mat.HasProperty("_Color"))mat.color=paint;
            return Save(mat,folder+name+".mat");
        }
        wx.coastalRoad=Finish("Jeju/Shore Lane","Samyang asphalt",Color.white);
        var road=Model("Gamsu coastal road",parent,Save(deck,folder+"Samyang promenade.asset"),wx.coastalRoad);
        if(!distant)road.gameObject.AddComponent<MeshCollider>().sharedMesh=road.GetComponent<MeshFilter>().sharedMesh;
        var wave=Model("Hamdeok wave parapet",parent,Save(Breakwater(p,distant),folder+"Hamdeok parapet.asset"),wx.coastalRoad);
        if(!distant)wave.gameObject.AddComponent<MeshCollider>().sharedMesh=wave.GetComponent<MeshFilter>().sharedMesh;
        var body=Save(Compact(source),folder+"Coastal compact.asset");
        wx.eastBody=Finish("Jeju/Coastal Travel","Sea ivory",new Color(.89f,.86f,.77f));
        wx.westBody=Finish("Jeju/Coastal Travel","Volcanic blue",new Color(.33f,.475f,.56f));
        wx.eastCompact=Model("Beachbound compact",parent,body,wx.eastBody);
        wx.westCompact=Model("Villagebound compact",parent,body,wx.westBody);
        wx.eastTrace=Even(east,out wx.eastMetres);
        wx.westTrace=Even(west,out wx.westMetres);
        wx.eastCompact.gameObject.SetActive(false);wx.westCompact.gameObject.SetActive(false);
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(wx.coastalRoad).Distinct().ToArray();
        Debug.Log("ISLAND drive "+wx.eastMetres+" / "+wx.westMetres+" metres, "+body.vertexCount+" verts");
    }
}
