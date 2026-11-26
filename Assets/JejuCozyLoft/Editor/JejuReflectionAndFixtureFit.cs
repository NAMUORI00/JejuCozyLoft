using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;
using VRC.SDKBase;
using Object = UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitPersonalMirrorViews()
        {
            var mirrors = root.gameObject.scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<VRC_MirrorReflection>(true)).ToArray();
            var main = T("JejuSystems").GetComponent<JejuMirrorController>();
            var surfaces = mirrors.Select(m => m.GetComponent<Renderer>()).ToArray();
            if (main.localReflectionSurfaces != null && main.localReflectionSurfaces.SequenceEqual(surfaces)) return false;

            var controllers = root.gameObject.scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<JejuMirrorController>(true)).ToArray();
            var low = controllers.Select(c => c.mirrorLQ).Concat(controllers.Select(c => c.tvWideLQ)).ToArray();
            foreach (var m in mirrors)
            {
                var so = new SerializedObject(m);
                var res = so.FindProperty("mirrorResolution");
                res.enumValueIndex = Array.IndexOf(res.enumNames, low.Contains(m.gameObject) ? "X512" : "Auto");
                so.FindProperty("m_DisablePixelLights").boolValue = true;
                so.FindProperty("maximumAntialiasing").intValue = 2;
                var layers = so.FindProperty("m_ReflectLayers");
                layers.intValue |= LayerMask.GetMask("Player", "MirrorReflection");
                so.ApplyModifiedPropertiesWithoutUndo();
                Record(m);
                var r = m.GetComponent<Renderer>();
                r.enabled = false;
                Record(r);
            }
            foreach (var c in controllers.Where(c => c.proximityMenu))
            {
                var panel = (RectTransform)c.opacitySlider.transform.parent;
                foreach (var btn in panel.GetComponentsInChildren<Button>(true))
                {
                    var label = btn.GetComponentInChildren<Text>();
                    label.raycastTarget = false;
                    label.rectTransform.sizeDelta = new Vector2(78, 37);
                    Record(label); Record(label.rectTransform);
                }
                c.opacitySlider.handleRect.sizeDelta = new Vector2(13, -14);
                c.opacitySlider.SetValueWithoutNotify(1);
                Record(c.opacitySlider); Record(c.opacitySlider.handleRect);
                var status = c.mirrorStatusLabels[0];
                // A separate status line leaves both the four hit targets and the slider unobstructed.
                panel.sizeDelta = new Vector2(352, 124);
                status.rectTransform.anchoredPosition = new Vector2(0, 50);
                status.rectTransform.sizeDelta = new Vector2(332, 23);
                status.fontSize = 16; status.text = "HQ"; status.raycastTarget = false;
                status.gameObject.SetActive(true);
                Record(status); Record(status.gameObject); Record(status.rectTransform);
                Record(panel); FitTouchSurface(panel); Sync(c);
            }
            main.localReflectionSurfaces = surfaces;
            Sync(main);
            return true;
        }

        static bool FinishCampsiteAndLid()
        {
            bool changed = false;
            var tent = T("CourtTouringDome");
            var seats = tent.GetComponentsInChildren<VRC.SDK3.Components.VRCStation>(true);
            if (seats.Length > 0)
            {
                var descriptor = root.gameObject.scene.GetRootGameObjects()
                    .SelectMany(o => o.GetComponentsInChildren<VRC_SceneDescriptor>(true)).Single();
                descriptor.NetworkIDCollection.RemoveAll(pair => seats.Any(s => s.gameObject == pair.gameObject));
                Record(descriptor);
                foreach (var s in seats) Object.DestroyImmediate(s.gameObject);
                changed = true;
            }
            foreach (var solid in tent.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger))
            {
                Object.DestroyImmediate(solid); changed = true;
            }
            var fire = T("CourtyardFireBowl").GetComponent<JejuCourtyardFire>();
            var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(fire);
            if (fire.burning.activeSelf || backing.InteractionText != "장작불 켜기")
            {
                fire.burning.SetActive(false); Record(fire.burning);
                fire.InteractionText = "장작불 켜기"; Sync(fire);
                backing.InteractionText = fire.InteractionText; Record(backing); changed = true;
            }
            var grip = T("LidHandle").GetComponent<BoxCollider>();
            var lid = T("lid_mesh").GetComponent<Renderer>().bounds;
            var pos = V(lid.center.x, lid.max.y + .004f, lid.min.z + .071f);
            var size = V(.235f,.031f,.115f);
            if (grip.size != size || (grip.transform.position - pos).sqrMagnitude > .000001f)
            {
                grip.transform.position = pos; grip.size = size; Record(grip); Record(grip.transform); changed = true;
            }
            return changed;
        }
    }
}
