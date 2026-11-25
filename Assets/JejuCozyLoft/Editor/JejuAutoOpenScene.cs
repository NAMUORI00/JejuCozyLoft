using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JejuCozyLoft.Editor
{
    [InitializeOnLoad]
    public static class JejuAutoOpenScene
    {
        private const string MainScenePath = "Assets/JejuCozyLoft/Scenes/JejuCozyLoft.unity";
        private const string SessionKey = "JejuCozyLoft_AutoOpenedMainScene";

        static JejuAutoOpenScene()
        {
            EditorApplication.delayCall += TryAutoOpenMainScene;
        }

        private static void TryAutoOpenMainScene()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (SessionState.GetBool(SessionKey, false))
                return;

            SessionState.SetBool(SessionKey, true);

            Scene active = SceneManager.GetActiveScene();
            if (active.path == MainScenePath)
            {
                EditorApplication.delayCall += FrameLivingRoom;
                return;
            }
            if (SceneManager.sceneCount == 1 && string.IsNullOrEmpty(active.path) && !active.isDirty && File.Exists(MainScenePath))
                OpenMainSceneInternal();
        }

        [MenuItem("JejuCozyLoft/Open Main Scene")]
        public static void OpenMainSceneMenu()
        {
            if (SceneManager.GetActiveScene().path == MainScenePath)
            {
                FrameLivingRoom();
                return;
            }
            if (File.Exists(MainScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                OpenMainSceneInternal();
        }

        [MenuItem("JejuCozyLoft/Capture Thumbnail From Scene View (1200x900)")]
        public static void CaptureThumbnailFromSceneView()
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv == null || sv.camera == null)
            {
                Debug.LogWarning("[JejuThumbnail] Scene View camera not found.");
                return;
            }

            const int width = 1200;
            const int height = 900;
            const string outAssetPath = "Assets/JejuCozyLoft/Textures/JejuCozyLoft_Thumbnail_Custom.png";
            GameObject tempGo = new GameObject("Jeju_ThumbnailCaptureCam");
            try
            {
                Camera cam = tempGo.AddComponent<Camera>();
                Camera mainCam = Camera.main;
                if (mainCam != null) cam.CopyFrom(mainCam);
                cam.transform.position = sv.camera.transform.position;
                cam.transform.rotation = sv.camera.transform.rotation;
                cam.fieldOfView = 52f;
                cam.allowHDR = true;

                if (mainCam != null)
                {
                    Component srcPpl = mainCam.GetComponent("PostProcessLayer");
                    if (srcPpl != null)
                    {
                        Component dstPpl = tempGo.AddComponent(srcPpl.GetType());
                        EditorUtility.CopySerialized(srcPpl, dstPpl);
                        var trigField = srcPpl.GetType().GetField("volumeTrigger");
                        if (trigField != null) trigField.SetValue(dstPpl, tempGo.transform);
                    }
                }

                RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                rt.antiAliasing = 4;
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;

                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);

                string fullPath = Path.GetFullPath(outAssetPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);

                AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
                Debug.Log($"[JejuThumbnail] Saved 1200x900 VRChat World Thumbnail to {outAssetPath}");
                EditorUtility.RevealInFinder(fullPath);
            }
            finally
            {
                Object.DestroyImmediate(tempGo);
            }
        }

        private static void OpenMainSceneInternal()
        {
            Scene opened = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            if (opened.IsValid()) EditorApplication.delayCall += FrameLivingRoom;
        }

        private static void FrameLivingRoom()
        {
            if (SceneManager.GetActiveScene().path != MainScenePath) return;
            var view = SceneView.lastActiveSceneView;
            if (view == null) view = EditorWindow.GetWindow<SceneView>();
            view.Focus();
            // An eye-level view from the entry hall also shows the living room, loft and maker desk.
            var eye = new Vector3(3.86f, 1.55f, 1.10f);
            var focus = new Vector3(2.65f, 1.30f, -.58f);
            view.in2DMode = false;
            view.orthographic = false;
            view.LookAtDirect(focus, Quaternion.LookRotation(focus - eye), Vector3.Distance(eye, focus) * .50f);
            view.Repaint();
        }

        // Batchmode verification helper: confirms the scene opens cleanly with all root objects.
        public static void VerifySceneOpensCleanly()
        {
            Scene s = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            GameObject[] roots = s.GetRootGameObjects();
            Debug.Log($"[JejuVerifyScene] Opened='{s.path}' Valid={s.IsValid()} RootCount={roots.Length}");
            foreach (GameObject r in roots)
            {
                Debug.Log($"[JejuVerifyScene]   Root: {r.name} (active={r.activeSelf}, children={r.transform.childCount})");
            }
        }
    }
}
