using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 编译完成后把 MainGame 场景升级到 C 轮（含 B 轮，SceneUpgradeC 内部会先补齐 B）。
    /// 只在「主场景打开 + 无未保存改动 + 尚未升级」时动手，随后跑一遍场景自检写日志。
    /// @trace MECH-003, NUM-001
    /// </summary>
    [InitializeOnLoad]
    public static class CUpgradeAutoRun
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";

        static CUpgradeAutoRun()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryAutoUpgrade;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        /// <summary>退出播放模式后再补跑一次：升级需要改场景，Play 中做不了。</summary>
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
                Debug.Log("[CUpgrade] 处于播放模式，跳过自动升级。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                Debug.Log("[CUpgrade] 当前场景不是 MainGame（" + scene.path + "），跳过自动升级。");
                return;
            }

            if (SceneUpgradeC.IsApplied())
            {
                return;
            }

            if (scene.isDirty)
            {
                Debug.LogWarning("[CUpgrade] 主场景有未保存改动，自动升级已跳过。"
                    + "请先保存场景，再执行菜单 Tools/武侠肉鸽/升级基础模块（C 轮）。");
                return;
            }

            bool changed = SceneUpgradeC.Apply(scene);
            if (!changed)
            {
                Debug.Log("[CUpgrade] 无需改动（场景已是 C 轮配置）。");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[CUpgrade] 场景保存失败，请手工执行菜单升级。");
                return;
            }

            Debug.Log("[CUpgrade] C 轮场景自动升级完成：5 个招式资产 + 训练木桩 + 判定框 + 结算链（命中定格 / 震屏 / 墨点）+ 内力。");
            SceneValidator.ValidateAndLog();
        }
    }
}
