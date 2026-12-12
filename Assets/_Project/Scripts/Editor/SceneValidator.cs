using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Wuxia.Core.Diagnostics;
using Wuxia.Core.Presentation;
using Wuxia.Input;
using Wuxia.Player;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// A 轮验收：把 MainGame 场景打开，逐项核对摄像机、场地高度、角色接线、输入资产。
    /// 批处理入口返回 0 表示全部通过，1 表示存在失败项。
    /// @trace PLAT-001, MECH-001, MECH-002, UI-001
    /// </summary>
    public static class SceneValidator
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";
        private const string CONFIG_PATH = "Assets/_Project/Data/Configs/player_config.asset";
        private const string INPUT_PATH = "Assets/_Project/Data/Configs/game_input.inputactions";
        private const float EPS = 0.01f;

        [MenuItem("Tools/武侠肉鸽/校验 MainGame 场景", false, 30)]
        public static void ValidateFromMenu()
        {
            ValidateAndLog();
        }

        public static void ValidateBatch()
        {
            bool passed = ValidateAndLog();
            EditorApplication.Exit(passed ? 0 : 1);
        }

        public static bool ValidateAndLog()
        {
            List<string> errors = new List<string>();
            List<string> passes = new List<string>();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE_PATH) == null)
            {
                Debug.LogError("[Validate] FAIL 场景不存在: " + SCENE_PATH);
                return false;
            }

            EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            ValidateCamera(errors, passes);
            ValidateLevel(errors, passes);
            ValidatePlayer(errors, passes);
            ValidateSystems(errors, passes);
            ValidateConfig(errors, passes);
            ValidateInputAsset(errors, passes);
            ValidateOneWayPlatforms(errors, passes);
            ValidatePlayerAbilities(errors, passes);
            ValidateCameraShake(errors, passes);

            for (int i = 0; i < passes.Count; i++)
            {
                Debug.Log("[Validate] OK   " + passes[i]);
            }

            for (int i = 0; i < errors.Count; i++)
            {
                Debug.LogError("[Validate] FAIL " + errors[i]);
            }

            Debug.Log("[Validate] 结果: 通过 " + passes.Count + " 项，失败 " + errors.Count + " 项。");
            return errors.Count == 0;
        }

        private static void ValidateCamera(List<string> errors, List<string> passes)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                errors.Add("找不到 Main Camera（tag 未设为 MainCamera）");
                return;
            }

            if (!camera.orthographic)
            {
                errors.Add("摄像机不是正交投影");
            }

            if (Mathf.Abs(camera.orthographicSize - 5.4f) > EPS)
            {
                errors.Add("Orthographic Size 应为 5.4，实为 " + camera.orthographicSize);
            }
            else
            {
                passes.Add("摄像机正交 Size = 5.4（可视 19.2 × 10.8 unit）");
            }

            float viewHeight = camera.orthographicSize * 2f;
            float viewWidth = viewHeight * camera.aspect;
            if (camera.aspect <= 0f)
            {
                passes.Add("摄像机 aspect 依赖运行时（编辑器未渲染时读出 0），跳过可视宽高比对");
            }
            else if (Mathf.Abs(viewHeight - 10.8f) > 0.05f)
            {
                errors.Add("可视高度应为 10.8 unit，实为 " + viewHeight);
            }
        }

        private static void ValidateLevel(List<string> errors, List<string> passes)
        {
            CheckPlatform(errors, passes, "Ground", -3.2f);
            CheckPlatform(errors, passes, "Mid_Left", -0.8f);
            CheckPlatform(errors, passes, "Mid_Right", -0.8f);
            CheckPlatform(errors, passes, "Upper_Left", 1.9f);
            CheckPlatform(errors, passes, "Upper_Right", 1.9f);

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0)
            {
                errors.Add("Layer Ground 不存在");
            }
            else
            {
                passes.Add("Layer Ground = " + groundLayer);
            }
        }

        private static void CheckPlatform(List<string> errors, List<string> passes, string name, float expectedTop)
        {
            GameObject platform = GameObject.Find(name);
            if (platform == null)
            {
                errors.Add("缺少平台 " + name);
                return;
            }

            BoxCollider2D collider = platform.GetComponent<BoxCollider2D>();
            if (collider == null)
            {
                errors.Add("平台 " + name + " 没有 BoxCollider2D");
                return;
            }

            float top = collider.bounds.max.y;
            if (Mathf.Abs(top - expectedTop) > 0.02f)
            {
                errors.Add("平台 " + name + " 顶面 y 应为 " + expectedTop + "，实为 " + top.ToString("F3"));
            }
            else
            {
                passes.Add("平台 " + name + " 顶面 y = " + top.ToString("F2"));
            }
        }

        private static void ValidatePlayer(List<string> errors, List<string> passes)
        {
            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                errors.Add("场景里没有 Player");
                return;
            }

            PlayerController controller = player.GetComponent<PlayerController>();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            BoxCollider2D collider = player.GetComponent<BoxCollider2D>();

            if (controller == null || motor == null || body == null || collider == null)
            {
                errors.Add("Player 缺少组件: Controller=" + (controller != null) + " Motor=" + (motor != null)
                    + " Rigidbody2D=" + (body != null) + " Collider=" + (collider != null));
                return;
            }

            if (Mathf.Abs(body.gravityScale) > EPS)
            {
                errors.Add("Rigidbody2D.gravityScale 应为 0（重力自写），实为 " + body.gravityScale);
            }
            else
            {
                passes.Add("Rigidbody2D.gravityScale = 0，重力由 PlayerMotor 接管");
            }

            if ((body.constraints & RigidbodyConstraints2D.FreezeRotation) == 0)
            {
                errors.Add("Rigidbody2D 未冻结旋转");
            }

            SerializedObject controllerSerialized = new SerializedObject(controller);
            Object inputRef = controllerSerialized.FindProperty("_input").objectReferenceValue;
            Object configRef = controllerSerialized.FindProperty("_config").objectReferenceValue;
            if (inputRef == null)
            {
                errors.Add("PlayerController._input 未挂 InputReader");
            }

            if (configRef == null)
            {
                errors.Add("PlayerController._config 未挂 PlayerConfig");
            }

            if (inputRef != null && configRef != null)
            {
                passes.Add("PlayerController 已接上 InputReader 与 PlayerConfig");
            }

            SerializedObject motorSerialized = new SerializedObject(motor);
            int mask = motorSerialized.FindProperty("_groundMask").intValue;
            int expectedMask = 1 << LayerMask.NameToLayer("Ground");
            if (mask != expectedMask)
            {
                errors.Add("PlayerMotor._groundMask 应为 Ground 层（" + expectedMask + "），实为 " + mask);
            }
            else
            {
                passes.Add("PlayerMotor 地面检测只打 Ground 层");
            }

            if (player.GetComponent<PlayerDebugSource>() == null)
            {
                errors.Add("Player 缺少 PlayerDebugSource，调试面板无主角分区");
            }
        }

        private static void ValidateSystems(List<string> errors, List<string> passes)
        {
            GameObject systems = GameObject.Find("Systems");
            if (systems == null)
            {
                errors.Add("场景里没有 Systems 对象");
                return;
            }

            InputReader reader = systems.GetComponent<InputReader>();
            DebugPanel panel = systems.GetComponent<DebugPanel>();
            if (reader == null)
            {
                errors.Add("Systems 上没有 InputReader");
            }

            if (panel == null)
            {
                errors.Add("Systems 上没有 DebugPanel");
                return;
            }

            if (reader != null)
            {
                SerializedObject readerSerialized = new SerializedObject(reader);
                Object actionsRef = readerSerialized.FindProperty("_actions").objectReferenceValue;
                if (actionsRef == null)
                {
                    errors.Add("InputReader._actions 未挂输入资产");
                }
                else
                {
                    passes.Add("InputReader 已挂 " + actionsRef.name);
                }
            }

            SerializedObject panelSerialized = new SerializedObject(panel);
            SerializedProperty sources = panelSerialized.FindProperty("_sourceBehaviours");
            if (sources.arraySize < 1)
            {
                errors.Add("DebugPanel._sourceBehaviours 为空，面板里没有可调分区");
            }
            else
            {
                passes.Add("DebugPanel 挂了 " + sources.arraySize + " 个分区");
            }

            Object panelInputRef = panelSerialized.FindProperty("_input").objectReferenceValue;
            if (panelInputRef == null)
            {
                errors.Add("DebugPanel._input 未挂 InputReader，F1 打不开面板");
            }
            else
            {
                passes.Add("DebugPanel 的 F1 开关已接 InputReader");
            }
        }

        private static void ValidateConfig(List<string> errors, List<string> passes)
        {
            PlayerConfig config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(CONFIG_PATH);
            if (config == null)
            {
                errors.Add("找不到 player_config.asset");
                return;
            }

            if (Mathf.Abs(config.MoveSpeed - 7f) > EPS
                || Mathf.Abs(config.Gravity - 45f) > EPS
                || Mathf.Abs(config.JumpVelocity - 15f) > EPS
                || Mathf.Abs(config.DoubleJumpVelocity - 12f) > EPS
                || Mathf.Abs(config.DashDistance - 4.5f) > EPS)
            {
                errors.Add("PlayerConfig 数值与 Game.md 不一致: MoveSpeed=" + config.MoveSpeed
                    + " Gravity=" + config.Gravity + " Jump=" + config.JumpVelocity
                    + " DoubleJump=" + config.DoubleJumpVelocity + " Dash=" + config.DashDistance);
            }
            else
            {
                passes.Add("PlayerConfig 关键数值与 Game.md 一致（7 / 45 / 15 / 12 / 4.5）");
            }

            if (Mathf.Abs(config.JumpCutMultiplier - 0.5f) > EPS
                || Mathf.Abs(config.DropThroughIgnoreTime - 0.25f) > EPS)
            {
                errors.Add("PlayerConfig 的 B 轮新增参数异常: JumpCutMultiplier=" + config.JumpCutMultiplier
                    + " DropThroughIgnoreTime=" + config.DropThroughIgnoreTime);
            }
            else
            {
                passes.Add("B 轮新增参数就位（松键截断 0.5 / 穿平台忽略 0.25 s）");
            }
        }

        /// <summary>B 轮：Ground 必须是实体，Mid_/Upper_ 必须是单向平台。</summary>
        private static void ValidateOneWayPlatforms(List<string> errors, List<string> passes)
        {
            string[] oneWayNames = { "Mid_Left", "Mid_Right", "Upper_Left", "Upper_Right" };
            int oneWayCount = 0;
            for (int i = 0; i < oneWayNames.Length; i++)
            {
                GameObject platform = GameObject.Find(oneWayNames[i]);
                if (platform == null)
                {
                    errors.Add("缺少平台 " + oneWayNames[i]);
                    continue;
                }

                PlatformEffector2D effector = platform.GetComponent<PlatformEffector2D>();
                BoxCollider2D collider = platform.GetComponent<BoxCollider2D>();
                if (effector == null)
                {
                    errors.Add("平台 " + oneWayNames[i] + " 没有 PlatformEffector2D，跳不上去也穿不下去");
                    continue;
                }

                if (!effector.useOneWay)
                {
                    errors.Add("平台 " + oneWayNames[i] + " 的 effector 未开启 useOneWay");
                    continue;
                }

                if (collider == null || !collider.usedByEffector)
                {
                    errors.Add("平台 " + oneWayNames[i] + " 的碰撞体 usedByEffector 为 false，effector 不生效");
                    continue;
                }

                oneWayCount++;
            }

            if (oneWayCount == oneWayNames.Length)
            {
                passes.Add("4 块中/上层平台均为单向（useOneWay + usedByEffector）");
            }

            GameObject ground = GameObject.Find("Ground");
            if (ground == null)
            {
                errors.Add("缺少 Ground");
                return;
            }

            PlatformEffector2D groundEffector = ground.GetComponent<PlatformEffector2D>();
            BoxCollider2D groundCollider = ground.GetComponent<BoxCollider2D>();
            if (groundEffector != null)
            {
                errors.Add("Ground 不该挂 PlatformEffector2D（地面应为实体，禁止 S 键穿透）");
            }
            else if (groundCollider != null && groundCollider.usedByEffector)
            {
                errors.Add("Ground 的 usedByEffector 应为 false");
            }
            else
            {
                passes.Add("Ground 为实体平台，S 键穿不下去");
            }
        }

        /// <summary>B 轮：跳跃 / 冲刺 / 穿平台三个能力挂好且接线完整。</summary>
        private static void ValidatePlayerAbilities(List<string> errors, List<string> passes)
        {
            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                errors.Add("场景里没有 Player");
                return;
            }

            PlayerJump jump = player.GetComponent<PlayerJump>();
            PlayerDash dash = player.GetComponent<PlayerDash>();
            PlayerDropThrough dropThrough = player.GetComponent<PlayerDropThrough>();
            PlayerController controller = player.GetComponent<PlayerController>();

            if (jump == null || dash == null || dropThrough == null)
            {
                errors.Add("Player 缺少 B 轮能力组件: Jump=" + (jump != null)
                    + " Dash=" + (dash != null) + " DropThrough=" + (dropThrough != null));
                return;
            }

            if (controller == null)
            {
                errors.Add("Player 上没有 PlayerController");
                return;
            }

            SerializedObject controllerSerialized = new SerializedObject(controller);
            Object jumpRef = controllerSerialized.FindProperty("_jump").objectReferenceValue;
            Object dashRef = controllerSerialized.FindProperty("_dash").objectReferenceValue;
            Object dropRef = controllerSerialized.FindProperty("_dropThrough").objectReferenceValue;
            if (jumpRef == null || dashRef == null || dropRef == null)
            {
                errors.Add("PlayerController 有引用未接: jump=" + (jumpRef != null)
                    + " dash=" + (dashRef != null) + " drop=" + (dropRef != null));
            }
            else
            {
                passes.Add("PlayerController 已接上 Jump / Dash / DropThrough");
            }

            SerializedObject jumpSerialized = new SerializedObject(jump);
            if (jumpSerialized.FindProperty("_body").objectReferenceValue == null)
            {
                errors.Add("PlayerJump._body 未接 Rigidbody2D");
            }

            SerializedObject dashSerialized = new SerializedObject(dash);
            if (dashSerialized.FindProperty("_body").objectReferenceValue == null)
            {
                errors.Add("PlayerDash._body 未接 Rigidbody2D");
            }

            SerializedObject dropSerialized = new SerializedObject(dropThrough);
            if (dropSerialized.FindProperty("_playerCollider").objectReferenceValue == null)
            {
                errors.Add("PlayerDropThrough._playerCollider 未接碰撞体");
            }
            else
            {
                passes.Add("跳跃 / 冲刺 / 穿平台的 Rigidbody2D 与碰撞体接线完整");
            }
        }

        /// <summary>B 轮：镜头震动组件在位且能拿到相机自身 transform。</summary>
        private static void ValidateCameraShake(List<string> errors, List<string> passes)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                errors.Add("找不到 Main Camera");
                return;
            }

            CameraShake shake = camera.GetComponent<CameraShake>();
            if (shake == null)
            {
                errors.Add("Main Camera 上没有 CameraShake，受击震动无法触发");
                return;
            }

            SerializedObject serialized = new SerializedObject(shake);
            if (serialized.FindProperty("_cameraTransform").objectReferenceValue == null)
            {
                errors.Add("CameraShake._cameraTransform 未接相机");
            }
            else
            {
                passes.Add("CameraShake 已挂在 Main Camera 且接线完整");
            }

            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                PlayerDebugSource debugSource = player.GetComponent<PlayerDebugSource>();
                if (debugSource != null)
                {
                    SerializedObject debugSerialized = new SerializedObject(debugSource);
                    if (debugSerialized.FindProperty("_cameraShake").objectReferenceValue != null)
                    {
                        passes.Add("调试面板的「测试镜头震动」按钮可用");
                    }
                }
            }
        }

        private static void ValidateInputAsset(List<string> errors, List<string> passes)
        {
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(INPUT_PATH);
            if (asset == null)
            {
                errors.Add("找不到 game_input.inputactions");
                return;
            }

            InputActionMap gameplay = asset.FindActionMap(InputActionNames.GAMEPLAY_MAP, false);
            if (gameplay == null)
            {
                errors.Add("输入资产缺少 Gameplay 映射");
                return;
            }

            int count = gameplay.actions.Count;
            if (count != InputActionNames.GAMEPLAY_ACTIONS.Length)
            {
                errors.Add("Gameplay 动作数应为 8，实为 " + count);
            }
            else
            {
                passes.Add("Gameplay 映射含 8 个动作");
            }

            for (int i = 0; i < InputActionNames.GAMEPLAY_ACTIONS.Length; i++)
            {
                string actionName = InputActionNames.GAMEPLAY_ACTIONS[i];
                if (gameplay.FindAction(actionName, false) == null)
                {
                    errors.Add("Gameplay 缺少动作 " + actionName);
                }
            }

            InputActionMap debugMap = asset.FindActionMap(InputActionNames.DEBUG_MAP, false);
            if (debugMap == null || debugMap.FindAction(InputActionNames.DEBUG_TOGGLE, false) == null)
            {
                errors.Add("输入资产缺少 Debug/TogglePanel（F1 开关）");
            }
            else
            {
                passes.Add("Debug 映射含 TogglePanel");
            }
        }
    }
}
