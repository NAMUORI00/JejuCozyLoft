using System.Linq;
using QvPen.Udon.UI;
using QvPen.UdonScript;
using QvPen.UdonScript.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UdonSharpEditor;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitPenStations()
        {
            var rack = T("QvPen");
            var master = rack.GetComponentInChildren<QvPen_ResetAllButton>(true);
            if (!master || master.GetComponent<JejuPenReset>()) return false;
            var button = master.gameObject;
            var oldBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(master);
            oldBacking.enabled = false;
            Record(oldBacking);
            master.enabled = false;
            Record(master);
            var reset = button.AddUdonSharpComponent<JejuPenReset>();
            reset.pens = rack.GetComponentsInChildren<QvPen_PenManager>(true);
            reset.erasers = rack.GetComponentsInChildren<QvPen_EraserManager>(true);
            reset.InteractionText = "내 그림 지우기 · 방장은 전체 리셋";
            foreach (var label in button.GetComponentsInChildren<Text>(true))
                if (label.text.Contains("Only") || label.name.Contains("Message")) {label.text = ""; Record(label);}
            Sync(reset);
            // The small return button shipped with the prefab only calls Respawn, leaving ink intact.
            foreach (var pen in reset.pens.Concat(new[]{T("RidgeDrawingPen").GetComponent<QvPen_PenManager>()}))
            {
                var proxy = new SerializedObject(pen);
                var obj = (GameObject)proxy.FindProperty("respawnButton").objectReferenceValue;
                var action = obj.GetComponent<QvPen_InteractButton>();
                var so = new SerializedObject(action);
                so.FindProperty("customEventName").stringValue = nameof(QvPen_PenManager.ResetPen);
                so.FindProperty("isGlobalEvent").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                action.InteractionText = "이 펜 그림 지우고 제자리로";
                Sync(action);
            }
            return true;
        }
    }
}
