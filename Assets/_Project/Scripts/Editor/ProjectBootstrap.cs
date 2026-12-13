using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Wuxia.Core.Diagnostics;
using Wuxia.Input;
using Wuxia.Player;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// A 轮（工程与基础）的构建入口：目录、Layer、占位贴图、数据资产、输入资产、主场景、构建设置。
    /// 场景与资产全部用 Editor API 生成，不手写 YAML。
    /// 用法：编辑器菜单 Tools/武侠肉鸽/重建基础模块，或批处理 -executeMethod Wuxia.EditorTools.ProjectBootstrap.BuildAllBatch
    /// @trace PLAT-001, MECH-002, ART-001
    /// </summary>
    public static class ProjectBootstrap
    {
        private const string ROOT = "Assets/_Project";
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";
        private const string CONFIG_PATH = "Assets/_Project/Data/Configs/player_config.asset";
        private const string INPUT_PATH = "Assets/_Project/Data/Configs/game_input.inputactions";
        private const string SPRITE_PATH = "Assets/_Project/Art/Placeholder/placeholder_square.png";

        private const string LAYER_GROUND = "Ground";
        private const string LAYER_PLAYER = "Player";

        // 四色板（ART-001），朱红留给 UI 与血条，场景占位只用前三个
        private static readonly Color PAPER_WHITE = new Color32(0xF2, 0xED, 0xE3, 0xFF);
        private static readonly Color INK_GRAY = new Color32(0x4A, 0x4A, 0x48, 0xFF);
        private static readonly Color INK_BLACK = new Color32(0x1A, 0x1A, 0x18, 0xFF);
        private static readonly Color VERMILION = new Color32(0xC8, 0x32, 0x2B, 0xFF);

        // 场地尺度（PLAT-001 / MECH-002）：1 unit = 100 px，摄像机 5.4
        private const float CAMERA_ORTHO_SIZE = 5.4f;
        private const float CAMERA_HEIGHT = 0.35f;
        private const float GROUND_TOP = -3.2f;
        private const float MID_TOP = -0.8f;
        private const float UPPER_TOP = 1.9f;
        // 平台厚度：地面顶 -3.2 到中层平台底必须容得下 2.0 高的角色，0.4 会让净空正好等于身高
        private const float PLATFORM_THICKNESS = 0.15f;
        private static readonly Vector3 PLAYER_SPAWN = new Vector3(-10f, -2.2f, 0f);

        [MenuItem("Tools/武侠肉鸽/重建基础模块（A 轮）", false, 10)]
        public static void BuildAllFromMenu()
        {
            try
            {
                BuildAll();
            }
            catch (Exception exception)
            {
                Debug.LogError("[ProjectBootstrap] 构建失败: " + exception);
                throw;
            }
        }

        /// <summary>批处理入口：成功退出 0，失败退出 1，便于流水线判定。</summary>
        public static void BuildAllBatch()
        {
            int exitCode = 0;
            try
            {
                BuildAll();
            }
            catch (Exception exception)
            {
                Debug.LogError("[ProjectBootstrap] 批处理构建失败: " + exception);
                exitCode = 1;
            }

            EditorApplication.Exit(exitCode);
        }

        private static void BuildAll()
        {
            EnsureFolders();
            EnsureLayer(LAYER_GROUND);
            EnsureLayer(LAYER_PLAYER);

            Sprite square = EnsurePlaceholderSprite();
            PlayerConfig config = EnsurePlayerConfig();
            InputActionAsset inputAsset = EnsureInputAsset();

            BuildMainScene(square, config, inputAsset);
            ApplyProjectSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ProjectBootstrap] A 轮基础模块构建完成。场景: " + SCENE_PATH);
        }

        // ---------------- 目录 ----------------

        private static void EnsureFolders()
        {
            string[] folders =
            {
                ROOT,
                ROOT + "/Scripts",
                ROOT + "/Scripts/Core",
                ROOT + "/Scripts/Core/Diagnostics",
                ROOT + "/Scripts/Input",
                ROOT + "/Scripts/Player",
                ROOT + "/Scripts/Combat",
                ROOT + "/Scripts/Level",
                ROOT + "/Scripts/UI",
                ROOT + "/Scripts/Skills",
                ROOT + "/Scripts/Progression",
                ROOT + "/Scripts/Enemies",
                ROOT + "/Scripts/Waves",
                ROOT + "/Scripts/Boss",
                ROOT + "/Scripts/Run",
                ROOT + "/Scripts/Editor",
                ROOT + "/Data",
                ROOT + "/Data/Configs",
                ROOT + "/Prefabs",
                ROOT + "/Scenes",
                ROOT + "/Art",
                ROOT + "/Art/Placeholder"
            };

            for (int i = 0; i < folders.Length; i++)
            {
                if (!AssetDatabase.IsValidFolder(folders[i]))
                {
                    string parent = Path.GetDirectoryName(folders[i]).Replace("\\", "/");
                    string leaf = Path.GetFileName(folders[i]);
                    AssetDatabase.CreateFolder(parent, leaf);
                }
            }
        }

        private static void EnsureLayer(string layerName)
        {
            UnityEngine.Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                Debug.LogError("[ProjectBootstrap] 读不到 TagManager，Layer 未设置: " + layerName);
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null)
            {
                Debug.LogError("[ProjectBootstrap] TagManager 缺少 layers 字段。");
                return;
            }

            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                {
                    return;
                }
            }

            // 0–7 是 Unity 内置层，自定义层从 8 起
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return;
                }
            }

            Debug.LogWarning("[ProjectBootstrap] 自定层已满，未能添加 " + layerName);
        }

        // ---------------- 占位资源 ----------------

        private static Sprite EnsurePlaceholderSprite()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PATH);
            if (existing != null)
            {
                return existing;
            }

            const int SIZE = 100; // 100 px @ 100 PPU = 1×1 unit
            Texture2D texture = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[SIZE * SIZE];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(SPRITE_PATH, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(SPRITE_PATH, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(SPRITE_PATH) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PATH);
        }

        private static PlayerConfig EnsurePlayerConfig()
        {
            PlayerConfig config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(CONFIG_PATH);
            if (config != null)
            {
                return config;
            }

            config = ScriptableObject.CreateInstance<PlayerConfig>();
            AssetDatabase.CreateAsset(config, CONFIG_PATH);
            return config;
        }

        // ---------------- 输入资产 ----------------

        private static InputActionAsset EnsureInputAsset()
        {
            InputActionAsset existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(INPUT_PATH);
            if (existing != null)
            {
                return existing;
            }

            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "game_input";

            InputActionMap gameplay = asset.AddActionMap(InputActionNames.GAMEPLAY_MAP);

            InputAction move = gameplay.AddAction(InputActionNames.MOVE, InputActionType.Value, null, null, null, null, "Axis");
            move.AddCompositeBinding("Axis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");

            gameplay.AddAction(InputActionNames.JUMP, InputActionType.Button, "<Keyboard>/space");
            gameplay.AddAction(InputActionNames.DROP_THROUGH, InputActionType.Button, "<Keyboard>/s");
            gameplay.AddAction(InputActionNames.DASH, InputActionType.Button, "<Keyboard>/leftShift");
            gameplay.AddAction(InputActionNames.ATTACK, InputActionType.Button, "<Keyboard>/u");
            gameplay.AddAction(InputActionNames.SKILL1, InputActionType.Button, "<Keyboard>/i");
            gameplay.AddAction(InputActionNames.SKILL2, InputActionType.Button, "<Keyboard>/o");
            gameplay.AddAction(InputActionNames.UP, InputActionType.Button, "<Keyboard>/w");

            InputActionMap debugMap = asset.AddActionMap(InputActionNames.DEBUG_MAP);
            debugMap.AddAction(InputActionNames.DEBUG_TOGGLE, InputActionType.Button, "<Keyboard>/f1");

            string json = asset.ToJson();
            UnityEngine.Object.DestroyImmediate(asset);

            File.WriteAllText(INPUT_PATH, json);
            AssetDatabase.ImportAsset(INPUT_PATH, ImportAssetOptions.ForceUpdate);

            InputActionAsset imported = AssetDatabase.LoadAssetAtPath<InputActionAsset>(INPUT_PATH);
            if (imported == null)
            {
                throw new InvalidOperationException("输入资产导入失败: " + INPUT_PATH);
            }

            int actionCount = imported.FindActionMap(InputActionNames.GAMEPLAY_MAP, false).actions.Count;
            if (actionCount != InputActionNames.GAMEPLAY_ACTIONS.Length)
            {
                Debug.LogWarning("[ProjectBootstrap] Gameplay 动作数 " + actionCount
                    + " 与预期 " + InputActionNames.GAMEPLAY_ACTIONS.Length + " 不一致。");
            }

            return imported;
        }

        // ---------------- 场景 ----------------

        private static void BuildMainScene(Sprite square, PlayerConfig config, InputActionAsset inputAsset)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            int groundLayer = LayerMask.NameToLayer(LAYER_GROUND);
            int playerLayer = LayerMask.NameToLayer(LAYER_PLAYER);
            if (groundLayer < 0 || playerLayer < 0)
            {
                Debug.LogWarning("[ProjectBootstrap] Layer 缺失（Ground=" + groundLayer + ", Player=" + playerLayer + "），碰撞与地面检测会失效。");
            }

            CreateCamera();
            Transform levelRoot = new GameObject("Level").transform;

            CreatePlatform(levelRoot, "Ground", 0f, GROUND_TOP, 24f, 1f, square, groundLayer, INK_GRAY);
            CreatePlatform(levelRoot, "Mid_Left", -5f, MID_TOP, 6f, PLATFORM_THICKNESS, square, groundLayer, INK_GRAY);
            CreatePlatform(levelRoot, "Mid_Right", 5f, MID_TOP, 6f, PLATFORM_THICKNESS, square, groundLayer, INK_GRAY);
            CreatePlatform(levelRoot, "Upper_Left", -3.5f, UPPER_TOP, 5f, PLATFORM_THICKNESS, square, groundLayer, INK_GRAY);
            CreatePlatform(levelRoot, "Upper_Right", 3.5f, UPPER_TOP, 5f, PLATFORM_THICKNESS, square, groundLayer, INK_GRAY);

            CreateSpawnMarker(levelRoot, square);

            CreatePlayer(square, config, inputAsset);

            // B 轮能力（单向平台 / 跳跃 / 冲刺 / 穿平台 / 镜头震动）由同一份升级逻辑补齐，
            // 保证「从零重建」与「对已有场景升级」两条路径产物一致
            SceneUpgradeB.Apply(scene);

            // C 轮能力（战斗 / 内力 / 木桩 / 结算链）同理
            SceneUpgradeC.Apply(scene);

            // D 轮能力（技能 / 被动 / 升级池 / HUD）
            SceneUpgradeD.Apply(scene);

            // E 轮能力（敌人 / 波次 / 关卡）
            SceneUpgradeE.Apply(scene);

            // F 轮能力（BOSS / 阶段 / 血条）
            SceneUpgradeF.Apply(scene);

            // G 轮能力（流程：主菜单 / 暂停 / 死亡回滚 / 结算）
            SceneUpgradeG.Apply(scene);

            // H 轮能力（美术与视听：远景 / 剪影 / 音效 / 景深）
            SceneUpgradeH.Apply(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, SCENE_PATH);
            if (!saved)
            {
                throw new InvalidOperationException("场景保存失败: " + SCENE_PATH);
            }

            EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene(SCENE_PATH, true)
            };
        }

        private static void CreateCamera()
        {
            GameObject cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, CAMERA_HEIGHT, -10f);

            Camera camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CAMERA_ORTHO_SIZE;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PAPER_WHITE;
            camera.nearClipPlane = -0.1f;
            camera.farClipPlane = 100f;

            cameraGo.AddComponent<AudioListener>();

            TryAddUniversalCameraData(cameraGo);
        }

        private static void TryAddUniversalCameraData(GameObject cameraGo)
        {
            Type cameraDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (cameraDataType == null)
            {
                Debug.Log("[ProjectBootstrap] 未找到 URP 相机数据组件类型，跳过（运行时 URP 会自动补上）。");
                return;
            }

            try
            {
                if (cameraGo.GetComponent(cameraDataType) == null)
                {
                    cameraGo.AddComponent(cameraDataType);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ProjectBootstrap] 添加 URP 相机数据失败: " + exception.Message);
            }
        }

        private static void CreatePlatform(Transform parent, string name, float centerX, float topY, float width, float thickness, Sprite sprite, int layer, Color color)
        {
            GameObject platform = new GameObject(name);
            platform.transform.SetParent(parent, false);
            platform.transform.position = new Vector3(centerX, topY - thickness * 0.5f, 0f);
            platform.transform.localScale = new Vector3(width, thickness, 1f);

            if (layer >= 0)
            {
                platform.layer = layer;
            }

            SpriteRenderer renderer = platform.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            // 景深 40%：地形用墨灰压到 0.45 不透明度，与角色 100% 区分开
            renderer.color = new Color(color.r, color.g, color.b, 0.45f);
            renderer.sortingOrder = 0;

            BoxCollider2D collider = platform.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
        }

        private static void CreateSpawnMarker(Transform parent, Sprite square)
        {
            GameObject marker = new GameObject("SpawnMarker");
            marker.transform.SetParent(parent, false);
            marker.transform.position = new Vector3(PLAYER_SPAWN.x, GROUND_TOP + 0.05f, 0f);
            marker.transform.localScale = new Vector3(0.24f, 0.1f, 1f);

            SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = VERMILION;
            renderer.sortingOrder = 5;
        }

        private static void CreatePlayer(Sprite square, PlayerConfig config, InputActionAsset inputAsset)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = PLAYER_SPAWN;

            int playerLayer = LayerMask.NameToLayer(LAYER_PLAYER);
            if (playerLayer >= 0)
            {
                player.layer = playerLayer;
            }

            player.transform.localScale = new Vector3(config.BodySize.x, config.BodySize.y, 1f);

            SpriteRenderer renderer = player.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = INK_BLACK;
            renderer.sortingOrder = 10;

            BoxCollider2D collider = player.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;

            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f; // 重力由 PlayerMotor 自写
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            PlayerMotor motor = player.AddComponent<PlayerMotor>();
            PlayerController controller = player.AddComponent<PlayerController>();
            PlayerDebugSource debugSource = player.AddComponent<PlayerDebugSource>();

            GameObject systems = new GameObject("Systems");
            InputReader reader = systems.AddComponent<InputReader>();
            DebugPanel panel = systems.AddComponent<DebugPanel>();

            SetObjectField(reader, "_actions", inputAsset);
            SetObjectField(controller, "_input", reader);
            SetObjectField(controller, "_config", config);
            SetObjectField(controller, "_motor", motor);
            SetObjectField(motor, "_body", body);
            SetObjectField(motor, "_bodyCollider", collider);
            SetIntField(motor, "_groundMask", 1 << Mathf.Max(0, LayerMask.NameToLayer(LAYER_GROUND)));
            SetObjectField(debugSource, "_controller", controller);
            SetObjectField(debugSource, "_motor", motor);
            SetObjectField(panel, "_input", reader);
            SetObjectArrayField(panel, "_sourceBehaviours", new UnityEngine.Object[] { debugSource });
        }

        // ---------------- 序列化字段赋值 ----------------

        internal static void SetObjectField(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("[ProjectBootstrap] 字段不存在: " + target.GetType().Name + "." + fieldName);
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetIntField(UnityEngine.Object target, string fieldName, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("[ProjectBootstrap] 字段不存在: " + target.GetType().Name + "." + fieldName);
                return;
            }

            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetObjectArrayField(UnityEngine.Object target, string fieldName, UnityEngine.Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("[ProjectBootstrap] 字段不存在: " + target.GetType().Name + "." + fieldName);
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- 工程设置 ----------------

        private static void ApplyProjectSettings()
        {
            PlayerSettings.productName = "WuxiaRogue";
            PlayerSettings.companyName = "YinchengAI";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;

            PlayerSettings.colorSpace = ColorSpace.Linear;
        }
    }
}
