using System.Linq;
using UnityEngine;
using UnityEditor;
using VRC.SDK3.Components;
using UdonSharpEditor;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static void BuildBeachWalk(Vector3[] p,Transform trim,Material steel,Material stone)
        {
            var descriptor=Object.FindObjectOfType<VRCSceneDescriptor>();
            descriptor.RespawnHeightY=Mathf.Min(-6.25f,descriptor.RespawnHeightY);
            Record(descriptor);
            var wood=M("Mat_WoodDark");var light=M("ResidentialConcrete");
            var guard=New("Promenade bounds",Vector3.zero);
            int At(float x)=>Enumerable.Range(0,p.Length).OrderBy(i=>Mathf.Abs(x-p[i].x)).First();
            Vector3 On(int i,float d,float h)=>p[i]-IslandDrive.Inland(p,i)*d+Vector3.up*h;
            void Limit(Vector3 a,Vector3 b)
            {
                var t=New("Walking edge",(a+b)*.5f+Vector3.up*1.51f,guard);
                t.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(b-a,Vector3.up));
                t.gameObject.AddComponent<BoxCollider>().size=V(.132f,3.66f,Vector3.Distance(a,b)+.15f);
            }
            int first=At(-22.8f),last=At(22.8f);
            for(int i=first;i<last;i+=2)
            {
                int j=Mathf.Min(i+2,last);
                Limit(On(i,2.41f,0),On(j,2.41f,0));
                Limit(On(i,IslandDrive.OuterEdge(p[i],false)-.26f,0),On(j,IslandDrive.OuterEdge(p[j],false)-.26f,0));
            }
            foreach(int i in new[]{first,last}){
                var a=On(i,2.39f,0);var b=On(i,IslandDrive.OuterEdge(p[i],false)-.38f,0);
                Limit(a,b);
                Beam(trim,a+Vector3.up*.36f,b+Vector3.up*.36f,.34f,.56f,stone);
                Beam(trim,a+Vector3.up*.65f,b+Vector3.up*.65f,.352f,.058f,light);
            }
            // Individual muted posts on the red edge. Keep the middle free for two walkers.
            for(int i=At(-26);i<=At(26);i+=3)
            {
                var m=i%4==0?wood:i%4==1?M("Mat_CamelliaRed"):steel;
                var a=On(i,2.483f,.086f);
                Detail(trim,"Kerb post",a+Vector3.up*.313f,V(.108f,.313f,.108f),m,PrimitiveType.Cylinder);
                Detail(trim,"Sleeve",a+Vector3.up*.549f,V(.115f,.026f,.115f),light,PrimitiveType.Cylinder);
            }
            foreach(float x in new[]{-15.4f,12.86f})
            {
                int i=At(x);var side=IslandDrive.Inland(p,i);
                var tangent=Vector3.Cross(Vector3.up,side);
                var seat=On(i,3.01f,.51f);
                for(int j=-1;j<=1;j++){
                    var board=seat+side*(j*.163f);
                    Beam(trim,board-tangent*.97f,board+tangent*.97f,.151f,.058f,wood);
                }
                foreach(float f in new[]{-.742f,.742f}){
                    var q=seat+tangent*f;
                    Beam(trim,q-side*.204f-Vector3.up*.229f,q+side*.204f-Vector3.up*.229f,.128f,.416f,stone);
                    var leg=q+side*.211f;
                    Beam(trim,leg-Vector3.up*.12f,leg+Vector3.up*.426f,.052f,.055f,steel);
                }
                foreach(float h in new[]{.234f,.386f}){
                    var board=seat+side*.178f+Vector3.up*h;
                    Beam(trim,board-tangent*.97f,board+tangent*.97f,.052f,.126f,wood);
                }
            }
            var home=New("Loft walk landing",V(-1.21f,.087f,-3.69f));
            var beach=New("Coast walk landing",On(At(-5.2f),4.13f,.156f));
            beach.rotation=Quaternion.Euler(0,146,0);
            var font=AssetDatabase.LoadAssetAtPath<Font>(A+"Fonts/NanumGothic-Bold.ttf");
            void Sign(string name,string label,Vector3 center,Vector3 facing,Transform target)
            {
                var t=New(name,center);
                t.rotation=Quaternion.LookRotation(-facing);
                Detail(t,"Post",V(0,-.48f,.008f),V(.048f,.93f,.046f),wood);
                Detail(t,"Direction",Vector3.zero,V(.45f,.142f,.043f),wood);
                var face=New("Enamel lettering",center+facing*.023f,t);
                face.localRotation=Quaternion.identity;
                var canvas=face.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                var rt=(RectTransform)canvas.transform;rt.sizeDelta=new Vector2(450,144);rt.localScale=Vector3.one*.001f;
                var text=JejuWorldBuilder.MakeLabel(rt,font,"Route",label,Vector2.zero,rt.sizeDelta,54,FontStyle.Bold,new Color(.95f,.92f,.78f));
                text.resizeTextMaxSize=54;text.raycastTarget=false;
                t.gameObject.AddComponent<BoxCollider>().size=V(.46f,.195f,.068f);
                var button=t.gameObject.AddUdonSharpComponent<JejuShoreWalk>();
                button.destination=target;button.InteractionText=label+" 이동";Sync(button);
                var ub=UdonSharpEditorUtility.GetBackingUdonBehaviour(button);ub.proximity=2.6f;
                var data=new SerializedObject(ub);
                data.FindProperty("interactText").stringValue=name=="Beach walk sign"?"해안 산책로로 이동":"집으로 돌아가기";
                data.ApplyModifiedPropertiesWithoutUndo();Record(ub);
            }
            Sign("Beach walk sign","해안 산책로",V(-2.405f,1.035f,-4.568f),Vector3.forward,beach);
            foreach(float x in new[]{-19.67f,-3.58f,19.56f}){
                int i=At(x);
                Sign("Return to loft","집으로",On(i,2.86f,1.023f),-IslandDrive.Inland(p,i),home);
            }
        }
    }
}
