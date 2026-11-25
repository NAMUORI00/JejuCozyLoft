using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    static bool PlantCoastalGrove()
    {
        if(root.Find("CoastalWoodlands"))return false;
        var beds=New("CoastalWoodlands",Vector3.zero);
        var random=new System.Random(23874);
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        var evergreen=M("Inland_Evergreens");
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        void Plant(float x,float y,float z,float height,float width,bool pine){
            var p=V(x,y-.065f,z);float angle=Range(0,180);
            for(int j=0;j<2;j++){
                var r=Quaternion.Euler(0,angle+j*85,0)*Vector3.right*(width*.5f);
                int h=vertices.Count;vertices.Add(p-r);vertices.Add(p+r);vertices.Add(p+r+Vector3.up*height);vertices.Add(p-r+Vector3.up*height);
                float u=pine?.002f:.502f;
                uv.Add(new Vector2(u,0));uv.Add(new Vector2(u+.496f,0));uv.Add(new Vector2(u+.496f,1));uv.Add(new Vector2(u,1));
                tris.AddRange(new[]{h,h+2,h+1,h,h+3,h+2});
            }
        }
        void Finish(string name){
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            var grove=New(name,Vector3.zero,beds);grove.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,name);
            var render=grove.gameObject.AddComponent<MeshRenderer>();render.sharedMaterial=evergreen;render.shadowCastingMode=ShadowCastingMode.Off;
            vertices.Clear();uv.Clear();tris.Clear();
        }
        foreach(var n in new[]{"Oreum_Right","Oreum_Left","Oreum_FarLeft"}){
            var land=T(n);var patch=new GroundPatch(land);var box=land.GetComponent<Renderer>().bounds;
            for(int i=0;i<4400;i++){
                float x=Range(box.min.x,box.max.x),z=Range(box.min.z,box.max.z),y=patch.Height(x,z,-1000);
                if(y< -6.4f)continue;
                float canopy=Mathf.PerlinNoise(x*.047f+31,z*.053f+16);
                if(Range(0,1)>Mathf.Lerp(.24f,.91f,canopy))continue;
                float h=Range(1.35f,3.75f)*(.78f+.53f*canopy);
                Plant(x,y,z,h,h*Range(.83f,1.43f),Range(0,1)<.52);
            }Finish("Woodland_"+n);
        }
        Hide(T("Jeju_Oreum_RimForest"));
        var coast=new GroundPatch(T("Jeju_Hillside_Terrain"));var hill=new GroundPatch(T("Inland_Hallasan"));
        // Sheltered garden edges ahead of the distant forest, leaving streets, yards and the summit axis open.
        foreach(var area in new[]{V(-43,11,4),V(45,12,5),V(-59,16,47),V(59,18,49),V(-20,5,57),V(25,5,64)}){
            for(int i=0;i<95;i++){
                float angle=Range(0,6.283f),r=Mathf.Sqrt(Range(0,1));float x=area.x+Mathf.Cos(angle)*area.y*r,z=area.z+Mathf.Sin(angle)*area.y*.37f*r;
                float y=hill.Height(x,z,coast.Height(x,z,-1000));if(y< -6.4f)continue;
                float h=Range(.55f,2.55f)*(1.15f-.4f*r);Plant(x,y,z,h,h*Range(1,1.7f),i%4==0);
            }
        }Finish("VillageShelterbelts");return true;
    }
}
}

