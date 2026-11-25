using UnityEditor;
using UnityEngine;
using UdonSharpEditor;
using UnityEngine.Rendering;

namespace JejuCozyLoft.Editor
{
    public static partial class JejuGuestLayout
    {
        static bool FitEntryDisplay()
        {
            if (root.Find("EntryWallphone")) return false;
            Hide(T("Home_Wallpad_Frame"));
            Hide(T("Home_Wallpad_Screen"));
            var back = T("Wing_Junction_South").GetComponent<Renderer>().bounds.min.x;
            const float y = 1.451f, z = 1.085f;
            var center = V(back - .012f, y, z);
            var shell = Surface("SpringPorcelainShell",new Color(.75f,.75f,.69f),.31f);
            var frame = Shape("EntryWallphone", center, V(.024f,.199f,.315f),shell,true);
            Shape("EntryDisplayGasket",center+Vector3.left*.014f,V(.007f,.169f,.277f),M("Mat_ObsidianBlack"));
            for (int i=0;i<12;i++)
                Shape("EntrySpeakerSlot",V(back-.0244f,y-.091f,z+.022f-i*.004f),V(.0014f,.0024f,.0021f),M("Mat_MetalDark"));
            var lens = Shape("EntryStatusLamp",V(back-.0246f,y-.092f,z-.117f),V(.0016f,.003f,.006f),M("CabinetDiffuser"));
            Material Screen(string name,Texture tex) {
                var mat = M(name);
                if (!mat) { mat=new Material(Shader.Find("Unlit/Texture")); AssetDatabase.CreateAsset(mat,F+name+".mat"); }
                mat.mainTexture=tex;Record(mat);return mat;
            }
            GameObject Pane(string name,float offset,Material mat) {
                var pane=Shape(name,V(back-offset,y,z),V(.259f,.149f,1),mat,false,PrimitiveType.Quad);
                pane.transform.rotation=Quaternion.Euler(0,90,0);
                var renderer=pane.GetComponent<Renderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                return pane;
            }
            Pane("EntryHomeScreen",.030f,Screen("SpringWallphoneHome",AssetDatabase.LoadAssetAtPath<Texture2D>(F+"SpringEntryDisplay.png")));
            var texture=AssetDatabase.LoadAssetAtPath<RenderTexture>(F+"SpringEntryCamera.renderTexture");
            if (!texture) {
                texture=new RenderTexture(512,288,16,RenderTextureFormat.ARGB32){name="SpringEntryCamera"};
                AssetDatabase.CreateAsset(texture,F+"SpringEntryCamera.renderTexture");
            }
            var feed=Pane("EntryVisitorVideo",.0308f,Screen("SpringWallphoneFeed",texture));
            feed.SetActive(false);
            var camera=New("EntryVisitorCamera",V(4.397f,1.61f,2.97f)).gameObject.AddComponent<Camera>();
            camera.enabled=false;camera.transform.LookAt(V(3.31f,1.21f,5.8f));
            camera.targetTexture=texture;camera.fieldOfView=76;camera.nearClipPlane=.045f;camera.farClipPlane=75;
            camera.stereoTargetEye=StereoTargetEyeMask.None;camera.allowHDR=false;camera.allowMSAA=false;
            camera.cullingMask=~LayerMask.GetMask("UI","UiMenu","MirrorReflection","PlayerLocal");
            var button=frame.AddUdonSharpComponent<JejuEntryMonitor>();button.entranceCamera=camera;button.videoPane=feed;
            button.InteractionText="현관 보기";Sync(button);
            return true;
        }
    }
}

