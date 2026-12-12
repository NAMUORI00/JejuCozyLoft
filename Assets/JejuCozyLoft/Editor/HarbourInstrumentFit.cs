using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UdonSharpEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using JejuCozyLoft;
using O=UnityEngine.Object;
using U=VRC.Udon.UdonBehaviour;

// Reuses the original persistent VRChat button events and per-visitor render settings.
public static class HarbourInstrumentFit
{
    static Color Hue(string hex){
        if(!ColorUtility.TryParseHtmlString("#"+hex,out var c))throw new Exception(hex);
        return c;
    }
    static void Fit(RectTransform t,float x,float y,float w,float h){
        t.anchorMin=t.anchorMax=t.pivot=new Vector2(.5f,.5f);
        t.anchoredPosition3D=new Vector3(x,y,0);t.sizeDelta=new Vector2(w,h);
        t.localScale=Vector3.one;
    }
    static void Ink(Text title,string value,int size,TextAnchor align=TextAnchor.MiddleCenter){
        title.text=value;title.fontSize=size;title.color=Hue("F6EFD9");title.resizeTextForBestFit=false;
        title.alignment=align;title.supportRichText=false;title.raycastTarget=false;
        title.horizontalOverflow=HorizontalWrapMode.Wrap;title.verticalOverflow=VerticalWrapMode.Truncate;
    }
    static void Tint(Button b,Color shade){
        b.transition=Selectable.Transition.ColorTint;
        var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.24f,1.28f,1.25f,1);
        colors.pressedColor=new Color(.75f,.85f,.82f);colors.selectedColor=Color.white;
        colors.fadeDuration=.075f;b.colors=colors;
        var face=b.GetComponent<Image>();face.color=shade;face.raycastTarget=true;
        var n=b.navigation;n.mode=Navigation.Mode.None;b.navigation=n;
    }
    static Image Mark(Transform b){
        Transform old=b.Find("Mode indicator");
        if(!old){
            old=new GameObject("Mode indicator",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).transform;
            old.SetParent(b,false);old.gameObject.layer=b.gameObject.layer;
        }
        var dot=old.GetComponent<Image>();dot.color=Hue("ABDCC7");dot.raycastTarget=false;return dot;
    }
    static void SizeHit(RectTransform menu){
        var box=menu.GetComponent<BoxCollider>();
        if(!box)throw new Exception("No UI shape: "+menu.name);
        float depth=.008f/menu.lossyScale.z;
        box.center=Vector3.forward*depth*.5f;
        box.size=new Vector3(menu.rect.width,menu.rect.height,depth);
    }
    static bool Screen(JejuMirrorController c){
        if(!c.opacitySlider)return false;
        var menu=(RectTransform)c.opacitySlider.transform.parent;
        bool tv=menu.name=="Mirror_SidePanel_Canvas";
        bool hall=menu.name=="HallMirrorPanel";
        bool bath=menu.name=="VanityMirrorPanel";
        bool tide=menu.name=="Mirror options";
        bool under=tide && menu.position.y<-.2f;
        bool attic=menu.name=="HideoutMirrorMenu";
        bool camp=menu.name=="CampMirrorControls";
        bool landscape=tv||hall||bath||tide||attic;
        var title=menu.Find("MirrorTitle").GetComponent<Text>();
        var state=menu.Find("MirrorSideLabel").GetComponent<Text>();
        var buttons=menu.GetComponentsInChildren<Button>(true);
        if(buttons.Length!=4)throw new Exception("Unexpected actions: "+menu.name+" "+buttons.Length);
        if(tv||hall){
            // A single backing holds two equally sized stations along a height-adjustable rail.
            var rail=GameObject.Find("FullLengthMenuRail").transform;
            var shell=rail.Find("TVMirrorWallControlBacking");
            shell.localScale=new Vector3(.449f,.557f,.022f);
            shell.position=new Vector3(rail.position.x,rail.position.y,2.769f);
            menu.localScale=Vector3.one*.001175f;
            menu.position=new Vector3(rail.position.x,rail.position.y+(tv?.135f:-.135f),2.755f);
        }
        if(attic){
            // Leave the volume dials above and return key below fully exposed.
            menu.localScale=Vector3.one*.00103f;
            menu.position=new Vector3(-1.407f,5.927f,.653f);
        }
        if(menu.name=="VerandaWindow_MirrorUI_Canvas"){
            // The wall between the print enclosure and framed picture is clear
            // at hand height. Move the control, its trim and the plate together.
            foreach(string part in new[]{"VerandaWindow_MirrorUI_Frame","VerandaWindow_MirrorUI_Backplate","VerandaWindow_MirrorUI_Canvas"}){
                var tr=GameObject.Find(part).transform;
                tr.position=new Vector3(1.753f,1.232f,tr.position.z);
            }
            menu.localScale=Vector3.one*.000922f;
        }
        if(bath)menu.localScale=Vector3.one*.00114f;
        if(landscape){
            menu.sizeDelta=new Vector2(364,216);
            title.gameObject.SetActive(tide||attic);
            state.gameObject.SetActive(true);
            if(tide||attic){
                Fit(title.rectTransform,-91f,71,152,40);
                Ink(title,attic?"다락 거울":under?"수중 거울":"창가 거울",24,TextAnchor.MiddleLeft);
                Fit(state.rectTransform,71,71,191,40);
                Ink(state,attic?"꺼짐":"아바타",20,TextAnchor.MiddleRight);
            }else{
                Fit(state.rectTransform,0,71,337,42);
                Ink(state,tv?"TV 앞 거울 · 꺼짐":hall?"전신 거울 · 전체":"욕실 거울 · 전체",23);
            }
        }else{
            title.gameObject.SetActive(true);
            Fit(title.rectTransform,0,174,286,42);Ink(title,title.text,24);
            Fit(state.rectTransform,0,134,286,37);Ink(state,state.text,20);
        }
        // A synced mode name may be longer than the serialized initial state.
        // Keep the whole caption in its bay, even with the fallback Korean typeface.
        state.resizeTextForBestFit=true;
        state.resizeTextMaxSize=state.fontSize;state.resizeTextMinSize=16;
        string[] settings={"끄기","가볍게","전체","아바타"};
        string[] portrait={"끄기","가볍게 · 하늘","전체 · 배경 포함","아바타만"};
        string[] commands=tv?new[]{"SetTVWideOff","SetTVWideLQ","SetTVWideHQ","SetTVWideTransparent"}:
                           new[]{"SetMirrorOff","SetMirrorLQ","SetMirrorHQ","SetMirrorCutout"};
        c.lensPilots=new Image[4];
        for(int j=0;j<4;j++){
            var b=buttons.Single(t=>t.name=="Btn_"+commands[j]);
            if(b.onClick.GetPersistentEventCount()<1||b.onClick.GetPersistentTarget(0)!=UdonSharpEditorUtility.GetBackingUdonBehaviour(c))throw new Exception("Lens binding "+b.name);
            var face=(RectTransform)b.transform;
            float w=landscape?79f:272f;float h=landscape?64f:45f;
            Fit(face,landscape?(j-1.5f)*86f:0,landscape?8:86-52*j,w,h);
            Tint(b,Hue(j==0?"60413F":j==2?"365F60":"344D50"));
            var label=b.GetComponentInChildren<Text>(true);
            Ink(label,landscape?settings[j]:portrait[j],landscape?21:22);
            Fit(label.rectTransform,0,1,w-2,h-2);
            Image mark=Mark(face);c.lensPilots[j]=mark;
            if(landscape)Fit(mark.rectTransform,0,-25f,36,3.8f);
            else Fit(mark.rectTransform,-121f,0,5,20);
        }
        var slider=(RectTransform)c.opacitySlider.transform;
        var track=(RectTransform)slider.Find("Track");
        var travel=(RectTransform)slider.Find("Handle travel");
        var grip=c.opacitySlider.handleRect;
        var readout=c.opacityReadout;
        if(!track||!travel||!grip||!readout)throw new Exception("Mirror slider");
        float bar=landscape?190:269;
        Fit(slider,landscape?74:0,landscape?-65:-162,bar,59);
        Fit(track,0,0,bar-22,9);Fit(travel,0,0,bar-22,47);
        track.GetComponent<Image>().color=Hue("6E9490");
        grip.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,20);grip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,34);grip.GetComponent<Image>().color=Hue("F5D69C");
        Fit(readout.rectTransform,landscape?-98:0,landscape?-65:-113,landscape?143:260,40);
        Ink(readout,"불투명도  "+Mathf.RoundToInt(c.opacitySlider.value*100)+"%",landscape?18:19);
        var n=c.opacitySlider.navigation;n.mode=Navigation.Mode.None;c.opacitySlider.navigation=n;
        if(camp){
            // Dual-use seated/standing stand. Concentrate the controls in its upper half.
            Fit(title.rectTransform,0,178,280,34);Ink(title,"캠핑 거울",22);
            Fit(state.rectTransform,0,141,280,34);
            int row=0;
            foreach(string cmd in commands){
                var b=buttons.Single(t=>t.name=="Btn_"+cmd);
                Fit((RectTransform)b.transform,(row%2==0?-69:69),87-61*(row/2),130,52);
                var label=b.GetComponentInChildren<Text>(true);Ink(label,settings[row],21);
                Fit(label.rectTransform,0,2,124,46);
                Fit(c.lensPilots[row].rectTransform,0,-20,52,4);row++;
            }
            Fit(readout.rectTransform,0,-28,253,41);
            Fit(slider,0,-76,268,53);
        }
        SizeHit(menu);
        int mode=tv?0:tide?3:c.proximityMenu?2:(c.mirrorHQ&&c.mirrorHQ.activeSelf?2:c.mirrorLQ&&c.mirrorLQ.activeSelf?1:c.mirrorCutout&&c.mirrorCutout.activeSelf?3:0);
        for(int k=0;k<4;k++)c.lensPilots[k].enabled=k==mode;
        UdonSharpEditorUtility.CopyProxyToUdon(c);
        return true;
    }
    public static void FitPanels(){
        string scene=SceneManager.GetActiveScene().path;
        bool tide=scene=="Assets/TideHouse/Scenes/JejuTideHouse.unity";
        if(!tide&&scene!="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity")throw new Exception("Wrong scene");
        int count=0;
        foreach(var c in O.FindObjectsOfType<JejuMirrorController>(true))if(Screen(c))count++;
        if(count!=(tide?2:8))throw new Exception("Station count "+count);
        if(!tide){
            foreach(string key in new[]{"Spawn_ControlPanel_Canvas","RidgeHouseMenu"}){
            var clock=GameObject.Find(key).transform;
            var next=clock.Find("Btn_SetGlobalTime").GetComponentInChildren<Text>(true);
            next.text="자동 시간";
            clock.Find("Title").GetComponent<Text>().text="함께 쓰는 시간과 날씨";
            clock.Find("Sec1").GetComponent<Text>().text="소품과 영상";
            clock.Find("Btn_CycleWeatherMode").GetComponentInChildren<Text>(true).text="날씨  ·  자동";
            foreach(var b in clock.GetComponentsInChildren<Button>(true))if(b.gameObject.activeSelf){
                Tint(b,Hue(b.name.Contains("Night")?"354764":b.name.Contains("Sunset")?"855035":b.name.Contains("Reset")?"60413F":"355C59"));
                var text=b.GetComponentInChildren<Text>();
                if(text)Ink(text,text.text,32);
            }
            }
        }
        Canvas.ForceUpdateCanvases();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("PEARL_LENS "+count+" independent panels");
    }
}
