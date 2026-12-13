using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Core.Presentation;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 把视频背景组件挂进主场景（只做一次装配，播放逻辑在 VideoBackdrop 里）。
    /// @trace ART-002
    /// </summary>
    public static class VideoBackdropSetup
    {
        private const string SCENE_FILE = "Assets/_Project/Scenes/MainGame.unity";
        private const string ROOT_NAME = "VideoBackdrop";

        public static bool IsApplied()
        {
            return GameObject.Find(ROOT_NAME) != null;
        }

        [MenuItem("Tools/武侠肉鸽/挂视频背景", false, 18)]
        public static void ApplyFromMenu()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_FILE)
            {
                scene = EditorSceneManager.OpenScene(SCENE_FILE, OpenSceneMode.Single);
            }

            bool changed = Apply();
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[VideoBackdrop] 装配完成，改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply()
        {
            if (GameObject.Find(ROOT_NAME) != null)
            {
                return false;
            }

            GameObject root = new GameObject(ROOT_NAME);
            root.transform.position = Vector3.zero;
            root.AddComponent<VideoBackdrop>();
            Debug.Log("[VideoBackdrop] 已创建视频背景节点（Resources/GameBackground.mp4）。");
            return true;
        }
    }
}
