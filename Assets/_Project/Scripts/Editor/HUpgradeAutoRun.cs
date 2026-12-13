using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 编译完成后把 MainGame 场景升级到 F 轮（SceneUpgradeH 会先补齐 E/C/D）。
    /// 只在「主场景打开 + 无未保存改动 + 尚未升级」时动手，然后跑自检。
    /// @trace ART-001, AUDIO-001
    /// </summary>
    [InitializeOnLoad]
    public static class HUpgradeAutoRun
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";

        static HUpgradeAutoRun()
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
                Debug.Log("[HUpgrade] 处于播放模式，跳过自动升级。");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                Debug.Log("[HUpgrade] 当前场景不是 MainGame（" + scene.path + "），跳过。");
                return;
            }

            if (SceneUpgradeH.IsApplied())
            {
                return;
            }

            if (scene.isDirty)
            {
                Debug.LogWarning("[HUpgrade] 主场景有未保存改动，自动升级已跳过。"
                    + "请先保存场景，再执行菜单 Tools/武侠肉鸽/升级基础模块（H 轮）。");
                return;
            }

            bool changed = SceneUpgradeH.Apply(scene);
            if (!changed)
            {
                Debug.Log("[HUpgrade] 无需改动（场景已是 F 轮配置）。");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[HUpgrade] 场景保存失败，请手工执行菜单升级。");
                return;
            }

            Debug.Log("[HUpgrade] H 轮场景自动升级完成：远景层 + 玩家剪影 + 音效总控 + 景深口径。");
            SceneValidator.ValidateAndLog();
        }
    }
}
