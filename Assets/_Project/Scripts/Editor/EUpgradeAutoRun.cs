using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 编译完成后把 MainGame 场景升级到 E 轮（内含 B/C/D，SceneUpgradeE 会先补齐）。
    /// 只在「主场景打开 + 未保存改动 + 尚未升级」时动手，然后跑自检。
    /// @trace MECH-005, MECH-006
    /// </summary>
    [InitializeOnLoad]
    public static class EUpgradeAutoRun
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";

        static EUpgradeAutoRun()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryAutoUpgrade;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        private static void HandlePlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            EditorApplication.delayCall += TryAutoUpgrade;
        }

        private static void TryAutoUpgrade()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[EUpgrade] 处于播放模式，跳过自动升级。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                Debug.Log("[EUpgrade] 当前场景不是 MainGame（" + scene.path + "），跳过。");
                return;
            }

            if (SceneUpgradeE.IsApplied())
            {
                return;
            }

            if (scene.isDirty)
            {
                Debug.LogWarning("[EUpgrade] 主场景有未保存改动，自动升级已跳过。"
                    + "请先保存场景，再执行菜单 Tools/武侠肉鸽/升级基础模块（E 轮）。");
                return;
            }

            bool changed = SceneUpgradeE.Apply(scene);
            if (!changed)
            {
                Debug.Log("[EUpgrade] 无需改动（场景已是 E 轮配置）。");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[EUpgrade] 场景保存失败，请手工执行菜单升级。");
                return;
            }

            Debug.Log("[EUpgrade] E 轮场景自动升级完成：6 个敌人资产 + 8 波配置 + 2 关卡 + 波次控制器。");
            SceneValidator.ValidateAndLog();
        }
    }
}
