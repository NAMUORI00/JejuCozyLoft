using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using Yamadev.YamaStream.Script;
using Yamadev.YamaStream;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool PlaceGlazingControls()
        {
            var panel = (RectTransform)T("VerandaWindow_MirrorUI_Canvas");
            var frame = T("VerandaWindow_MirrorUI_Frame");
            var plate = T("VerandaWindow_MirrorUI_Backplate");
            var wall = T("Wall_Back_Left").GetComponent<Renderer>().bounds;
            var post = T("Loft_Back_Post").GetComponent<Renderer>().bounds;
            var spoolCover = T("Bambu_AMS_Lid").GetComponent<Renderer>().bounds;
            var frameBounds = frame.GetComponent<Renderer>().bounds;
            // Leave room to aim at the outer controls from either side of the desk.
            var centre = new Vector3(post.max.x + frameBounds.extents.x + .13f,
                spoolCover.max.y + frameBounds.extents.y + .15f, wall.max.z + frameBounds.extents.z);
            bool changed = false;
            void Align(Transform part, Vector3 current, Vector3 target)
            {
                var offset = target - current;
                if (offset.sqrMagnitude < .00000001f) return;
                part.position += offset;
                Record(part);
                changed = true;
            }
            Align(frame, frameBounds.center, centre);
            var plateBounds = plate.GetComponent<Renderer>().bounds;
            var plateCentre = centre + Vector3.forward * (frameBounds.extents.z + plateBounds.extents.z);
            Align(plate, plateBounds.center, plateCentre);
            Align(panel, panel.position, plateCentre + Vector3.forward * (plateBounds.extents.z + .003f));

            var hit = panel.GetComponent<BoxCollider>();
            float depth = .008f / Mathf.Abs(panel.lossyScale.z);
            if (!hit || !hit.enabled || !hit.isTrigger ||
                (hit.size - new Vector3(panel.rect.width, panel.rect.height, depth)).sqrMagnitude > .00001f ||
                (hit.center - new Vector3(panel.rect.center.x, panel.rect.center.y, depth * .5f)).sqrMagnitude > .00001f)
            {
                FitTouchSurface(panel);
                changed = true;
            }
            var vanity = T("VanityMirrorPanel");
            if (!root.Find("FullLengthMenuRail")) Align(vanity, vanity.position, V(-4.80f, .984f, .543f));

            // Face the north-window controls into the room, on a short arm fixed to the corner reveal.
            var north = (RectTransform)T("RidgeCurtainMirrorSettings");
            var angle = Quaternion.Euler(0, -38f, 0);
            var corner = V(-1.229f, 6.34f, 1.426f);
            Align(north, north.position, corner);
            if (Quaternion.Angle(north.rotation, angle) > .01f)
            {
                north.rotation = angle;
                Record(north);
                changed = true;
            }
            if (!root.Find("NorthWindowTabletBack"))
            {
                var walnut = M("Mat_WalnutVeneer");
                var plateCenter = corner + north.forward * .013f;
                var back = Shape("NorthWindowTabletBack", plateCenter, V(.28f, .363f, .019f), walnut);
                back.transform.rotation = angle;
                var pier = V(-1.441f, corner.y, 1.615f);
                var joint = plateCenter + north.forward * .010f;
                var arm = Shape("NorthWindowTabletArm", (pier + joint) * .5f,
                    V(.019f, .033f, Vector3.Distance(pier, joint)), M("Mat_MetalDark"));
                arm.transform.rotation = Quaternion.LookRotation(pier - joint);
                changed = true;
            }

            // Slider drives the vertical anchors to fill its travel rect at runtime.
            foreach (var slider in root.gameObject.scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Slider>(true)).Where(s => s.name == "MirrorOpacity"))
            {
                var handle = slider.handleRect;
                var travel = (RectTransform)handle.parent;
                float delta = Mathf.Min(30f, travel.rect.height) - travel.rect.height;
                if (Mathf.Approximately(handle.sizeDelta.y, delta)) continue;
                handle.sizeDelta = new Vector2(handle.sizeDelta.x, delta);
                Record(handle);
                changed = true;
            }
            return changed;
        }

        static bool FitMirrorControls(Scene scene)
        {
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            Transform Find(string name) => all.Single(t => t && t.name == name);
            var main = all.Select(t => t.GetComponent<JejuMirrorController>()).First(c => c && c.defaultFullLength);
            // These overlay views are free-standing graphics, including the bed ceiling reflector. Physical glass, gates, the vanity,
            // wall mirror, ceiling, floor and UI trigger colliders have separate owners.
            var panels = all.Select(t => t.GetComponent<JejuMirrorController>()).Where(c => c &&
                (c.name == "GlazingMirrorSystem" || c.name == "JejuTerraceMirrorSystem")).ToArray();
            var floating = panels.SelectMany(c => new[] {c.mirrorLQ, c.mirrorHQ, c.mirrorCutout})
                .Concat(new[] {main.tvWideLQ, main.tvWideHQ, main.tvWideTransparent, main.bedMirror});
            bool collisionChanged = false;
            foreach (var view in floating.Where(v => v))
            {
                foreach (var hit in view.GetComponentsInChildren<Collider>(true))
                {
                    if (!hit.enabled || hit.isTrigger) continue;
                    hit.enabled = false;
                    Record(hit);
                    collisionChanged = true;
                }
            }
            if (main.opacitySlider) return collisionChanged;
            var glass = Shader.Find("Jeju/AdjustableMirror");
            if (!glass || ShaderUtil.ShaderHasError(glass)) throw new InvalidOperationException("Adjustable mirror shader");
            var plain = Surface("MirrorBackground", Color.white);
            var cut = Surface("MirrorSilhouette", Color.white);
            var tv = Surface("MirrorVideoBackground", Color.white);
            var tvCut = Surface("MirrorVideoSilhouette", Color.white);
            foreach (var m in new[]{plain, cut, tv, tvCut})
            {
                m.shader = glass;
                m.SetFloat("_AvatarCutout", m == cut || m == tvCut ? 1 : 0);
                m.SetFloat("_MirrorOpacity", 1);
                m.renderQueue = m == tv || m == tvCut ? 4030 : 3020;
                Record(m);
            }
            void Configure(GameObject view, int mode, bool television)
            {
                var c = view.GetComponents<Component>().First(k => k.GetType().Name.Contains("MirrorReflection"));
                var so = new SerializedObject(c);
                int players = LayerMask.GetMask("Player","MirrorReflection");
                int room = ~LayerMask.GetMask("PlayerLocal","Water","UiMenu","InternalUI","HardwareObjects");
                so.FindProperty("m_ReflectLayers").intValue = mode == 1 ? room : players;
                var res = so.FindProperty("mirrorResolution");
                res.enumValueIndex = Array.IndexOf(res.enumNames,"Auto");
                so.FindProperty("m_DisablePixelLights").boolValue = false;
                var clear = so.FindProperty("cameraClearFlags");
                string option = mode == 2 ? "SolidColor" : "CustomSkybox";
                clear.enumValueIndex = Array.FindIndex(clear.enumNames, s => s.Equals(option,StringComparison.OrdinalIgnoreCase));
                if (clear.enumValueIndex < 0) throw new Exception(string.Join(",",clear.enumNames));
                so.FindProperty("customSkybox").objectReferenceValue = mode == 2 ? null : RenderSettings.skybox;
                so.FindProperty("customClearColor").colorValue = Color.clear;
                so.FindProperty("customShader").objectReferenceValue = glass;
                so.FindProperty("TurnOffMirrorOcclusion").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                var r=view.GetComponent<Renderer>();
                r.sharedMaterial = television ? (mode == 2 ? tvCut : tv) : (mode == 2 ? cut : plain);
                Record(r); Record(c);
            }
            void MakeMenu(Transform surface, JejuMirrorController controller, GameObject[] modes, bool television)
            {
                var panel = (RectTransform)surface;
                var title = panel.Find("MirrorTitle").GetComponent<Text>();
                var status = panel.Find("MirrorSideLabel").GetComponent<Text>();
                float h = panel.rect.height*.5f;
                title.rectTransform.anchoredPosition = new Vector2(0,h-35);
                status.rectTransform.anchoredPosition = new Vector2(0,h-72);
                string[] actions = television ? new[]{"SetTVWideOff","SetTVWideLQ","SetTVWideHQ","SetTVWideTransparent"} : new[]{"SetMirrorOff","SetMirrorLQ","SetMirrorHQ","SetMirrorCutout"};
                string[] labels = {"끄기","LQ · 하늘","HQ · 전체","컷아웃 · 아바타"};
                for(int i=0;i<4;i++){
                    var btn = (RectTransform)panel.Find("Btn_"+actions[i]);
                    btn.anchoredPosition=new Vector2(0,h-119-i*48);
                    btn.sizeDelta=new Vector2(240,39);
                    var label=btn.GetComponentInChildren<Text>();label.text=labels[i];label.fontSize=21; Record(btn);Record(label);
                }
                var readout=JejuWorldBuilder.MakeLabel(panel,title.font,"OpacityReadout","불투명도  100%",new Vector2(0,-h+88),new Vector2(245,31),19,FontStyle.Normal,new Color(.92f,.88f,.78f));
                readout.raycastTarget=false;
                RectTransform Part(Transform parent,string n, Vector2 size, Color color){
                    var obj=new GameObject(n,typeof(RectTransform),typeof(Image));var rt=(RectTransform)obj.transform;
                    rt.SetParent(parent,false);rt.sizeDelta=size;obj.GetComponent<Image>().color=color;return rt;
                }
                var area=Part(panel,"MirrorOpacity",new Vector2(249,54),Color.clear);
                area.anchoredPosition=new Vector2(0,-h+42);
                var track=Part(area,"Track",new Vector2(225,8),new Color(.49f,.55f,.49f));track.GetComponent<Image>().raycastTarget=false;
                var travel=new GameObject("Handle travel",typeof(RectTransform)).GetComponent<RectTransform>();
                travel.SetParent(area,false);travel.sizeDelta=new Vector2(225,45);
                var handle=Part(travel,"Handle",new Vector2(19,31),new Color(.90f,.84f,.67f));
                var slider=area.gameObject.AddComponent<Slider>();slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();slider.minValue=0;slider.maxValue=1;slider.value=1;
                var backing=UdonSharpEditorUtility.GetBackingUdonBehaviour(controller);
                UnityEventTools.AddStringPersistentListener(slider.onValueChanged,new UnityAction<string>(backing.SendCustomEvent),"ApplyMirrorOpacity");
                controller.opacitySlider=slider;controller.opacityReadout=readout;
                controller.adjustableViews=modes.Select(x=>x.GetComponent<Renderer>()).ToArray();
                for(int i=0;i<3;i++)Configure(modes[i],i,television);
                Sync(controller);
            }
            Configure(main.mirrorLQ,0,false);main.mirrorLQ.SetActive(false);Record(main.mirrorLQ);
            MakeMenu(Find("Mirror_SidePanel_Canvas"),main,new[]{main.tvWideLQ,main.tvWideHQ,main.tvWideTransparent},true);
            foreach(var pair in new[]{new[]{"GlazingMirrorSystem","VerandaWindow_MirrorUI_Canvas"},new[]{"JejuTerraceMirrorSystem","VerandaOutside_MirrorUI_Canvas"}}){
                var c=Find(pair[0]).GetComponent<JejuMirrorController>();
                MakeMenu(Find(pair[1]),c,new[]{c.mirrorLQ,c.mirrorHQ,c.mirrorCutout},false);
            }
            var comfort=all.Select(x=>x.GetComponent<JejuComfortPanelController>()).First(x=>x);
            var weather=comfort.timeWeatherController;weather.globalTimeMode=true;Sync(weather);
            var settings=Find("Spawn_ControlPanel_Canvas");
            var obsolete=settings.Find("Btn_ToggleMovieQuiet");
            if(obsolete){
                var label=obsolete.GetComponentInChildren<Text>();
                comfort.movieQuietLabel=JejuWorldBuilder.MakeLabel(settings,label.font,"MovieQuietNotice","영상 로딩·재생 중에는 BGM만 음소거",new Vector2(122,-240),new Vector2(307,55),18,FontStyle.Normal,Color.white);
                Object.DestroyImmediate(obsolete.gameObject);
            }
            var player=Find("VideoPlayer_Projector");
            comfort.worldEffects=all.Where(x=>x).SelectMany(x=>x.GetComponents<AudioSource>()).Where(s=>s!=comfort.bgmSource && !s.mute && !s.transform.IsChildOf(player)).Distinct().ToArray();
            Sync(comfort);PreviewFilmDefault(comfort);
            var source=player.GetComponentsInChildren<PlayList>(true).First(x=>x.name=="JejuDefaultPlaylist");
            var list=new SerializedObject(source);list.FindProperty("playListName").stringValue="로프트 플레이리스트";list.ApplyModifiedPropertiesWithoutUndo();Record(source);
            foreach(var p in all.Where(t=>t).SelectMany(t=>t.GetComponents<VRC.SDK3.Components.VRCPickup>()).Where(p=>p.InteractionText!=null&&p.InteractionText.Contains("제주"))){p.InteractionText=p.InteractionText.Replace("제주 ","");Record(p);}
            return true;
        }
        public static void ApplyRoomEdits(Scene scene)
        {
            var fixtures=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="GuestHouseFixtures");
            RemoveLegacyMediaPanel(fixtures);
            FitKitchenDining(scene);
            FitExteriorServices(scene);
            FitMirrorControls(scene);
        }
    }
}



