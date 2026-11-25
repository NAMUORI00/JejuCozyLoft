using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;
using Object=UnityEngine.Object;
namespace JejuCozyLoft.Editor{
public static partial class JejuGuestLayout{
    static void FitBedMirror(){
        var main=root.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<JejuMirrorController>(true)).First(c=>c.televisionFeed);
        var pos=V(-.26f,2.572f,-1.165f);var delta=pos-V(-2.22f,2.25f,-2.48f);
        foreach(var id in new[]{"Loft_Bedside_Lamp","Loft_MoodLamp_Ring","Loft_MoodLamp_Base","Lamp_LoftBedside"}){var t=T(id);t.position+=delta;Record(t);}
        var wood=M("Mat_WalnutVeneer");
        Shape("BedsideTableTop",pos+Vector3.down*.014f,V(.327f,.028f,.292f),wood,true);
        Shape("BedsidePedestal",V(pos.x,2.406f,pos.z),V(.27f,.307f,.25f),wood,true);
        var view=Object.Instantiate(main.mirrorLQ,root);view.name="RecliningCeilingMirror";view.transform.SetPositionAndRotation(V(-.95f,4.05f,-2.025f),Quaternion.LookRotation(Vector3.up,Vector3.right));view.transform.localScale=V(1.23f,1.78f,1);MirrorMode(view,false,512,null);
        view.SetActive(false);main.bedMirror=view;
        var panel=(RectTransform)Object.Instantiate(T("Mirror_SidePanel_Canvas"),root);panel.name="BedsideMirrorControl";
        foreach(var c in panel.Cast<Transform>().ToArray())Object.DestroyImmediate(c.gameObject);
        var font=T("Mirror_SidePanel_Canvas").GetComponentInChildren<Text>(true).font;
        panel.SetPositionAndRotation(V(-.402f,2.488f,-1.16f),Quaternion.LookRotation(new Vector3(.97f,-.24f,0),Vector3.up));panel.sizeDelta=new Vector2(228,90);panel.localScale=Vector3.one*.00107f;
        var box=panel.GetComponent<BoxCollider>();if(box){box.size=V(228,90,5);box.isTrigger=true;}
        main.bedMirrorLabel=JejuWorldBuilder.MakeUdonButton(panel,font,"천장 거울 · 꺼짐",Vector2.zero,new Vector2(223,85),new Color(.18f,.28f,.25f),main,"ToggleBedMirror");Sync(main);
    }
}}

