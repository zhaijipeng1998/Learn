using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 编译完成后把 MainGame 场景升级到 F 轮（SceneUpgradeG 会先补齐 E/C/D）。
    /// 只在「主场景打开 + 无未保存改动 + 尚未升级」时动手，然后跑自检。
    /// @trace MECH-008, UI-004
    /// </summary>
    [InitializeOnLoad]
    public static class GUpgradeAutoRun
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";

        static GUpgradeAutoRun()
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
                Debug.Log("[GUpgrade] 处于播放模式，跳过自动升级。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                Debug.Log("[GUpgrade] 当前场景不是 MainGame（" + scene.path + "），跳过。");
                return;
            }

            if (SceneUpgradeG.IsApplied())
            {
                return;
            }

            if (scene.isDirty)
            {
                Debug.LogWarning("[GUpgrade] 主场景有未保存改动，自动升级已跳过。"
                    + "请先保存场景，再执行菜单 Tools/武侠肉鸽/升级基础模块（G 轮）。");
                return;
            }

            bool changed = SceneUpgradeG.Apply(scene);
            if (!changed)
            {
                Debug.Log("[GUpgrade] 无需改动（场景已是 F 轮配置）。");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[GUpgrade] 场景保存失败，请手工执行菜单升级。");
                return;
            }

            Debug.Log("[GUpgrade] G 轮场景自动升级完成：流程中枢 + 主菜单/暂停/死亡/结算界面 + ESC 暂停键。");
            SceneValidator.ValidateAndLog();
        }
    }
}
