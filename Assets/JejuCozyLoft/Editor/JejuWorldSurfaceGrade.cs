using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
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
            menu.gradedWorldMaterials=materials;menu.worldBaseColors=materials.Select(m=>m.GetColor("_Color")).ToArray();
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
