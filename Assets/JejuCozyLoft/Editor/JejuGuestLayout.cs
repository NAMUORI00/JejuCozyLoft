using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UdonSharp;
using UdonSharpEditor;
using Object=UnityEngine.Object;
namespace JejuCozyLoft.Editor
{
public static partial class JejuGuestLayout
{
    const string A="Assets/JejuCozyLoft/";
    const string F=A+"GuestFixtures/";
    static Transform root;
    static Transform[] original;
    static bool FinishHouseRevision()
    {
        bool changed = FitUpperRoomInteraction();
        changed |= FitRidgeWindows();
        changed |= FitDeskPower();
        changed |= SeatBathroomFixture();
        changed |= FitPenStations();
        changed |= FitWallMirrors();
        changed |= FitHouseClocks();
        changed |= FitDoorStay();
        changed |= FitConsolePortraits();
        changed |= CloseSpeakerCabinets();
        changed |= FinishVillageRevision();
        changed |= FinishEntryAndFruit();
        changed |= FinishCoastParking();
        changed |= FitStudioWallAndMicrophone();
        changed |= FitRangeFlashing();
        changed |= AlignSportageAxles();
        changed |= FitEntryApproach();
        changed |= FitCourtyardCamp();
        changed |= FitCampAccess();
        changed |= FitCampPortraitMirror();
        changed |= FitServerSupplies();
        changed |= FitDeviceClocks();
        changed |= FitRidgeFabricGrabs();
        changed |= FitRidgeCurtainReveals();
        changed |= RestWindowCushions();
        changed |= ClearHerbalShop();
        changed |= FitWeatherFronts();
        changed |= PlaceStylerKeepsake();
        changed |= FitReadingDeskPrint();
        changed |= FitCharacterPrintViewers();
        changed |= FitConsoleFrameContact();
        changed |= BindSummitTerrain();
        changed |= FitPersonalMirrorViews();
        changed |= FinishCampsiteAndLid();
        changed |= GradeNeighbourApproaches();
        changed |= FitWorkbenchModels();
        changed |= FitRidgeControlStation();
        changed |= FitLoftRailSockets();
        changed |= FitControllerLanyards();
        changed |= FitAeronSuspension();
        changed |= FitPantryAppliances();
        changed |= FitHandShowerCradle();
        changed |= FitHarborLaybys();
        changed |= FitHearthEffects();
        changed |= PlaceGlazingControls();
        changed |= BalanceConnectedRoomLights();
        changed |= FitSkylightWalk();
        changed |= FitEntryUmbrellas();
        changed |= FitBagCat();
        changed |= BindWorldPalette();
        changed |= FinishCozyViews();
        changed |= FitLocalLighting();
        changed |= FitShoreLife();
        changed |= FitFixtureNetworkIds();
        return changed;
    }
    static Transform T(string name) => original.FirstOrDefault(t=>t && t.name==name) ?? root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static void Record(Object o){EditorUtility.SetDirty(o);if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
    static void Sync(UdonSharpBehaviour u){UdonSharpEditorUtility.CopyProxyToUdon(u);Record(u);Record(UdonSharpEditorUtility.GetBackingUdonBehaviour(u));}
    static void Hide(Transform t){t.gameObject.SetActive(false);Record(t.gameObject);}
    static Material M(string name)=>AssetDatabase.LoadAssetAtPath<Material>(A+"Materials/"+name+".mat") ?? AssetDatabase.LoadAssetAtPath<Material>(F+name+".mat");
    static Material Surface(string name,Color color,float gloss=0.32f,float metal=0f,string map=null,string normal=null)
    {
        var mat=M(name);if (!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,F+name+".mat");}
        mat.color=color;mat.SetFloat("_Glossiness",gloss);mat.SetFloat("_Metallic",metal);
        if(map!=null)mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(F+map+".png");
        if(normal!=null){
            var im=(TextureImporter)AssetImporter.GetAtPath(F+normal+".png");if(im.textureType!=TextureImporterType.NormalMap){im.textureType=TextureImporterType.NormalMap;im.SaveAndReimport();}
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(F+normal+".png"));mat.SetFloat("_BumpScale",.65f);mat.EnableKeyword("_NORMALMAP");}
        Record(mat);return mat;
    }
    static Transform New(string name,Vector3 pos,Transform parent=null){var t=new GameObject(name).transform;t.SetParent(parent?parent:root,false);t.position=pos;return t;}
    static GameObject Shape(string n,Vector3 p,Vector3 size,Material m,bool solid=false,PrimitiveType type=PrimitiveType.Cube)
    {
        var o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(root,false);o.transform.position=p;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=m;if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());return o;
    }
    static Light Lamp(string name,Vector3 p,float power,float range){var l=New(name,p).gameObject.AddComponent<Light>();l.type=LightType.Point;l.range=range;l.intensity=power;l.color=new Color(1,.80f,.6f);l.shadows=LightShadows.None;return l;}
    static void Skin(Transform t,Material mat){var r=t.GetComponent<Renderer>();r.sharedMaterial=mat;Record(r);}
    static Transform Model(string file){var model=AssetDatabase.LoadAssetAtPath<GameObject>(F+file+".fbx");var t=((GameObject)PrefabUtility.InstantiatePrefab(model,root)).transform;t.localPosition=Vector3.zero;return t;}
    static void FitBox(Transform t)
    {
        var box=t.GetComponent<BoxCollider>();if(!box)box=t.gameObject.AddComponent<BoxCollider>();
        var b=t.GetComponent<MeshFilter>().sharedMesh.bounds;box.center=b.center;box.size=b.size;box.isTrigger=false;Record(box);
    }
    static void Fixtures()
    {
        foreach(var t in original.Where(t=>t && (t.name.StartsWith("Bath_Toilet_")||t.name.StartsWith("Bath_Tub_")||t.name.StartsWith("Loft_Pillow_")||new[]{"CC0_Bath_SoakingTub","CC0_Loft_ThrowPillow","Loft_Blanket","Loft_Duvet_Cuff","Loft_Futon_Mattress"}.Contains(t.name))))Hide(t);
        Surface("Chrome",new Color(.79f,.81f,.81f),.79f,.94f);
        Surface("Enamel",new Color(.88f,.91f,.88f),.74f);
        Surface("Cardboard",new Color(.48f,.36f,.23f));Surface("Paper",new Color(.94f,.927f,.87f),.13f,0,null,"PaperEmboss");
        Surface("Winding",new Color(.76f,.74f,.66f));
        Surface("Linen",new Color(.77f,.74f,.64f),.20f,0,null,"LinenWeave");
        Surface("Binding",new Color(.45f,.43f,.36f));Surface("Sage",new Color(.43f,.52f,.45f),.16f,0,null,"LinenWeave");
        Surface("Ivory",new Color(.88f,.84f,.72f),.19f,0,null,"LinenWeave");
        var fixes=Model("HouseFixtures");foreach(var r in fixes.GetComponentsInChildren<MeshRenderer>()){
            var mat=M(r.sharedMaterial.name);if(mat==null)throw new Exception(r.sharedMaterial.name);Skin(r.transform,mat);
            if(r.name=="Enamel_Basin"){r.gameObject.AddComponent<MeshCollider>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;}
            if(new[]{"TubStep","PocketSpring","ServicePier"}.Contains(r.name))FitBox(r.transform);
        }
        var bath=T("Bathtub_Faucet_Interact").GetComponent<JejuBathFixtureController>();bath.transform.position=V(-6.34f,.73f,2.98f);
        var hit=bath.GetComponent<BoxCollider>();hit.center=Vector3.zero;hit.size=V(.23f,.16f,.20f);
        var water=bath.waterSurfaceTransform;water.position=V(-6.445f,.13f,2.31f);water.localScale=Vector3.Scale(water.localScale,V(.77f,1,.89f));Record(water);
        bath.waterEmptyLocalY=.115f;bath.waterFullLocalY=.385f;
        bath.primaryWaterParticles.transform.position=V(-6.445f,.667f,2.807f);var main=bath.primaryWaterParticles.main;main.startLifetime=.30f;main.startSpeed=1.5f;
        var sh=bath.primaryWaterParticles.shape;sh.scale=V(.013f,.013f,.013f);sh.rotation=V(90,0,0);
        bath.secondaryMistOrSteamParticles.transform.position=V(-6.445f,.37f,2.25f);
        if(bath.waterAudio)bath.waterAudio.transform.position=bath.primaryWaterParticles.transform.position;Sync(bath);
        var tile=Surface("BathWallPorcelain",new Color(.86f,.89f,.85f),.32f);
        tile.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/bath_tile_diff.png");
        tile.EnableKeyword("_EMISSION");tile.SetColor("_EmissionColor",new Color(.084f,.082f,.071f));Record(tile);
        foreach(var panel in original.Where(t=>t&&t.name.StartsWith("Bath_Wall_")&&t.GetComponent<Renderer>()))Skin(panel,tile);
        var bathLight=Lamp("BathMirrorWallWash",V(-5.01f,1.87f,1.62f),1.28f,3.3f);bathLight.color=new Color(1,.92f,.84f);bathLight.renderMode=LightRenderMode.ForcePixel;
        var wc=Model("TevyCeramic");wc.SetPositionAndRotation(V(-4.53f,.012f,2.735f),Quaternion.Euler(90,0,0)*Quaternion.Euler(0,180,0));Record(wc);
        var glaze=Surface("CeramicGlaze",Color.white,.76f,0,"toilet_color","toilet_normal");
        var imp=(TextureImporter)AssetImporter.GetAtPath(F+"CeramicMetalGloss.png");if(imp.sRGBTexture){imp.sRGBTexture=false;imp.SaveAndReimport();}
        glaze.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(F+"CeramicMetalGloss.png"));glaze.EnableKeyword("_METALLICGLOSSMAP");Record(glaze);
        foreach(var r in wc.GetComponentsInChildren<MeshRenderer>())Skin(r.transform,glaze);
        var body=wc.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="toilet_body");body.gameObject.AddComponent<MeshCollider>().sharedMesh=body.GetComponent<MeshFilter>().sharedMesh;
        var lid=wc.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="lid_mesh");var hinge=New("LidHinge",lid.transform.parent.position);
        // Keep imported mesh hierarchy intact. The ceramic sits on the same hinge axis as this handle.
        var pivot=lid.transform.parent;
        PrefabUtility.UnpackPrefabInstance(wc.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        pivot.SetParent(hinge,true);
        var lidSwitch=New("LidHandle",lid.bounds.center+Vector3.up*.018f,hinge);var col=lidSwitch.gameObject.AddComponent<BoxCollider>();col.size=V(.33f,.075f,.39f);col.isTrigger=true;
        var control=lidSwitch.gameObject.AddUdonSharpComponent<JejuToiletControl>();control.hinge=hinge;control.InteractionText="변기 뚜껑 열기";Sync(control);
        var bowl=Shape("BowlWater",V(-4.53f,.286f,2.66f),V(.212f,.008f,.254f),Surface("GlazedWater",new Color(.45f,.66f,.67f),.92f),false,PrimitiveType.Sphere);
        var flush=New("FlushButton",V(-4.53f,.787f,2.976f));var fc=flush.gameObject.AddComponent<BoxCollider>();fc.size=V(.15f,.115f,.125f);fc.isTrigger=true;
        var ctl=flush.gameObject.AddUdonSharpComponent<JejuToiletControl>();ctl.bowlWater=bowl.transform;ctl.InteractionText="물 내리기";
        var audio=flush.gameObject.AddComponent<AudioSource>();audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(F+"CeramicFlush.wav");audio.playOnAwake=false;audio.spatialBlend=1;audio.volume=.52f;audio.minDistance=.55f;audio.maxDistance=5;audio.rolloffMode=AudioRolloffMode.Linear;ctl.flushAudio=audio;Sync(ctl);
    }
    static void Views()
    {
        var mirror=original.Select(t=>t?t.GetComponent<JejuMirrorController>():null).First(c=>c&&c.name!="JejuTerraceMirrorSystem");
        var terrace=T("JejuTerraceMirrorSystem").GetComponent<JejuMirrorController>();mirror.otherMirror=terrace;terrace.otherMirror=mirror;
        mirror.startEnabledLQ=terrace.startEnabledLQ=false;
        var rug=T("Lounge_WovenRug").GetComponent<Renderer>();mirror.wovenRug=rug;
        mirror.carpetMirror=Object.Instantiate(mirror.mirrorHQ,root);mirror.carpetMirror.name="CarpetReflection";
        mirror.carpetMirror.transform.SetPositionAndRotation(rug.bounds.center+Vector3.up*.012f,Quaternion.Euler(90,0,0));
        mirror.carpetMirror.transform.localScale=V(rug.bounds.size.x,rug.bounds.size.z,1);
        var screen=T("ProjectorScreen_Surface").GetComponent<Renderer>().bounds;
        var rt=new RenderTexture(768,432,16);rt.name="LivingRoomFeed";AssetDatabase.CreateAsset(rt,F+"LivingRoomFeed.renderTexture");
        var cam=New("LivingRoomCamera",V(-.72f,1.27f,2.64f)).gameObject.AddComponent<Camera>();cam.transform.LookAt(V(-.58f,.98f,.21f));cam.fieldOfView=55;cam.nearClipPlane=.08f;cam.farClipPlane=13;cam.cullingMask=(1<<0)|(1<<9)|(1<<18);cam.stereoTargetEye=StereoTargetEyeMask.None;cam.targetTexture=rt;cam.allowHDR=false;cam.allowMSAA=false;mirror.televisionFeed=cam.gameObject;
        var tvmat=new Material(Shader.Find("Unlit/Texture"));tvmat.mainTexture=rt;AssetDatabase.CreateAsset(tvmat,F+"LivingRoomTV.mat");
        mirror.televisionScreen=Shape("LivingRoomTVScreen",screen.center+Vector3.back*.012f,V(screen.size.x,screen.size.y,1),tvmat,false,PrimitiveType.Quad);
        mirror.SetMirrorOff();terrace.SetMirrorOff();
        var panel=T("Mirror_SidePanel_Canvas").GetComponent<RectTransform>();panel.position=V(1.245f,.69f,2.72f);panel.localScale*=.77f;
        panel.sizeDelta=new Vector2(310,560);var click=panel.GetComponent<BoxCollider>();if(click){click.size=V(310,560,4);click.isTrigger=true;}
        foreach(var t in new[]{"MirrorPanel_Frame","MirrorPanel_Backplate"})Hide(T(t));
        Sync(mirror);Sync(terrace);
    }
    static void WideViews()
    {
        var indoor=original.Select(t=>t?t.GetComponent<JejuMirrorController>():null).First(c=>c&&c.name!="JejuTerraceMirrorSystem");
        var outside=T("JejuTerraceMirrorSystem").GetComponent<JejuMirrorController>();
        var inside=New("GlazingMirrorSystem",Vector3.zero).gameObject.AddUdonSharpComponent<JejuMirrorController>();
        indoor.otherMirror=outside;indoor.thirdMirror=inside;inside.otherMirror=indoor;inside.thirdMirror=outside;
        outside.otherMirror=indoor;outside.thirdMirror=inside;
        var deck=T("Veranda_WoodDeck").GetComponent<Renderer>().bounds;
        var l=T("Wall_Back_Left").GetComponent<Renderer>().bounds;
        var r=T("Wall_Back_Right").GetComponent<Renderer>().bounds;
        float middle=(l.min.x+r.max.x)*.5f,width=l.min.x-r.max.x-.045f,height=2.065f;
        GameObject Pair(GameObject outer,string label){
            var inner=Object.Instantiate(outer,root);inner.name="GlazingMirror"+label;
            foreach(var go in new[]{inner,outer}){
                go.transform.localScale=V(width,height,1);go.transform.SetPositionAndRotation(
                    V(middle,1.07f,go==inner?-2.50f:deck.min.z+.035f),Quaternion.Euler(0,180,0));
                go.SetActive(false);Record(go.transform);Record(go);
            }return inner;}
        inside.mirrorLQ=Pair(outside.mirrorLQ,"LQ");inside.mirrorHQ=Pair(outside.mirrorHQ,"HQ");inside.mirrorCutout=Pair(outside.mirrorCutout,"Cutout");
        var window=T("VerandaWindow_MirrorUI_Canvas");var tab=T("VerandaOutside_MirrorUI_Canvas");
        window.Find("MirrorTitle").GetComponent<Text>().text="통유리 거울";
        tab.Find("MirrorTitle").GetComponent<Text>().text="데크 거울";
        inside.mirrorStatusLabels=new[]{window.Find("MirrorSideLabel").GetComponent<Text>()};outside.mirrorStatusLabels=new[]{tab.Find("MirrorSideLabel").GetComponent<Text>()};
        foreach(var button in window.GetComponentsInChildren<Button>()){
            var ev=button.onClick;
            for(int i=ev.GetPersistentEventCount()-1;i>=0;i--)UnityEditor.Events.UnityEventTools.RemovePersistentListener(ev,i);
            var target=UdonSharpEditorUtility.GetBackingUdonBehaviour(inside);
            UnityEditor.Events.UnityEventTools.AddStringPersistentListener(ev,new UnityEngine.Events.UnityAction<string>(target.SendCustomEvent),button.name.Substring(4));Record(button);
        }
        inside.startEnabledLQ=false;inside.SetMirrorOff();outside.SetMirrorOff();
        Hide(T("VerandaOutside_MirrorUI_Backplate"));Hide(T("VerandaOutside_MirrorUI_Frame"));
        var orientation=Quaternion.Euler(55,175,0);
        var tablet=Shape("DeckTablet",V(-.19f,.177f,-4.15f),V(.30f,.397f,.021f),Surface("TabletShell",new Color(.078f,.083f,.089f),.42f,.2f));tablet.transform.rotation=orientation;
        tab.rotation=orientation;((RectTransform)tab).anchoredPosition3D=tablet.transform.position-orientation*Vector3.forward*.014f;tab.localScale*=.85f;
        Shape("TabletFolioBase",V(-.19f,.052f,-4.15f),V(.298f,.019f,.32f),M("Mat_WoodDark"));
        Shape("TabletFolioSupport",V(-.19f,.112f,-4.18f),V(.21f,.13f,.023f),M("Mat_MetalDark"));
        foreach(var t in new[]{tab,window}){var c=t.GetComponent<BoxCollider>();if(c)c.isTrigger=true;}
        Sync(inside);Sync(outside);Sync(indoor);
    }


    static void Rails()
    {
        void Grip(JejuDoorController door,string name,Vector3 closed,Vector3 open){
            var t=New(name,Vector3.Lerp(closed,open,door.startOpen?1:0));
            var col=t.gameObject.AddComponent<BoxCollider>();col.size=V(.16f,.39f,.15f);
            col.isTrigger=true;
            var rb=t.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            var pickup=t.gameObject.AddComponent<VRC.SDK3.Components.VRCPickup>();
            pickup.AutoHold=VRC.SDK3.Components.VRCPickup.AutoHoldMode.No;pickup.InteractionText="손잡이 잡고 밀기";pickup.proximity=1.65f;
            var grip=t.gameObject.AddUdonSharpComponent<JejuRailGrip>();grip.closedPoint=closed;grip.openPoint=open;grip.rail=door;Sync(grip);
        }
        var glass=T("Terrace_CafeDoor_InteractTrigger").GetComponent<JejuDoorController>();
        var sheer=T("Terrace_Curtains_InteractTrigger").GetComponent<JejuDoorController>();
        foreach(var d in new[]{glass,sheer}){
            var hit=d.GetComponent<Collider>();if(hit)hit.enabled=false;
            if(d==glass){
                foreach(var old in d.doorBlockingColliders)if(old)old.enabled=false;
                d.doorBlockingColliders=new Collider[0];
                foreach(var key in new[]{"Fixed","Mid","Lead"}){
                    var pane=T("Terrace_CafeDoor_"+key+"_Glass");FitBox(pane);
                }
                d.midClosedLocalPos=d.slideLeafMid.parent.InverseTransformPoint(V(-.69f,d.slideLeafMid.position.y,d.slideLeafMid.position.z));
                d.leadClosedLocalPos=d.slideLeafLead.parent.InverseTransformPoint(V(-1.61f,d.slideLeafLead.position.y,d.slideLeafLead.position.z));
            }
            float delta=d==glass?-.35f:-.18f;
            Vector3 a=d.slideLeafLead.parent.TransformPoint(d.leadClosedLocalPos),b=d.slideLeafLead.parent.TransformPoint(d.leadOpenLocalPos);
            a.y=b.y=d==glass?1.02f:1.25f;a.z=b.z=d==glass?-2.866f:-2.55f;a.x+=delta;b.x+=delta;
            Grip(d,d==glass?"GlassRailGrip":"LinenRailGrip",a,b);
            if(d==sheer){
                a=d.slideLeafMid.parent.TransformPoint(d.midClosedLocalPos);b=d.slideLeafMid.parent.TransformPoint(d.midOpenLocalPos);a.y=b.y=1.25f;a.z=b.z=-2.55f;
                Grip(d,"LinenReturnGrip",a,b);
            }
            Sync(d);
        }
        var night=Surface("BlackoutLinen",new Color(.19f,.23f,.24f),.18f,0,null,"LinenWeave");
        night.shader=Shader.Find("Jeju/BlackoutLinen");night.SetTexture("_MainTex",M("Mat_BlackStarCurtain").mainTexture);Record(night);
        var box=New("LoftBlackoutRail",Vector3.zero).gameObject.AddUdonSharpComponent<JejuDoorController>();
        box.isSlidingDoor=true;box.alsoScaleLeaves=true;box.startOpen=true;
        var sources=new[]{T("Loft_StarCurtain_FrontL"),T("Loft_StarCurtain_FrontR")};box.slideLeafMid=sources[0];box.slideLeafLead=sources[1];
        for(int i=0;i<2;i++){
            var t=sources[i];Skin(t,night);float sign=i==0?1:-1;float edge=i==0?.620f:-2.357f;
            float closedW=1.515f,openW=.29f;var baseWidth=t.GetComponent<Renderer>().bounds.size.x;var sc=t.localScale;var pos=t.position;pos.z=i==0?-.944f:-.953f;
            Vector3 Scale(float width){var v=sc;v.x*=width/baseWidth;return v;}
            Vector3 Center(float width){var v=pos;v.x=edge-sign*width*.5f;return t.parent.InverseTransformPoint(v);}
            if(i==0){box.midClosedLocalPos=Center(closedW);box.midOpenLocalPos=Center(openW);box.midClosedLocalScale=Scale(closedW);box.midOpenLocalScale=Scale(openW);}
            else{box.leadClosedLocalPos=Center(closedW);box.leadOpenLocalPos=Center(openW);box.leadClosedLocalScale=Scale(closedW);box.leadOpenLocalScale=Scale(openW);}
            t.localPosition=Center(openW);t.localScale=Scale(openW);Record(t);
            Grip(box,"BlackoutGrip"+i,V(edge-sign*closedW,3.04f,-.969f),V(edge-sign*openW,3.04f,-.969f));
        }
        // Back window has its own lining on the same pull. Closed leaves overlap at the center.
        var extra=new List<Transform>();var cp=new List<Vector3>();var op=new List<Vector3>();var cs=new List<Vector3>();var os=new List<Vector3>();
        for(int i=0;i<2;i++){
            var source=sources[i];var t=Object.Instantiate(source,root);t.name="LoftWindowLining"+i;
            foreach(var c in t.GetComponents<Collider>())Object.DestroyImmediate(c);
            float edge=i==0?-.16f:-1.44f,sign=i==0?1:-1;
            t.position=V(edge-sign*.09f,3.17f,-2.71f);var baseWidth=t.GetComponent<Renderer>().bounds.size.x;var s=t.localScale;
            t.localScale=V(s.x*.18f/baseWidth,s.y*.57f,s.z);
            extra.Add(t);op.Add(t.localPosition);os.Add(t.localScale);
            cp.Add(V(edge-sign*.332f,3.17f,-2.71f));cs.Add(V(t.localScale.x*.664f/.18f,t.localScale.y,t.localScale.z));
            Grip(box,"LoftWindowGrip"+i,V(edge-sign*.664f,3.15f,-2.68f),V(edge-sign*.18f,3.15f,-2.68f));
        }
        var ret=T("Loft_StarCurtain_EastReturn");Skin(ret,night);Skin(T("Loft_StarCurtain_WestFull"),night);
        var west=T("Loft_StarCurtain_WestFull");west.position=V(.594f,3f,-1.840f);Record(west);
        ret.position=V(-2.351f,3f,-1.201f);Record(ret);
        foreach(var name in new[]{"Loft_CurtainRail_Front","Loft_CurtainRail_West","Loft_CurtainRail_EastReturn"}){
            var track=T(name);if(name.EndsWith("Front"))track.position=V(-.865f,3.746f,-.949f);
            else if(name.EndsWith("West"))track.position=V(.594f,3.746f,-1.84f);
            else{track.position=V(-2.351f,3.746f,-1.83f);var sc=track.localScale;sc.y*=2.74f;track.localScale=sc;}Record(track);
        }
        var targetScale=ret.localScale;int axis=Mathf.Abs(ret.InverseTransformDirection(Vector3.forward).x)>.5f?0:2;targetScale[axis]*=1.79f/.60f;
        extra.Add(ret);op.Add(ret.localPosition);os.Add(ret.localScale);cp.Add(ret.parent.InverseTransformPoint(V(-2.351f,3f,-1.808f)));cs.Add(targetScale);
        box.additionalPanels=extra.ToArray();box.additionalOpenPosition=op.ToArray();box.additionalClosedPosition=cp.ToArray();box.additionalOpenScale=os.ToArray();box.additionalClosedScale=cs.ToArray();Sync(box);
    }

    static void Entrance()
    {
        var board=T("RosterPanel_Backplate").GetComponent<Renderer>().bounds;
        var canvas=T("Entry_RosterPanel_Canvas");canvas.position=board.center+Vector3.right*(board.extents.x+.003f);
        foreach(var c in canvas.GetComponentsInChildren<BoxCollider>(true)){c.isTrigger=true;Record(c);}
        var roster=original.Select(t=>t?t.GetComponent<JejuPlayerRosterController>():null).First(r=>r);
        foreach(var slot in roster.rowTextSlots){var r=slot.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(64,4);r.offsetMax=new Vector2(-12,-4);slot.supportRichText=false;slot.resizeTextForBestFit=true;slot.resizeTextMinSize=14;slot.resizeTextMaxSize=22;slot.horizontalOverflow=HorizontalWrapMode.Overflow;}
        roster.profileNicknameLabel.supportRichText=false;Sync(roster);
        var d=T("Jungmun_InteractTrigger").GetComponent<JejuDoorController>();var fixedPane=T("Jungmun_Leaf_Fixed_Glass").GetComponent<Renderer>().bounds;
        d.doorBlockingColliders=new Collider[0];T("Jungmun_Doorway_Collider").GetComponent<Collider>().enabled=false;
        foreach(var tag in new[]{"Fixed","Mid","Lead"}){
            var glass=T("Jungmun_Leaf_"+tag+"_Glass");var b=glass.GetComponent<Renderer>().bounds;
            var leaf=New("DoorLeafCollision_"+tag,V(b.center.x,1.05f,b.center.z),tag=="Fixed"?root:glass.parent);
            var c=leaf.gameObject.AddComponent<BoxCollider>();c.size=V(.529f,2.10f,.036f);
        }
        Vector3 AtX(Transform t,float x){var pos=t.position;pos.x=x;return t.parent.InverseTransformPoint(pos);}
        d.midClosedLocalPos=AtX(d.slideLeafMid,3.88f);d.leadClosedLocalPos=AtX(d.slideLeafLead,4.406f);
        d.midOpenLocalPos=AtX(d.slideLeafMid,fixedPane.center.x+.018f);d.leadOpenLocalPos=AtX(d.slideLeafLead,fixedPane.center.x+.036f);
        d.slideLeafMid.localPosition=d.midOpenLocalPos;d.slideLeafLead.localPosition=d.leadOpenLocalPos;
        var slideHit=d.GetComponent<BoxCollider>();d.transform.SetParent(d.slideLeafLead,true);d.transform.position=T("Jungmun_Leaf_Lead_Glass").GetComponent<Renderer>().bounds.center+Vector3.down*.20f;slideHit.center=Vector3.zero;slideHit.size=V(.54f,1.99f,.14f);slideHit.isTrigger=true;Sync(d);
        var door=T("Entry_Door_Panel");FitBox(door);var dc=door.GetComponent<JejuDoorController>();
        // One interaction collider extends past the inner lock and exterior handle on both faces.
        var doorBox=door.GetComponent<BoxCollider>();var physical=doorBox.size;physical.z+=.07f/Mathf.Abs(door.lossyScale.z);doorBox.size=physical;Record(doorBox);Sync(dc);
        foreach(var suffix in new[]{"Glass","Base"})FitBox(T("Entry_Partition_"+suffix));
        var warm=Surface("CabinetDiffuser",new Color(.87f,.78f,.64f));warm.EnableKeyword("_EMISSION");warm.SetColor("_EmissionColor",new Color(.70f,.43f,.22f));Record(warm);
        Skin(T("Entry_ShoeCabinet_UnderLED"),warm);Skin(T("Entry_ShoeCabinet_NicheLED"),warm);
        for(int i=0;i<2;i++){
            var z=1.68f+i*.55f;
            Shape("HandleChannel",V(4.386f,.452f,z),V(.019f,.022f,.43f),M("Mat_MetalDark"));
            Lamp("ShoeCabinetFloorWash",V(4.38f,.103f,z),.29f,1.24f);
        }
        var cabinet=Surface("CabinetOak",new Color(.83f,.78f,.70f),.34f);
        cabinet.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/floor_wood_diff.jpg");cabinet.EnableKeyword("_EMISSION");cabinet.SetColor("_EmissionColor",new Color(.066f,.053f,.039f));Record(cabinet);
        foreach(var part in new[]{"Entry_ShoeCabinet_Lower","Entry_ShoeCabinet_Tall","Entry_ShoeCabinet_Upper"})Skin(T(part),cabinet);
        var entryTile=Surface("EntryPorcelain",new Color(.66f,.64f,.60f),.42f);
        entryTile.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/bath_tile_diff.png");entryTile.EnableKeyword("_EMISSION");entryTile.SetColor("_EmissionColor",new Color(.06f,.057f,.05f));Record(entryTile);Skin(T("Floor_Entryway_Tile"),entryTile);
        Shape("EntryCeilingDiffuser",V(3.54f,2.44f,2.06f),V(.25f,.022f,.25f),warm,false,PrimitiveType.Cylinder);
        Lamp("EntryWarmDownlight",V(3.54f,2.36f,2.06f),1.32f,3.3f).renderMode=LightRenderMode.ForcePixel;
    }

    static void Outside()
    {
        var wood=M("Mat_WoodDeck");var metal=M("Mat_MetalDark");var stone=M("Mat_TerrazzoStone");
        foreach(var t in original.Where(t=>t && (t.name.StartsWith("Veranda_Bench_")||t.name.StartsWith("Veranda_Fan_")||t.name.StartsWith("Veranda_Heater_")||t.name=="Prop_HandLantern"||t.name=="CC0_GardenShrub_06"||t.name=="Court_PlantBed"||t.name=="Inland_Evergreen_4")))Hide(t);
        var reset=original.Select(t=>t?t.GetComponent<JejuPickupRespawn>():null).First(c=>c);reset.pickupObjects=reset.pickupObjects.Where(t=>t&&t.gameObject.activeInHierarchy).ToArray();Sync(reset);
        var ac=T("CC0_Exterior_AC_Unit");ac.position=V(7.78f,.135f,1.80f);ac.rotation=Quaternion.Euler(0,180,0);Record(ac);
        Shape("CondenserPlinth",V(7.78f,.025f,1.80f),V(.76f,.21f,.48f),stone);
        Shape("RefrigerantDuct",V(8.12f,.52f,1.59f),V(.065f,.96f,.07f),stone);
        var slate=Surface("CourtyardSlate",new Color(.43f,.45f,.43f),.24f);
        slate.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/jeju_basalt_diff.jpg");Record(slate);
        for(int col=0;col<4;col++)for(int row=0;row<5;row++)
            Shape("BasaltPaver",V(-.209f+col*.633f,-.115f,4.126f+row*.572f),V(.629f,.046f,.568f),slate,true);
        foreach(float x in new[]{-.39f,1.85f})foreach(float z in new[]{4.02f,6.46f})
            Shape("CanopyPost",V(x,1.04f,z),V(.075f,2.29f,.075f),metal,true);
        var roof=Shape("StandingSeamRoof",V(.73f,2.232f,5.23f),V(2.53f,.07f,2.68f),metal,true);roof.transform.rotation=Quaternion.Euler(3,0,0);
        for(int i=0;i<9;i++){
            var r=Shape("RoofSeam",V(-.49f+i*.302f,2.274f,5.23f),V(.021f,.024f,2.67f),metal);r.transform.rotation=roof.transform.rotation;
        }
        for(int i=0;i<5;i++){float z=4.06f+i*.57f;Shape("CanopyRafter",V(.73f,2.17f-(z-5.23f)*.0524f,z),V(2.39f,.085f,.074f),wood);}
        for(int i=0;i<6;i++)Shape("TableSlat",V(.485f+i*.103f,.655f,5.28f),V(.098f,.045f,1.32f),wood,true);
        foreach(float x in new[]{.50f,.98f})foreach(float z in new[]{4.74f,5.82f})Shape("TableLeg",V(x,.267f,z),V(.042f,.74f,.042f),metal,true);
        // A single ceramic mosquito-coil tray on the veranda, with an actual wound strip.
        Shape("CoilSaucer",V(-2.42f,.056f,-3.39f),V(.172f,.008f,.172f),stone,false,PrimitiveType.Cylinder);
        var ash=Surface("Incense",new Color(.24f,.31f,.20f));var v=new List<Vector3>();var f=new List<int>();
        for(int i=0;i<=160;i++){float t=i/160f,a=t*5.4f*Mathf.PI,r=.008f+.058f*t;for(int k=0;k<6;k++){float b=k*Mathf.PI/3;v.Add(V(Mathf.Cos(a)*(r+.0031f*Mathf.Cos(b)),.0023f*Mathf.Sin(b),Mathf.Sin(a)*(r+.0031f*Mathf.Cos(b))));}
            if(i>0)for(int k=0;k<6;k++){int a0=(i-1)*6+k,b0=(i-1)*6+(k+1)%6;f.AddRange(new[]{a0,a0+6,b0,b0,a0+6,b0+6});}}
        var mesh=new Mesh();mesh.name="Mosquito Coil";mesh.SetVertices(v);mesh.SetTriangles(f,0);mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,F+"IncenseSpiral.asset");
        var coil=New("MosquitoCoil",V(-2.42f,.078f,-3.39f));coil.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;coil.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ash;
        Shape("CoilStand",V(-2.42f,.068f,-3.39f),V(.013f,.021f,.027f),metal);
        // Cut a high, sealed two-light window above the TV, retaining the continuous wall collider.
        var wall=T("Wall_Front_E");var wallMat=wall.GetComponent<Renderer>().sharedMaterial;var wallRenderer=wall.GetComponent<Renderer>();wallRenderer.enabled=false;Record(wallRenderer);
        float left=-3.53f,right=3.44f,lo=-1.71f,hi=.24f,bot=2.20f,top=2.79f;
        void WallPart(float x0,float x1,float y0,float y1){Shape("FrontPlaster",V((x0+x1)*.5f,(y0+y1)*.5f,2.86f),V(x1-x0,y1-y0,.14f),wallMat);}
        WallPart(left,lo,0,3.85f);WallPart(hi,right,0,3.85f);WallPart(lo,hi,0,bot);WallPart(lo,hi,top,3.85f);
        foreach(float x in new[]{lo,(lo+hi)/2,hi})Shape("WindowMullion",V(x,(bot+top)/2,2.86f),V(.04f,.60f,.15f),metal);
        foreach(float y in new[]{bot,top})Shape("WindowReveal",V((lo+hi)/2,y,2.864f),V(1.98f,.04f,.18f),metal);
        Shape("ClerestoryGlass",V((lo+hi)/2,(bot+top)/2,2.86f),V(1.95f,.59f,.013f),M("Mat_GlassClear"));
        Shape("StoneWindowSill",V((lo+hi)/2,bot-.035f,2.91f),V(2.07f,.052f,.23f),stone);
        var lampMat=Surface("PorchOpal",new Color(.76f,.72f,.63f));lampMat.EnableKeyword("_EMISSION");Record(lampMat);
        var lights=new List<Light>{T("Lamp_VerandaLantern").GetComponent<Light>()};
        Skin(T("Eaves_Lantern_Body"),lampMat);
        foreach(float x in new[]{1.88f,4.55f}){
            Shape("SconceBack",V(x,1.85f,2.963f),V(.135f,.24f,.065f),metal);
            Shape("SconceOpal",V(x,1.834f,3.003f),V(.108f,.158f,.049f),lampMat);
            lights.Add(Lamp("CourtyardWallLight",V(x,1.80f,3.10f),.5f,2.8f));
        }
        var weather=original.Select(t=>t?t.GetComponent<JejuTimeWeatherController>():null).First(c=>c);
        weather.interiorLights=weather.interiorLights.Where(l=>l&&l!=lights[0]).ToArray();weather.duskFixtures=lights.ToArray();weather.duskDiffuser=lampMat;
        var bugs=weather.firefliesParticles;bugs.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=bugs.main;main.playOnAwake=false;main.startSize=new ParticleSystem.MinMaxCurve(.014f,.034f);main.startLifetime=new ParticleSystem.MinMaxCurve(2.9f,5.2f);main.maxParticles=20;
        var color=bugs.colorOverLifetime;color.enabled=true;var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(new Color(.83f,1f,.46f),0),new GradientColorKey(new Color(1f,.88f,.43f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.68f,.21f),new GradientAlphaKey(.12f,.42f),new GradientAlphaKey(.84f,.67f),new GradientAlphaKey(0,1)});color.color=g;
        var noise=bugs.noise;noise.enabled=true;noise.strength=.16f;noise.frequency=.48f;noise.scrollSpeed=.13f;Sync(weather);
    }
    static void KitchenSoundsAndWeather()
    {
        var chrome=M("Chrome");Surface("PrintedLager",Color.white,.54f,.33f,"LagerLabel");
        var foil=Surface("SnackFoil",Color.white,.45f,0,null,"SnackBagNormal");
        foil.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(F+"SnackBagColor.jpg");foil.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(F+"SnackBagGloss.png"));foil.EnableKeyword("_METALLICGLOSSMAP");Record(foil);
        foreach(var file in new[]{"IslandLager","PotatoChips"}){
            bool beer=file=="IslandLager";Vector3 pos=beer?V(6.18f,.902f,-.72f):V(6.41f,.902f,-.78f);
            var prop=New(beer?"LagerPickup":"ChipsPickup",pos);var visual=Model(file);visual.SetParent(prop,true);
            var renderers=visual.GetComponentsInChildren<MeshRenderer>();var bounds=renderers[0].bounds;
            foreach(var r in renderers){
                bounds.Encapsulate(r.bounds);Skin(r.transform,beer?(r.name=="FoilWrap"?M("PrintedLager"):chrome):foil);
            }
            visual.position+=pos-V(bounds.center.x,bounds.min.y,bounds.center.z);
            var rb=prop.gameObject.AddComponent<Rigidbody>();rb.mass=beer?.33f:.105f;rb.isKinematic=true;rb.useGravity=false;
            var c=prop.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*bounds.extents.y;c.size=bounds.size+Vector3.one*.004f;
            var pickup=prop.gameObject.AddComponent<VRC.SDK3.Components.VRCPickup>();pickup.AutoHold=VRC.SDK3.Components.VRCPickup.AutoHoldMode.Yes;pickup.InteractionText=beer?"라거 집기":"감자칩 집기";
            var net=prop.gameObject.AddComponent<VRC.SDK3.Components.VRCObjectSync>();
            var control=prop.gameObject.AddUdonSharpComponent<JejuSnackPickup>();control.pickup=pickup;control.objectSync=net;control.drink=beer;control.wrapping=visual;
            if(beer){control.pullTab=renderers.First(r=>r.name=="PullTab").transform;
                var mouth=Shape("LagerOpening",pos+V(0,.1241f,-.009f),V(.017f,.001f,.025f),M("Mat_MetalDark"),false,PrimitiveType.Sphere);mouth.transform.SetParent(prop,true);mouth.SetActive(false);control.opening=mouth;}
            var audio=prop.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=1;audio.minDistance=.24f;audio.maxDistance=4.5f;audio.rolloffMode=AudioRolloffMode.Linear;control.sound=audio;
            control.openClip=AssetDatabase.LoadAssetAtPath<AudioClip>(F+(beer?"CanOpen":"BagOpen")+".wav");control.useClip=AssetDatabase.LoadAssetAtPath<AudioClip>(F+(beer?"Sip":"Crunch")+".wav");Sync(control);
        }
        var w=T("WashTower_Interact").GetComponent<JejuWashTowerController>();var hit=w.GetComponent<Collider>();if(hit)hit.enabled=false;
        var sd=New("LaundryChime",w.transform.position).gameObject.AddComponent<AudioSource>();sd.spatialBlend=1;sd.playOnAwake=false;sd.minDistance=.65f;sd.maxDistance=4.1f;sd.rolloffMode=AudioRolloffMode.Linear;
        w.signalAudio=sd;w.startupClip=AssetDatabase.LoadAssetAtPath<AudioClip>(F+"ApplianceStart.wav");w.cycleSeconds=90f;Sync(w);
        var reset=original.Select(t=>t?t.GetComponent<JejuPickupRespawn>():null).First(c=>c);
        reset.pickupObjects=reset.pickupObjects.Concat(new[]{root.Find("LagerPickup"),root.Find("ChipsPickup")}).ToArray();Sync(reset);
        var weather=original.Select(t=>t?t.GetComponent<JejuTimeWeatherController>():null).First(c=>c);
        if(weather.rainWindowOverlay)Hide(weather.rainWindowOverlay.transform);
        weather.rainWindowOverlay=null;weather.rainWindowOverlayMaterial=null;
        BoxCollider Dry(string label,Vector3 center,Vector3 size){
            var t=New(label,center);t.gameObject.layer=2;var b=t.gameObject.AddComponent<BoxCollider>();b.isTrigger=true;b.size=size;return b;}
        var covers=new[]{Dry("HouseDryVolume",V(.63f,2.48f,0),V(8.32f,5.20f,5.75f)),
            Dry("KitchenDryVolume",V(6.61f,1.74f,-.58f),V(3.78f,3.71f,4.29f)),
            Dry("BathDryVolume",V(-5.19f,1.32f,1.78f),V(3.48f,2.85f,2.83f)),
            Dry("DeckDryVolume",V(-.95f,1.18f,-3.83f),V(5.21f,2.55f,1.83f)),
            Dry("PergolaDryVolume",V(.73f,1.01f,5.23f),V(2.56f,2.50f,2.69f))};
        foreach(var ps in new[]{weather.rainParticles,weather.rainSplashParticles,weather.courtRainParticles,weather.snowParticles,weather.courtSnowParticles,weather.eavesRainDripParticles,weather.eavesSlowDripParticles,weather.eavesRainSplashParticles}){
            if(!ps)continue;var tr=ps.trigger;tr.enabled=true;tr.enter=ParticleSystemOverlapAction.Kill;tr.inside=ParticleSystemOverlapAction.Kill;
            for(int i=0;i<covers.Length;i++)tr.SetCollider(i,covers[i]);
        }
        Sync(weather);
        var mix=New("HouseSoundTransmission",Vector3.zero).gameObject.AddUdonSharpComponent<JejuRoomAcoustics>();
        mix.bathDoor=T("Bath_Door_Panel").GetComponent<JejuDoorController>();mix.entryDoor=T("Entry_Door_Panel").GetComponent<JejuDoorController>();mix.slidingDoor=T("Jungmun_InteractTrigger").GetComponent<JejuDoorController>();mix.terraceDoor=T("Terrace_CafeDoor_InteractTrigger").GetComponent<JejuDoorController>();
        var sounds=original.Where(t=>t && (t.name.StartsWith("SFX_")||t.name.StartsWith("Audio_"))).Select(t=>t.GetComponent<AudioSource>()).Concat(root.GetComponentsInChildren<AudioSource>(true)).Where(a=>a).Distinct().ToArray();
        var lp=new List<AudioLowPassFilter>();var gains=new List<AudioReverbFilter>();
        foreach(var audio in sounds){
            var filter=audio.gameObject.AddComponent<AudioLowPassFilter>();filter.lowpassResonanceQ=1;filter.cutoffFrequency=21000;lp.Add(filter);
            var g=audio.gameObject.AddComponent<AudioReverbFilter>();g.reverbPreset=AudioReverbPreset.User;g.room=-10000;g.roomHF=-10000;g.roomLF=-10000;g.reflectionsLevel=-10000;g.reverbLevel=-10000;g.dryLevel=0;gains.Add(g);
        }
        mix.lowpass=lp.ToArray();mix.gain=gains.ToArray();Sync(mix);
    }


    static void FinishMovingMeshes(Scene scene)
    {
        var doors=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<JejuDoorController>(true));
        foreach(var d in doors){
            var ts=new[]{d.slideLeafMid,d.slideLeafLead,d.pivotTransform}.Concat(d.additionalPanels??new Transform[0]);
            foreach(var t in ts.Where(t=>t))
                foreach(var r in t.GetComponentsInChildren<Renderer>(true)){
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject,0);r.lightmapIndex=-1;Record(r.gameObject);Record(r);
                }
        }
        foreach(var item in new[]{"JejuConvStore","JejuLocalMart"}){
            var back=T(item+"_InteriorBackdrop");var dir=T(item+"_SignFront").GetComponent<Renderer>().bounds.center-back.GetComponent<Renderer>().bounds.center;
            dir.y=0;back.position+=dir.normalized*(item=="JejuConvStore"?1.35f:.89f);Record(back);
            var rend=back.GetComponent<Renderer>();rend.lightmapIndex=-1;GameObjectUtility.SetStaticEditorFlags(back.gameObject,0);Record(back.gameObject);Record(rend);
        }
        Skin(T("JejuLocalMart_Awning"),Surface("HerbalCanvas",new Color(.31f,.30f,.24f),.16f,0,null,"LinenWeave"));
        Transform Place(string file,Vector3 pos,Material m){
            var t=Model(file);var rs=t.GetComponentsInChildren<MeshRenderer>();var b=rs[0].bounds;
            foreach(var rr in rs){Skin(rr.transform,m);b.Encapsulate(rr.bounds);}
            t.position+=pos-V(b.center.x,b.min.y,b.center.z);Record(t);return t;
        }
        foreach(var n in new[]{"Prop_TeaMug_A","Prop_TeaMug_B"}){
            var t=T(n);var rr=t.GetComponent<Renderer>();var b=rr.bounds;rr.enabled=false;Record(rr);
            var cup=Place("TeaMug",V(b.center.x,b.min.y,b.center.z),M("Enamel"));cup.SetParent(t,true);Record(cup);
        }
        Place("PrepBoard",V(8.0f,.895f,.03f),M("Mat_WoodDeck"));
        var sp=Place("CookingSpatula",V(7.81f,.897f,-.30f),M("Mat_WoodDark"));
        var handles=root.GetComponentsInChildren<JejuRailGrip>(true);
        // Leave the upper window grips on the room side of the lining.
        foreach(var grip in handles)Sync(grip);
    }
    static void Street()
    {
        var village=M("Mat_VillageWindows");village.shader=Shader.Find("Jeju/VillageGlazing");village.color=new Color(.40f,.45f,.45f);Record(village);
        foreach(var t in original.Where(t=>t && t.name.Contains("VillageWindows") && t.GetComponent<Renderer>())){
            var renderer=t.GetComponent<Renderer>();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;Record(renderer);
        }
        foreach(var pair in new[]{new[]{"JejuConvStore_SignFront","CoastStoreSign"},new[]{"JejuLocalMart_SignFront","HerbalSign"},new[]{"JejuConvStore_InteriorBackdrop","MarketShelves"},new[]{"JejuLocalMart_InteriorBackdrop","HerbDrawers"}}){
            var m=Surface(pair[1]+"Surface",new Color(.84f,.84f,.84f),.26f,0,pair[1]);
            m.SetTexture("_EmissionMap",m.mainTexture);m.SetColor("_EmissionColor",new Color(.17f,.154f,.128f));m.EnableKeyword("_EMISSION");Record(m);Skin(T(pair[0]),m);
        }
        var bodies=Model("BodyPanels");
        foreach(var t in original.Where(t=>t && t.name.StartsWith("JejuCar_")&&t.name.EndsWith("_Body"))){
            var originalBody=t.GetComponent<MeshRenderer>();var r=bodies.GetComponentsInChildren<MeshRenderer>().First(k=>k.name==t.name);
            if(Vector3.Distance(originalBody.bounds.center,r.bounds.center)>.15f)throw new Exception("Car pose differs "+r.name+" "+r.bounds);
            originalBody.enabled=false;Record(originalBody);var old=originalBody.sharedMaterials;
            for(int i=0;i<old.Length;i++){
                var oldMat=old[i];if(!oldMat || (!oldMat.name.Contains("CarPaint")&&!oldMat.name.Contains("TruckBlue")))continue;
                var c=oldMat.HasProperty("_Color")?oldMat.color:new Color(.39f,.45f,.48f);
                old[i]=Surface("Clearcoat"+oldMat.name,c*.89f,.78f,.51f);
            }r.sharedMaterials=old;Record(r);
        }
    }
    public static void Apply(Scene scene)
    {
        original=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        var existing=original.FirstOrDefault(t=>t.name=="GuestHouseFixtures");
        if(existing){root=existing;bool changed=ApplyAnnexAndShipping();changed=FillInlandBlock()||changed;changed=FitWallConsole(scene)||changed;changed=SeparateWindowLining()||changed;changed=PlantCoastalGrove()||changed;changed=LightVillageWindows(scene)||changed;changed=BuildLaneCafe(scene)||changed;changed=PlantLaneVerges(scene)||changed;changed=FinishExteriorGround(scene)||changed;changed=FinishStreetDetails(scene)||changed;changed=FitLoftTextiles()||changed;changed=FitAvatarViews(scene)||changed;changed=FitSpringVillage(scene)||changed;changed=FinishSmallSurfaces()||changed;changed=FitKitchenDining(scene)||changed;changed=FitExteriorServices(scene)||changed;changed=FitMirrorControls(scene)||changed;changed=FitStreetAndBench(scene)||changed;changed=FitHideoutAndControls()||changed;changed=FinishShowerAndWindow()||changed;changed=FinishStreetAndLivingDetails(scene)||changed;changed=FinishHouseRevision()||changed;if(changed)EditorSceneManager.MarkSceneDirty(scene);return;}
        root=new GameObject("GuestHouseFixtures").transform;
        foreach(var t in original.Where(t=>t && (t.name.StartsWith("Seat_")||t.name=="Btn_ToggleSeats")).ToArray())Object.DestroyImmediate(t.gameObject);
        Fixtures();Views();WideViews();Rails();Entrance();Outside();Street();KitchenSoundsAndWeather();FinishMovingMeshes(scene);SealJunctions();ExtendVillage();ApplyAnnexAndShipping();FillInlandBlock();FitWallConsole(scene);SeparateWindowLining();PlantCoastalGrove();LightVillageWindows(scene);BuildLaneCafe(scene);PlantLaneVerges(scene);FinishExteriorGround(scene);FinishStreetDetails(scene);FitLoftTextiles();FitAvatarViews(scene);FitSpringVillage(scene);FinishSmallSurfaces();FitKitchenDining(scene);FitExteriorServices(scene);FitMirrorControls(scene);FitStreetAndBench(scene);FitHideoutAndControls();FinishShowerAndWindow();FinishStreetAndLivingDetails(scene);FinishHouseRevision();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
    }
    public static void UpgradeSaved()
    {
        JejuWorldBuilder.EnsureAndCompileUdonSharpAssets();
        var s=EditorSceneManager.OpenScene(A+"Scenes/JejuCozyLoft.unity");Apply(s);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();
        Debug.Log("JEJU_GUEST_UPGRADE saved "+s.path);
    }
}
}
