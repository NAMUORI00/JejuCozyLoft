using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UdonSharpEditor;
using Yamadev.YamaStream;

namespace JejuCozyLoft.Editor
{
    // In Play Mode Yama 1.5.9 creates its playlist through AddUdonSharpComponent,
    // which initializes the VM before ClientSim gets to register scene networking.
    // Retain the baked fields but give the simulator a fresh, uninitialized instance.
    public sealed class JejuPlaylistPreview : IProcessSceneWithReport
    {
        public int callbackOrder => -99;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null || !EditorApplication.isPlaying) return;
            foreach (var controller in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Controller>(true)))
            {
                if(controller.name!="VideoPlayer_Projector" && !controller.GetComponentsInParent<Transform>(true).Any(t=>t.name=="VideoPlayer_Projector"))continue;
                var lists=controller.GetProgramVariable("_playlists") as Playlist[];
                if(lists==null)continue;
                bool replaced=false;
                for(int i=0;i<lists.Length;i++)
                {
                    var list=lists[i];
                    if(!list||!UdonSharpEditorUtility.GetBackingUdonBehaviour(list).IsInitialized)continue;
                    var copy=Object.Instantiate(list.gameObject,list.transform.parent,false);
                    copy.name=list.name;
                    lists[i]=copy.GetComponent<Playlist>();
                    UdonSharpEditorUtility.CopyProxyToUdon(lists[i]);
                    Object.DestroyImmediate(list.gameObject);
                    replaced=true;
                }
                if(replaced){
                    controller.SetProgramVariable("_playlists",lists);
                    UdonSharpEditorUtility.CopyProxyToUdon(controller);
                }
            }
        }
    }
}
