using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitTelevisionGrade()
        {
            var player=T("VideoPlayer_Projector");
            var screen=player.Find("Screen");
            if(screen.Find("VideoPanelPixelMask"))return false;
            var layer=T("Main Camera").GetComponent<PostProcessLayer>();
            var resources=AssetDatabase.LoadAssetAtPath<PostProcessResources>(F+"SpringPlayerGrade.asset");
            if (!resources) {
                var stock=AssetDatabase.LoadAssetAtPath<PostProcessResources>("Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
                resources=Object.Instantiate(stock);resources.name="SpringPlayerGrade";
                AssetDatabase.CreateAsset(resources,F+"SpringPlayerGrade.asset");
            }
            resources.shaders.uber=Shader.Find("Hidden/Jeju/WorldGradeWithClearPlayer");
            if(!resources.shaders.uber||ShaderUtil.ShaderHasError(resources.shaders.uber))throw new System.Exception("Player composition shader failed");
            Record(resources);layer.Init(resources);Record(layer);
            var material=M("SpringPlayerMask");
            if (!material) {
                material=new Material(Shader.Find("Jeju/VideoPanelMask")){name="SpringPlayerMask"};
                AssetDatabase.CreateAsset(material,F+"SpringPlayerMask.mat");
            }
            var mask=new GameObject("VideoPanelPixelMask",typeof(MeshFilter),typeof(MeshRenderer));
            mask.transform.SetParent(screen,false);mask.transform.localPosition=Vector3.back*.0018f;
            mask.GetComponent<MeshFilter>().sharedMesh=screen.GetComponent<MeshFilter>().sharedMesh;
            var renderer=mask.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            var main=T("JejuSystems").GetComponent<JejuMirrorController>();main.videoPixelMask=mask;Sync(main);
            return true;
        }
    }
}
