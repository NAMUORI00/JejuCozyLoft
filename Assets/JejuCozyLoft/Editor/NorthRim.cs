using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using JejuCozyLoft;
using O=UnityEngine.Object;

// One survey faces two viewing axes. Preserve the triangulation under each
// settlement. Spend the extra samples on the actual skyline and crater lip.
public sealed class NorthRim
{
    const string Art="Assets/JejuCozyLoft/";
    const string Output=Art+"GuestFixtures/";
    const string Surface="Inland_Hallasan";
    const float Forward=1f;
    const float Distance=182f;
    const float Lateral=12f;
    const float Top=46.45f;
    const int W=1280,H=896;
    const float Step=26.25f;
    const float Scale=18835f/(Step*Distance);
    const float Width=.912f;
    byte[] field;
    List<Vector3> source;
    List<Vector2> uv;
    List<Color> tint;
    List<int> indices=new List<int>();
    Dictionary<ulong,int> splits=new Dictionary<ulong,int>();
    bool marine;
    static float Ease(float a,float b,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
    static Vector2 Chart(Vector3 p)=>new Vector2(p.x*Forward-Lateral,p.z*Forward-Distance);
    float Weight(Vector3 p,Vector2 tex)
    {
        var q=Chart(p);
        if(marine)
            return Ease(162f,210f,tex.x)*Ease(316f,262f,Mathf.Abs(q.x))*Ease(254f,177f,q.y);
        return Ease(93f,121f,p.z)*Ease(140,116,Mathf.Abs(p.x))*Ease(265,221,p.z);
    }
    float Height(int x,int y){
        int k=(y*W+x)*2;
        return (field[k]+256*field[k+1])*.1f;
    }
    float Sample(Vector3 p)
    {
        var q=Chart(p)*Scale;
        q.x=Mathf.Clamp(q.x*Width+(W-1)*.5f,0,W-1.002f);
        q.y=Mathf.Clamp(q.y+(H-1)*.5f,0,H-1.002f);
        int x=(int)q.x,y=(int)q.y;
        float a=Mathf.Lerp(Height(x,y),Height(x+1,y),q.x-x);
        float b=Mathf.Lerp(Height(x,y+1),Height(x+1,y+1),q.x-x);
        return Mathf.Lerp(a,b,q.y-y)*Top/1931f;
    }
    float Ratio(int a,int b)
    {
        var mid=(source[a]+source[b])*.5f;
        var tex=(uv[a]+uv[b])*.5f;
        if(Weight(mid,tex)<.022f)return 0;
        var delta=source[a]-source[b];
        float r=Chart(mid).magnitude/Distance;
        float aim=Distance*(.00292f+.0151f*Ease(.026f,.185f,r)+.034f*Ease(.21f,.59f,r));
        return (delta.x*delta.x+delta.z*delta.z)/(aim*aim);
    }
    int Middle(int a,int b)
    {
        ulong k=((ulong)(uint)Mathf.Min(a,b)<<32)|(uint)Mathf.Max(a,b);
        if(splits.TryGetValue(k,out int index))return index;
        index=source.Count;splits[k]=index;
        source.Add(.5f*(source[a]+source[b]));
        uv.Add(.5f*(uv[a]+uv[b]));
        if(tint.Count>0)tint.Add(.5f*(tint[a]+tint[b]));
        return index;
    }
    void Face(int a,int b,int c,int depth=0)
    {
        if(depth>17)throw new InvalidOperationException("Irregular survey face");
        float ab=Ratio(a,b),bc=Ratio(b,c),ca=Ratio(c,a);
        if(ab<=1 && bc<=1 && ca<=1){indices.Add(a);indices.Add(b);indices.Add(c);return;}
        if(bc>ab&&bc>=ca){int old=a;a=b;b=c;c=old;}
        else if(ca>ab&&ca>bc){int old=a;a=c;c=b;b=old;}
        int m=Middle(a,b);
        Face(a,m,c,depth+1);Face(m,b,c,depth+1);
    }

    Mesh Raised(Mesh original)
    {
        if(original.subMeshCount!=1)throw new InvalidOperationException("Mountain chart");
        source=original.vertices.ToList();uv=original.uv.ToList();tint=original.colors.ToList();
        if(uv.Count!=source.Count)throw new InvalidOperationException("Elevation coordinates");
        var tris=original.triangles;
        for(int i=0;i<tris.Length;i+=3)Face(tris[i],tris[i+1],tris[i+2]);
        Vector3[] v=source.ToArray();
        int changed=0,held=0;
        for(int i=0;i<source.Count;i++){
            var q=source[i];
            float blend=Weight(q,uv[i]);
            if(blend<=0){held++;continue;}
            q.y=Mathf.Lerp(q.y,Sample(q),blend);
            v[i]=q;changed++;
            if(marine)uv[i]=new Vector2(uv[i].x,q.y);
        }
        var m=new Mesh{name="Upland and crater rim"};
        if(v.Length>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices=v;m.SetUVs(0,uv);if(tint.Count>0)m.SetColors(tint);
        m.SetTriangles(indices,0);m.RecalculateNormals();
        var normals=m.normals;var before=original.normals;
        var grouped=new Dictionary<Vector3,Vector3>();
        for(int i=0;i<v.Length;i++){
            if(i<before.Length&&Weight(v[i],uv[i])<.002f){normals[i]=before[i];continue;}
            if(grouped.TryGetValue(v[i],out var sum)) grouped[v[i]]=sum+normals[i];
            else grouped.Add(v[i],normals[i]);
        }
        for(int i=0;i<v.Length;i++)if(grouped.TryGetValue(v[i],out var sum)&&sum.sqrMagnitude>.02f)normals[i]=sum.normalized;
        m.normals=normals;m.RecalculateBounds();
        var high=v.OrderByDescending(point=>point.y).First();
        Debug.Log("UPLAND SURVEY top="+high.ToString("F2")+" changed="+changed+" unaltered="+held+" control="+source.Count+" triangles="+indices.Count/3);
        if(high.y<Top*.97f || high.y>Top*1.02f || Chart(high).magnitude>Distance*.06f || indices.Count>3*127000)
            throw new Exception("Survey peak "+high);
        return m;
    }
    void TreesOnSlope(Mesh range)
    {
        var grove=GameObject.Find("InlandGardenTrees").GetComponent<MeshFilter>();
        var d=O.Instantiate(grove.sharedMesh);d.name="Forest on the north face";
        var leaves=d.vertices;
        if(leaves.Length%8!=0)throw new InvalidOperationException("Windbreak groups");
        var sample=new GameObject("Upland survey sampler");
        int moved=0;
        try{
            var land=sample.AddComponent<MeshCollider>();land.sharedMesh=range;
            Physics.SyncTransforms();
            for(int j=0;j<leaves.Length;j+=8){
                var root=Vector3.zero;float foot=500;
                for(int k=0;k<8;k++){
                    var w=grove.transform.TransformPoint(leaves[j+k]);root+=w*.125f;foot=Mathf.Min(foot,w.y);
                }
                if(root.z<91f)continue;
                if(!land.Raycast(new Ray(new Vector3(root.x,76,root.z),Vector3.down),out var h,105))throw new Exception("Tree anchor "+root);
                float shrink=1-.708f*Ease(87f,148f,root.z);
                float lift=h.point.y-.11f;
                for(int k=0;k<8;k++){
                    var w=grove.transform.TransformPoint(leaves[j+k]);w=Vector3.Lerp(new Vector3(root.x,foot,root.z),w,shrink);
                    w.y+=lift-foot;
                    leaves[j+k]=grove.transform.InverseTransformPoint(w);
                }
                moved++;
            }
        }finally{O.DestroyImmediate(sample);}
        d.vertices=leaves;d.RecalculateBounds();
        grove.sharedMesh=IslandDrive.Save(d,Output+d.name+".asset");EditorUtility.SetDirty(grove);
        Debug.Log("UPLAND ANCHORS "+moved+" evergreen clusters");
    }

    public static void Fit()
    {
        var s=SceneManager.GetActiveScene();
        if (s.path!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new InvalidOperationException("Island landscape");
        var wx=O.FindObjectOfType<JejuTimeWeatherController>();
        if(wx.ridgeTop)return;
        var r=GameObject.Find(Surface).GetComponent<MeshRenderer>();
        var f=r.GetComponent<MeshFilter>();
        var survey=new NorthRim{marine=Forward<0,field=AssetDatabase.LoadAssetAtPath<TextAsset>(Art+"Editor/SummitSurvey.bytes").bytes};
        if(survey.field.Length!=W*H*6)throw new Exception("Incomplete terrain sample");
        var m=survey.Raised(f.sharedMesh);
        if(!survey.marine)survey.TreesOnSlope(m);
        var col=r.GetComponent<MeshCollider>();
        bool solid=col&&col.sharedMesh==f.sharedMesh;
        f.sharedMesh=IslandDrive.Save(m,Output+"Upland and crater rim.asset");EditorUtility.SetDirty(f);
        if(solid){col.sharedMesh=f.sharedMesh;EditorUtility.SetDirty(col);}
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,true,true){name="Northern watershed",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=3};
        tex.SetPixelData<byte>(survey.field,0,W*H*2);
        tex.Apply(true,false);
        EditorUtility.CompressTexture(tex,TextureFormat.BC7,TextureCompressionQuality.Normal);
        tex.Apply(false,true);
        tex=IslandDrive.Save(tex,Output+"Northern watershed.asset");
        var mat=new Material(r.sharedMaterial){name="Air over the caldera"};
        if(!mat.HasProperty("_Survey") || ShaderUtil.ShaderHasError(mat.shader))throw new Exception("Relief shader");
        mat.SetTexture("_Survey",tex);
        float u=Forward*Scale*Width/W, z=Forward*Scale/H;
        mat.SetVector("_LandChart",new Vector4(u,z,.5f-Lateral*Scale*Width/W,.5f-Distance*Scale/H));
        mat.SetVector("_AlpineLight",new Vector4(.34f,.67f,-.62f,1));
        mat.SetVector("_RidgeClimate",new Vector4(survey.marine?1f:0f,0f,.15f,.87f));
        mat.SetVector("_CrownCycle",new Vector4(0,1,0,0));
        mat.SetVector("_RidgeWater",Vector4.zero);
        if(!survey.marine&&wx.seasonalHills){
            var trees=wx.seasonalHills;
            if(!trees.HasProperty("_Survey")||ShaderUtil.ShaderHasError(trees.shader))throw new Exception("Woodland projection");
            var output=new Material(trees){name="Forests below the rim"};
            output.SetTexture("_Survey",tex);
            foreach(var key in new[]{"_LandChart","_AlpineLight","_RidgeClimate","_CrownCycle","_RidgeWater"})
                output.SetVector(key,mat.GetVector(key));
            var season=IslandDrive.Save(output,Output+"Forests below the rim.mat");
            foreach(var tr in O.FindObjectsOfType<MeshRenderer>(true))if(tr.sharedMaterials.Contains(trees)){
                tr.sharedMaterials=tr.sharedMaterials.Select(t=>t==trees?season:t).ToArray();
                EditorUtility.SetDirty(tr);
            }
            wx.seasonalHills=season;
            wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Concat(new[]{season}).Distinct().ToArray();
        }
        r.sharedMaterial=IslandDrive.Save(mat,Output+"Air over the caldera.mat");EditorUtility.SetDirty(r);
        wx.ridgeTop=r.sharedMaterial;
        if(!survey.marine)wx.summitMaterial=wx.ridgeTop;
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Concat(new[]{wx.ridgeTop}).Distinct().ToArray();
        UdonSharpEditorUtility.CopyProxyToUdon(wx);
        EditorUtility.SetDirty(wx);EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(wx));
        EditorSceneManager.MarkSceneDirty(s);
    }
}
