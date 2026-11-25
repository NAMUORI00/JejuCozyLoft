using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void FinishDeskSurfaces()
        {
            var screen=T("Monitor_Main_Screen").GetComponent<Renderer>();
            var photo=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"PrivateDeskConversation.png");
            var screenMat=M("PrivateDesktopDisplay");if(!screenMat){
                screenMat=new Material(Shader.Find("Unlit/Texture"));
                AssetDatabase.CreateAsset(screenMat,F+"PrivateDesktopDisplay.mat");
            }
            screenMat.mainTexture=photo;Record(screenMat);screen.sharedMaterial=screenMat;Record(screen);
            var im=(TextureImporter)AssetImporter.GetAtPath(F+"DuckTrackerAtlas.png");
            im.npotScale=TextureImporterNPOTScale.None;im.maxTextureSize=2048;im.wrapMode=TextureWrapMode.Clamp;im.anisoLevel=8;im.filterMode=FilterMode.Trilinear;im.SaveAndReimport();
            var t=T("TrackerChargingRack");var r=t.GetComponent<Renderer>();var mats=r.sharedMaterials;int slot=System.Array.FindIndex(mats,mat=>mat.name=="Mat_SlimeTop");
            var f=t.GetComponent<MeshFilter>();var m=Object.Instantiate(f.sharedMesh);var u=m.uv;var v=m.vertices;
            foreach(int j in m.GetTriangles(slot).Distinct()){
                var p=t.TransformPoint(v[j]);
                int col=Mathf.Clamp(Mathf.RoundToInt((p.x-2.798f)/.046f),0,4),row=(p.z< -2.545f)?1:0;
                u[j]=new Vector2((col+Mathf.Lerp(.01f,.99f,u[j].x))/5f,(1-row+Mathf.Lerp(.01f,.99f,u[j].y))/2);
            }
            m.uv=u;f.sharedMesh=SaveBlockMesh(m,"NumberedTrackerFaces");Record(f);
            mats[slot]=Surface("DuckTrackerLabels",Color.white,.23f,0,"DuckTrackerAtlas");r.sharedMaterials=mats;Record(r);
            var trim=New("FittedMouseControls",Vector3.zero);var dark=Surface("MousePartingLine",new Color(.106f,.109f,.118f),.19f);
            var graphite=Surface("MouseGripElastomer",new Color(.226f,.233f,.242f),.16f);var silver=M("SpringSatinAlloy");
            foreach(bool vertical in new[]{false,true}){
                var shell=T(vertical?"LG_Gram_MXVertical_Body":"Desk_Mouse_GPX2");
                var surf=new GroundPatch(shell);var bb=shell.GetComponent<Renderer>().bounds;
                if(vertical)Skin(shell,graphite);
                float SurfaceY(float x,float z)=>surf.Height(x,z,-10);
                // GroundPatch returns the first triangle, so sample from above against the actual mouse surface.
                var collider=shell.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=shell.GetComponent<MeshFilter>().sharedMesh;
                Vector3 Top(float x,float z){
                    if(collider.Raycast(new Ray(V(x,bb.max.y+.03f,z),Vector3.down),out var hit,.18f))return hit.point+hit.normal*.00032f;
                    return V(x,SurfaceY(x,z)+.00032f,z);
                }
                var wheel=T(vertical?"LG_Gram_MXVertical_Wheel":"Desk_Mouse_Wheel").GetComponent<Renderer>().bounds;
                Vector3 last=Vector3.zero;int n=22;
                for(int i=0;i<=n;i++){
                    float a=i/(float)n;
                    float x=vertical?Mathf.Lerp(2.874f,2.882f,a):Mathf.Lerp(4.119f,4.169f,a);
                    float z=vertical?Mathf.Lerp(-2.396f,-2.348f,a):Mathf.Lerp(-2.269f,-2.274f,a);
                    var p=Top(x,z);if(i>0 && p.y>bb.min.y && last.y>bb.min.y)Beam(trim,last,p,.0008f,.00072f,dark);
                    last=p;
                }
                for(int i=0;i<7;i++){
                    float a=(i-3)*.00165f;
                    var p=wheel.center+Vector3.up*(wheel.extents.y*Mathf.Sqrt(Mathf.Max(0,1-a*a/.000117f)));
                    if(vertical){p.z+=a;Detail(trim,"ScrollRib",p,V(.011f,.0009f,.00075f),graphite);}
                    else{p.x+=a;Detail(trim,"ScrollRib",p,V(.00082f,.0009f,.0055f),graphite);}
                }
                if(vertical){
                    for(int j=0;j<10;j++){
                        Vector3 prev=Vector3.zero;
                        for(int i=0;i<=9;i++){
                            float x=2.886f+.020f*i/9f,z=-2.361f+j*.0044f+.004f*Mathf.Sin(i*.31f);
                            var p=Top(x,z);
                            if(i>0&&p.y>bb.min.y&&prev.y>bb.min.y)Beam(trim,prev,p,.00068f,.0006f,dark);
                            prev=p;
                        }
                    }
                }else{
                    Detail(trim,"ChargingSocket",V(bb.max.x-.0014f,.784f,-2.276f),V(.0021f,.0036f,.0081f),dark);
                    Detail(trim,"UsbTongue",V(bb.max.x-.0001f,.784f,-2.276f),V(.0007f,.0007f,.0049f),silver);
                }
                Object.DestroyImmediate(collider);
            }
            BakeDetailGroup(trim);
        }
    }
}
