using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using JejuCozyLoft;

// Shared cross sections. All dimensions and longitudinal texture coordinates are metres.
public sealed class VillageSurface
{
    public const int Lane=0, Main=1, Promenade=2, Town=3, Kerb=4, Alley=5, Gutter=6, Rock=7, Metal=8, Bulb=9, White=10, Stripe=11, TreeBed=12, Brick=13;
    readonly List<Vector3> verts=new List<Vector3>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<Color> tint=new List<Color>();
    readonly List<int> tri=new List<int>();
    public readonly List<Vector3> lamps=new List<Vector3>();
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int kind,float s,float e,float l,float r,float value=1f){
        int i=verts.Count;
        verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
        uv.Add(new Vector2(s,l));uv.Add(new Vector2(s,r));uv.Add(new Vector2(e,r));uv.Add(new Vector2(e,l));
        var col=new Color(kind/16f,0,value,1);
        for(int j=0;j<4;j++)tint.Add(col);
        if(Vector3.Cross(b-a,c-a).y>=0)tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
        else tri.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
    }
    public void Strip(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int kind,float s,float e,float l,float r){
        Quad(a,b,d,c,kind,s,e,l,r);
    }
    public void Curb(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float s,float e,float width,int kind,float curb=.145f){
        // a and c are at the carriageway, b and d are on the property line.
        var edgeA=Vector3.MoveTowards(a,b,curb);
        var edgeB=Vector3.MoveTowards(c,d,curb);
        Strip(a,edgeA,c,edgeB,Kerb,s,e,0,curb);
        Strip(edgeA,b,edgeB,d,kind,s,e,0,width-curb);
        var drop=Vector3.down*.77f;
        Strip(a+drop,a,c+drop,c,Kerb,s,e,0,.77f);
        Strip(b,b+drop,d,d+drop,Rock,s,e,0,.77f);
    }
    public void Block(Vector3 pivot,Vector3 axis,float length,float width,float height,int type,float value=1){
        Vector3 tangent=Vector3.ProjectOnPlane(axis,Vector3.up).normalized;
        var side=Vector3.Cross(tangent,Vector3.up)*(.5f*width);
        var x=tangent*(length*.5f);var top=Vector3.up*height;
        var a=pivot-x-side;var b=pivot-x+side;var c=pivot+x+side;var d=pivot+x-side;
        Quad(a+top,b+top,c+top,d+top,type,0,length,0,width,value);
        Quad(a,d,d+top,a+top,type,0,height,0,length,value);
        Quad(c,b,b+top,c+top,type,0,height,0,length,value);
        Quad(b,a,a+top,b+top,type,0,height,0,width,value);
        Quad(d,c,c+top,d+top,type,0,height,0,width,value);
        if(type==Bulb||type==Metal)Quad(a,d,c,b,type,0,width,0,length,value);
    }
    public void Lamp(Vector3 origin,Vector3 arm,float height){
        var dir=Vector3.ProjectOnPlane(arm,Vector3.up).normalized;
        var tip=origin+Vector3.up*height;
        Block(origin-Vector3.up*.22f,dir,.115f,.115f,height+.22f,Metal);
        Block(origin-Vector3.up*.04f,dir,.19f,.19f,.45f,Rock);
        Block(tip+dir*.52f,dir,1.12f,.067f,.084f,Metal);
        Block(tip+dir*1.08f-Vector3.up*.052f,dir,.625f,.254f,.136f,Metal);
        Block(tip+dir*1.08f-Vector3.up*.091f,dir,.534f,.204f,.039f,Bulb);
        lamps.Add(origin+dir*1.36f);
    }
    public Mesh Make(string id,IList<Vector3> lights){
        for(int i=0;i<verts.Count;i++){
            var col=tint[i];float min=36;
            for(int j=0;j<lights.Count;j++){
                var q=verts[i]-lights[j];float d=q.x*q.x+q.z*q.z;
                if(d<min)min=d;
            }
            col.g=(1-min/36)*(1-min/36);
            tint[i]=col;
        }
        var m=new Mesh{name=id,indexFormat=IndexFormat.UInt32};
        m.SetVertices(verts);m.SetTriangles(tri,0);m.SetColors(tint);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    public static Material Palette(JejuTimeWeatherController wx,string folder){
        var shader=Shader.Find("Jeju/Village Paving");
        if(!shader)throw new System.Exception("Missing street shader");
        var mat=IslandDrive.Save(new Material(shader){name="Village paving"},folder+"Village paving.mat");
        wx.outdoorWeatherMaterials=wx.outdoorWeatherMaterials.Append(mat).Distinct().ToArray();
        wx.villageSurfaces=wx.villageSurfaces.Append(mat).Distinct().ToArray();
        return mat;
    }
    public Transform Build(string id,string folder,Transform owner,Material mat,List<Vector3> lights,bool floor=false){
        var m=IslandDrive.Save(Make(id,lights),folder+id+".asset");
        var model=IslandDrive.Model(id,owner,m,mat);
        if(floor){
            model.gameObject.AddComponent<MeshCollider>().sharedMesh=m;
            model.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        return model;
    }
}
