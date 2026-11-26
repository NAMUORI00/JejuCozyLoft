using System.Linq;
using UnityEngine;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitLoftRailSockets()
        {
            if(root.Find("BlackoutRailJoinery")) return false;
            var group=New("BlackoutRailJoinery",Vector3.zero);
            var finish=M("Mat_ObsidianBlack");
            var steel=M("Mat_MetalDark");
            var front=T("Loft_CurtainRail_Front").GetComponent<Renderer>().bounds;
            float y=front.center.y, z=front.center.z;
            var left=T("Loft_CurtainRail_EastReturn").GetComponent<Renderer>().bounds;
            var right=T("Loft_CurtainRail_West").GetComponent<Renderer>().bounds;
            foreach(var id in new[]{"Front","EastReturn","West"}) Hide(T("Loft_CurtainRail_"+id));
            const float bend=.041f;
            float radius=front.extents.y;
            CampTube(group,V(left.center.x+bend,y,z),V(right.center.x-bend,y,z),radius,finish);
            foreach(int side in new[]{-1,1})
            {
                var rail=side<0?left:right;
                float x=rail.center.x;
                float end=-2.744f;
                CampTube(group,V(x,y,end),V(x,y,z-bend),radius,finish);
                var c=V(x-side*bend,y,z-bend);
                CampPart(group,"Elbow",CampSurface(12,12,(u,v)=>{
                    float turn=v*Mathf.PI*.5f, ring=u*2*Mathf.PI;
                    var direction=V(side*Mathf.Sin(turn),0,Mathf.Cos(turn));
                    return c+direction*(bend+radius*Mathf.Cos(ring))+Vector3.up*(radius*Mathf.Sin(ring));
                },true),finish);
                // Cast socket from each freestanding post to the curved track.
                var post=T("Loft_CurtainPost_"+(side<0?"2.44_0.80":"-0.72_0.80")).GetComponent<Renderer>().bounds;
                var a=V(post.center.x,y,post.center.z);
                var b=c+V(side,0,1).normalized*bend;
                CampTube(group,a-Vector3.up*.032f,a+Vector3.up*.010f,.022f,steel);
                CampTube(group,a,b,.011f,steel);
                CampTube(group,V(x,y,z-bend-.020f),V(x,y,z-bend+.002f),.0165f,steel);
                var tip=V(x,y,end);
                var bracket=side>0?T("Loft_CurtainPost_-0.72_2.74").GetComponent<Renderer>().bounds.center:V(x,y,-2.805f);
                bracket.y=y;
                CampTube(group,bracket,tip,.0125f,steel);
                if(side<0) Detail(group,"Wall flange",bracket,V(.063f,.063f,.013f),steel);
                else CampTube(group,bracket-Vector3.up*.030f,bracket+Vector3.up*.011f,.022f,steel);
                CampTube(group,tip,tip+Vector3.forward*.028f,.017f,steel);
            }
            BakeDetailGroup(group);
            return true;
        }

        static bool FitControllerLanyards()
        {
            if(root.Find("TouchProHangerHardware")) return false;
            var group=New("TouchProHangerHardware",Vector3.zero);
            var steel=M("Mat_MetalDark");
            var webbing=M("DeskQuestWeave");
            foreach(string hand in new[]{"L","R"})
            {
                var body=T("CC0_QuestPro_Touch_"+hand);
                var vertices=body.GetComponent<MeshFilter>().sharedMesh.vertices.Select(body.TransformPoint).ToArray();
                var bounds=body.GetComponent<Renderer>().bounds;
                // The grip butt is the narrow end along the imported handset's length.
                var near=vertices.Where(p=>p.z<bounds.min.z+bounds.size.z*.20f).ToArray();
                var far=vertices.Where(p=>p.z>bounds.max.z-bounds.size.z*.20f).ToArray();
                float Width(Vector3[] a)=>a.Max(v=>v.x)-a.Min(v=>v.x);
                bool front=Width(far)<Width(near);
                var cap=vertices.Where(p=>front?p.z>bounds.max.z-.0025f:p.z<bounds.min.z+.0025f).ToArray();
                var socket=cap.Aggregate(Vector3.zero,(a,b)=>a+b)/cap.Length;
                var pin=T("VR_TouchPro_PegPin_"+hand).GetComponent<Renderer>().bounds;
                var hook=V(pin.center.x,pin.center.y,-2.696f);
                var eye=hook+Vector3.down*.113f;
                var rotation=Quaternion.FromToRotation(bounds.center-socket,Vector3.down);
                body.rotation=rotation*body.rotation;
                body.position=eye+rotation*(body.position-socket);
                Record(body);
                foreach(var id in new[]{"HandStrap","StrapCinch","PegLip"}) Hide(T("VR_TouchPro_"+id+"_"+hand));
                CampTube(group,V(hook.x,hook.y,-2.763f),hook+Vector3.forward*.010f,.0048f,steel);
                CampTube(group,hook+Vector3.forward*.009f,hook+V(0,.010f,.015f),.0056f,steel);
                // Two flat woven legs wrap over the pin and gather at the controller eyelet.
                CampPart(group,"Webbing",CampSurface(1,20,(u,v)=>{
                    float a=v*Mathf.PI;
                    return hook+V(.006f*Mathf.Cos(a),.006f*Mathf.Sin(a),(u-.5f)*.007f);
                },true),webbing);
                for(int side=-1;side<=1;side+=2)
                {
                    CampPart(group,"Strap",CampSurface(1,6,(u,v)=>
                        Vector3.Lerp(hook+Vector3.right*(side*.006f),eye+Vector3.up*.011f,v)
                        +V(side*.0032f*Mathf.Sin(v*Mathf.PI),0,(u-.5f)*.007f),true),webbing);
                }
                Detail(group,"Leather keeper",eye+Vector3.up*.014f,V(.011f,.013f,.009f),steel,PrimitiveType.Sphere);
                CampTube(group,eye-Vector3.up*.002f,eye+Vector3.up*.013f,.0023f,webbing);
            }
            BakeDetailGroup(group);
            return true;
        }

        static bool FitAeronSuspension()
        {
            if(root.Find("AeronSuspensionHardware")) return false;
            var hub=T("Chair_Aeron_Hub").GetComponent<Renderer>().bounds.center;
            var origin=V(hub.x,0,hub.z);
            var rear=V(-.913545f,0,.406737f);
            var side=Vector3.Cross(Vector3.up,rear);
            var group=New("AeronSuspensionHardware",Vector3.zero);
            var steel=M("Mat_MetalDark");
            var rubber=M("Mat_ObsidianBlack");
            Vector3 At(float d,float y,float w)=>origin+rear*d+Vector3.up*y+side*w;
            foreach(var tr in original.Where(t=>t.name.StartsWith("Chair_Aeron_YSpine") || t.name=="Chair_Aeron_SpineHub"))
            {
                tr.position+=rear*.038f;
                Record(tr);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<2;j++)
                {
                    float y=j==0?.622f:.801f;
                    float v=(y-.765f)/.268f;
                    float halfWidth=.184f+.082f*Mathf.Sin(Mathf.PI*(.14f+.36f*(v+1)));
                    float edge=Mathf.Pow(1-Mathf.Pow(Mathf.Abs(v),2/.74f),.74f/2);
                    float depth=.215f-.032f*Mathf.Exp(-Mathf.Pow((v+.45f)/.48f,2))
                        +.048f*Mathf.Max(0,v)+.028f*edge*edge;
                    float width=halfWidth*edge;
                    // The wing terminates on the back of the perimeter molding, clear of the membrane.
                    CampTube(group,At(depth+.025f,y,s*(width-.030f)),At(depth+.012f,y,s*width),.009f,steel);
                }
                var arm=T("Chair_Aeron_ArmPad_"+(s<0?"-1":"+1"));
                var center=arm.GetComponent<Renderer>().bounds.center;
                Hide(arm);
                var pad=Detail(group,"Soft arm pad",center,V(.092f,.039f,.254f),rubber,PrimitiveType.Sphere);
                pad.rotation=Quaternion.LookRotation(rear);
                Detail(group,"Arm socket",center-Vector3.up*.019f,V(.066f,.022f,.090f),steel,PrimitiveType.Sphere).rotation=pad.rotation;
            }
            foreach(var level in new[]{.572f,.665f})
            {
                var cushion=Detail(group,"Sacral support",At(.223f,level,0),V(.119f,.066f,.024f),rubber,PrimitiveType.Sphere);
                cushion.rotation=Quaternion.LookRotation(rear);
                CampTube(group,At(.237f,level,0),At(.263f,level,0),.011f,steel);
            }
            var cloth=Surface("AeronSuspensionWeave",Color.white,.23f,0,"SuspensionWeave");
            // The lit double-sided cutout keeps the far side of the suspension visible from the desk.
            cloth.shader=Shader.Find("Jeju/Suspension fabric");
            cloth.mainTexture=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(F+"SuspensionWeave.png");
            Record(cloth);
            foreach(var n in new[]{"Chair_Seat","Chair_Aeron_BackMesh"}) Skin(T(n),cloth);
            BakeDetailGroup(group);
            return true;
        }
    }
}
