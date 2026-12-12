using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 编译完成后把 MainGame 场景升级到 D 轮（内含 B/C，SceneUpgradeD 会先补齐）。
    /// 只在「主场景打开 + 未保存改动 + 尚未升级」时动手，然后跑自检。
    /// @trace MECH-004
    /// </summary>
    [InitializeOnLoad]
    public static class DUpgradeAutoRun
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";

        static DUpgradeAutoRun()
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
                Debug.Log("[DUpgrade] 处于播放模式，跳过自动升级。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                Debug.Log("[DUpgrade] 当前场景不是 MainGame（" + scene.path + "），跳过。");
                return;
            }

            if (SceneUpgradeD.IsApplied())
            {
                return;
            }

            if (scene.isDirty)
            {
                Debug.LogWarning("[DUpgrade] 主场景有未保存改动，自动升级已跳过。"
                    + "请先保存场景，再执行菜单 Tools/武侠肉鸽/升级基础模块（D 轮）。");
                return;
            }

            bool changed = SceneUpgradeD.Apply(scene);
            if (!changed)
            {
                Debug.Log("[DUpgrade] 无需改动（场景已是 D 轮配置）。");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[DUpgrade] 场景保存失败，请手工执行菜单升级。");
                return;
            }

            Debug.Log("[DUpgrade] D 轮场景自动升级完成：12 个技能资产 + 技能槽/释放器/被动/HUD + 升级池与三选一面板 + F2 触发。");
            SceneValidator.ValidateAndLog();
        }
    }
}
