using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.Events;
using UdonSharpEditor;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FinishBedHeadAndGuard()
        {
            if(root.Find("LoftGuardFrontCollision"))return false;
            var shift=Vector3.right*1.46f;
            foreach(var n in new[]{"Loft_BedOutlet_Out_+0.026","Loft_BedOutlet_Out_-0.026","Loft_BedOutlet_Plate","Loft_BedDimmer_Plate","Loft_BedDimmer_Rocker"}){
                var part=T(n);part.position+=shift;Record(part);
            }
            foreach(var part in original.Where(t=>t&&t.name.StartsWith("Loft_Guard")))
                foreach(var collider in part.GetComponents<Collider>()){collider.enabled=false;Record(collider);}
            // From floor to the roof, on the two guard lines only. The top is buried inside
            // the roof so jumping never reaches a horizontal standing surface from the loft.
            void Barrier(string id,float x0,float x1,float z0,float z1){
                float Top(float x)=>5.208f-.265f*Mathf.Abs(x-.65f);
                const float bottom=2.244f;
                var mesh=new Mesh{name=id};
                mesh.vertices=new[]{V(x0,bottom,z0),V(x1,bottom,z0),V(x1,bottom,z1),V(x0,bottom,z1),V(x0,Top(x0),z0),V(x1,Top(x1),z0),V(x1,Top(x1),z1),V(x0,Top(x0),z1)};
                mesh.triangles=new[]{0,1,2,0,2,3,4,6,5,4,7,6,0,4,5,0,5,1,3,2,6,3,6,7,0,3,7,0,7,4,1,5,6,1,6,2};
                mesh.RecalculateBounds();var col=New(id,Vector3.zero).gameObject.AddComponent<MeshCollider>();
                col.sharedMesh=SaveBlockMesh(mesh,id);col.convex=true;
            }
            Barrier("LoftGuardFrontCollision",-2.49f,.785f,-.838f,-.731f);
            Barrier("LoftGuardSideCollision",.665f,.792f,-2.795f,-.735f);
            return true;
        }
        static bool AddBrightnessWheel(Slider slider,JejuComfortPanelController comfort)
        {
            if(slider.GetComponent<EventTrigger>())return false;
            var trigger=slider.gameObject.AddComponent<EventTrigger>();
            var scroll=new EventTrigger.Entry{eventID=EventTriggerType.Scroll};
            UnityEventTools.AddStringPersistentListener(scroll.callback,new UnityAction<string>(UdonSharpEditorUtility.GetBackingUdonBehaviour(comfort).SendCustomEvent),"ScrollBrightness");
            trigger.triggers.Add(scroll);Record(trigger);
            var reset=slider.transform.parent.Find("Btn_ResetPickups") as RectTransform;
            if(reset){reset.anchoredPosition=new Vector2(-210,reset.anchoredPosition.y);Record(reset);}
            return true;
        }
        static bool OpenUpperLimitAroundHideout()
        {
            var limit=T("UpperLimit");
            var originalLimit=limit.GetComponent<BoxCollider>();
            if(limit.Find("HideoutHeadroom"))return false;
            var outer=originalLimit.bounds;
            var room=T("HideoutFloor").GetComponent<BoxCollider>().bounds;
            var perimeter=New("HideoutHeadroom",outer.center,limit);
            void Strip(float left,float right,float back,float front){
                var part=perimeter.gameObject.AddComponent<BoxCollider>();
                part.center=perimeter.InverseTransformPoint(V((left+right)*.5f,outer.center.y,(back+front)*.5f));
                part.size=V(right-left,outer.size.y,front-back);
            }
            Strip(outer.min.x,room.min.x,outer.min.z,outer.max.z);
            Strip(room.max.x,outer.max.x,outer.min.z,outer.max.z);
            Strip(room.min.x,room.max.x,outer.min.z,room.min.z);
            Strip(room.min.x,room.max.x,room.max.z,outer.max.z);
            originalLimit.enabled=false;Record(originalLimit);
            return true;
        }

        static bool SealRooftopEnvelope()
        {
            var gateway=T("KitchenSealedRooflight").GetComponent<JejuAtticAccess>();
            if(gateway.roomBounds!=null)return false;
            var floor=T("HideoutFloor").GetComponent<BoxCollider>();
            // Thicken outwards to preserve the walkable floor and the sloping interior headroom.
            floor.center+=Vector3.down*.075f;
            floor.size+=V(.16f,.15f,.16f);Record(floor);
            for(int side=-1;side<=1;side+=2){
                var sideWall=T("HideoutSideWall"+side).GetComponent<BoxCollider>();
                sideWall.center+=V(side*.04f,-.025f,0);sideWall.size+=V(.08f,.19f,.14f);Record(sideWall);
                var endWall=T("HideoutEndWall"+side).GetComponent<BoxCollider>();
                endWall.center+=V(0,.11f,side*.04f);endWall.size+=V(.14f,.48f,.08f);Record(endWall);
                var roof=T("HideoutCeiling"+side).GetComponent<BoxCollider>();
                roof.center+=Vector3.up*.055f;roof.size+=V(.11f,.11f,.16f);Record(roof);
            }
            // Keep the landing near the ridge, clear of the mattress, side windows and TV.
            gateway.landing.position=V(.78f,floor.bounds.max.y+.035f,.47f);Record(gateway.landing);
            gateway.roomBounds=T("RidgeRoomBoundary").GetComponent<BoxCollider>();
            var ceiling=T("HideoutCeiling1").GetComponent<BoxCollider>();
            gateway.roofSlope=Mathf.Abs(Mathf.Tan(ceiling.transform.eulerAngles.z*Mathf.Deg2Rad));
            gateway.ridgeHeight=ceiling.transform.position.y+1.08f*gateway.roofSlope-.050f;
            Sync(gateway);
            return true;
        }

        static bool FitHideoutAndControls()
        {
            bool loftChanged=FinishBedHeadAndGuard();
            if(root.Find("RidgeHideout")){
                loftChanged=OpenUpperLimitAroundHideout()||loftChanged;
                loftChanged=FitHideoutTelevision()||loftChanged;
                loftChanged=SealRooftopEnvelope()||loftChanged;
                loftChanged=FurnishRidgeStudio()||loftChanged;
                var card=(RectTransform)T("HideoutMirrorMenu");var mount=V(-1.407f,6.035f,.62f);
                if(Vector3.Distance(card.anchoredPosition3D,mount)>.001f){card.anchoredPosition3D=mount;Record(card);return true;}
                var settingsSlider=T("Spawn_ControlPanel_Canvas").Find("RoomBrightness").GetComponent<Slider>();
                var prefs=original.Select(t=>t?t.GetComponent<JejuComfortPanelController>():null).First(c=>c);
                return AddBrightnessWheel(settingsSlider,prefs)||loftChanged;
            }
            SpringPrefab("RidgeHideout","RidgeHideout",Vector3.zero);
            var vacuum=SpringPrefab("StickVacuum","DockedCordlessV12",V(-3.17f,.001f,-2.657f));
            vacuum.rotation=Quaternion.Euler(0,-90,0);Record(vacuum);
            foreach(var part in new[]{"Home_UnderLoftSw_Plate","Home_UnderLoftSw_Rocker"})Hide(T(part));

            void Box(string id,Vector3 center,Vector3 size){
                var c=New(id,center).gameObject.AddComponent<BoxCollider>();c.size=size;
            }
            Box("HideoutFloor",V(.63f,5.215f,0),V(4.32f,.07f,3.60f));
            OpenUpperLimitAroundHideout();
            Box("RefrigeratorStandingSurface",V(8.03f,1.818f,-.96f),V(.596f,.044f,.576f));
            Box("KitchenCounterStep",V(8.07f,.869f,-.365f),V(.52f,.038f,.44f));
            var glass=M("Mat_GlassClear");
            for(int side=-1;side<=1;side+=2){
                float z=1.8f*side,x=.63f+2.16f*side;
                Box("HideoutEndWall"+side,V(.63f,6.26f,z),V(4.32f,2.04f,.092f));
                Box("HideoutSideWall"+side,V(x,6.23f,0),V(.092f,1.98f,3.60f));
                Shape("RidgePanorama"+side,V(.63f,6.365f,z),V(4.22f,1.36f,.012f),glass);
                Shape("RidgeSideLight"+side,V(x,6.365f,0),V(.014f,1.34f,3.51f),glass);
                var slope=New("HideoutCeiling"+side,V(.63f+side*1.08f,7.337f,0));
                slope.rotation=Quaternion.Euler(0,0,-side*12.4f);slope.gameObject.AddComponent<BoxCollider>().size=V(2.23f,.10f,3.64f);
            }
            var offset=V(.79f,2.94f,1.18f);
            foreach(var name in new[]{"PocketSpring","MattressPiping","MattressPiping.001","DuvetPercale","PillowNorthPercale","PillowSouthPercale"}){
                var originalPart=T(name);var part=Object.Instantiate(originalPart.gameObject,originalPart.parent);
                part.name="Hideout"+name;part.transform.SetParent(root,true);part.transform.position=originalPart.position+offset;
                foreach(var col in part.GetComponents<Collider>())Object.DestroyImmediate(col);
                part.SetActive(true);
                var r=part.GetComponent<Renderer>();r.enabled=true;r.allowOcclusionWhenDynamic=false;
            }
            Box("HideoutMattressSurface",V(-.16f,5.389f,-.84f),V(1.87f,.185f,1.24f));
            var lamp=Lamp("RidgeReadingLight",V(-1.20f,6.36f,.60f),.8f,3.3f);
            var comfort=T("Spawn_ControlPanel_Canvas").GetComponentInChildren<Canvas>(true).gameObject.scene.GetRootGameObjects()
                .SelectMany(o=>o.GetComponentsInChildren<JejuComfortPanelController>(true)).First();
            var weather=comfort.timeWeatherController;weather.interiorLights=weather.interiorLights.Concat(new[]{lamp}).ToArray();Sync(weather);

            var src=T("JejuTerraceMirrorSystem").GetComponent<JejuMirrorController>();
            var mirror=New("HideoutMirrorSystem",Vector3.zero).gameObject.AddUdonSharpComponent<JejuMirrorController>();
            mirror.startEnabledLQ=false;
            GameObject Reflect(GameObject model,string id){
                var view=Object.Instantiate(model,root);view.name="HideoutMirror"+id;
                view.transform.SetPositionAndRotation(V(-1.419f,6.32f,-.20f),Quaternion.LookRotation(Vector3.left));
                view.transform.localScale=V(1.075f,.985f,1);
                foreach(var col in view.GetComponents<Collider>())Object.DestroyImmediate(col);
                view.SetActive(false);return view;
            }
            mirror.mirrorLQ=Reflect(src.mirrorLQ,"LQ");mirror.mirrorHQ=Reflect(src.mirrorHQ,"HQ");mirror.mirrorCutout=Reflect(src.mirrorCutout,"Cutout");
            mirror.adjustableViews=new[]{mirror.mirrorLQ.GetComponent<Renderer>(),mirror.mirrorHQ.GetComponent<Renderer>(),mirror.mirrorCutout.GetComponent<Renderer>()};
            var controllers=new[]{src,src.otherMirror,src.thirdMirror};mirror.otherMirror=controllers[0];mirror.thirdMirror=controllers[1];mirror.atticPeer=controllers[2];
            foreach(var peer in controllers){peer.atticPeer=mirror;Sync(peer);}
            var template=(RectTransform)T("VerandaOutside_MirrorUI_Canvas");
            var menu=Object.Instantiate(template,root);menu.name="HideoutMirrorMenu";menu.localScale=Vector3.one*.00112f;
            menu.rotation=Quaternion.LookRotation(Vector3.left);menu.anchoredPosition3D=V(-1.407f,6.035f,.62f);Record(menu);
            menu.Find("MirrorTitle").GetComponent<Text>().text="다락 거울";
            mirror.mirrorStatusLabels=new[]{menu.Find("MirrorSideLabel").GetComponent<Text>()};
            mirror.opacitySlider=menu.GetComponentInChildren<Slider>(true);mirror.opacityReadout=menu.Find("OpacityReadout").GetComponent<Text>();
            var mirrorBacking=UdonSharpEditorUtility.GetBackingUdonBehaviour(mirror);
            foreach(var button in menu.GetComponentsInChildren<Button>(true)){
                for(int i=button.onClick.GetPersistentEventCount()-1;i>=0;i--)UnityEventTools.RemovePersistentListener(button.onClick,i);
                UnityEventTools.AddStringPersistentListener(button.onClick,new UnityAction<string>(mirrorBacking.SendCustomEvent),button.name.Substring(4));
            }
            void Connect(Slider slider,UdonSharp.UdonSharpBehaviour target,string method){
                var ev=slider.onValueChanged;for(int i=ev.GetPersistentEventCount()-1;i>=0;i--)UnityEventTools.RemovePersistentListener(ev,i);
                UnityEventTools.AddStringPersistentListener(ev,new UnityAction<string>(UdonSharpEditorUtility.GetBackingUdonBehaviour(target).SendCustomEvent),method);
                Record(slider);
            }
            Connect(mirror.opacitySlider,mirror,"ApplyMirrorOpacity");Sync(mirror);
            var rooflight=T("KitchenSealedRooflight");
            var access=rooflight.gameObject.AddUdonSharpComponent<JejuAtticAccess>();access.roomMirror=mirror;
            var hit=rooflight.GetComponent<BoxCollider>();if(!hit)hit=rooflight.gameObject.AddComponent<BoxCollider>();
            hit.enabled=true;access.InteractionText="채광창 살펴보기";
            access.landing=New("HideoutLanding",V(1.60f,5.27f,.63f));access.landing.rotation=Quaternion.Euler(0,215,0);
            access.kitchen=New("HideoutKitchenReturn",V(6.79f,.038f,.12f));
            var font=menu.Find("MirrorTitle").GetComponent<Text>().font;
            RectTransform Panel(string id,Vector2 size,float scale){
                var rt=Object.Instantiate(template,root);rt.name=id;foreach(var c in rt.Cast<Transform>().ToArray())Object.DestroyImmediate(c.gameObject);
                rt.sizeDelta=size;rt.localScale=Vector3.one*scale;var box=rt.GetComponent<BoxCollider>();if(!box)box=rt.gameObject.AddComponent<BoxCollider>();box.size=V(size.x,size.y,2);box.isTrigger=true;
                var img=rt.GetComponent<Image>();if(!img)img=rt.gameObject.AddComponent<Image>();img.color=new Color(.10f,.13f,.14f,.99f);return rt;
            }
            var pad=Panel("SkylightNumberPad",new Vector2(270,351),.0018f);access.keypad=pad.gameObject;
            access.readout=JejuWorldBuilder.MakeLabel(pad,font,"EntryDisplay","비밀번호 입력",new Vector2(0,137),new Vector2(252,46),21,FontStyle.Bold,Color.white);
            var digitColor=new Color(.20f,.29f,.30f);var special=new Color(.31f,.35f,.27f);
            for(int i=0;i<12;i++){
                string value=i==9?"지움":i==10?"0":i==11?"열기":(i+1).ToString();
                string method=i==9?"Backspace":i==11?"Confirm":"Digit"+value;
                JejuWorldBuilder.MakeUdonButton(pad,font,value,new Vector2((i%3-1)*81,78-i/3*51),new Vector2(72,44),i==9||i==11?special:digitColor,access,method);
            }
            JejuWorldBuilder.MakeUdonButton(pad,font,"닫기",new Vector2(0,-134),new Vector2(234,38),digitColor,access,"ClosePad");pad.gameObject.SetActive(false);
            var back=Panel("HideoutReturnPanel",new Vector2(196,62),.00135f);
            back.SetPositionAndRotation(V(-1.418f,5.72f,.62f),Quaternion.LookRotation(Vector3.left));
            JejuWorldBuilder.MakeUdonButton(back,font,"주방으로",Vector2.zero,new Vector2(184,53),digitColor,access,"ReturnToKitchen");
            Sync(access);
            var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(access);backing.proximity=2.65f;Record(backing);
            var boundary=New("RidgeRoomBoundary",V(.63f,6.48f,0)).gameObject;
            var bounds=boundary.AddComponent<BoxCollider>();bounds.size=V(4.25f,2.48f,3.51f);bounds.isTrigger=true;
            var guard=boundary.AddUdonSharpComponent<JejuAtticAccess>();guard.gateway=access;Sync(guard);
            // Do not offer a secondary interaction prompt from the boundary volume.
            UdonSharpEditorUtility.GetBackingUdonBehaviour(guard).DisableInteractive=true;Record(UdonSharpEditorUtility.GetBackingUdonBehaviour(guard));
            var settings=(RectTransform)T("Spawn_ControlPanel_Canvas");
            foreach(var n in new[]{"Btn_SetBrightnessDark","Btn_SetBrightnessComfort","Btn_SetBrightnessBright","Btn_ToggleInteriorLamps","Btn_CycleAudioLevel"}){
                var part=settings.Find(n);if(part)Object.DestroyImmediate(part.gameObject);
            }
            comfort.lampsButtonLabel=null;comfort.audioButtonLabel=null;
            var bright=Object.Instantiate(mirror.opacitySlider,settings);bright.name="RoomBrightness";
            var rtBright=(RectTransform)bright.transform;rtBright.anchoredPosition=new Vector2(-32,-52);rtBright.sizeDelta=new Vector2(514,54);
            ((RectTransform)bright.transform.Find("Track")).sizeDelta=new Vector2(485,8);
            ((RectTransform)bright.handleRect.parent).sizeDelta=new Vector2(485,45);
            bright.value=.5f;comfort.brightnessSlider=bright;
            Connect(bright,comfort,"ApplyBrightnessSlider");AddBrightnessWheel(bright,comfort);
            for(int i=0;i<3;i++){
                var label=JejuWorldBuilder.MakeLabel(settings,font,"BrightnessMark"+i,new[]{"수면","기본","밝음"}[i],new Vector2(-272+i*240,-91),new Vector2(110,26),17,FontStyle.Normal,new Color(.89f,.85f,.75f));label.raycastTarget=false;
            }
            comfort.comfortStatusLabel.text="밝기: 기본  |  필터: 필름";Sync(comfort);
            FitHideoutTelevision();
            SealRooftopEnvelope();
            FurnishRidgeStudio();
            return true;
        }

        static bool FitHideoutTelevision()
        {
            if(root.Find("HideoutTelevision"))return false;
            var living=T("VideoPlayer_Projector");
            var controller=living.GetComponentInChildren<Yamadev.YamaStream.Controller>(true);
            var livingSurface=living.Find("Screen").GetComponent<MeshRenderer>();
            var attic=T("HideoutMirrorSystem").GetComponent<JejuMirrorController>();
            var main=original.Select(t=>t?t.GetComponent<JejuMirrorController>():null).First(c=>c&&c.defaultFullLength);
            const float width=1.20f, height=width*9f/16f;
            var unit=New("HideoutTelevision",V(-1.391f,6.28f,-.22f));
            unit.rotation=Quaternion.LookRotation(Vector3.left);
            Transform Part(string name,Vector3 p,Vector3 size,Material finish,PrimitiveType shape=PrimitiveType.Cube){
                var t=Shape(name,Vector3.zero,size,finish,false,shape).transform;
                t.SetParent(unit,false);t.localPosition=p;return t;
            }
            var charcoal=M("Mat_VRGear_Dark");
            Part("WallMount",V(0,0,.039f),V(.48f,.18f,.045f),charcoal);
            Part("DisplayHousing",V(0,0,.008f),V(width+.032f,height+.032f,.040f),charcoal);
            var screen=Part("Screen",V(0,0,-.014f),V(width,height,1),livingSurface.sharedMaterial,PrimitiveType.Quad);
            var screenLink=screen.gameObject.AddUdonSharpComponent<Yamadev.YamaStream.YamaPlayerScreen>();
            void Connect(UdonSharp.UdonSharpBehaviour component){
                var so=new SerializedObject(component);
                so.FindProperty("_controller").objectReferenceValue=controller;
                so.ApplyModifiedPropertiesWithoutUndo();Sync(component);
            }
            Connect(screenLink);
            var livingUI=living.Find("ScreenUI");
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(livingUI));
            var controls=((GameObject)PrefabUtility.InstantiatePrefab(asset,unit)).transform;
            var ratio=width/livingSurface.bounds.size.x;
            controls.localScale=livingUI.lossyScale*ratio;
            controls.localPosition=screen.localPosition+Vector3.back*.002f;
            foreach(var ui in controls.GetComponentsInChildren<Yamadev.YamaStream.UI.UIController>(true))Connect(ui);

            var livingViews=new[]{main.tvWideLQ,main.tvWideHQ,main.tvWideTransparent};
            var atticViews=new[]{attic.mirrorLQ,attic.mirrorHQ,attic.mirrorCutout};
            for(int i=0;i<atticViews.Length;i++){
                var view=atticViews[i];
                var source=new SerializedObject(livingViews[i].GetComponent<VRC.SDKBase.VRC_MirrorReflection>());
                var reflection=view.GetComponent<VRC.SDKBase.VRC_MirrorReflection>();
                var dest=new SerializedObject(reflection);
                foreach(var field in new[]{"m_ReflectLayers","mirrorResolution","maximumAntialiasing","m_DisablePixelLights","TurnOffMirrorOcclusion","customShader","cameraClearFlags","customSkybox","customClearColor"})
                    dest.CopyFromSerializedPropertyIfDifferent(source.FindProperty(field));
                dest.ApplyModifiedPropertiesWithoutUndo();Record(reflection);
                var display=view.GetComponent<Renderer>();
                display.sharedMaterial=livingViews[i].GetComponent<Renderer>().sharedMaterial;Record(display);
                var size=view.GetComponent<MeshFilter>().sharedMesh.bounds.size;
                view.transform.SetPositionAndRotation(unit.TransformPoint(V(0,0,-.17f)),unit.rotation);
                view.transform.localScale=V((width+.024f)/size.x,(height+.024f)/size.y,1);Record(view.transform);
            }
            attic.sharedTVMirror=main;main.sharedTVMirror=attic;Sync(attic);Sync(main);
            return true;
        }
    }
}
