using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UdonSharpEditor;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        [MenuItem("Jeju/Loft/Fit personal lighting controls")]
        public static void RefreshLighting()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != A+"Scenes/JejuCozyLoft.unity") return;
            original = scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
            root = original.First(t=>t.name=="GuestHouseFixtures");
            if (FitLocalLighting()) EditorSceneManager.MarkSceneDirty(scene);
        }

        static int ShadeIndex(string name)
        {
            if (name.StartsWith("Stair_StepLED_")) return 5;
            if (name.StartsWith("Mirror_HaloLED_")) return 14;
            if (name.StartsWith("UnderLoft_Downlight") || name.StartsWith("Loft_DownlightGlow") ||
                name.StartsWith("Loft_CoveLED")) return 15;
            if (name.StartsWith("Kitchen_Island_Bulb")) return 3;
            switch (name)
            {
                case "HanjiFloorLamp_Shade": return 0;
                case "BedsideOpalShade": case "Loft_Bedside_Lamp": return 1;
                case "Bath_CeilingLight": return 2;
                case "Kitchen_TaskLight": case "KitchenGasAndExtraction": case "KitchenSpunPendants": return 3;
                case "Ceiling_Pendant_Shade": return 4;
                case "RidgeHideout": return 7;
                case "RidgeWindowNook": return 8;
                default: return -1;
            }
        }

        static void FitPrintedPouch()
        {
            var body = T("SnackBag").GetComponent<MeshRenderer>();
            var bounds = body.GetComponent<MeshFilter>().sharedMesh.bounds;
            var source = body.sharedMaterial;
            var print = AssetDatabase.LoadAssetAtPath<Material>(F+"SeaSaltPrint.mat");
            if (!print)
            {
                print = new Material(Shader.Find("Jeju/Sea Salt Foil"));
                foreach (var channel in new[]{"_MainTex","_BumpMap","_MetallicGlossMap"})
                    print.SetTexture(channel,source.GetTexture(channel));
                print.SetVector("_PrintBox",new Vector4(1/bounds.size.x,1/bounds.size.z,
                    -bounds.min.x/bounds.size.x,-bounds.min.z/bounds.size.z));
                AssetDatabase.CreateAsset(print,F+"SeaSaltPrint.mat");
            }
            body.sharedMaterial=print; Record(body);
            // Keep the crimped seam, hide only the old raised artwork covering the type.
            foreach (var decal in body.transform.parent.GetComponentsInChildren<MeshRenderer>(true))
                if (decal.name.StartsWith("SnackBag.") && decal.name!="SnackBag.001")
                {
                    decal.enabled=false; Record(decal);
                }
        }

        static bool FitLocalLighting()
        {
            var lower = T("Spawn_ControlPanel_Canvas");
            if (lower.Find("LocalLighting")) return false;
            var upper = T("RidgeHouseMenu");
            var control = T("JejuSystems").GetComponent<JejuComfortPanelController>();
            var wx = control.timeWeatherController;
            var all = root.gameObject.scene.GetRootGameObjects();
            var lights = all.SelectMany(g=>g.GetComponentsInChildren<Light>(true)).ToArray();
            // Stable slots, including two separate low lights in the shoe cabinet.
            var ordered = new[]{"Lamp_HanjiFloor","Lamp_LoftBedside","Lamp_Bathroom","KitchenCeilingWash",
                "PendantWarmBounce","LandingFloorWash","LoftFestoonBounce","RidgeReadingLight",
                "RidgeTableLight","USB lantern light","BathMirrorWallWash","EntryWarmDownlight"}
                .Select(n=>lights.Single(l=>l.name==n))
                .Concat(lights.Where(l=>l.name=="ShoeCabinetFloorWash").OrderBy(l=>l.transform.position.z)).ToArray();
            if (ordered.Length!=14) throw new System.InvalidOperationException("Check cabinet fixtures");
            wx.interiorLights = ordered;
            wx.fixtureOutput = new[]{1f,.93f,1f,1.06f,1f,.82f,.78f,.94f,.85f,.84f,1.42f,1.34f,.34f,.34f};
            control.fixtureNames = new[]{"한지 스탠드","침대 협탁","욕실 천장","주방","거실 펜던트","계단","다락 전구","옥탑 독서등",
                "옥탑 테이블","캠핑 랜턴","세면대","현관 천장","신발장 오른쪽","신발장 왼쪽","전신거울 테두리","다락 간접등"};
            // Split only the bulb slots of combined meshes. Leave appliances, cafe and glazing alone.
            var shades = new Material[16];
            foreach (var renderer in all.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)))
            {
                int slot = ShadeIndex(renderer.name);
                if (slot<0) continue;
                var mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i=0;i<mats.Length;i++)
                {
                    var mat = mats[i];
                    if (!mat || (mat.name!="Mat_HanjiGlow" && mat.name!="Mat_MirrorHaloLED")) continue;
                    if (!shades[slot])
                    {
                        string path = F+"LampShade"+slot.ToString("00")+".mat";
                        shades[slot] = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (!shades[slot])
                        {
                            var shade = new Material(mat);
                            int id = System.Array.IndexOf(control.gradedWorldMaterials, mat);
                            if (id>=0) shade.color=control.worldBaseColors[id];
                            shade.EnableKeyword("_EMISSION");
                            AssetDatabase.CreateAsset(shade,path);
                            shades[slot]=shade;
                        }
                    }
                    mats[i]=shades[slot];
                    changed=true;
                }
                if (changed) { renderer.sharedMaterials=mats; Record(renderer); }
            }
            shades[9] = wx.hanjiGlowMaterials.First(m=>m && m.name=="CampLanternDiffuser");
            wx.fixtureShades=shades;
            var signs = new[]{"CoastStoreSignSurface","CafeLettering","DongbaekBlade","DongbaekFascia","GrillExteriorSign"}
                .Select(n=>AssetDatabase.LoadAssetAtPath<Material>(F+n+".mat"));
            wx.villageSurfaces = wx.villageSurfaces.Concat(signs).Where(m=>m).Distinct().ToArray();
            Sync(wx);

            var pages = new List<GameObject>();
            var texts = new List<Text>();
            var tiles = new List<Image>();
            var switches = new List<Text>();
            var font = control.highSpecButtonLabel.font;
            var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(control);
            foreach (Transform canvas in new[]{lower,upper})
            {
                var toggle = (canvas.Find("Btn_CycleFilterMode") ?? canvas.Find("Btn_ToggleAutomaticLighting")).GetComponent<Button>();
                var sprite = toggle.GetComponent<Image>().sprite;
                toggle.name="Btn_ToggleAutomaticLighting";
                var evt = toggle.onClick;
                for(int i=evt.GetPersistentEventCount()-1;i>=0;i--) UnityEventTools.RemovePersistentListener(evt,i);
                UnityEventTools.AddStringPersistentListener(evt,new UnityAction<string>(backing.SendCustomEvent),nameof(JejuComfortPanelController.ToggleAutomaticLighting));
                var label = toggle.GetComponentInChildren<Text>(true);
                label.text="낮밤 자동 조명  켜짐";
                switches.Add(label);
                Record(toggle); Record(label);
                var status = canvas.Find("ComfortStatus").GetComponent<Text>();
                status.text="밝기  기본     ·     필름 고정"; Record(status);
                var button = JejuWorldBuilder.MakeUdonButton(canvas,font,"개별 조명",new Vector2(390,-152),
                    new Vector2(265,58),new Color(.31f,.35f,.29f),control,nameof(JejuComfortPanelController.ShowRoomLights),sprite);
                button.raycastTarget=false;
                var page = new GameObject("LocalLighting",typeof(RectTransform),typeof(Image));
                var area = (RectTransform)page.transform;
                area.SetParent(canvas,false);
                area.sizeDelta = new Vector2(1080,596);
                var background = page.GetComponent<Image>();
                background.color = new Color(.115f,.118f,.12f,1);
                background.raycastTarget=true;
                JejuWorldBuilder.MakeLabel(area,font,"Header","개별 조명     /     내 화면에만 적용",new Vector2(-136,223),
                    new Vector2(678,62),27,FontStyle.Bold,new Color(.97f,.89f,.76f)).raycastTarget=false;
                JejuWorldBuilder.MakeUdonButton(area,font,"메뉴로",new Vector2(375,222),new Vector2(231,65),
                    new Color(.35f,.27f,.21f),control,nameof(JejuComfortPanelController.CloseRoomLights),sprite).raycastTarget=false;
                for (int i=0;i<16;i++)
                {
                    var line = JejuWorldBuilder.MakeUdonButton(area,font,control.fixtureNames[i]+"   켜짐",
                        new Vector2(-375+(i%4)*250,115-(i/4)*106),new Vector2(232,84),new Color(.29f,.36f,.31f),control,"SwitchLamp"+i,sprite);
                    line.raycastTarget=false;
                    line.fontSize=21;
                    texts.Add(line);
                    tiles.Add(line.transform.parent.GetComponent<Image>());
                }
                page.SetActive(false);
                pages.Add(page);
            }
            control.lightingPages=pages.ToArray();
            control.lightReadouts=texts.ToArray();
            control.lightTiles=tiles.ToArray();
            control.automaticReadouts=switches.ToArray();
            Sync(control);
            FitPrintedPouch();
            BindWorldPalette();
            return true;
        }
    }
}
