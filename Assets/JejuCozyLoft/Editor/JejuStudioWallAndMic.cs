using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UdonSharpEditor;
using Object=UnityEngine.Object;
namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void FitStudioMirrors(){
            var tv=T("HideoutMirrorSystem").GetComponent<JejuMirrorController>();
            var menu=(RectTransform)T("HideoutMirrorMenu");Canvas.ForceUpdateCanvases();
            var corners=new Vector3[4];menu.GetWorldCorners(corners);
            float right=Mathf.Min(.52f,corners.Min(p=>p.z)-.035f);
            float left=-.904f,bottom=5.260f,top=7.875f;
            var second=New("RidgeCurtainMirror",Vector3.zero).gameObject.AddUdonSharpComponent<JejuMirrorController>();
            var originalViews=new[]{tv.mirrorLQ,tv.mirrorHQ,tv.mirrorCutout};var views=new GameObject[3];
            for(int i=0;i<3;i++){
                var part=originalViews[i].transform;var size=part.GetComponent<MeshFilter>().sharedMesh.bounds.size;
                part.position=V(part.position.x,(bottom+top)*.5f,(left+right)*.5f);
                part.localScale=V((right-left)/size.x,(top-bottom)/size.y,1);Record(part);
                var other=Object.Instantiate(part.gameObject,root);other.name="CurtainPanorama"+i;
                other.transform.SetPositionAndRotation(V(.815f,6.5575f,1.429f),Quaternion.identity);
                other.transform.localScale=V(3.72f/size.x,2.595f/size.y,1);
                other.SetActive(false);views[i]=other;
            }
            second.mirrorLQ=views[0];second.mirrorHQ=views[1];second.mirrorCutout=views[2];
            second.adjustableViews=views.Select(v=>v.GetComponent<Renderer>()).ToArray();
            var panel=Object.Instantiate(menu,root);panel.name="RidgeCurtainMirrorSettings";
            panel.localScale=Vector3.one*.00083f;panel.SetPositionAndRotation(V(-1.262f,6.34f,1.412f),Quaternion.identity);
            panel.Find("MirrorTitle").GetComponent<Text>().text="창가 전신거울";
            second.mirrorStatusLabels=new[]{panel.Find("MirrorSideLabel").GetComponent<Text>()};
            second.opacitySlider=panel.GetComponentInChildren<Slider>(true);second.opacityReadout=panel.Find("OpacityReadout").GetComponent<Text>();
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(second);
            foreach(var button in panel.GetComponentsInChildren<Button>(true)){
                for(int i=button.onClick.GetPersistentEventCount()-1;i>=0;i--)UnityEventTools.RemovePersistentListener(button.onClick,i);
                UnityEventTools.AddStringPersistentListener(button.onClick,new UnityAction<string>(backing.SendCustomEvent),button.name.Substring(4));Record(button);
            }
            var ev=second.opacitySlider.onValueChanged;
            for(int i=ev.GetPersistentEventCount()-1;i>=0;i--)UnityEventTools.RemovePersistentListener(ev,i);
            UnityEventTools.AddStringPersistentListener(ev,new UnityAction<string>(backing.SendCustomEvent),"ApplyMirrorOpacity");
            FitTouchSurface(panel);Sync(second);
            var access=T("KitchenSealedRooflight").GetComponent<JejuAtticAccess>();access.windowWallMirror=second;Sync(access);
            // Transfer the postcard shelf, both brackets and the plant to the opposite jamb as one assembly.
            var nook=T("RidgeWindowNook");var f=nook.GetComponent<MeshFilter>();var mesh=Object.Instantiate(f.sharedMesh);
            var verts=mesh.vertices;var norms=mesh.normals;var normalsRotation=Quaternion.Euler(0,180,0);
            for(int i=0;i<verts.Length;i++){
                var pt=nook.TransformPoint(verts[i]);
                if(pt.x<1.064f||pt.x>1.89f||pt.y<5.65f||pt.y>6.173f||pt.z<1.385f||pt.z>1.71f)continue;
                pt=V(2.96f-pt.x,pt.y,-pt.z);verts[i]=nook.InverseTransformPoint(pt);
                norms[i]=nook.InverseTransformDirection(normalsRotation*nook.TransformDirection(norms[i]));
            }
            mesh.vertices=verts;mesh.normals=norms;mesh.RecalculateTangents();mesh.RecalculateBounds();f.sharedMesh=SaveBlockMesh(mesh,"RidgePostcardShelf");Record(f);
        }

        static void FitDeskMicrophone(){
            var capsule=T("BoomMic_SM7B_Windscreen");var head=capsule.GetComponent<Renderer>().bounds.center;
            var body=T("BoomMic_SM7B_Body").GetComponent<Renderer>().bounds.center;
            var seat=T("Chair_Aeron_SeatFrame").GetComponent<Renderer>().bounds.center;
            var target=V(3.856f,1.182f,-2.193f);
            var aim=(seat+V(0,.75f,0)-target).normalized;
            var q=Quaternion.FromToRotation((head-body).normalized,aim);
            foreach(var t in original.Where(t=>t.name.StartsWith("BoomMic_SM7B")||t.name.StartsWith("BoomMic_Yoke"))){
                t.position=target+q*(t.position-head);t.rotation=q*t.rotation;Record(t);
            }
            foreach(var t in original.Where(t=>t.name.StartsWith("BoomMic_UpperStrut")||t.name.StartsWith("BoomMic_LowerStrut")||
                t.name=="BoomMic_TensionKnob"||t.name=="BoomMic_ElbowKnuckle"||t.name=="DeskMicrophoneCable"))Hide(t);
            var assembly=New("DeskArticulatedMicArm",Vector3.zero);
            var clamp=T("BoomMic_Clamp").GetComponent<Renderer>().bounds.center+Vector3.up*.016f;
            var elbow=V(4.35f,1.333f,-2.58f);var yoke=T("BoomMic_YokeTop").GetComponent<Renderer>().bounds.center;
            var metal=M("Mat_MetalDark");var nickel=M("SpringSatinAlloy");
            for(int j=-1;j<=1;j+=2){
                var offset=V(.007f*j,0,.006f*j);
                Beam(assembly,clamp+offset,elbow+offset,.014f,.013f,metal);
                Beam(assembly,elbow+offset,yoke+offset,.012f,.012f,metal);
            }
            foreach(var p in new[]{clamp,elbow,yoke})Detail(assembly,"Pivot",p,V(.037f,.037f,.045f),nickel,PrimitiveType.Sphere);
            Vector3[] cable={V(4.51f,.627f,-2.661f),V(4.572f,.648f,-2.654f),clamp,elbow+V(.009f,-.023f,-.011f),
                elbow+V(-.07f,-.033f,.025f),yoke+V(.023f,-.027f,0),target-aim*.082f};
            for(int i=1;i<cable.Length;i++)Beam(assembly,cable[i-1],cable[i],.004f,.004f,metal);
            BakeDetailGroup(assembly);
            var audio=T("HouseSoundTransmission").GetComponent<JejuRoomAcoustics>();
            var axis=New("DeskMicrophonePickupAxis",target);audio.microphoneCapsule=axis;audio.chairCenter=seat;audio.microphoneAxis=aim;Sync(audio);
        }

        static void StockNoodles(){
            var rice=T("PantryRiceSupply");var b=rice.GetComponent<Renderer>().bounds;
            const float h=.289f,w=.542f,d=.352f;var center=V(b.center.x,b.min.y+h*.5f,b.center.z);
            var carton=New("YukgaejangCase24",center);
            Detail(carton,"Carton",Vector3.zero,V(w,h,d),M("Cardboard"));
            foreach(int side in new[]{-1,1}){
                var front=Detail(carton,"Print",V(0,0,side*(d/2+.0008f)),V(w-.003f,h-.003f,1),Surface("YukgaejangFront",Color.white,.1f,0,"YukgaejangFront"),PrimitiveType.Quad);
                front.localRotation=Quaternion.Euler(0,side<0?0:180,0);
                var end=Detail(carton,"Print",V(side*(w/2+.0008f),0,0),V(d-.003f,h-.003f,1),Surface("YukgaejangEnd",Color.white,.1f,0,"YukgaejangEnd"),PrimitiveType.Quad);
                end.localRotation=Quaternion.Euler(0,-90*side,0);
            }
            var lid=Detail(carton,"Lid",V(0,h*.5f+.0005f,0),V(w,d,1),Surface("YukgaejangLid",Color.white,.1f,0,"YukgaejangLid"),PrimitiveType.Quad);
            lid.localRotation=Quaternion.Euler(90,0,0);BakeDetailGroup(carton);
            rice.position+=Vector3.up*(h+.0005f);Record(rice);
        }

        static bool FitStudioWallAndMicrophone(){
            if(root.Find("RidgeCurtainMirror"))return false;
            FitStudioMirrors();FitDeskMicrophone();StockNoodles();ServePancake();
            var roster=original.Select(t=>t.GetComponent<JejuPlayerRosterController>()).First(c=>c);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(roster);backing.SyncMethod=VRC.SDKBase.Networking.SyncType.Manual;Record(backing);
            return true;
        }
    }
}
