using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UdonSharpEditor;
using VRC.SDKBase;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitWallMirrors()
        {
            var main = original.Select(t=>t.GetComponent<JejuMirrorController>()).First(c=>c && c.defaultFullLength);
            if (main.separateWallMenus) return false;
            var source = T("JejuTerraceMirrorSystem").GetComponent<JejuMirrorController>();
            var template = (RectTransform)T("HideoutMirrorMenu");
            foreach (bool bath in new[]{false,true}) {
                string id = bath ? "Vanity" : "Hall";
                var anchor = New(id+"MirrorOptions",Vector3.zero);
                var c = anchor.gameObject.AddUdonSharpComponent<JejuMirrorController>();
                c.proximityMenu = true;
                c.mirrorHQ = bath ? main.vanityMirror : main.mirrorHQ;
                GameObject Variant(GameObject model,string name) {
                    var view = Object.Instantiate(model, c.mirrorHQ.transform.parent);
                    view.name = id + name;
                    view.transform.SetPositionAndRotation(c.mirrorHQ.transform.position,c.mirrorHQ.transform.rotation);
                    view.transform.localScale = c.mirrorHQ.transform.localScale;
                    foreach(var hit in view.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(hit);
                    return view;
                }
                c.mirrorLQ = bath ? Variant(source.mirrorLQ,"MirrorLQ") : main.mirrorLQ;
                c.mirrorCutout = bath ? Variant(source.mirrorCutout,"MirrorCutout") : main.mirrorCutout;
                var views = new[]{c.mirrorLQ,c.mirrorHQ,c.mirrorCutout};
                var presets = new[]{source.mirrorLQ,source.mirrorHQ,source.mirrorCutout};
                for(int i=0;i<views.Length;i++) {
                    var dest=views[i].GetComponent<VRC_MirrorReflection>(); var sample=presets[i].GetComponent<VRC_MirrorReflection>();
                    EditorUtility.CopySerialized(sample,dest); Record(dest);
                    var renderer=views[i].GetComponent<Renderer>(); renderer.sharedMaterial=presets[i].GetComponent<Renderer>().sharedMaterial;Record(renderer);
                    views[i].SetActive(false);Record(views[i]);
                }
                c.adjustableViews = views.Select(v=>v.GetComponent<Renderer>()).ToArray();
                var menu=Object.Instantiate(template,anchor); menu.name=id+"MirrorPanel";
                menu.sizeDelta=new Vector2(352,96);
                menu.SetPositionAndRotation(bath ? V(-4.65f,.984f,.543f) : V(.99f,.222f,2.732f),c.mirrorHQ.transform.rotation);
                menu.localScale=Vector3.one*.00105f;
                menu.Find("MirrorTitle").gameObject.SetActive(false);
                var status=menu.Find("MirrorSideLabel").GetComponent<Text>();
                status.gameObject.SetActive(false);c.mirrorStatusLabels=new[]{status};
                var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(c);
                string[] actions={"SetMirrorOff","SetMirrorLQ","SetMirrorHQ","SetMirrorCutout"};
                string[] labels={"끄기","LQ","HQ","컷아웃"};
                for(int i=0;i<actions.Length;i++) {
                    var btn=menu.Find("Btn_"+actions[i]).GetComponent<Button>();
                    var rt=(RectTransform)btn.transform;rt.sizeDelta=new Vector2(80,39);
                    rt.anchoredPosition=new Vector2((i-1.5f)*85,23);
                    var label=btn.GetComponentInChildren<Text>(); label.text=labels[i];label.fontSize=20;
                    for(int j=btn.onClick.GetPersistentEventCount()-1;j>=0;j--) UnityEventTools.RemovePersistentListener(btn.onClick,j);
                    UnityEventTools.AddStringPersistentListener(btn.onClick,new UnityAction<string>(backing.SendCustomEvent),actions[i]);Record(btn);
                }
                c.opacitySlider=menu.GetComponentInChildren<Slider>();
                ((RectTransform)c.opacitySlider.transform).anchoredPosition=new Vector2(45,-22);
                c.opacityReadout=menu.Find("OpacityReadout").GetComponent<Text>();
                c.opacityReadout.rectTransform.anchoredPosition=new Vector2(-110,-22);
                c.opacityReadout.rectTransform.sizeDelta=new Vector2(112,40);c.opacityReadout.fontSize=14;
                var changed=c.opacitySlider.onValueChanged;
                for(int i=changed.GetPersistentEventCount()-1;i>=0;i--)UnityEventTools.RemovePersistentListener(changed,i);
                UnityEventTools.AddStringPersistentListener(changed,new UnityAction<string>(backing.SendCustomEvent),"ApplyMirrorOpacity");
                c.opacitySlider.SetValueWithoutNotify(bath?.86f:1f);Record(c.opacitySlider);
                FitTouchSurface(menu);Sync(c);
            }
            foreach(var trigger in original.Select(t=>t.GetComponent<JejuMirrorController>()).Where(c=>c && c.vanityOwner==main)){
                trigger.vanityOwner=null; Sync(trigger);
            }
            main.separateWallMenus=true; Sync(main);
            // Budget per eye. Keep both avatar layers and all visible scene geometry in HQ.
            foreach(var m in root.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VRC_MirrorReflection>(true))) {
                var so=new SerializedObject(m);
                var res=so.FindProperty("mirrorResolution");
                bool avatarOnly=(m.m_ReflectLayers.value & (1<<0))==0;
                res.enumValueIndex=Array.IndexOf(res.enumNames,avatarOnly?"X512":"X1024");
                so.FindProperty("m_DisablePixelLights").boolValue=true;
                var aa=so.FindProperty("maximumAntialiasing");
                aa.intValue=2;
                so.ApplyModifiedPropertiesWithoutUndo();Record(m);
            }
            return true;
        }
    }
}
