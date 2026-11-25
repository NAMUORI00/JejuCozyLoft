using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitRangeFlashing()
        {
            if(root.Find("FlueCeilingFlashing"))return false;
            var t=T("Kitchen_RangeHood_Flue");var filter=t.GetComponent<MeshFilter>();
            var b=t.GetComponent<Renderer>().bounds;var mesh=Object.Instantiate(filter.sharedMesh);
            var vertices=mesh.vertices;
            for(int i=0;i<vertices.Length;i++){
                var p=t.TransformPoint(vertices[i]);
                if(p.y>b.center.y){
                    p.y=WingTop(p.z)-.099f+(p.y-b.max.y);
                    vertices[i]=t.InverseTransformPoint(p);
                }
            }
            mesh.vertices=vertices;mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
            filter.sharedMesh=SaveBlockMesh(mesh,"FlueCeilingCut");Record(filter);
            float pitch=Mathf.Atan(.74f/2.23f);
            var collar=Shape("FlueCeilingFlashing",V(b.center.x,WingTop(b.center.z)-.104f,b.center.z),
                V(b.size.x+.025f,.009f,(b.size.z+.027f)/Mathf.Cos(pitch)),t.GetComponent<Renderer>().sharedMaterial);
            collar.transform.rotation=Quaternion.Euler(pitch*Mathf.Rad2Deg,0,0);Record(collar.transform);
            return true;
        }

        static bool AlignSportageAxles()
        {
            bool updated=false;
            foreach(var name in new[]{"PassingCar","CoastalParkedSportage"}){
                var car=T(name);var filter=car.GetComponentInChildren<MeshFilter>(true);var visual=filter.transform;
                var mesh=filter.sharedMesh;
                var tail=System.Array.FindIndex(filter.GetComponent<Renderer>().sharedMaterials,m=>m && m.name=="Mat_CamelliaRed");
                if(tail<0)continue;
                var local=car.worldToLocalMatrix*visual.localToWorldMatrix;
                var points=mesh.vertices.Select(p=>local.MultiplyPoint3x4(p)).ToArray();
                var rear=mesh.GetTriangles(tail).Distinct().Average(i=>points[i].z);
                if(rear>0){
                    visual.RotateAround(car.position,car.up,180);Record(visual);updated=true;
                    for(int i=0;i<points.Length;i++)points[i]=V(-points[i].x,points[i].y,-points[i].z);
                }
                var contact=new Vector3[4];int k=0;
                for(int z=-1;z<=1;z+=2)for(int x=-1;x<=1;x+=2){
                    var band=points.Where(p=>p.x*x>.46f && p.z*z>.72f).ToArray();
                    float y=band.Min(p=>p.y);
                    var patch=band.Where(p=>p.y<y+.008f).ToArray();
                    contact[k++]=V(patch.Average(p=>p.x),y,patch.Average(p=>p.z));
                }
                var along=contact[3]+contact[2]-contact[1]-contact[0];
                var across=contact[3]+contact[1]-contact[2]-contact[0];
                var normal=Vector3.Cross(along,across).normalized;
                var correction=Quaternion.FromToRotation(normal,Vector3.up);
                correction.ToAngleAxis(out float angle,out Vector3 axis);
                if(angle>.06f){
                    visual.RotateAround(car.position,car.TransformDirection(axis),angle);updated=true;Record(visual);
                }
                local=car.worldToLocalMatrix*visual.localToWorldMatrix;
                float bottom=mesh.vertices.Min(p=>local.MultiplyPoint3x4(p).y);
                if(Mathf.Abs(bottom)>.0008f){visual.position-=car.up*bottom;updated=true;Record(visual);}
            }
            return updated;
        }
    }
}
