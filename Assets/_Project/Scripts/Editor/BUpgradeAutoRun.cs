using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Player;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 编译完成后自动把 MainGame 场景升级到 B 轮配置，然后跑一遍场景自检并写日志。
    /// 只在「当前打开的就是主场景 + 没有未保存改动 + 尚未升级」三个条件同时满足时动手，
    /// 避免覆盖你正在编辑的内容。已升级则每轮域重载只做一次廉价检查。
    /// @trace MECH-002, NUM-001
    /// </summary>
    [InitializeOnLoad]
    public static class BUpgradeAutoRun
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";

        static BUpgradeAutoRun()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryAutoUpgrade;
        }

        private static void TryAutoUpgrade()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.Log("[BUpgrade] 处于播放模式，跳过自动升级。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                Debug.Log("[BUpgrade] 当前场景不是 MainGame（" + scene.path + "），跳过自动升级。");
                return;
            }

            if (SceneUpgradeB.IsApplied())
            {
                return;
            }

            if (scene.isDirty)
            {
                Debug.LogWarning("[BUpgrade] 主场景有未保存改动，自动升级已跳过。"
                    + "请先保存场景，再执行菜单 Tools/武侠肉鸽/升级基础模块（B 轮）。");
                return;
            }

            bool changed = SceneUpgradeB.Apply(scene);
            if (!changed)
            {
                Debug.Log("[BUpgrade] 无需改动（场景已是 B 轮配置）。");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[BUpgrade] 场景保存失败，请手工执行菜单升级。");
                return;
            }

            Debug.Log("[BUpgrade] B 轮场景自动升级完成：单向平台 effector + 跳跃 / 冲刺 / 穿平台 / 镜头震动组件与接线。");
            // 自检统一由 CUpgradeAutoRun 触发，避免 C 轮组件尚未安装时报一批假失败
        }
    }
}
