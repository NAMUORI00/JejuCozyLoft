using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace JejuCozyLoft.Editor {
public static partial class JejuGuestLayout {
    static void MirrorMode(GameObject obj,bool avatars,int resolution,Material transparent){
        var mirror=obj.GetComponents<Component>().First(c=>c.GetType().Name.Contains("MirrorReflection"));
        var data=new SerializedObject(mirror);
        var mask=data.FindProperty("m_ReflectLayers");
        int players=LayerMask.GetMask("Player","MirrorReflection");
        mask.intValue=avatars?players:((mask.intValue|players)&~LayerMask.GetMask("PlayerLocal"));
        var rp=data.FindProperty("mirrorResolution");rp.enumValueIndex=Array.IndexOf(rp.enumNames,resolution==0?"Auto":"X"+resolution);
        data.FindProperty("TurnOffMirrorOcclusion").boolValue=true;
        if(avatars){
            data.FindProperty("customShader").objectReferenceValue=Shader.Find("Jeju/AvatarOnlyMirror");
            data.FindProperty("cameraClearFlags").enumValueIndex=Array.IndexOf(data.FindProperty("cameraClearFlags").enumNames,"SolidColor");
            data.FindProperty("customClearColor").colorValue=Color.clear;
            var r=obj.GetComponent<MeshRenderer>();r.sharedMaterial=transparent;Record(r);
        }
        data.ApplyModifiedPropertiesWithoutUndo();Record(mirror);
    }
    static void CloseLoungeCloth(){
        var door=T("Terrace_Curtains_InteractTrigger").GetComponent<JejuDoorController>();
        var fabric=Surface("LivingBlackoutCotton",new Color(.22f,.205f,.19f),.10f);
        fabric.shader=Shader.Find("Jeju/BlackoutLinen");fabric.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"PercaleWeave.jpg");
        fabric.SetColor("_Color",new Color(.23f,.216f,.20f));fabric.SetFloat("_Pattern",0);Record(fabric);
        var star=M("BlackoutLinen");star.SetFloat("_Pattern",1);Record(star);
        for(int i=0;i<2;i++){
            var t=i==0?door.slideLeafMid:door.slideLeafLead;var r=t.GetComponent<MeshRenderer>();r.sharedMaterial=fabric;Record(r);
            Vector3 op=i==0?door.midOpenLocalPos:door.leadOpenLocalPos, os=i==0?door.midOpenLocalScale:door.leadOpenLocalScale;
            t.localPosition=op;t.localScale=os;
            float left=i==0?-.79f:-2.27f,right=i==0?.80f:-.69f;var scale=os;
            int widthAxis=Mathf.Abs(t.TransformDirection(Vector3.right).x)>.5f?0:2;
            scale[widthAxis]*=(right-left)/r.bounds.size.x;scale.y*=2.10f/r.bounds.size.y;t.localScale=scale;
            t.position+=V((left+right)*.5f,1.085f,i==0?-2.591f:-2.702f)-r.bounds.center;
            var cp=t.localPosition;if(i==0){door.midClosedLocalPos=cp;door.midClosedLocalScale=scale;}else{door.leadClosedLocalPos=cp;door.leadClosedLocalScale=scale;}
            t.localPosition=op;t.localScale=os;Record(t);
            var grip=T(i==0?"LinenReturnGrip":"LinenRailGrip").GetComponent<JejuRailGrip>();grip.closedPoint=V(i==0?left:right,1.25f,-2.55f);Sync(grip);
        }
        Sync(door);
    }
    static bool RepairReflectionShaders(Scene scene){
        bool changed=false;
        var controls=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<JejuMirrorController>(true));
        foreach(var ctrl in controls){
            foreach(var item in new[]{ctrl.vanityMirror}){
                if(!item || ctrl.separateWallMenus)continue;
                var mirror=item.GetComponents<Component>().First(x=>x.GetType().Name.Contains("MirrorReflection"));
                var state=new SerializedObject(mirror);var shaderSlot=state.FindProperty("customShader");
                var shader=Shader.Find(item==ctrl.vanityMirror?"Jeju/SilveredVanity":"Jeju/AvatarOnlyMirror");
                if(shaderSlot.objectReferenceValue!=shader){
                    shaderSlot.objectReferenceValue=shader;state.ApplyModifiedPropertiesWithoutUndo();Record(mirror);changed=true;
                }
                var renderer=item.GetComponent<MeshRenderer>();
                bool inFrontOfTV=item==ctrl.tvWideLQ||item==ctrl.tvWideHQ||item==ctrl.tvWideTransparent;
                string name=item==ctrl.vanityMirror?"SpringVanityGlass":inFrontOfTV?"SpringVideoAvatarGlass":"ClearAvatarReflection";
                var mat=M(name);
                if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,F+name+".mat");changed=true;}
                if(mat.shader!=shader){mat.shader=shader;Record(mat);changed=true;}
                if(inFrontOfTV && mat.renderQueue!=4030){mat.renderQueue=4030;Record(mat);changed=true;}
                if(renderer.sharedMaterial!=mat){renderer.sharedMaterial=mat;Record(renderer);changed=true;}
            }
        }
        return changed;
    }
    internal static bool RemoveLegacyMediaPanel(Transform fixtures)
    {
        bool changed = false;
        foreach (var name in new[] { "MediaConsoleLocalControls", "MediaConsoleControlHousing" })
        {
            var child = fixtures.Find(name);
            if (!child) continue;
            Object.DestroyImmediate(child.gameObject);
            changed = true;
        }
        return changed;
    }

    internal static void PreviewFilmDefault(JejuComfortPanelController panel)
    {
        for (int i = 0; i < panel.filterVolumes.Length; i++)
            SetActive(panel.filterVolumes[i], i == 0);
        SetActive(panel.defaultGrade, true);
        SetActive(panel.sunLightComfortObject, false);
        SetActive(panel.sunLightHighSpecObject, true);
        foreach (var accent in panel.pcPhotoAccentObjects) SetActive(accent, true);
        SetLabel(panel.highSpecButtonLabel, "필터: 필름");
        SetLabel(panel.comfortStatusLabel, "밝기: 보통  |  필터: 필름");
        void SetActive(GameObject obj, bool active)
        {
            if (!obj || obj.activeSelf == active) return;
            obj.SetActive(active);
            Record(obj);
        }
        void SetLabel(Text label, string value)
        {
            if (!label || label.text == value) return;
            label.text = value;
            Record(label);
        }
    }

    static bool FitAvatarViews(Scene scene){
        bool removed = RemoveLegacyMediaPanel(root);
        if(root.Find("TVFrontAvatarLQ"))return RepairReflectionShaders(scene) || removed;
        var controls=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<JejuMirrorController>(true)).ToArray();
        var main=controls.Single(c=>c.televisionFeed);var glazing=controls.Single(c=>c.name=="GlazingMirrorSystem");
        var shader=Shader.Find("Jeju/AvatarOnlyMirror");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Missing stereo avatar shader");
        var mat=M("ClearAvatarReflection");if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,F+"ClearAvatarReflection.mat");}
        foreach(var ctrl in controls){
            MirrorMode(ctrl.mirrorLQ,false,512,mat);MirrorMode(ctrl.mirrorHQ,false,0,mat);MirrorMode(ctrl.mirrorCutout,true,0,mat);
            ctrl.defaultFullLength=ctrl==main;ctrl.startEnabledLQ=ctrl==main;Sync(ctrl);
        }
        GameObject Television(string name,int resolution){
            var go=Object.Instantiate(glazing.mirrorCutout,root);go.name=name;
            go.transform.SetPositionAndRotation(V(-.72f,1.07f,1.94f),Quaternion.identity);
            go.transform.localScale=glazing.mirrorCutout.transform.lossyScale;
            foreach(var c in go.GetComponentsInChildren<Collider>(true)){c.enabled=false;Record(c);}
            MirrorMode(go,true,resolution,mat);go.SetActive(false);return go;
        }
        main.tvWideLQ=Television("TVFrontAvatarLQ",512);
        main.tvWideHQ=Television("TVFrontAvatarHQ",1024);
        main.tvWideTransparent=Television("TVFrontAvatarTransparent",0);
        var panel=(RectTransform)T("Mirror_SidePanel_Canvas");
        var font=panel.GetComponentInChildren<Text>(true).font;
        var green=new Color(.23f,.37f,.32f);var dark=new Color(.36f,.25f,.24f);
        foreach(var child in panel.Cast<Transform>().Where(x=>x.GetComponent<Button>()).ToArray())Object.DestroyImmediate(child.gameObject);
        panel.sizeDelta=new Vector2(310,446);panel.position=V(1.76f,1.22f,2.756f);panel.localScale=Vector3.one*.00139f;
        var box=panel.GetComponent<BoxCollider>();if(box)box.size=V(310,446,4);
        var back=Shape("TVMirrorWallControlBacking",panel.position+Vector3.forward*.013f,V(.449f,.644f,.022f),M("TabletShell"));
        var title=panel.Find("MirrorTitle").GetComponent<Text>();title.text="TV 앞 거울";title.rectTransform.anchoredPosition=new Vector2(0,172);
        main.tvWideStatus=panel.Find("MirrorSideLabel").GetComponent<Text>();main.tvWideStatus.rectTransform.anchoredPosition=new Vector2(0,119);main.tvWideStatus.text="TV 앞 거울 · 꺼짐";
        main.mirrorStatusLabels=new Text[0];
        string[] events={"SetTVWideOff","SetTVWideLQ","SetTVWideHQ","SetTVWideTransparent"};string[] labels={"끄기","LQ","HQ","투명 · 아바타"};
        for(int i=0;i<4;i++)JejuWorldBuilder.MakeUdonButton(panel,font,labels[i],new Vector2(0,58-65*i),new Vector2(248,53),i==0?dark:green,main,events[i]);
        Record(panel);Record(title);Record(main.tvWideStatus);if(box)Record(box);Sync(main);
        foreach(var c in controls)c.SuspendViews();main.RestoreDefaultIfIdle();
        foreach(var c in controls){Record(c.mirrorLQ);Sync(c);}
        CloseLoungeCloth();return true;
    }
}
}
