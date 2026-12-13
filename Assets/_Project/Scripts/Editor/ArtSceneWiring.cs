using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Core.Presentation;
using Wuxia.Player;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// 把成品美术接进主场景：玩家换成成品贴图 + 5 段动作，并移除程序化剪影皮肤。
    /// 素材本身在 Resources/Art 下按约定路径存在，这里只做组件装配。
    /// @trace ART-003
    /// </summary>
    public static class ArtSceneWiring
    {
        private const string SCENE_FILE = "Assets/_Project/Scenes/MainGame.unity";
        private const string PLAYER = "Player";

        public static bool IsApplied()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                return false;
            }

            return player.GetComponent<PlayerArtView>() != null && player.GetComponent<SilhouetteSkin>() == null;
        }

        [MenuItem("Tools/武侠肉鸽/接入成品美术", false, 19)]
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

            Debug.Log("[ArtWiring] 装配完成，改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                return false;
            }

            bool changed = false;

            SilhouetteSkin skin = player.GetComponent<SilhouetteSkin>();
            if (skin != null)
            {
                Object.DestroyImmediate(skin);
                changed = true;
            }

            PlayerArtView view = player.GetComponent<PlayerArtView>();
            if (view == null)
            {
                view = player.AddComponent<PlayerArtView>();
                changed = true;
            }

            SerializedObject serialized = new SerializedObject(view);
            SerializedProperty controller = serialized.FindProperty("_controller");
            if (controller != null && controller.objectReferenceValue == null)
            {
                controller.objectReferenceValue = player.GetComponent<PlayerController>();
                changed = true;
            }

            SerializedProperty renderer = serialized.FindProperty("_renderer");
            if (renderer != null && renderer.objectReferenceValue == null)
            {
                renderer.objectReferenceValue = player.GetComponent<SpriteRenderer>();
                changed = true;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }
    }
}
