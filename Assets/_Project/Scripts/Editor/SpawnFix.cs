using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 玩家出生点修正：原来写死在 x = −10，而摄像机水平视野只有 ±9.6，
    /// 玩家整局都在屏幕外（只能看到边缘一条），动作做得再好也看不见。
    /// @trace UI-005
    /// </summary>
    public static class SpawnFix
    {
        private const string SCENE = "Assets/_Project/Scenes/MainGame.unity";
        private const string PLAYER = "Player";
        // 视野 ±9.6，放在左侧 1/4 处，右侧留出 3 个身位
        private const float PLAYER_X = -6f;

        public static bool Apply()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                return false;
            }

            Vector3 position = player.transform.position;
            if (Mathf.Abs(position.x - PLAYER_X) < 0.05f)
            {
                return false;
            }

            player.transform.position = new Vector3(PLAYER_X, position.y, position.z);
            Debug.Log("[SpawnFix] 玩家出生点 x: " + position.x.ToString("F2") + " → " + PLAYER_X);
            return true;
        }

        [MenuItem("Tools/武侠肉鸽/修正玩家出生点", false, 22)]
        public static void ApplyFromMenu()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE)
            {
                scene = EditorSceneManager.OpenScene(SCENE, OpenSceneMode.Single);
            }

            bool changed = Apply();
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[SpawnFix] 完成，改动=" + changed);
            SceneValidator.ValidateAndLog();
        }
    }
}
