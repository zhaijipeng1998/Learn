using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Core.Diagnostics;

namespace Wuxia.EditorTools
{
    /// <summary>进 Play 实拍截图的点火器（一次性，跑完自动退出 Play）。</summary>
    [InitializeOnLoad]
    public static class ScreenshotRunner
    {
        private const string SCENE = "Assets/_Project/Scenes/MainGame.unity";
        private const string ARM = "Logs/screenshot.arm";
        private static double _deadline;

        static ScreenshotRunner()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryArm;
        }

        private static string Root
        {
            get { return Directory.GetParent(Application.dataPath).FullName; }
        }

        [MenuItem("Tools/武侠肉鸽/实拍截图（进 Play 拍 6 张）", false, 41)]
        public static void ArmFromMenu()
        {
            File.WriteAllText(Path.Combine(Root, ARM), "arm");
            TryArm();
        }

        private static void TryArm()
        {
            string armPath = Path.Combine(Root, ARM);
            if (!File.Exists(armPath))
            {
                return;
            }

            File.Delete(armPath);

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE)
            {
                EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            }

            _deadline = EditorApplication.timeSinceStartup + 60d;
            File.WriteAllText(Path.Combine(Root, "Logs/shooting.flag"), "shot");
            EditorApplication.isPlaying = true;
            EditorApplication.update += Watch;
        }

        /// <summary>只看门狗：Play 卡住就强退，避免编辑器被锁在 Play 里。</summary>
        private static void Watch()
        {
            if (EditorApplication.timeSinceStartup > _deadline)
            {
                EditorApplication.update -= Watch;
                if (EditorApplication.isPlaying)
                {
                    EditorApplication.isPlaying = false;
                }

                Debug.LogWarning("[Shot] 超时，已退出 Play。");
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Watch;
            }
        }
    }
}
