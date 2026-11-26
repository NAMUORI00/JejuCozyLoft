using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool BalanceConnectedRoomLights()
        {
            var loungeFill=T("BakedFill_Lounge").GetComponent<Light>();
            var kitchenFill=T("BakedFill_Kitchen").GetComponent<Light>();
            // Match the indirect illumination of the open rooms, allowing for the higher kitchen ceiling.
            float power=loungeFill.intensity*1.30f;
            if (Mathf.Approximately(kitchenFill.intensity,power) && kitchenFill.color==loungeFill.color &&
                T("KitchenCeilingWash").GetComponent<Light>().color==RoomLampWhite) return false;
            kitchenFill.intensity=power;kitchenFill.color=loungeFill.color;Record(kitchenFill);
            foreach(var name in new[]{"KitchenCeilingWash","PendantWarmBounce"})
            {
                var lamp=T(name).GetComponent<Light>();lamp.color=RoomLampWhite;
                lamp.range=name=="KitchenCeilingWash" ? 6.1f : 5.8f;Record(lamp);
            }
            return true;
        }

        static Color RoomLampWhite => new Color(1f,.885f,.755f);

        static bool BindWorldPalette()
        {
            var scene=root.gameObject.scene;
            var objects=scene.GetRootGameObjects();
            var menu=objects.SelectMany(g=>g.GetComponentsInChildren<JejuComfortPanelController>(true)).First();
            var materials=objects.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true))
                .SelectMany(r=>r.sharedMaterials).Where(m=>m && m.HasProperty("_Color") &&
                    AssetDatabase.GetAssetPath(m).StartsWith(A) && m.shader &&
                    m.shader.name.IndexOf("mirror",System.StringComparison.OrdinalIgnoreCase)<0 &&
                    m.shader.name.IndexOf("video",System.StringComparison.OrdinalIgnoreCase)<0 &&
                    !m.shader.name.Contains("UI/") && !m.shader.name.Contains("Text") && !m.shader.name.Contains("Screen") &&
                    m.shader.name!="Jeju/Silvered Vanity" && m.renderQueue<=2500)
                .Distinct().OrderBy(AssetDatabase.GetAssetPath).ToArray();
            if(menu.gradedWorldMaterials!=null && materials.SequenceEqual(menu.gradedWorldMaterials))return false;
            // Existing entries are the authored neutral colours, even if an editor preview
            // has since tinted the materials. Only newly discovered surfaces need a baseline.
            var oldMaterials=menu.gradedWorldMaterials;
            var oldColors=menu.worldBaseColors;
            menu.worldBaseColors=materials.Select(m=>{
                int slot=oldMaterials==null ? -1 : System.Array.IndexOf(oldMaterials,m);
                return slot>=0 && oldColors!=null && slot<oldColors.Length ? oldColors[slot] : m.GetColor("_Color");
            }).ToArray();
            menu.gradedWorldMaterials=materials;
            foreach(var vol in objects.SelectMany(g=>g.GetComponentsInChildren<PostProcessVolume>(true))){
                if(vol.isGlobal){vol.enabled=false;Record(vol);}
            }
            foreach(var obj in menu.filterVolumes)if(obj)Hide(obj.transform);
            if(menu.defaultGrade)Hide(menu.defaultGrade.transform);
            // Scene-only materials are collected before any local or remote avatar is loaded.
            Sync(menu);return true;
        }
    }
}
