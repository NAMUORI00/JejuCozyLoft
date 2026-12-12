using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitWorkbenchModels()
        {
            if (root.Find("PowerplayHandset")) return false;
            foreach (var t in original.Where(t=>t && (t.name.StartsWith("Desk_Mouse_") ||
                t.name.StartsWith("LG_Gram_MXVertical_") || t.name=="FittedMouseControls"))) Hide(t);
            BuildHandset(false); BuildHandset(true); FitTrackerBoard();
            return true;
        }

        public static void RestoreDeskGrip()
        {
            // sin(pi) can round slightly negative. A fractional power made a seam
            // non-finite. Rebuild only the affected shell and reuse the transform.
            original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            root=T("GuestHouseFixtures");
            var filter=T("ErgonomicHandset").GetComponent<MeshFilter>();
            var cleaner=BuildHandset(true,"MouldedHandset");
            var fixedMesh=cleaner.GetComponent<MeshFilter>().sharedMesh;
            if(fixedMesh.vertices.Concat(fixedMesh.normals).Any(v=>float.IsNaN(v.sqrMagnitude)||float.IsInfinity(v.sqrMagnitude)))
                throw new InvalidOperationException("Mouse surface");
            filter.sharedMesh=fixedMesh;
            Record(filter);
            Object.DestroyImmediate(cleaner.gameObject);
        }

        static Transform BuildHandset(bool vertical,string altName=null)
        {
            var old = T(vertical?"LG_Gram_MXVertical_Base":"Desk_Mouse_GPX2").GetComponent<Renderer>().bounds;
            float baseY=vertical?old.min.y:T("Desk_Powerplay_Cloth").GetComponent<Renderer>().bounds.max.y;
            var obj=New(altName??(vertical?"ErgonomicHandset":"PowerplayHandset"),V(old.center.x,baseY,old.center.z));
            var ivory=T("Desk_Mouse_GPX2").GetComponent<Renderer>().sharedMaterial;
            var elastomer=M("MouseGripElastomer"); var seam=M("MousePartingLine");
            var top=vertical?M("Mat_MetalDark"):ivory;
            var metal=M("SpringSatinAlloy");
            // Local +Z is the USB end. Loft transverse sections to form the thumb shelf and tilted button deck.
            Vector3 SkinPoint(float x,float t){
                float belly=Mathf.Sin(Mathf.PI*t);
                float half=(vertical?.0375f:.0307f)*(.87f+.13f*belly);
                float end=Mathf.Pow(Mathf.Abs(x),3.2f);
                float z=(t-.5f)*(vertical?.12f:.125f) + (.5f-t)*.019f*end;
                float crown=Mathf.Pow(Mathf.Max(0,1-x*x),.57f);
                float centre=vertical?(.033f+.040f*Mathf.Sin(Mathf.PI*(.12f+.84f*t))):(.0165f+.022f*Mathf.Sin(Mathf.PI*(.17f+.82f*t)));
                float height=vertical?
                    .009f+(centre-.009f)*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*Mathf.Clamp01((x+1)*.5f))),.63f)*(1-.54f*x):
                    .009f+(centre-.009f)*crown;
                return V(x*half,height,z);
            }
            void Sheet(string name,float x0,float x1,float z0,float z1,Material mat,float lift=0){
                var mesh=CampSurface(18,16,(u,v)=>SkinPoint(Mathf.Lerp(x0,x1,u),Mathf.Lerp(z0,z1,v))+Vector3.up*lift);
                CampPart(obj,name,mesh,mat);
            }
            // Recess the dark chassis under separate keyplates, leaving real slots around the encoder.
            Sheet("Undershell",-1,1,0,1,seam,-.0011f);
            float mid=vertical?.23f:0, wheelStart=.682f,wheelEnd=.843f;
            Sheet("Palm moulding",-1,1,0,.48f,vertical?elastomer:top);
            foreach(bool right in new[]{false,true}){
                float a=right?mid+.011f:-1,b=right?1:mid-.011f;
                Sheet("Key heel",a,b,.487f,wheelStart,top);
                Sheet("Key around roller",right?mid+.12f:a,right?b:mid-.12f,wheelStart,wheelEnd,top);
                Sheet("Key nose",a,b,wheelEnd,1,top);
            }
            Vector3 EdgePoint(float u){
                float q=u*4;
                if(q<1)return SkinPoint(2*q-1,0);
                if(q<2)return SkinPoint(1,q-1);
                if(q<3)return SkinPoint(1-2*(q-2),1);
                return SkinPoint(-1,4-q);
            }
            CampPart(obj,"Radiused lower housing",CampSurface(112,8,(u,v)=>{
                var p=EdgePoint(u);float radius=.958f+.042f*Mathf.Sin(v*Mathf.PI*.57f);
                return V(p.x*radius,Mathf.Lerp(.0011f,p.y,v),p.z*radius);
            },true),vertical?elastomer:top);
            void Button(string name,Vector3 pos,Vector3 size,Quaternion rot,Material m){
                var part=Detail(obj,name,pos,size,m,PrimitiveType.Sphere);part.localRotation=rot;
            }
            var wheelPoint=SkinPoint(mid,(wheelStart+wheelEnd)*.5f);
            var across=(SkinPoint(mid+.05f,.76f)-SkinPoint(mid-.05f,.76f)).normalized;
            var yaw=Quaternion.FromToRotation(Vector3.right,across);
            var axis=yaw*Vector3.up;
            var hub=wheelPoint-axis*.0058f;
            var wheelMesh=CampSurface(96,10,(u,v)=>{
                float ang=u*2*Mathf.PI;
                float edge=Mathf.Abs(v-.5f)*2;
                float radius=.0108f-.0015f*Mathf.Pow(edge,3)-.00035f*(.5f+.5f*Mathf.Cos(ang*32));
                return hub+yaw*V((v-.5f)*.0076f,radius*Mathf.Cos(ang),radius*Mathf.Sin(ang));
            },true);
            CampPart(obj,"Recessed knurled roller",wheelMesh,seam);
            Button("Encoder hub",hub,V(.0078f,.0185f,.0185f),yaw,seam);
            if(vertical){
                // Brushed spine sits on the crown, the flutes follow the rubber thumb face.
                Sheet("Brushed spine",-.42f,-.29f,.18f,.64f,metal,.00045f);
                var dpi=SkinPoint(-.358f,.47f)+Vector3.up*.0009f;
                Button("Sensitivity key",dpi,V(.0034f,.0021f,.012f),Quaternion.identity,seam);
                for(int i=0;i<15;i++){
                    int k=i;
                    CampPart(obj,"Moulded grip flute",CampSurface(2,12,(u,v)=>{
                        float t=.14f+.042f*k+.057f*v*v;
                        var p=SkinPoint(Mathf.Lerp(-.978f,-.48f,v),t+(u-.5f)*.009f);
                        return p+V(-.00032f,.00025f,0)*Mathf.Sin(v*Mathf.PI);
                    },true),seam);
                }
            }
            for(int i=0;i<2;i++){
                float t=.48f+.152f*i,x=vertical?-.81f:-.964f;
                var p=SkinPoint(x,t);var normal=Vector3.Cross(SkinPoint(x,t+.002f)-p,SkinPoint(x+.002f,t)-p).normalized;
                Button("Thumb switch",p+normal*.00065f,V(.0054f,.0026f,.0145f),Quaternion.FromToRotation(Vector3.up,normal),vertical?metal:seam);
            }
            var nose=SkinPoint(0,1);
            Button("Recessed charge port",V(0,.0061f,nose.z*.983f+.00045f),V(.009f,.0035f,.0018f),Quaternion.identity,seam);
            Detail(obj,"USB tongue",V(0,.006f,nose.z*.983f+.00125f),V(.0054f,.0006f,.0005f),metal);
            BakeDetailGroup(obj);obj.rotation=Quaternion.Euler(0,vertical?180:90,0);Record(obj);return obj;
        }

        static void FitTrackerBoard()
        {
            var tools=T("ElectronicsServiceTools");var f=tools.GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(f.sharedMesh);var points=mesh.vertices.Select(tools.TransformPoint).ToArray();
            // These two rows of loose contacts and three former chips were baked into the tool tray.
            bool OldComponent(Vector3 p) => p.x>2.211f && p.x<2.276f && p.y>.775f && p.y<.784f &&
                ((Mathf.Abs(p.z+2.413f)<.003f || Mathf.Abs(p.z+2.387f)<.003f) || Mathf.Abs(p.z+2.429f)<.005f);
            for(int s=0;s<mesh.subMeshCount;s++){
                var tri=mesh.GetTriangles(s);var keep=new List<int>();
                for(int i=0;i<tri.Length;i+=3){
                    if(OldComponent(points[tri[i]]) && OldComponent(points[tri[i+1]]) && OldComponent(points[tri[i+2]]))continue;
                    keep.Add(tri[i]);keep.Add(tri[i+1]);keep.Add(tri[i+2]);
                }
                mesh.SetTriangles(keep,s);
            }
            f.sharedMesh=SaveBlockMesh(mesh,"WorkbenchInstruments");Record(f);
            foreach(var t in original.Where(t=>t&&t.name.StartsWith("SlimeDIY_") && t.name!="SlimeDIY_PCB" && t.name!="SlimeDIY_OpenShell"))Hide(t);
            var board=T("SlimeDIY_PCB").GetComponent<Renderer>().bounds;
            var origin=V(board.center.x,board.max.y,board.center.z);
            var assembly=New("WorkbenchTrackerAssembly",origin);
            var pcb=Surface("TrackerBoardMask",Color.white,.28f,0,"TrackerBoardSilk");
            var dark=M("Mat_MetalDark");var tin=M("SpringSatinAlloy");var brass=M("Mat_MetalBrass");
            CampPart(assembly,"Solder mask",CampSurface(1,1,(u,v)=>V((u-.5f)*.050f,.00010f,(v-.5f)*.036f)),pcb);
            Detail(assembly,"IMU package",V(-.005f,.00155f,.0025f),V(.006f,.0027f,.006f),dark);
            Detail(assembly,"RF shield",V(.009f,.0019f,.0007f),V(.015f,.0036f,.015f),tin);
            Detail(assembly,"Shield stamp",V(.009f,.00374f,.0007f),V(.0082f,.00013f,.0056f),dark);
            for(int i=0;i<6;i++){
                float x=-.018f+i*.006f;
                foreach(int side in new[]{-1,1}){
                    float z=side*.0147f;
                    Detail(assembly,"Tinned annulus",V(x,.00031f,z),V(.0035f,.00023f,.0035f),brass,PrimitiveType.Cylinder);
                    Detail(assembly,"Plated hole",V(x,.00057f,z),V(.0015f,.00012f,.0015f),dark,PrimitiveType.Cylinder);
                }
                float zc=-.0079f;
                Detail(assembly,"SMD termination",V(x,.00057f,zc),V(.0017f,.00095f,.0032f),tin);
                Detail(assembly,"SMD body",V(x,.0008f,zc),V(.00175f,.00086f,.0019f),M("Mat_ParcelKraft"));
            }
            Detail(assembly,"Cell pouch",V(0,-.0005f,-.060f),V(.034f,.006f,.026f),tin);
            Detail(assembly,"Kapton seal",V(0,-.00035f,-.0476f),V(.034f,.0063f,.004f),M("TouringOchreWebbing"));
            Detail(assembly,"Battery socket",V(-.012f,.0023f,-.013f),V(.010f,.0044f,.0059f),M("Enamel"));
            foreach(int side in new[]{-1,1}){
                var a=V(side*.003f,.0006f,-.046f);var end=V(-.012f+side*.0020f,.0024f,-.0158f);
                var prev=a;
                for(int i=1;i<=12;i++){float t=i/12f;var p=Vector3.Lerp(a,end,t)+V(side*.0036f,-.0015f,.0005f)*Mathf.Sin(Mathf.PI*t);
                    CampTube(assembly,prev,p,.00073f,side==1?M("Mat_WireRed"):dark);prev=p;}
            }
            Detail(assembly,"USB shell",V(.022f,.002f,.004f),V(.007f,.0037f,.009f),tin);
            Detail(assembly,"USB recess",V(.02555f,.002f,.004f),V(.0002f,.0023f,.0069f),dark);
            BakeDetailGroup(assembly);
        }
    }
}
