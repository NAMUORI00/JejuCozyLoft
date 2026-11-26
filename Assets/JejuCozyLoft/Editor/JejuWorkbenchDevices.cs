using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitServerSupplies()
        {
            if (root.Find("WorknodeMainsFlex")) return false;
            var jacket = M("Mat_ObsidianBlack");
            var right = T("Elec_Outlet_WBR_Plug_1");
            right.gameObject.SetActive(true); Record(right.gameObject);
            var leftWell = T("Elec_Outlet_WBL_Well_1").GetComponent<Renderer>().bounds.center;
            var leftPlug = Object.Instantiate(right.gameObject,root);
            leftPlug.name = "NASWallPlug";
            leftPlug.transform.position += leftWell - T("Elec_Outlet_WBR_Well_1").GetComponent<Renderer>().bounds.center;
            Bounds BoundsOf(string id) => T(id).GetComponent<Renderer>().bounds;
            Vector3 CordEnd(Renderer renderer) {
                var b = renderer.bounds;
                return V(b.center.x,b.center.y,b.max.z-.003f);
            }
            var io = BoundsOf("Homelab_Server_RearIO");
            var inlet = V(io.max.x,BoundsOf("Homelab_Server_PSUShroud").center.y,io.min.z+.044f);
            Shape("WorknodeInletFlange",inlet,V(.006f,.034f,.045f),M("Mat_MetalDark"));
            Shape("WorknodeIECPlug",inlet+Vector3.right*.014f,V(.030f,.023f,.035f),jacket);
            var gpuEnd = CordEnd(right.GetComponent<Renderer>());
            SupplyFlex("WorknodeMainsFlex",.0046f,inlet+Vector3.right*.027f,inlet+Vector3.right*.066f,
                V(inlet.x+.09f,.043f,-2.645f),V(2.73f,.020f,-2.680f),V(2.30f,.011f,-2.694f),
                V(1.82f,.022f,-2.694f),V(1.72f,.083f,-2.684f),gpuEnd+V(0,-.045f,.035f),gpuEnd+Vector3.forward*.024f,gpuEnd);
            var nas=BoundsOf("Homelab_Synology_Chassis");
            var dc=V(nas.center.x+.059f,nas.min.y+.032f,nas.min.z);
            Shape("NASRearPowerBoot",dc+Vector3.back*.009f,V(.013f,.014f,.020f),jacket);
            var brick=V(3.268f,.023f,-2.639f);
            Shape("NASPowerAdapter",brick,V(.128f,.044f,.057f),M("Mat_MetalDark"));
            SupplyFlex("NASLowVoltageFlex",.0028f,dc+Vector3.back*.018f,dc+V(0,-.008f,-.056f),
                V(3.160f,.011f,-2.665f),brick+V(-.085f,-.007f,0),brick+Vector3.left*.063f);
            var nasEnd=CordEnd(leftPlug.GetComponent<Renderer>());
            SupplyFlex("NASAdapterMainsFlex",.0039f,brick+Vector3.right*.063f,brick+V(.094f,-.008f,0),
                V(3.445f,.019f,-2.676f),V(3.467f,.075f,-2.686f),
                nasEnd+V(0,-.052f,.039f),nasEnd+Vector3.forward*.024f,nasEnd);
            return true;
        }

        // Locate each readout in screen UV space, including the curved ultrawide, tilted lid and face-up display.
        static Text DeviceClock(string id, Transform screen, Vector2 at, float uvHeight, Font font)
        {
            var mesh=screen.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.vertices.Select(screen.TransformPoint).ToArray();
            var uv=mesh.uv; var triangles=mesh.triangles;
            for (int i=0;i<triangles.Length;i+=3) {
                int a=triangles[i], b=triangles[i+1], c=triangles[i+2];
                var ab=uv[b]-uv[a]; var ac=uv[c]-uv[a]; var d=at-uv[a];
                float det=ab.x*ac.y-ac.x*ab.y;
                if (Mathf.Abs(det)<.000001f) continue;
                float s=(d.x*ac.y-d.y*ac.x)/det, t=(ab.x*d.y-ab.y*d.x)/det;
                if (s < -.00001f || t < -.00001f || s+t>1.00001f) continue;
                var u=(vertices[b]-vertices[a])*ac.y-(vertices[c]-vertices[a])*ab.y;
                var v=(vertices[c]-vertices[a])*ab.x-(vertices[b]-vertices[a])*ac.x;
                u/=det; v/=det;
                var into=Vector3.Cross(u,v).normalized;
                var canvas=new GameObject(id,typeof(RectTransform),typeof(Canvas));
                var rt=(RectTransform)canvas.transform; rt.SetParent(root,false);
                rt.SetPositionAndRotation(vertices[a]+s*(vertices[b]-vertices[a])+t*(vertices[c]-vertices[a])-into*.0008f,
                    Quaternion.LookRotation(into,v));
                rt.localScale=Vector3.one*(v.magnitude*uvHeight/32f);
                rt.sizeDelta=new Vector2(94,32);
                canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                var label=JejuWorldBuilder.MakeLabel(rt,font,"LocalTime","00:00",Vector2.zero,rt.sizeDelta,28,FontStyle.Normal,Color.white);
                label.raycastTarget=false;
                return label;
            }
            throw new InvalidOperationException("No screen triangle at clock position on "+screen.name);
        }

        static bool FitDeviceClocks()
        {
            var weather=original.Where(t=>t).Select(t=>t.GetComponent<JejuTimeWeatherController>()).First(c=>c);
            if (root.Find("UltrawideTime")) return false;
            var font=weather.computerClock.font;
            Object.DestroyImmediate(T("DesktopTaskbarTime").gameObject);
            weather.computerClock=DeviceClock("UltrawideTime",T("Monitor_Main_Screen"),new Vector2(.956f,.023f),.032f,font);
            weather.additionalDeviceClocks=new[] {
                DeviceClock("PortraitMonitorTime",T("Monitor_Side_Screen"),new Vector2(.900f,.025f),.023f,font),
                DeviceClock("NotebookTaskbarTime",T("LG_Gram_Display"),new Vector2(.922f,.032f),.036f,font),
                DeviceClock("WorknodeTelemetryTime",T("Homelab_PortMon_Display"),new Vector2(.935f,.957f),.037f,font)
            };
            Sync(weather);
            return true;
        }
    }
}
