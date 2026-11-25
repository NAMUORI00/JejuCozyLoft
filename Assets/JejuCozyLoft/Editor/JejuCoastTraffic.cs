using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        // Bake stationary trim and repeated parts into one renderer per assembly.
        static void BakeDetailGroup(Transform group)
        {
            var parts=group.GetComponentsInChildren<MeshFilter>().Where(p=>p.transform!=group).ToArray();
            var mats=parts.SelectMany(p=>p.GetComponent<Renderer>().sharedMaterials).Distinct().ToArray();
            var temporary=new List<Mesh>();
            foreach(var mat in mats){
                var pieces=new List<CombineInstance>();
                foreach(var p in parts){
                    var materials=p.GetComponent<Renderer>().sharedMaterials;
                    for(int i=0;i<materials.Length;i++) if(materials[i]==mat)
                        pieces.Add(new CombineInstance{mesh=p.sharedMesh,subMeshIndex=i,transform=group.worldToLocalMatrix*p.transform.localToWorldMatrix});
                }
                var part=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};part.CombineMeshes(pieces.ToArray());temporary.Add(part);
            }
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(temporary.Select(m=>new CombineInstance{mesh=m,transform=Matrix4x4.identity}).ToArray(),false,false);
            group.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveBlockMesh(mesh,group.name);
            group.gameObject.AddComponent<MeshRenderer>().sharedMaterials=mats;
            foreach(var p in parts)UnityEngine.Object.DestroyImmediate(p.gameObject);
            foreach(var p in temporary)UnityEngine.Object.DestroyImmediate(p);
        }
        static Transform Detail(Transform group,string id,Vector3 local,Vector3 size,Material mat,PrimitiveType kind=PrimitiveType.Cube)
        {
            var p=Shape(id,Vector3.zero,size,mat,false,kind).transform;
            p.SetParent(group,false);p.localPosition=local;return p;
        }
        static float BusRoadZ(float x)=>28.6f+2.15f*Mathf.Sin(x*.044f);
        static void FitRouteTraffic(JejuTimeWeatherController weather,GroundPatch road)
        {
            var blue=Surface("CoastTransitBlue",new Color(.065f,.34f,.61f),.35f);
            var glass=M("SmokedResidentialGlass");var dark=M("Mat_MetalDark");var alloy=M("SpringSatinAlloy");
            var bus=New("CoastRoute201",Vector3.zero);var front=Surface("CoachLED",Color.white,.1f,0,"RouteDisplay");
            var sign=Surface("CoachSideLivery",Color.white,.25f,0,"RouteSide");
            void Box(Vector3 p,Vector3 size,Material m)=>Detail(bus,"CoachPart",p,size,m);
            Box(V(0,1.53f,0),V(2.32f,2.47f,9.10f),blue);Box(V(0,2.79f,0),V(2.28f,.13f,8.99f),M("Ivory"));
            Box(V(0,2.96f,-.23f),V(1.47f,.30f,3.25f),alloy);
            Box(V(0,2.03f,4.555f),V(2.18f,1.22f,.035f),glass);Box(V(0,1.94f,-4.556f),V(1.83f,.96f,.042f),glass);
            Box(V(0,.47f,4.555f),V(2.32f,.19f,.069f),alloy);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<7;j++)
                    Box(V(side*1.169f,2.025f,-3.74f+j*1.21f),V(.027f,1.08f,1.135f),glass);
                Box(V(side*1.17f,1.389f,0),V(.019f,.068f,9.06f),M("Ivory"));
                Box(V(side*.886f,.833f,4.589f),V(.38f,.19f,.044f),M("LaneOpal"));
                Box(V(side*.94f,.85f,-4.582f),V(.15f,.48f,.042f),M("Mat_CamelliaRed"));
                foreach(float axle in new[]{-2.49f,2.86f}){
                    var wheel=Detail(bus,"Tire",V(side*1.098f,.476f,axle),V(.92f,.131f,.92f),dark,PrimitiveType.Cylinder);
                    wheel.localRotation=Quaternion.Euler(0,0,90);
                    var hub=Detail(bus,"Hub",V(side*1.235f,.476f,axle),V(.49f,.023f,.49f),alloy,PrimitiveType.Cylinder);
                    hub.localRotation=wheel.localRotation;
                }
                var decal=Detail(bus,"Route",V(side*1.186f,1.01f,-1.08f),V(1.92f,.387f,1),sign,PrimitiveType.Quad);
                decal.localRotation=Quaternion.LookRotation(Vector3.left*side);
            }
            foreach(float z in new[]{.26f,3.69f})
                for(int j=-1;j<=1;j+=2)Box(V(1.191f,1.42f,z+j*.225f),V(.036f,1.99f,.42f),glass);
            var led=Detail(bus,"HeadSign",V(0,2.46f,4.583f),V(1.69f,.337f,1),front,PrimitiveType.Quad);led.localRotation=Quaternion.Euler(0,180,0);
            BakeDetailGroup(bus);weather.routeBus=bus;
            var compact=T("SportageInBay");var car=New("PassingCar",Vector3.zero);
            var visual=UnityEngine.Object.Instantiate(compact.gameObject,car).transform;
            var bounds=visual.GetComponent<Renderer>().bounds;visual.position-=V(bounds.center.x,bounds.min.y,bounds.center.z);
            // The parked vehicle is almost longitudinally aligned with X. Align its wheelbase with local Z.
            var verts=visual.GetComponent<MeshFilter>().sharedMesh.vertices.Select(visual.TransformPoint).ToArray();
            float xx=0,zz=0,xz=0;foreach(var p in verts){xx+=p.x*p.x;zz+=p.z*p.z;xz+=p.x*p.z;}
            float heading=.5f*Mathf.Atan2(2*xz,xx-zz)*Mathf.Rad2Deg;
            visual.RotateAround(Vector3.zero,Vector3.up,heading-90f);
            foreach(var c in visual.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            weather.passingCar=car;
            weather.busHeights=new float[89];weather.carHeights=new float[89];
            for(int i=0;i<89;i++){
                float x=-88+i*2;
                weather.busHeights[i]=road.Height(x,BusRoadZ(x)+1.65f,-10f);
                weather.carHeights[i]=road.Height(x,BusRoadZ(x)-1.6f,-10f);
            }
            bus.gameObject.SetActive(false);car.gameObject.SetActive(false);
        }
    }
}
