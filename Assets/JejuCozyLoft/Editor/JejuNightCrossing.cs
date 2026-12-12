using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace JejuCozyLoft.Editor
{
 public static partial class JejuGuestLayout
 {
    [MenuItem("Jeju/Loft/Align the night sky")]
    public static void FitMarineSky()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=A+"Scenes/JejuCozyLoft.unity")return;
        var wx=Object.FindObjectOfType<JejuTimeWeatherController>();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"Textures/Galactic dust.png");
        var sky=wx.skyboxMaterial;
        if(!texture||texture.width<2048||texture.mipmapCount<6||!sky||!sky.HasProperty("_MarinePhase")||
            ShaderUtil.ShaderHasError(sky.shader))throw new System.Exception("Night sky dependencies");
        if(sky.name=="Moon over the strait"&&sky.GetTexture("_StarryTex")==texture)return;
        var fitted=new Material(sky){name="Moon over the strait"};
        fitted.SetTexture("_StarryTex",texture);
        fitted.SetFloat("_MarinePhase",0);
        wx.skyboxMaterial=IslandDrive.Save(fitted,F+"Moon over the strait.mat");
        RenderSettings.skybox=wx.skyboxMaterial;
        Sync(wx);
        EditorSceneManager.MarkSceneDirty(scene);
    }
 }
}
