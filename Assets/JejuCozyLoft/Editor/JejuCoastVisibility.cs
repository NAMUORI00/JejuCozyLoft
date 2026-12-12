using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

// Refresh only the Umbra visibility cells. Keep the directional lightmaps of
// the original loft and its upholstery. Build on the scene's own object IDs.
public static class JejuCoastVisibility
{
    const string path="Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity";
    const string survey="Reachable viewing area";
    public static void Prepare(){
        var s=SceneManager.GetActiveScene();
        if(s.path!=path||!s.isLoaded||GameObject.Find(survey))throw new Exception("Visibility base");
        var views=new GameObject(survey);
        var area=views.AddComponent<OcclusionArea>();
        area.center=new Vector3(0,1.6f,-5.8f);
        area.size=new Vector3(111,24,98);
        int solid=0,subject=0,free=0;
        foreach(var r in s.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<MeshRenderer>(true))){
            var go=r.gameObject;
            string n=r.name;
            var old=GameObjectUtility.GetStaticEditorFlags(go);
            var bits=old;
            bool active=r.enabled&&go.activeInHierarchy;
            bool home=n.StartsWith("JejuDoljip_")||n.StartsWith("JejuPen_")||n.StartsWith("JejuRural_")
                ||n.StartsWith("JejuModVilla_");
            bool shell=home&&(n.Contains("_Wall_")||n.Contains("_Base_")||n.Contains("_2F_")||n.Contains("_Fnd_"));
            bool earth=n=="Jeju_Hillside_Terrain"||n=="Inland_Hallasan";
            bool light=n.Contains("Glass")||n.Contains("Curtain")||n.Contains("Windows")||n.Contains("Mirror")||n.Contains("BalcRail");
            if((light||!active)&&(old&StaticEditorFlags.OccluderStatic)!=0)bits&=~StaticEditorFlags.OccluderStatic;
            if(active&&(shell||earth)&&!light)bits|=StaticEditorFlags.OccluderStatic|StaticEditorFlags.OccludeeStatic;
            if(active&&(home||n.StartsWith("Vista_Kit_")||n=="Seolchon lanes"||n=="Hillside turning lanes"||n=="WindbreakBusShelter"||n=="Quay masonry and shutters"||n=="Gable panes"))
                bits|=StaticEditorFlags.OccludeeStatic;
            if((n.EndsWith("_8")&&n.StartsWith("JejuDoljip_")||n.EndsWith("_3")&&n.StartsWith("JejuPen_"))&&!n.Contains("_Fnd_")){
                bits&=~StaticEditorFlags.ContributeGI;
                r.lightmapIndex=-1;
                EditorUtility.SetDirty(r);
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            if(old!=bits){
                GameObjectUtility.SetStaticEditorFlags(go,bits);
                EditorUtility.SetDirty(go);PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            }
            if(!active)continue;
            if((bits&StaticEditorFlags.OccluderStatic)!=0)solid++;
            if((bits&StaticEditorFlags.OccludeeStatic)!=0)subject++;else free++;
        }
        Debug.Log("VISIBILITY SUBJECTS solid="+solid+" static="+subject+" loose="+free);
        EditorSceneManager.MarkSceneDirty(s);
    }
    public static void Bake(){
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=path||!GameObject.Find(survey)||scene.isDirty||EditorApplication.isPlaying||StaticOcclusionCulling.isRunning)
            throw new Exception("Saved scene required for visibility");
        var start=EditorApplication.timeSinceStartup;
        const string cells="Assets/JejuCozyLoft/Scenes/JejuCozyLoft/OcclusionCullingData.asset";
        long prior=System.IO.File.Exists(cells)?new System.IO.FileInfo(cells).Length:0;
        StaticOcclusionCulling.Compute();
        AssetDatabase.SaveAssets();
        var bytes=System.IO.File.Exists(cells)?new System.IO.FileInfo(cells).Length:0;
        Debug.Log("VISIBILITY CELLS prior="+prior+" bytes="+bytes+
            " seconds="+(EditorApplication.timeSinceStartup-start).ToString("F1"));
        if(bytes<=1024||StaticOcclusionCulling.isRunning||!AssetDatabase.LoadMainAssetAtPath(cells))
            throw new Exception("Visibility cells not ready");
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Visibility save");
    }
}
