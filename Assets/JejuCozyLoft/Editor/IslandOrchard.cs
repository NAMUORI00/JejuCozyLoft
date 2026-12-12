using System.Collections.Generic;
using UnityEngine;
using JejuCozyLoft;

// Species 0 is spreading cherry, 1 is upright ginkgo, 2 is maple.
// Crown clusters are anchored to their own branch tips. Wood remains through leaf fall.
public sealed class IslandOrchard
{
    readonly List<Vector3> v=new List<Vector3>();
    readonly List<Vector2> tex=new List<Vector2>();
    readonly List<Vector3> pivot=new List<Vector3>();
    readonly List<Color> colors=new List<Color>();
    readonly List<int> indices=new List<int>();
    readonly System.Random seed=new System.Random(18734);
    readonly bool distant;
    // On the near headland, the whole crown is still readable from the promenade.
    public bool coastalSprays;
    float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)seed.NextDouble());
    Vector3 Dir(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    public IslandOrchard(bool offshore){distant=offshore;}
    void Point(Vector3 p,Vector3 center,Color tint)
    {v.Add(p);tex.Add(Vector2.zero);pivot.Add(center);colors.Add(tint);}
    void Stem(Vector3 a,Vector3 b,float radius)
    {
        int start=v.Count,n=distant?3:5;
        Vector3 dir=(b-a).normalized,side=Vector3.Cross(dir,Vector3.right).normalized,along=Vector3.Cross(dir,side);
        for(int i=0;i<n;i++){
            float angle=i*Mathf.PI*2/n;
            var r=(Mathf.Cos(angle)*along+Mathf.Sin(angle)*side)*radius;
            var bark=new Color(.098f,.064f,.043f,0);
            Point(a+r,a,bark);Point(b+r*.57f,b,bark);
            int j=start+i*2,k=start+(i+1)%n*2;
            indices.AddRange(new[]{j,j+1,k,k,j+1,k+1});
        }
    }
    void Cluster(Vector3 c,float radius,int species)
    {
        float width=Rand(.73f,1.19f)*radius,depth=Rand(.76f,1.21f)*radius;
        float h=radius*(species==1?1.14f:species==0?.66f:.84f);
        var tint=new Color((species+.5f)/3f,Rand(.05f,.98f),Rand(.45f,1),Rand(.047f,.993f));
        if(distant&&coastalSprays)
        {
            float spin=Rand(0,6.283f);
            for(int j=0;j<3;j++){
                var axis=Dir(spin+j*1.0472f);
                var cross=Vector3.Cross(axis,Vector3.up);
                float r=radius*Rand(1.17f,1.57f);
                var spread=axis*r;
                var stem=Vector3.up*radius*Rand(1.39f,2.11f)+cross*radius*Rand(-.65f,.65f);
                var startAt=c-Vector3.up*radius*.483f;
                int n=v.Count;
                foreach(int k in new[]{0,1,2,3}){
                    bool top=k>1,right=k==1||k==2;
                    var p=startAt+(top?stem:Vector3.zero)+(right?1f:-1f)*spread*(top?1f:.79f);
                    Point(p,c,tint);
                    tex[tex.Count-1]=new Vector2(right?3:2,top?1:0);
                }
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            return;
        }
        if(!distant)
        {
            // Three inclined sprays meet at the end of an actual twig. Their alpha is
            // sampled from the original botanical atlas, including its secondary stems.
            float azimuth=Rand(0,6.28f);
            for(int j=0;j<3;j++){
                float a=azimuth+j*2.094395f;
                Vector3 outwards=Dir(a);
                Vector3 side=Dir(a+1.571f)*radius*Rand(.84f,1.25f);
                Vector3 stem=outwards*radius*Rand(.85f,1.68f)+Vector3.up*h*Rand(.81f,1.85f);
                int n=v.Count;
                for(int z=0;z<2;z++)for(int k=0;k<3;k++){
                    Vector3 p=c+stem*(z-.21f)+side*(k-1)+outwards*(k==1?.18f:0)*radius;
                    Point(p,c,tint);
                    tex[tex.Count-1]=new Vector2(.5f*k,z);
                }
                indices.AddRange(new[]{n,n+1,n+3,n+3,n+1,n+4,n+1,n+2,n+4,n+4,n+2,n+5});
            }
            width*=.52f; depth*=.48f; h*=.57f;
        }
        int sides=distant?5:4;
        int start=v.Count;
        float baseA=Rand(0,6.28f);
        for(int y=0;y<3;y++)for(int i=0;i<sides;i++){
            float a=baseA+(i+y*.28f)*Mathf.PI*2/sides;
            float r=Rand(.76f,1.14f)*(y==1?1f:y==2?.51f:.64f);
            var p=c+new Vector3(width*Mathf.Cos(a)*r,h*(.64f*(y-1)+Rand(-.13f,.13f)),depth*Mathf.Sin(a)*r);
            Point(p,c,tint);tex[tex.Count-1]=new Vector2(-1,-1);
            int j=start+y*sides+i,k=start+y*sides+(i+1)%sides;
            if(y>0)indices.AddRange(new[]{j-sides,j,k,j-sides,k,k-sides});
        }
        for(int i=1;i<sides-1;i++){
            int k=start+2*sides;indices.AddRange(new[]{start,start+i,start+i+1,k,k+i+1,k+i});
        }
    }
    public void Tree(Vector3 foot,float height,int species)
    {
        var up=Vector3.up*height;
        var lean=Dir(Rand(0,6.28f))*Rand(.023f,.064f)*height;
        var crotch=foot+.31f*up+lean*.37f;
        Stem(foot-up*.026f,crotch,height*.024f);
        var top=foot+.83f*up+lean;
        Stem(crotch,top,height*.016f);
        float turn=Rand(0,6.28f);
        int count=distant?7:13;
        for(int j=0;j<count;j++)
        {
            float f=(float)j/count;
            var origin=Vector3.Lerp(crotch,top,.94f*f);
            float a=turn+j*2.39996f+Rand(-.18f,.18f);
            float reach=species==1?Mathf.Lerp(.224f,.065f,f):species==0?Mathf.Lerp(.385f,.156f,f):Mathf.Lerp(.308f,.129f,f);
            var outer=Dir(a)*height*reach*Rand(.76f,1.1f);
            var elbow=origin+.57f*outer+up*Rand(.018f,.104f);
            var end=origin+outer+up*Rand(.112f,.208f);
            Stem(origin,elbow,height*.009f);Stem(elbow,end,height*.0058f);
            for(int n=0;n<(distant?2:4);n++)
            {
                Vector3 start=Vector3.Lerp(elbow,end,.32f+n*.19f);
                Vector3 tip=start+Dir(a+(n%2==0?1:-1)*Rand(.38f,1.6f))*height*Rand(.045f,.101f)+up*Rand(.036f,.11f);
                Stem(start,tip,height*(distant?.0047f:.0026f));
                float r=height*Rand(.081f,.156f)*(species==1?.80f:1f);
                Cluster(tip,distant?r*1.4f:r,species);
                if(!distant){
                    var twig=tip+Dir(a+n*.89f)*r*.79f+up*.027f;
                    Stem(tip,twig,height*.0013f);Cluster(twig,r*.7f,species);
                }
            }
        }
    }
    public Mesh CanopyMesh()
    {
        var mesh=new Mesh{name="Mixed seasonal canopy",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(v);mesh.SetUVs(0,tex);mesh.SetUVs(2,pivot);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        return mesh;
    }
    public void Finish(JejuTimeWeatherController weather,Transform parent,string dir)
    {
        var mesh=CanopyMesh();
        var mat=new Material(Shader.Find("Jeju/Seasonal Branches"));
        mat.SetFloat("_Distant",distant?1:0);
        if(!distant)mat.mainTexture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/JejuCozyLoft/Textures/jeju_tree_leaves_alpha.png");
        weather.seasonalCrown=IslandDrive.Save(mat,dir+"Deciduous.mat");
        var go=IslandDrive.Model("Cherry, ginkgo and maple",parent,IslandDrive.Save(mesh,dir+"Seasonal trees.asset"),weather.seasonalCrown);
        go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Debug.Log("ISLAND seasonal triangles "+indices.Count/3);
    }
}
