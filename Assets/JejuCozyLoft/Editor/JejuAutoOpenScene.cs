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
            if (!string.IsNullOrEmpty(active.path))
                return;

            if (!File.Exists(MainScenePath))
                return;

            OpenMainSceneInternal();
        }

        [MenuItem("JejuCozyLoft/Open Main Scene")]
        public static void OpenMainSceneMenu()
        {
            if (File.Exists(MainScenePath))
                OpenMainSceneInternal();
            else
                Debug.LogWarning($"[JejuAutoOpenScene] Scene not found at {MainScenePath}");
        }

        private static void OpenMainSceneInternal()
        {
            Scene opened = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            if (!opened.IsValid())
                return;

            EditorApplication.delayCall += () =>
            {
                SceneView sv = SceneView.lastActiveSceneView;
                if (sv == null)
                    return;

                GameObject camObj = GameObject.Find("Main Camera");
                if (camObj != null)
                {
                    sv.LookAtDirect(
                        camObj.transform.position + camObj.transform.forward * 2.5f,
                        camObj.transform.rotation,
                        3.5f);
                    sv.Repaint();
                }
            };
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
