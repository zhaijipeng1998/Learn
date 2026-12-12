using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 自动试玩测试的「点火器」：编译完成后若发现 Temp/autoplaytest.arm 存在，
    /// 就自动打开主场景、写运行标记、进入 Play，测试驱动器会把断言结果写成报告并自己退出。
    /// 另带 120 s 超时看门狗，避免测试卡住把编辑器锁在 Play 里。
    /// @trace MECH-004
    /// </summary>
    [InitializeOnLoad]
    public static class AutoPlayTestRunner
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";
        private const string ARM_FILE = "Logs/autoplaytest.arm";
        private const string RUN_FILE = "Logs/autoplaytest.run";
        private const double TIMEOUT_SECONDS = 120d;

        private static double _deadline;

        static AutoPlayTestRunner()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryArm;
        }

        private static string ProjectRoot
        {
            get { return Directory.GetParent(Application.dataPath).FullName; }
        }

        [MenuItem("Tools/武侠肉鸽/自动试玩测试（进 Play 跑一轮）", false, 40)]
        public static void ArmFromMenu()
        {
            File.WriteAllText(Path.Combine(ProjectRoot, ARM_FILE), "arm");
            TryArm();
        }

        private static void TryArm()
        {
            string armPath = Path.Combine(ProjectRoot, ARM_FILE);
            if (!File.Exists(armPath))
            {
                return;
            }

            File.Delete(armPath);

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[AutoTest] 已经在播放模式，跳过自动测试。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                Debug.Log("[AutoTest] 当前不是主场景，先打开 " + SCENE_PATH);
                scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
            }

            if (scene.isDirty)
            {
                EditorSceneManager.SaveScene(scene);
            }

            // 关键：先把场景升到最新一轮（E 内含 D/C/B），否则测试会跑在旧场景上
            bool upgraded = SceneUpgradeE.Apply(scene);
            if (upgraded)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[AutoTest] 进 Play 前已补齐场景升级。");
            }

            File.WriteAllText(Path.Combine(ProjectRoot, RUN_FILE), "run");

            _deadline = EditorApplication.timeSinceStartup + TIMEOUT_SECONDS;
            EditorApplication.update += Watchdog;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;

            Debug.Log("[AutoTest] 进入 Play 模式执行自动测试…");
            EditorApplication.isPlaying = true;
        }

        private static void Watchdog()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Watchdog;
                return;
            }

            if (EditorApplication.timeSinceStartup < _deadline)
            {
                return;
            }

            EditorApplication.update -= Watchdog;
            Debug.LogError("[AutoTest] 超过 " + TIMEOUT_SECONDS + " s 未结束，强制退出 Play。");
            Time.timeScale = 1f;
            EditorApplication.isPlaying = false;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.update -= Watchdog;
            Debug.Log("[AutoTest] 已退出 Play。报告路径：Logs/autoplaytest-report.txt");
        }
    }
}
