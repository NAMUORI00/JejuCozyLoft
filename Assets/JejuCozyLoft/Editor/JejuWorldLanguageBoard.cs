using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UdonSharp;
using UdonSharpEditor;
using VRC.SDK3.Components;
using VRC.Udon;
using O = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    // Fills the scene's JejuWorldLanguage board with every fixed label,
    // interaction hint and pickup hint, in Korean and English. Labels that a
    // script redraws at runtime are skipped: those scripts localize themselves.
    // Shared by the loft and the tide house projects.
    public static class JejuWorldLanguageBoard
    {
        // source text -> { Korean, English }
        static readonly Dictionary<string, string[]> Words = new Dictionary<string, string[]>
        {
            // Mirror panels
            { "끄기", new[] { "끄기", "Off" } },
            { "전체", new[] { "전체", "Full" } },
            { "가볍게", new[] { "가볍게", "Lite" } },
            { "아바타", new[] { "아바타", "Avatar" } },
            { "아바타만", new[] { "아바타만", "Avatars only" } },
            { "전체 · 배경 포함", new[] { "전체 · 배경 포함", "Full · with scenery" } },
            { "가볍게 · 하늘", new[] { "가볍게 · 하늘", "Lite · sky" } },
            { "TV 앞 거울", new[] { "TV 앞 거울", "TV mirror" } },
            { "캠핑 거울", new[] { "캠핑 거울", "Camp mirror" } },
            { "데크 거울", new[] { "데크 거울", "Deck mirror" } },
            { "통유리 거울", new[] { "통유리 거울", "Window mirror" } },
            { "다락 거울", new[] { "다락 거울", "Loft mirror" } },
            { "창가 전신거울", new[] { "창가 전신거울", "Window mirror" } },
            { "창가 거울", new[] { "창가 거울", "Window mirror" } },
            { "침실 거울", new[] { "침실 거울", "Bedroom mirror" } },
            { "테라스 거울", new[] { "테라스 거울", "Terrace mirror" } },
            { "수중 거울", new[] { "수중 거울", "Sea mirror" } },
            // Guest roster
            { "GUEST ROSTER  ·  입실자 현황 & 프로필", new[] { "GUEST ROSTER  ·  입실자 현황 & 프로필", "GUEST ROSTER  ·  Visitors & profiles" } },
            { "내 프로필", new[] { "내 프로필", "My profile" } },
            { "다음 유저 ▸", new[] { "다음 유저 ▸", "Next ▸" } },
            { "다음 페이지 ▸", new[] { "다음 페이지 ▸", "Next page ▸" } },
            // Gate, roof and kitchen
            { "정 낭", new[] { "정 낭", "GATE" } },
            { "지붕", new[] { "지붕", "Roof" } },
            { "주방으로", new[] { "주방으로", "To kitchen" } },
            // Retired number pads (hidden, kept consistent)
            { "마을 산책", new[] { "마을 산책", "Village walk" } },
            { "지움", new[] { "지움", "Del" } },
            { "지우기", new[] { "지우기", "Delete" } },
            { "전체 지우기", new[] { "전체 지우기", "Clear all" } },
            { "확인", new[] { "확인", "Enter" } },
            { "열기", new[] { "열기", "Open" } },
            { "닫기", new[] { "닫기", "Close" } },
            { "* 지움     # 확인", new[] { "* 지움     # 확인", "* Delete     # Enter" } },
            // Comfort panel buttons
            { "소품 정리", new[] { "소품 정리", "Tidy props" } },
            { "자동 시간", new[] { "자동 시간", "Auto time" } },
            { "낮", new[] { "낮", "Day" } },
            { "밤", new[] { "밤", "Night" } },
            { "노을", new[] { "노을", "Sunset" } },
            { "TV 영상 보기", new[] { "TV 영상 보기", "Watch TV" } },
            { "소품과 영상", new[] { "소품과 영상", "Props & video" } },
            { "함께 쓰는 시간과 날씨", new[] { "함께 쓰는 시간과 날씨", "Shared time & weather" } },
            { "필터: 필름", new[] { "필터: 필름", "Filter: film" } },
            // Laundry
            { "세탁 · 건조", new[] { "세탁 · 건조", "Wash · dry" } },

            // Switches and other interaction hints
            { "낮밤 조명 자동 조절", new[] { "낮밤 조명 자동 조절", "Auto day/night lighting" } },
            { "다락 전체 조명", new[] { "다락 전체 조명", "All loft lights" } },
            { "다락 줄전구", new[] { "다락 줄전구", "Loft string lights" } },
            { "다락 아래 간접등", new[] { "다락 아래 간접등", "Under-loft cove light" } },
            { "신발장 왼쪽 발밑등", new[] { "신발장 왼쪽 발밑등", "Shoe cabinet footlight (left)" } },
            { "신발장 오른쪽 발밑등", new[] { "신발장 오른쪽 발밑등", "Shoe cabinet footlight (right)" } },
            { "한지 스탠드", new[] { "한지 스탠드", "Paper floor lamp" } },
            { "침대 협탁등", new[] { "침대 협탁등", "Bedside lamp" } },
            { "전신거울 조명", new[] { "전신거울 조명", "Mirror light" } },
            { "라디오 음악", new[] { "라디오 음악", "Radio music" } },
            { "주변 소리와 효과음", new[] { "주변 소리와 효과음", "Ambience and sound effects" } },
            { "옥탑 테이블등", new[] { "옥탑 테이블등", "Rooftop table lamp" } },
            { "옥탑 독서등", new[] { "옥탑 독서등", "Rooftop reading lamp" } },
            { "옥탑 전체 조명", new[] { "옥탑 전체 조명", "All rooftop lights" } },
            { "마당 자동등", new[] { "마당 자동등", "Yard light (auto)" } },
            { "테라스 자동등", new[] { "테라스 자동등", "Terrace light (auto)" } },
            { "세면대 거울등", new[] { "세면대 거울등", "Vanity mirror light" } },
            { "거실 전체 조명", new[] { "거실 전체 조명", "All living room lights" } },
            { "거실 펜던트", new[] { "거실 펜던트", "Living room pendant" } },
            { "캠핑 랜턴", new[] { "캠핑 랜턴", "Camping lantern" } },
            { "랜턴 유선 스위치", new[] { "랜턴 유선 스위치", "Lantern cord switch" } },
            { "실내등 밝기", new[] { "실내등 밝기", "Indoor light brightness" } },
            { "계단 발밑등", new[] { "계단 발밑등", "Stair footlights" } },
            { "현관 천장등", new[] { "현관 천장등", "Entry ceiling light" } },
            { "현관 전체 조명", new[] { "현관 전체 조명", "All entry lights" } },
            { "욕실 전체 조명", new[] { "욕실 전체 조명", "All bathroom lights" } },
            { "욕실 천장등", new[] { "욕실 천장등", "Bathroom ceiling light" } },
            { "주방 조명", new[] { "주방 조명", "Kitchen lights" } },
            { "바다 보며 앉기", new[] { "바다 보며 앉기", "Sit facing the sea" } },
            { "1·2층 실내등", new[] { "1·2층 실내등", "Indoor lights (both floors)" } },
            { "천창 선팅", new[] { "천창 선팅", "Skylight tint" } },
            { "찻상 등", new[] { "찻상 등", "Tea table lamp" } },
            { "계류함 작업등", new[] { "계류함 작업등", "Mooring box work light" } },
            { "실외기 작업등", new[] { "실외기 작업등", "AC unit work light" } },
            { "커튼 여닫기", new[] { "커튼 여닫기", "Open or close curtain" } },
            { "문 커튼", new[] { "문 커튼", "Door curtain" } },
            { "2층 방 왼쪽 커튼", new[] { "2층 방 왼쪽 커튼", "Upstairs curtain (left)" } },
            { "2층 방 정면 커튼", new[] { "2층 방 정면 커튼", "Upstairs curtain (front)" } },
            { "거실 왼쪽 커튼", new[] { "거실 왼쪽 커튼", "Living room curtain (left)" } },
            { "거실 오른쪽 커튼", new[] { "거실 오른쪽 커튼", "Living room curtain (right)" } },
            { "거실 정면 커튼", new[] { "거실 정면 커튼", "Living room curtain (front)" } },
            { "거실 뒤쪽 커튼", new[] { "거실 뒤쪽 커튼", "Living room curtain (back)" } },
            { "바닷속으로", new[] { "바닷속으로", "Dive into the sea" } },
            { "데크로", new[] { "데크로", "Back to the deck" } },
            { "문 여닫기", new[] { "문 여닫기", "Open or close door" } },
            // Pen package buttons
            { "Clear All", new[] { "전체 지우기", "Clear all" } },
            { "Erase", new[] { "지우기", "Erase" } },
            { "Respawn", new[] { "제자리로", "Respawn" } },
            { "Respawn (Global)", new[] { "모두 제자리로", "Respawn (all)" } },
            { "Reset All", new[] { "전체 초기화", "Reset all" } },
            { "Show / Hide", new[] { "보이기 / 숨기기", "Show / hide" } },
            { "Enable / Disable", new[] { "켜기 / 끄기", "Enable / disable" } },

            // Pickups
            { "Pen", new[] { "펜", "Pen" } },
            { "Draw", new[] { "그리기", "Draw" } },
            { "Eraser", new[] { "지우개", "Eraser" } },
            { "Use", new[] { "사용", "Use" } },
            { "집기", new[] { "집기", "Pick up" } },
            { "보기", new[] { "보기", "Look" } },
            { "커튼 천 잡고 밀기", new[] { "커튼 천 잡고 밀기", "Grab and slide the curtain" } },
            { "손잡이 잡고 밀기", new[] { "손잡이 잡고 밀기", "Grab the handle and slide" } },
            { "풍경 엽서 보기", new[] { "풍경 엽서 보기", "Look at the postcard" } },
            { "엽서 뒤집기", new[] { "엽서 뒤집기", "Flip the postcard" } },
        };

        // Scripts that write their own interaction hint at runtime.
        static readonly HashSet<string> SelfHinting = new HashSet<string>
        {
            "JejuOlleGate", "JejuDoorController", "JejuAtticAccess", "JejuBathFixtureController",
            "JejuCourtyardFire", "JejuEntryMonitor", "JejuToiletControl", "JejuBagCat", "JejuPenReset",
            "JejuShoreWalk",
        };
        // Scripts that write their own pickup hints at runtime.
        static readonly HashSet<string> SelfHintingPickups = new HashSet<string> { "JejuSnackPickup" };
        // Label fields a script references but never writes; their scene text is fixed.
        static readonly HashSet<string> FixedFields = new HashSet<string>
        {
            "JejuComfortPanelController.highSpecButtonLabel", "JejuComfortPanelController.lampsButtonLabel",
            "JejuComfortPanelController.downstairsReadouts",
        };
        // Compact English lamp names for the lighting readout rows (fixtureNames -> fixtureNamesEn).
        static readonly Dictionary<string, string> LampNames = new Dictionary<string, string>
        {
            { "한지 스탠드", "Paper lamp" }, { "침대 협탁", "Bedside" }, { "욕실 천장", "Bath ceiling" },
            { "주방", "Kitchen" }, { "거실 펜던트", "Pendant" }, { "계단", "Stairs" }, { "계단 발밑등", "Stair lights" },
            { "다락 전구", "Loft bulbs" }, { "다락 줄전구", "String lights" }, { "옥탑 독서등", "Reading lamp" },
            { "옥탑 테이블", "Table lamp" }, { "캠핑 랜턴", "Lantern" }, { "세면대 거울등", "Vanity light" },
            { "현관 천장등", "Entry light" }, { "신발장 오른쪽 발밑등", "Shoe shelf R" },
            { "신발장 왼쪽 발밑등", "Shoe shelf L" }, { "전신거울 조명", "Mirror light" }, { "다락 아래 간접등", "Cove light" },
        };

        static bool Hangul(string s) => s != null && s.Any(c => (c >= '가' && c <= '힣') || (c >= 'ㄱ' && c <= 'ㆎ'));
        static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;
        static bool ThirdParty(Component c)
        {
            foreach (var m in c.GetComponentsInParent<MonoBehaviour>(true))
            {
                var ns = m ? m.GetType().Namespace ?? "" : "";
                if (ns.StartsWith("Yamadev") || ns.StartsWith("QvPen") || m && m.GetType().Name.StartsWith("QvPen")) return true;
            }
            return false;
        }
        static string[] Lookup(string source, List<string> missing)
        {
            if (Words.TryGetValue(source, out var pair)) return pair;
            missing.Add(source);
            return null;
        }

        [MenuItem("Jeju/Language/Fill world language board")]
        public static void Fill()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use edit mode");

            // Every object a script holds in a field. Scripts redraw those.
            var held = new Dictionary<O, List<string>>();
            foreach (var u in O.FindObjectsOfType<UdonSharpBehaviour>(true))
            {
                if (u is JejuWorldLanguage) continue;
                for (var type = u.GetType(); type != null && type != typeof(UdonSharpBehaviour); type = type.BaseType)
                foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var v = f.GetValue(u);
                    IEnumerable<O> refs = v is O one ? new[] { one } : v is O[] many ? many : Enumerable.Empty<O>();
                    foreach (var r in refs.Where(r => r))
                    {
                        if (!held.TryGetValue(r, out var list)) held[r] = list = new List<string>();
                        list.Add(u.GetType().Name + "." + f.Name);
                    }
                }
            }
            bool Redrawn(O o) => held.TryGetValue(o, out var by) && by.Any(b => !FixedFields.Contains(b));

            var missing = new List<string>();
            var labels = new List<Text>(); var labelKo = new List<string>(); var labelEn = new List<string>();
            var fitted = new List<string>();
            foreach (var t in O.FindObjectsOfType<Text>(true).OrderBy(t => PathOf(t.transform)))
            {
                if (!Hangul(t.text) || Redrawn(t) || ThirdParty(t)) continue;
                var pair = Lookup(t.text, missing);
                if (pair == null) continue;
                labels.Add(t); labelKo.Add(pair[0]); labelEn.Add(pair[1]);
                if (FitBothLanguages(t, pair)) fitted.Add(PathOf(t.transform) + " (" + pair[1] + ")");
            }

            var hints = new List<UdonBehaviour>(); var hintKo = new List<string>(); var hintEn = new List<string>();
            foreach (var b in O.FindObjectsOfType<UdonBehaviour>(true).OrderBy(b => PathOf(b.transform)))
            {
                if (string.IsNullOrEmpty(b.InteractionText) || !Exports(b, "_interact")) continue;
                var owner = UdonSharpEditorUtility.GetProxyBehaviour(b);
                if (owner && SelfHinting.Contains(owner.GetType().Name)) continue;
                var pair = Lookup(b.InteractionText, missing);
                if (pair == null) continue;
                hints.Add(b); hintKo.Add(pair[0]); hintEn.Add(pair[1]);
            }

            var pickups = new List<VRCPickup>(); var grabKo = new List<string>(); var grabEn = new List<string>();
            var useKo = new List<string>(); var useEn = new List<string>();
            foreach (var p in O.FindObjectsOfType<VRCPickup>(true).OrderBy(p => PathOf(p.transform)))
            {
                var b = p.GetComponent<UdonBehaviour>();
                var owner = b ? UdonSharpEditorUtility.GetProxyBehaviour(b) : null;
                if (owner && SelfHintingPickups.Contains(owner.GetType().Name)) continue;
                var grab = Lookup(p.InteractionText, missing);
                var use = Lookup(string.IsNullOrEmpty(p.UseText) ? "Use" : p.UseText, missing);
                if (grab == null || use == null) continue;
                pickups.Add(p); grabKo.Add(grab[0]); grabEn.Add(grab[1]); useKo.Add(use[0]); useEn.Add(use[1]);
            }

            var video = new List<UdonBehaviour>();
            foreach (var u in O.FindObjectsOfType<UdonSharpBehaviour>(true))
            {
                var type = u.GetType();
                if (!(type.Namespace ?? "").StartsWith("Yamadev") || type.GetMethod("SetLanguageKorean") == null) continue;
                var controller = type.GetField("_controller", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (controller != null && !(controller.GetValue(u) is O c && c)) continue;
                video.Add(UdonSharpEditorUtility.GetBackingUdonBehaviour(u));
            }

            // Scripts that keep a Korean name list next to an English one.
            foreach (var u in O.FindObjectsOfType<UdonSharpBehaviour>(true))
            {
                var ko = u.GetType().GetField("fixtureNames");
                var en = u.GetType().GetField("fixtureNamesEn");
                if (ko == null || en == null || !(ko.GetValue(u) is string[] names)) continue;
                var english = new string[names.Length];
                for (int n = 0; n < names.Length; n++)
                    if (!LampNames.TryGetValue(names[n], out english[n])) missing.Add("lamp:" + names[n]);
                en.SetValue(u, english);
                UdonSharpEditorUtility.CopyProxyToUdon(u);
                EditorUtility.SetDirty(u);
                EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(u));
            }

            if (missing.Count > 0)
                throw new InvalidOperationException("Add translations for: " + string.Join(" | ", missing.Distinct().Select(m => "\"" + m.Replace("\n", "\\n") + "\"")));

            var board = O.FindObjectsOfType<JejuWorldLanguage>(true).SingleOrDefault();
            if (!board)
            {
                var go = new GameObject("World language");
                SceneManager_MoveToScene(go, scene);
                board = go.AddUdonSharpComponent<JejuWorldLanguage>();
            }
            board.labels = labels.ToArray(); board.labelKo = labelKo.ToArray(); board.labelEn = labelEn.ToArray();
            board.hints = hints.ToArray(); board.hintKo = hintKo.ToArray(); board.hintEn = hintEn.ToArray();
            board.pickups = pickups.ToArray(); board.grabKo = grabKo.ToArray(); board.grabEn = grabEn.ToArray();
            board.useKo = useKo.ToArray(); board.useEn = useEn.ToArray();
            board.videoPanels = video.ToArray();
            UdonSharpEditorUtility.CopyProxyToUdon(board);
            EditorUtility.SetDirty(board);
            EditorUtility.SetDirty(UdonSharpEditorUtility.GetBackingUdonBehaviour(board));
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("WORLD_LANGUAGE labels=" + labels.Count + " hints=" + hints.Count + " pickups=" + pickups.Count +
                      " video=" + video.Count + " fitted=" + fitted.Count + (fitted.Count > 0 ? "\n  " + string.Join("\n  ", fitted) : ""));
        }

        static void SceneManager_MoveToScene(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);

        static bool Exports(UdonBehaviour b, string symbol)
        {
            try { return b.programSource is AbstractUdonProgramSource src && src.SerializedProgramAsset.RetrieveProgram().EntryPoints.HasExportedSymbol(symbol); }
            catch { return false; }
        }

        // Let a label shrink, never grow, when the longer language would not
        // fit its box. Labels that already fit keep their exact look.
        static bool FitBothLanguages(Text t, string[] pair)
        {
            var box = ((RectTransform)t.transform).rect.size;
            if (box.x <= 1f || t.font == null) return false;
            var settings = t.GetGenerationSettings(new Vector2(box.x, box.y));
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.resizeTextForBestFit = false;
            var gen = new TextGenerator();
            float widest = pair.Max(s => gen.GetPreferredWidth(s, settings) / t.pixelsPerUnit);
            if (widest <= box.x * .98f) return false;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Max(8, Mathf.RoundToInt(t.fontSize * .55f));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            EditorUtility.SetDirty(t);
            return true;
        }

        // A U# script needs its program asset beside it before it can be added to a scene.
        static void EnsureProgramAsset()
        {
            var script = AssetDatabase.FindAssets("JejuWorldLanguage t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath).Single(p => p.EndsWith("/JejuWorldLanguage.cs"));
            var path = script.Substring(0, script.Length - 3) + ".asset";
            if (AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path)) return;
            var program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = AssetDatabase.LoadAssetAtPath<MonoScript>(script);
            AssetDatabase.CreateAsset(program, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // Batch entry:-executeMethod JejuCozyLoft.Editor.JejuWorldLanguageBoard.FillAndSave -languageScene <path>
        public static void FillAndSave()
        {
            try
            {
                EnsureProgramAsset();
                UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync(new UdonSharp.Compiler.UdonSharpCompileOptions { IsEditorBuild = true });
                if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError()) throw new Exception("Udon compile failed");
                var args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-languageScene");
                var scene = EditorSceneManager.OpenScene(args[i + 1]);
                Fill();
                if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Save failed");
                AssetDatabase.SaveAssets();
                Debug.Log("WORLD_LANGUAGE_SAVED " + scene.path);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
