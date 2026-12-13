using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Player;

namespace Wuxia.Editor
{
    /// <summary>
    /// 分层切片的导入口径：同画布、同 PPU、轴心居中、不压缩。
    /// 6 层必须完全一致，否则骨骼叠加会错位。
    /// @trace ART-005
    /// </summary>
    public static class RigImportSetup
    {
        private const string DIR = "Assets/Resources/Art/characters/player/rig";
        private const float PPU = 1024f;
        private const string SCENE_FILE = "Assets/_Project/Scenes/MainGame.unity";
        private const string PLAYER = "Player";

        [MenuItem("Wuxia/Art/设置分层切片导入并挂骨骼", false, 21)]
        public static void ApplyFromMenu()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_FILE)
            {
                scene = EditorSceneManager.OpenScene(SCENE_FILE, OpenSceneMode.Single);
            }

            Apply();
            bool wired = WirePlayer();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (wired)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[Rig] 装配完成，挂载=" + wired);
            Wuxia.EditorTools.SceneValidator.ValidateAndLog();
        }

        /// <summary>把骨骼视图挂到玩家身上并接线控制器。</summary>
        public static bool WirePlayer()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                Debug.LogWarning("[Rig] 场景里找不到 Player");
                return false;
            }

            PlayerRigView view = player.GetComponent<PlayerRigView>();
            bool changed = false;

            if (view == null)
            {
                view = player.AddComponent<PlayerRigView>();
                changed = true;
            }

            SerializedObject serialized = new SerializedObject(view);
            SerializedProperty controller = serialized.FindProperty("_controller");
            if (controller != null && controller.objectReferenceValue == null)
            {
                controller.objectReferenceValue = player.GetComponent<PlayerController>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(view);
            }

            return changed;
        }

        public static bool Apply()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { DIR });
            int count = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!System.IO.Path.GetFileName(path).StartsWith("rig_"))
                {
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PPU;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteBorder = Vector4.zero;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
                count++;
            }

            Debug.Log("[Rig] 已设置 " + count + " 张分层切片的导入参数（PPU " + PPU + "，轴心居中）");
            return count > 0;
        }
    }
}
