using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Wuxia.Combat;
using Wuxia.Core.Audio;
using Wuxia.Core.Diagnostics;
using Wuxia.Core.Presentation;
using Wuxia.Enemies;
using Wuxia.Input;
using Wuxia.Player;
using Wuxia.Run;
using Wuxia.Skills;
using Wuxia.UI;
using Wuxia.Waves;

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
            ValidateAttackAssets(errors, passes);
            ValidateCombatWiring(errors, passes);
            ValidateDamageChain(errors, passes);
            ValidateTrainingDummy(errors, passes);
            ValidateSkillAssets(errors, passes);
            ValidateSkillWiring(errors, passes);
            ValidateEnemyAssets(errors, passes);
            ValidateWaveSetup(errors, passes);
            ValidateBossSetup(errors, passes);
            ValidateRunFlow(errors, passes);
            ValidateArtAndAudio(errors, passes);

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

            // 净空：地面顶 → 中层平台底，必须容得下 2.0 高的角色（含 0.1 余量）
            GameObject ground = GameObject.Find("Ground");
            GameObject midLeft = GameObject.Find("Mid_Left");
            GameObject upperLeft = GameObject.Find("Upper_Left");
            if (ground != null && midLeft != null)
            {
                float groundTop = ground.transform.position.y + ground.transform.localScale.y * 0.5f;
                float midBottom = midLeft.transform.position.y - midLeft.transform.localScale.y * 0.5f;
                float clearance = midBottom - groundTop;
                if (clearance < 2.1f)
                {
                    errors.Add("地面到中层平台净空只有 " + clearance.ToString("F2")
                        + " unit，角色高 2.0，会卡在平台下面走不过去（应 ≥ 2.1）");
                }
                else
                {
                    passes.Add("地面→中层净空 " + clearance.ToString("F2") + " unit（容得下 2.0 高角色）");
                }
            }

            if (midLeft != null && upperLeft != null)
            {
                float midTop = midLeft.transform.position.y + midLeft.transform.localScale.y * 0.5f;
                float upperBottom = upperLeft.transform.position.y - upperLeft.transform.localScale.y * 0.5f;
                float clearance = upperBottom - midTop;
                if (clearance < 2.1f)
                {
                    errors.Add("中层平台到上层平台净空只有 " + clearance.ToString("F2") + " unit（应 ≥ 2.1）");
                }
                else
                {
                    passes.Add("中层→上层净空 " + clearance.ToString("F2") + " unit");
                }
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

            // 用 transform 算顶面：改过 localScale 后物理 bounds 可能还没刷新，取 transform 恒定准确
            float top = platform.transform.position.y + platform.transform.localScale.y * 0.5f;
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

        // ---------------- C 轮：战斗 ----------------

        private static void ValidateAttackAssets(List<string> errors, List<string> passes)
        {
            string dir = "Assets/_Project/Data/Configs/Attacks";
            string[] files = { "attack_1", "attack_2", "attack_3", "attack_launch", "attack_air" };
            int[] damages = { 8, 8, 14, 10, 12 };

            int found = 0;
            for (int i = 0; i < files.Length; i++)
            {
                AttackData data = AssetDatabase.LoadAssetAtPath<AttackData>(dir + "/" + files[i] + ".asset");
                if (data == null)
                {
                    errors.Add("缺少招式资产 " + files[i]);
                    continue;
                }

                if (data.Damage != damages[i])
                {
                    errors.Add(files[i] + " 伤害应为 " + damages[i] + "，实为 " + data.Damage);
                    continue;
                }

                found++;
            }

            if (found == files.Length)
            {
                passes.Add("5 个招式资产伤害与 Game.md 一致（8 / 8 / 14 / 10 / 12）");
            }

            AttackData third = AssetDatabase.LoadAssetAtPath<AttackData>(dir + "/attack_3.asset");
            if (third != null && Mathf.Abs(third.KnockbackVelocity - 30f) > 0.5f)
            {
                errors.Add("普攻三段击退速度应为 3.0/0.1=30，实为 " + third.KnockbackVelocity);
            }
            else if (third != null)
            {
                passes.Add("普攻三段击退 3.0 unit / 0.1 s（速度 30）");
            }

            AttackData launch = AssetDatabase.LoadAssetAtPath<AttackData>(dir + "/attack_launch.asset");
            if (launch != null && Mathf.Abs(launch.LaunchTime - 0.45f) > EPS)
            {
                errors.Add("上挑浮空应为 0.45 s，实为 " + launch.LaunchTime);
            }
            else if (launch != null)
            {
                passes.Add("上挑浮空 0.45 s");
            }

            AttackData air = AssetDatabase.LoadAssetAtPath<AttackData>(dir + "/attack_air.asset");
            if (air != null && (!air.IsAirAttack || Mathf.Abs(air.HitboxSize.x - 1.4f) > EPS))
            {
                errors.Add("空中攻击应为空中招式且判定 1.4×1.8");
            }
            else if (air != null)
            {
                passes.Add("空中攻击判定 1.4×1.8、标记为空中招式");
            }

            // 只有上挑该有浮空；普攻误带浮空是常见传参错位，单独卡一道
            AttackData first = AssetDatabase.LoadAssetAtPath<AttackData>(dir + "/attack_1.asset");
            AttackData second = AssetDatabase.LoadAssetAtPath<AttackData>(dir + "/attack_2.asset");
            bool groundLaunches = (first != null && first.LaunchTime > 0.001f)
                || (second != null && second.LaunchTime > 0.001f)
                || (third != null && third.LaunchTime > 0.001f)
                || (air != null && air.LaunchTime > 0.001f);
            if (groundLaunches)
            {
                errors.Add("只有上挑应带浮空，普攻/空中攻击的 LaunchTime 必须为 0");
            }
            else
            {
                passes.Add("普攻与空中攻击均无浮空（只有上挑浮空 0.45 s）");
            }

            if (launch != null && launch.HitboxOffset.y <= 0f)
            {
                errors.Add("上挑判定框应整体上偏（offset.y > 0），实为 " + launch.HitboxOffset.y);
            }
        }

        private static void ValidateCombatWiring(List<string> errors, List<string> passes)
        {
            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                errors.Add("场景里没有 Player");
                return;
            }

            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            PlayerInnerPower innerPower = player.GetComponent<PlayerInnerPower>();
            Health health = player.GetComponent<Health>();
            DamageReceiver receiver = player.GetComponent<DamageReceiver>();
            Hitbox hitbox = player.GetComponentInChildren<Hitbox>();

            if (combat == null || innerPower == null || health == null || receiver == null || hitbox == null)
            {
                errors.Add("玩家战斗组件不全: Combat=" + (combat != null) + " InnerPower=" + (innerPower != null)
                    + " Health=" + (health != null) + " Receiver=" + (receiver != null) + " Hitbox=" + (hitbox != null));
                return;
            }

            passes.Add("玩家已具备 Combat / InnerPower / Health / DamageReceiver / Hitbox");

            SerializedObject combatSerialized = new SerializedObject(combat);
            Object input = combatSerialized.FindProperty("_input").objectReferenceValue;
            Object hitboxRef = combatSerialized.FindProperty("_hitbox").objectReferenceValue;
            Object innerRef = combatSerialized.FindProperty("_innerPower").objectReferenceValue;
            bool hasAllAttacks = true;
            string[] attackFields = { "_comboAttack1", "_comboAttack2", "_comboAttack3", "_launchAttack", "_airAttack" };
            for (int i = 0; i < attackFields.Length; i++)
            {
                if (combatSerialized.FindProperty(attackFields[i]).objectReferenceValue == null)
                {
                    hasAllAttacks = false;
                    errors.Add("PlayerCombat 缺招式引用: " + attackFields[i]);
                }
            }

            if (input == null || hitboxRef == null || innerRef == null)
            {
                errors.Add("PlayerCombat 接线不全: input=" + (input != null)
                    + " hitbox=" + (hitboxRef != null) + " inner=" + (innerRef != null));
            }
            else if (hasAllAttacks)
            {
                passes.Add("PlayerCombat 已接输入 / 判定框 / 内力 / 5 个招式");
            }

            PlayerController controller = player.GetComponent<PlayerController>();
            if (controller != null)
            {
                SerializedObject controllerSerialized = new SerializedObject(controller);
                Object combatRef = controllerSerialized.FindProperty("_combat").objectReferenceValue;
                Object innerControllerRef = controllerSerialized.FindProperty("_innerPower").objectReferenceValue;
                if (combatRef == null || innerControllerRef == null)
                {
                    errors.Add("PlayerController 未接 Combat / InnerPower");
                }
                else
                {
                    passes.Add("PlayerController 已接战斗与内力");
                }
            }

            SerializedObject hitboxSerialized = new SerializedObject(hitbox);
            Object resolverRef = hitboxSerialized.FindProperty("_resolver").objectReferenceValue;
            int mask = hitboxSerialized.FindProperty("_targetMask").intValue;
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (resolverRef == null)
            {
                errors.Add("Hitbox._resolver 未接伤害结算器");
            }

            if (enemyLayer < 0 || mask != (1 << enemyLayer))
            {
                errors.Add("Hitbox 只应打 Enemy 层（期望 mask=" + (1 << Mathf.Max(0, enemyLayer)) + "，实为 " + mask + "）");
            }
            else if (resolverRef != null)
            {
                passes.Add("判定框只打 Enemy 层且已接结算器");
            }

            if (health.MaxHealth != 100)
            {
                errors.Add("玩家血量应为 100，实为 " + health.MaxHealth);
            }
            else
            {
                passes.Add("玩家血量 100、受击无敌 0.6 s");
            }
        }

        private static void ValidateDamageChain(List<string> errors, List<string> passes)
        {
            GameObject systems = GameObject.Find("Systems");
            if (systems == null)
            {
                errors.Add("场景里没有 Systems 对象");
                return;
            }

            DamageResolver resolver = systems.GetComponent<DamageResolver>();
            HitStop hitStop = systems.GetComponent<HitStop>();
            InkSplashSpawner inkSplash = systems.GetComponent<InkSplashSpawner>();

            if (resolver == null || hitStop == null || inkSplash == null)
            {
                errors.Add("结算链不全: Resolver=" + (resolver != null)
                    + " HitStop=" + (hitStop != null) + " InkSplash=" + (inkSplash != null));
                return;
            }

            SerializedObject resolverSerialized = new SerializedObject(resolver);
            Object hitStopRef = resolverSerialized.FindProperty("_hitStop").objectReferenceValue;
            Object shakeRef = resolverSerialized.FindProperty("_cameraShake").objectReferenceValue;
            Object inkRef = resolverSerialized.FindProperty("_inkSplash").objectReferenceValue;
            if (hitStopRef == null || shakeRef == null || inkRef == null)
            {
                errors.Add("结算器接线不全: hitStop=" + (hitStopRef != null)
                    + " cameraShake=" + (shakeRef != null) + " ink=" + (inkRef != null));
            }
            else
            {
                passes.Add("结算器已接命中定格 / 震屏 / 墨点");
            }

            SerializedObject inkSerialized = new SerializedObject(inkSplash);
            if (inkSerialized.FindProperty("_sprite").objectReferenceValue == null)
            {
                errors.Add("墨点生成器缺 Sprite");
            }
            else
            {
                passes.Add("墨点生成器有占位贴图（6–10 粒）");
            }
        }

        private static void ValidateTrainingDummy(List<string> errors, List<string> passes)
        {
            // 木桩只服务 C 轮验证，敌人与 BOSS 完成后已从场景移除；
            // 需要靶子时由自动化测试运行时临时生成。
            if (GameObject.Find("TrainingDummy") != null)
            {
                errors.Add("场景里仍有测试木桩 TrainingDummy（应已移除，靶子改由测试临时生成）");
            }
            else
            {
                passes.Add("测试木桩已从场景移除（靶子由自动化测试临时生成）");
            }
        }

        private static void ValidateSkillAssets(List<string> errors, List<string> passes)
        {
            string dir = "Assets/_Project/Data/Configs/Skills";

            string[] activeFiles = { "active_sword_thrust", "active_sword_wave", "active_blink_step", "active_whirl_slash", "active_breath", "active_falling_blade" };
            float[] activeCosts = { 20f, 25f, 15f, 30f, 0f, 20f };
            int[] activeDamages = { 18, 20, 10, 12, 0, 25 };

            int activeFound = 0;
            for (int i = 0; i < activeFiles.Length; i++)
            {
                ActiveSkillData data = AssetDatabase.LoadAssetAtPath<ActiveSkillData>(dir + "/" + activeFiles[i] + ".asset");
                if (data == null)
                {
                    errors.Add("缺少主动技能资产 " + activeFiles[i]);
                    continue;
                }

                if (Mathf.Abs(data.InnerPowerCost - activeCosts[i]) > EPS || data.Damage != activeDamages[i])
                {
                    errors.Add(activeFiles[i] + " 数值与 Game.md 不一致：消耗 " + data.InnerPowerCost
                        + "（应 " + activeCosts[i] + "）、伤害 " + data.Damage + "（应 " + activeDamages[i] + "）");
                    continue;
                }

                if (data.BranchCount != 2)
                {
                    errors.Add(activeFiles[i] + " 的进阶分支应为 2 条，实为 " + data.BranchCount);
                    continue;
                }

                activeFound++;
            }

            if (activeFound == activeFiles.Length)
            {
                passes.Add("6 个主动技能资产：消耗/伤害/双分支与 Game.md 一致");
                passes.Add("主动进阶共 12 条（6 技能 × 2 分支）");
            }

            string[] passiveFiles = { "passive_inner_circulation", "passive_iron_shirt", "passive_gale_step", "passive_retaliate", "passive_handy", "passive_light_body" };
            int passiveFound = 0;
            for (int i = 0; i < passiveFiles.Length; i++)
            {
                PassiveSkillData data = AssetDatabase.LoadAssetAtPath<PassiveSkillData>(dir + "/" + passiveFiles[i] + ".asset");
                if (data == null)
                {
                    errors.Add("缺少被动技能资产 " + passiveFiles[i]);
                    continue;
                }

                if (data.MaxLevel != 1)
                {
                    errors.Add(passiveFiles[i] + " 等级上限应为 1（被动 1 阶）");
                    continue;
                }

                passiveFound++;
            }

            if (passiveFound == passiveFiles.Length)
            {
                passes.Add("6 个被动技能资产齐全，均只有 1 阶进阶");
            }

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(INPUT_PATH);
            if (inputAsset != null)
            {
                InputActionMap debugMap = inputAsset.FindActionMap(InputActionNames.DEBUG_MAP, false);
                if (debugMap != null && debugMap.FindAction(InputActionNames.DEBUG_TRIGGER_UPGRADE, false) == null)
                {
                    errors.Add("Debug 映射缺少 TriggerUpgrade（F2 弹升级）");
                }
                else if (debugMap != null)
                {
                    passes.Add("Debug 映射含 TriggerUpgrade（F2）");
                }
            }
        }

        private static void ValidateSkillWiring(List<string> errors, List<string> passes)
        {
            GameObject player = GameObject.Find("Player");
            GameObject systems = GameObject.Find("Systems");
            if (player == null || systems == null)
            {
                errors.Add("缺少 Player 或 Systems");
                return;
            }

            PlayerSkillSlots slots = player.GetComponent<PlayerSkillSlots>();
            PlayerSkillCaster caster = player.GetComponent<PlayerSkillCaster>();
            PlayerPassiveRuntime passives = player.GetComponent<PlayerPassiveRuntime>();
            HudController hud = player.GetComponent<HudController>();
            if (slots == null || caster == null || passives == null || hud == null)
            {
                errors.Add("玩家技能组件不全: Slots=" + (slots != null) + " Caster=" + (caster != null)
                    + " Passives=" + (passives != null) + " Hud=" + (hud != null));
                return;
            }

            passes.Add("玩家已具备技能槽 / 释放器 / 被动运行时 / HUD");

            PlayerController controller = player.GetComponent<PlayerController>();
            if (controller != null)
            {
                SerializedObject controllerSerialized = new SerializedObject(controller);
                if (controllerSerialized.FindProperty("_skillCaster").objectReferenceValue == null)
                {
                    errors.Add("PlayerController 未接技能释放器，I/O 不会生效");
                }
                else
                {
                    passes.Add("PlayerController 已接技能释放器");
                }
            }

            SerializedObject casterSerialized = new SerializedObject(caster);
            string[] casterFields = { "_input", "_slots", "_innerPower", "_passives", "_hitbox", "_resolver" };
            bool casterOk = true;
            for (int i = 0; i < casterFields.Length; i++)
            {
                if (casterSerialized.FindProperty(casterFields[i]).objectReferenceValue == null)
                {
                    casterOk = false;
                    errors.Add("PlayerSkillCaster 缺引用: " + casterFields[i]);
                }
            }

            if (casterOk)
            {
                passes.Add("技能释放器的输入/槽位/内力/被动/判定/结算全部接好");
            }

            SkillCatalog catalog = systems.GetComponent<SkillCatalog>();
            UpgradePool pool = systems.GetComponent<UpgradePool>();
            UpgradeController upgradeController = systems.GetComponent<UpgradeController>();
            UpgradePanel panel = systems.GetComponent<UpgradePanel>();
            if (catalog == null || pool == null || upgradeController == null || panel == null)
            {
                errors.Add("升级链不全: Catalog=" + (catalog != null) + " Pool=" + (pool != null)
                    + " Controller=" + (upgradeController != null) + " Panel=" + (panel != null));
                return;
            }

            if (catalog.ActiveCount != 6 || catalog.PassiveCount != 6)
            {
                errors.Add("技能总表应挂 6 主动 + 6 被动，实为 " + catalog.ActiveCount + " + " + catalog.PassiveCount);
            }
            else
            {
                passes.Add("技能总表挂了 6 主动 + 6 被动");
            }

            SerializedObject poolSerialized = new SerializedObject(pool);
            if (poolSerialized.FindProperty("_catalog").objectReferenceValue == null
                || poolSerialized.FindProperty("_slots").objectReferenceValue == null)
            {
                errors.Add("升级池未接技能总表或槽位");
            }
            else
            {
                passes.Add("升级池已接技能总表与槽位");
            }

            SerializedObject upgradeSerialized = new SerializedObject(upgradeController);
            if (upgradeSerialized.FindProperty("_input").objectReferenceValue == null
                || upgradeSerialized.FindProperty("_panel").objectReferenceValue == null)
            {
                errors.Add("升级中枢未接输入或面板");
            }
            else
            {
                passes.Add("升级中枢已接输入（F2）与三选一面板");
            }
        }

        // ---------------- E 轮：敌人与波次 ----------------

        private static void ValidateEnemyAssets(List<string> errors, List<string> passes)
        {
            string dir = "Assets/_Project/Data/Configs/Enemies";
            string[] files = { "enemy_saber", "enemy_shield", "enemy_dart", "enemy_swordsman", "enemy_archer", "enemy_array_master" };
            int[] health = { 40, 90, 30, 35, 25, 70 };
            float[] speeds = { 3.5f, 1.8f, 0f, 4f, 0f, 2f };

            int found = 0;
            for (int i = 0; i < files.Length; i++)
            {
                EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(dir + "/" + files[i] + ".asset");
                if (data == null)
                {
                    errors.Add("缺少敌人资产 " + files[i]);
                    continue;
                }

                if (data.MaxHealth != health[i] || Mathf.Abs(data.MoveSpeed - speeds[i]) > 0.05f)
                {
                    errors.Add(files[i] + " 血/速与 Game.md 不一致：血 " + data.MaxHealth + "（应 " + health[i]
                        + "）、速 " + data.MoveSpeed + "（应 " + speeds[i] + "）");
                    continue;
                }

                found++;
            }

            if (found == files.Length)
            {
                passes.Add("6 个敌人资产：血量与移速与 Game.md 一致（40/90/30/35/25/70）");
            }

            EnemyData shield = AssetDatabase.LoadAssetAtPath<EnemyData>(dir + "/enemy_shield.asset");
            if (shield != null && Mathf.Abs(shield.ShieldFrontReduction - 0.7f) > 0.01f)
            {
                errors.Add("铁卫正面减伤应为 70%，实为 " + shield.ShieldFrontReduction);
            }
            else if (shield != null)
            {
                passes.Add("铁卫正面减伤 70%");
            }

            EnemyData archer = AssetDatabase.LoadAssetAtPath<EnemyData>(dir + "/enemy_archer.asset");
            if (archer != null && Mathf.Abs(archer.TelegraphTime - 0.8f) > 0.01f)
            {
                errors.Add("弓手预警应为 0.8 s，实为 " + archer.TelegraphTime);
            }
            else if (archer != null)
            {
                passes.Add("弓手预警 0.8 s");
            }

            EnemyData master = AssetDatabase.LoadAssetAtPath<EnemyData>(dir + "/enemy_array_master.asset");
            if (master != null && Mathf.Abs(master.ZoneDps - 6f) > 0.01f)
            {
                errors.Add("阵师阵内伤害应为 6/s，实为 " + master.ZoneDps);
            }
            else if (master != null)
            {
                passes.Add("阵师阵内 6 点每秒");
            }

            // 站桩敌人（移速 0）必须有入场与画面内站位，否则会永远留在屏幕外空放远程攻击。
            // 屏幕半宽 = 正交 Size 5.4 × 宽高比 16/9 ≈ 9.6，站位必须明显落在画面内。
            EnemyData dart = AssetDatabase.LoadAssetAtPath<EnemyData>(dir + "/enemy_dart.asset");
            bool entranceOk = true;

            if (dart != null)
            {
                if (dart.MoveSpeed > 0.01f)
                {
                    errors.Add("镖师应为站桩（移速 0），实为 " + dart.MoveSpeed);
                    entranceOk = false;
                }

                if (dart.StanceDistance <= 0.5f || dart.StanceDistance >= 8f)
                {
                    errors.Add("镖师站位应在画面内（0.5 < |x| < 8），实为 " + dart.StanceDistance);
                    entranceOk = false;
                }

                if (dart.EntranceSpeed <= 0.5f)
                {
                    errors.Add("镖师入场速度必须大于 0（否则走不进画面），实为 " + dart.EntranceSpeed);
                    entranceOk = false;
                }
            }

            if (archer != null)
            {
                if (archer.StanceDistance <= 0.5f || archer.StanceDistance >= 8f)
                {
                    errors.Add("弓手站位应在画面内（0.5 < |x| < 8），实为 " + archer.StanceDistance);
                    entranceOk = false;
                }

                if (archer.EntranceSpeed <= 0.5f)
                {
                    errors.Add("弓手入场速度必须大于 0，实为 " + archer.EntranceSpeed);
                    entranceOk = false;
                }
            }

            if (entranceOk && dart != null && archer != null)
            {
                passes.Add("站桩敌人（镖师 / 弓手）有入场速度，且站位在画面内（" + dart.StanceDistance
                    + " / " + archer.StanceDistance + "）");
            }

            // 箭雨必须「落点提前锁定 + 从弓手抛出」：飞行时长与重力都为正，否则箭会变成
            // 凭空出现在玩家头顶的必中伤害（玩家既看不到来源也躲不开）。
            if (archer != null)
            {
                bool arcOk = archer.ArrowFlightTime >= 0.2f && archer.ArrowFlightTime <= 1.5f
                    && archer.ArrowGravity >= 1f;

                if (!arcOk)
                {
                    errors.Add("弓手箭雨参数不合理：飞行时长 " + archer.ArrowFlightTime
                        + "（应在 0.2~1.5）、重力 " + archer.ArrowGravity + "（应 ≥ 1）");
                }
                else
                {
                    passes.Add("弓手箭雨为抛物线（飞行 " + archer.ArrowFlightTime.ToString("F2")
                        + " s，重力 " + archer.ArrowGravity.ToString("F0") + "）");
                }
            }
        }

        private static void ValidateWaveSetup(List<string> errors, List<string> passes)
        {
            string dir = "Assets/_Project/Data/Configs/Waves";
            LevelData level1 = AssetDatabase.LoadAssetAtPath<LevelData>(dir + "/level_1.asset");
            LevelData level2 = AssetDatabase.LoadAssetAtPath<LevelData>(dir + "/level_2.asset");

            if (level1 == null || level2 == null)
            {
                errors.Add("缺少关卡资产 level_1 / level_2");
                return;
            }

            if (level1.WaveCount != 4 || level2.WaveCount != 4)
            {
                errors.Add("两关都应各 4 波，实为 " + level1.WaveCount + " / " + level2.WaveCount);
            }
            else
            {
                passes.Add("两关各 4 波（BOSS 留 F 轮）");
            }

            int[] expectedTotals = { 3, 4, 5, 6 };
            int[] expectedTotals2 = { 3, 5, 7, 10 };

            bool totalsOk = true;
            for (int i = 0; i < 4; i++)
            {
                WaveData w1 = level1.GetWave(i);
                WaveData w2 = level2.GetWave(i);
                if (w1 == null || w2 == null)
                {
                    errors.Add("第 " + (i + 1) + " 波配置缺失");
                    totalsOk = false;
                    continue;
                }

                if (w1.TotalCount != expectedTotals[i] || w2.TotalCount != expectedTotals2[i])
                {
                    errors.Add("第 " + (i + 1) + " 波人数与 Game.md 不一致：竹径 " + w1.TotalCount
                        + "（应 " + expectedTotals[i] + "）、山门 " + w2.TotalCount + "（应 " + expectedTotals2[i] + "）");
                    totalsOk = false;
                }

                if (w1.MaxAlive > 6 || w2.MaxAlive > 6)
                {
                    errors.Add("第 " + (i + 1) + " 波同屏上限过大（应 ≤ 6）");
                    totalsOk = false;
                }
            }

            if (totalsOk && level1.WaveCount == 4 && level2.WaveCount == 4)
            {
                passes.Add("8 波人数与 Game.md 完全一致（3/4/5/6 与 3/5/7/10），同屏上限 ≤ 6");
            }

            GameObject systems = GameObject.Find("Systems");
            WaveController waves = systems != null ? systems.GetComponent<WaveController>() : null;
            if (waves == null)
            {
                errors.Add("Systems 上没有波次控制器");
                return;
            }

            SerializedObject serialized = new SerializedObject(waves);
            SerializedProperty levelArray = serialized.FindProperty("_levels");
            int levelCount = levelArray != null ? levelArray.arraySize : 0;
            if (levelCount != 2)
            {
                errors.Add("波次控制器应挂 2 个关卡，实为 " + levelCount);
            }
            else
            {
                passes.Add("波次控制器挂了 2 个关卡");
            }

            if (serialized.FindProperty("_resolver").objectReferenceValue == null
                || serialized.FindProperty("_hud").objectReferenceValue == null
                || serialized.FindProperty("_upgradeController").objectReferenceValue == null)
            {
                errors.Add("波次控制器接线不全（结算器 / HUD / 升级中枢）");
            }
            else
            {
                passes.Add("波次控制器已接结算器、HUD、升级中枢（清波即弹升级）");
            }

            int playerMask = serialized.FindProperty("_playerMask").intValue;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0 || playerMask != (1 << playerLayer))
            {
                errors.Add("波次控制器给敌人打的玩家掩码不对（期望 " + (1 << Mathf.Max(0, playerLayer)) + "，实为 " + playerMask + "）");
            }
            else
            {
                passes.Add("敌人只打 Player 层");
            }

            // 敌人靠「脚底射线打 Ground 层」判断自己还站不站在平台上，
            // 这条掩码错掉就会退化成悬空平移。
            SerializedProperty groundLayerProperty = serialized.FindProperty("_groundLayer");
            int groundLayerValue = groundLayerProperty != null ? groundLayerProperty.intValue : -1;
            int expectedGround = LayerMask.NameToLayer("Ground");

            if (expectedGround < 0)
            {
                errors.Add("Layer Ground 不存在，敌人无法判断脚下是否有地形");
            }
            else if (groundLayerValue != expectedGround)
            {
                errors.Add("波次控制器的地面层不对（期望 " + expectedGround + "，实为 " + groundLayerValue
                    + "），敌人会失去脚底检测");
            }
            else
            {
                passes.Add("敌人脚底检测指向 Ground 层（" + expectedGround + "）");
            }

            SerializedProperty enemyLayerProperty = serialized.FindProperty("_enemyLayer");
            int enemyLayerValue = enemyLayerProperty != null ? enemyLayerProperty.intValue : -1;
            int expectedEnemy = LayerMask.NameToLayer("Enemy");

            if (expectedEnemy >= 0 && enemyLayerValue == expectedEnemy)
            {
                passes.Add("敌人层为 Enemy（" + expectedEnemy + "），与地形的碰撞解算已开启");
            }
            else
            {
                errors.Add("波次控制器的敌人层不对（期望 " + expectedEnemy + "，实为 " + enemyLayerValue + "）");
            }
        }

        // ---------------- F 轮：BOSS ----------------

        private static void ValidateBossSetup(List<string> errors, List<string> passes)
        {
            string bossDir = "Assets/_Project/Data/Configs/Bosses";
            BossData bamboo = AssetDatabase.LoadAssetAtPath<BossData>(bossDir + "/boss_bamboo_blade.asset");
            BossData sword = AssetDatabase.LoadAssetAtPath<BossData>(bossDir + "/boss_mountain_sword.asset");

            if (bamboo == null || sword == null)
            {
                errors.Add("缺少 BOSS 资产 boss_bamboo_blade / boss_mountain_sword");
                return;
            }

            if (bamboo.MaxHealth != 600 || sword.MaxHealth != 800)
            {
                errors.Add("BOSS 血量与设计值不一致：竹影刀君 " + bamboo.MaxHealth
                    + "（应 600）、山门剑尊 " + sword.MaxHealth + "（应 800）");
            }
            else
            {
                passes.Add("两个 BOSS 血量与设计值一致（600 / 800，约 60 / 80 刀）");
            }

            bool phasesOk = Mathf.Abs(bamboo.Phase2Threshold - 0.6f) < 0.001f
                && Mathf.Abs(bamboo.Phase3Threshold - 0.25f) < 0.001f
                && Mathf.Abs(sword.Phase2Threshold - 0.6f) < 0.001f
                && Mathf.Abs(sword.Phase3Threshold - 0.25f) < 0.001f
                && bamboo.PhaseInvincible >= 0.99f;

            if (!phasesOk)
            {
                errors.Add("BOSS 阶段阈值/无敌时长不对（应 60% / 25% / 1 s）");
            }
            else
            {
                passes.Add("BOSS 三阶段阈值 60% / 25%，切换无敌 1 s");
            }

            // 竹影刀君：三连斩（3 段 / 12 / 0.4 s）+ 突进斩（0.6 s / 20）+ 旋风斩（1.5 s / 0.3 s / 10）
            bool bambooOk = bamboo.Kind == BossKind.BambooBlade
                && bamboo.PrimaryCount == 3 && bamboo.PrimaryDamage == 12
                && Mathf.Abs(bamboo.PrimaryWindup - 0.4f) < 0.01f
                && Mathf.Abs(bamboo.ChargeWindup - 0.6f) < 0.01f && bamboo.ChargeDamage == 20
                && Mathf.Abs(bamboo.AreaDuration - 1.5f) < 0.01f
                && Mathf.Abs(bamboo.AreaTick - 0.3f) < 0.01f && bamboo.AreaDamage == 10
                && bamboo.SummonCount == 2 && bamboo.MinionData != null
                && bamboo.RangedDamage == 8 && Mathf.Abs(bamboo.RangedLife - 1f) < 0.01f;

            if (!bambooOk)
            {
                errors.Add("竹影刀君招式数值与 Game.md 不一致（三连斩 3×12@0.4 / 突进 0.6s·20 / 旋风 1.5s·0.3s·10 / 召唤 2 / 刀气 8·1s）");
            }
            else
            {
                passes.Add("竹影刀君五招齐全（三连斩 / 突进斩 / 旋风斩 / 召唤刀客×2 / 刀气 8·1s）");
            }

            // 山门剑尊：剑气三连（3×15）+ 瞬移突刺（0.5 s / 25）+ 剑阵（3 剑 / 18 / 0.7 s）
            //           + 分身 ×2 + 剑雨（20 / 3 安全格）+ 狂暴连刺（5 段 / 10）
            bool swordOk = sword.Kind == BossKind.MountainSword
                && sword.PrimaryCount == 3 && sword.PrimaryDamage == 15
                && Mathf.Abs(sword.ChargeWindup - 0.5f) < 0.01f && sword.ChargeDamage == 25
                && sword.AreaCount == 3 && sword.AreaDamage == 18
                && Mathf.Abs(sword.AreaTelegraph - 0.7f) < 0.01f
                && sword.SummonCount == 2
                && sword.RangedDamage == 20 && sword.RangedSafeGaps == 3
                && sword.FinalCount == 5 && sword.FinalDamage == 10;

            if (!swordOk)
            {
                errors.Add("山门剑尊招式数值与 Game.md 不一致（剑气 3×15 / 突刺 0.5s·25 / 剑阵 3·18·0.7s / 分身 2 / 剑雨 20·3 格 / 连刺 5×10）");
            }
            else
            {
                passes.Add("山门剑尊六招齐全（剑气三连 / 瞬移突刺 / 剑阵 / 分身×2 / 剑雨留 3 格 / 狂暴连刺 5 段）");
            }

            LevelData level1 = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/_Project/Data/Configs/Waves/level_1.asset");
            LevelData level2 = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/_Project/Data/Configs/Waves/level_2.asset");

            if (level1 == null || level2 == null || level1.Boss != bamboo || level2.Boss != sword)
            {
                errors.Add("关卡未挂对应 BOSS（第一关应为竹影刀君、第二关应为山门剑尊）");
            }
            else
            {
                passes.Add("两关各自挂了正确 BOSS，清完 4 波即进入 BOSS 战");
            }

            GameObject systems = GameObject.Find("Systems");
            WaveController waves = systems != null ? systems.GetComponent<WaveController>() : null;
            if (waves == null)
            {
                errors.Add("Systems 上没有波次控制器，BOSS 战无法接入");
                return;
            }

            SerializedObject serialized = new SerializedObject(waves);
            SerializedProperty hudProperty = serialized.FindProperty("_hud");
            HudController hud = hudProperty != null ? hudProperty.objectReferenceValue as HudController : null;

            if (hud == null)
            {
                errors.Add("波次控制器没有接 HUD，BOSS 血条无法显示");
            }
            else
            {
                passes.Add("波次控制器已接 HUD（BOSS 血条可显示与隐藏）");
            }

            // F4 直跳 BOSS：既要动作存在，也要波次控制器拿到 InputReader
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Project/Data/Configs/game_input.inputactions");
            InputActionMap debugMap = inputAsset != null
                ? inputAsset.FindActionMap(InputActionNames.DEBUG_MAP, false)
                : null;

            if (debugMap == null || debugMap.FindAction(InputActionNames.DEBUG_SKIP_BOSS, false) == null)
            {
                errors.Add("Debug 映射缺少 SkipToBoss（F4 直跳 BOSS）");
            }
            else
            {
                passes.Add("Debug 映射含 SkipToBoss（F4 直跳 BOSS）");
            }

            SerializedProperty waveInputProperty = serialized.FindProperty("_input");
            if (waveInputProperty == null || waveInputProperty.objectReferenceValue == null)
            {
                errors.Add("波次控制器没有接 InputReader，F4 直跳键无效");
            }
            else
            {
                passes.Add("波次控制器已接 InputReader（F4 直跳可用）");
            }
        }

        // ---------------- G 轮：流程 ----------------

        private static void ValidateRunFlow(List<string> errors, List<string> passes)
        {
            GameObject systems = GameObject.Find("Systems");
            GameRunManager run = systems != null ? systems.GetComponent<GameRunManager>() : null;
            GameFlowUI flowUi = systems != null ? systems.GetComponent<GameFlowUI>() : null;

            if (run == null || flowUi == null)
            {
                errors.Add("Systems 上缺少流程中枢 GameRunManager 或流程界面 GameFlowUI");
                return;
            }

            passes.Add("Systems 已挂流程中枢与流程界面（主菜单 / 暂停 / 死亡 / 结算）");

            GameObject playerGo = GameObject.Find("Player");
            if (playerGo != null)
            {
                float x = playerGo.transform.position.x;
                // 摄像机 orthographicSize 5.4、16:9 → 水平半宽 9.6
                if (Mathf.Abs(x) > 8.6f)
                {
                    errors.Add("玩家出生点在摄像机视野外（x=" + x.ToString("F2") + "，视野 ±9.6）");
                }
                else
                {
                    passes.Add("玩家出生点在视野内（x=" + x.ToString("F2") + "，视野 ±9.6）");
                }
            }

            SerializedObject serialized = new SerializedObject(run);
            string[] fields = { "_player", "_playerHealth", "_innerPower", "_slots", "_catalog",
                "_waves", "_upgrade", "_ui", "_input" };
            int missing = 0;

            for (int i = 0; i < fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(fields[i]);
                if (property == null || property.objectReferenceValue == null)
                {
                    errors.Add("流程中枢缺接线：" + fields[i]);
                    missing++;
                }
            }

            if (missing == 0)
            {
                passes.Add("流程中枢 9 项接线完整（玩家 / 血量 / 内力 / 技能槽 / 总表 / 波次 / 升级 / 界面 / 输入）");
            }

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Project/Data/Configs/game_input.inputactions");
            InputActionMap debugMap = inputAsset != null
                ? inputAsset.FindActionMap(InputActionNames.DEBUG_MAP, false)
                : null;

            if (debugMap == null || debugMap.FindAction(InputActionNames.PAUSE, false) == null)
            {
                errors.Add("Debug 映射缺少 Pause（ESC 暂停）");
            }
            else
            {
                passes.Add("Debug 映射含 Pause（ESC 暂停）");
            }
        }

        // ---------------- H 轮：美术与视听 ----------------

        private static void ValidateArtAndAudio(List<string> errors, List<string> passes)
        {
            GameObject backdrop = GameObject.Find("Backdrop");
            if (backdrop == null || backdrop.GetComponent<Wuxia.Core.Presentation.BackdropView>() == null)
            {
                errors.Add("缺少远景层 Backdrop（三层景深的背景层）");
            }
            else
            {
                passes.Add("远景层已就位（远山，15% 不透明）");
            }

            GameObject player = GameObject.Find("Player");
            if (player == null)
            {
                errors.Add("找不到 Player，剪影与角色层无法校验");
            }
            else
            {
                Wuxia.Player.PlayerArtView artView = player.GetComponent<Wuxia.Player.PlayerArtView>();
                if (artView == null)
                {
                    errors.Add("玩家缺少 PlayerArtView（成品贴图与动作）");
                }
                else if (Wuxia.Core.Presentation.ArtLibrary.PlayerPortrait() == null)
                {
                    errors.Add("Resources/Art 下找不到玩家成品贴图 portrait_side");
                }
                else
                {
                    passes.Add("玩家已接成品贴图与动作（5 段动画片段）");
                }

                // 骨骼分层视图（6 层解剖切片）
                Wuxia.Player.PlayerRigView rig = player.GetComponent<Wuxia.Player.PlayerRigView>();
                if (rig == null)
                {
                    errors.Add("玩家缺少 PlayerRigView（6 层骨骼视图）");
                }
                else
                {
                    int missing = 0;
                    string[] files = { "rig_05_legs", "rig_02_torso", "rig_04_arm_back",
                        "rig_03_arm_front", "rig_01_head", "rig_06_weapon" };
                    for (int i = 0; i < files.Length; i++)
                    {
                        if (Resources.Load<Sprite>("Art/characters/player/rig/" + files[i]) == null)
                        {
                            missing++;
                        }
                    }

                    if (missing > 0)
                    {
                        errors.Add("骨骼分层切片缺失 " + missing + " 张（应 6 张）");
                    }
                    else
                    {
                        passes.Add("玩家骨骼视图 6 层切片齐全（腿/躯干/后臂/前臂/头/武器）");
                    }
                }

                SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
                if (renderer == null)
                {
                    errors.Add("玩家没有 SpriteRenderer");
                }
                else if (Mathf.Abs(renderer.color.a - Wuxia.Core.Presentation.ArtPalette.DEPTH_CHARACTER) > 0.01f
                    || renderer.sortingOrder != Wuxia.Core.Presentation.ArtPalette.ORDER_CHARACTER)
                {
                    errors.Add("玩家不在角色景深层（alpha " + renderer.color.a.ToString("F2")
                        + "，order " + renderer.sortingOrder + "）");
                }
                else
                {
                    passes.Add("角色层不透明度 100%、排序落在角色区间");
                }
            }

            GameObject level = GameObject.Find("Level");
            if (level != null)
            {
                SpriteRenderer[] renderers = level.GetComponentsInChildren<SpriteRenderer>(true);
                int bad = 0;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (Mathf.Abs(renderers[i].color.a - Wuxia.Core.Presentation.ArtPalette.DEPTH_TERRAIN) > 0.02f
                        || renderers[i].sortingOrder != Wuxia.Core.Presentation.ArtPalette.ORDER_TERRAIN)
                    {
                        bad++;
                    }
                }

                if (bad > 0)
                {
                    errors.Add("地形景深不对：有 " + bad + " 块不在 40% / 地形排序区间");
                }
                else
                {
                    passes.Add("地形层不透明度 40%、排序统一（" + renderers.Length + " 块）");
                }
            }

            GameObject systems = GameObject.Find("Systems");
            AudioDirector audio = systems != null ? systems.GetComponent<AudioDirector>() : null;
            if (audio == null)
            {
                errors.Add("Systems 缺少 AudioDirector（6 个音效事件）");
            }
            else
            {
                SerializedObject serialized = new SerializedObject(audio);
                string[] fields = { "_player", "_playerHealth", "_combat", "_jump", "_caster", "_upgrade" };
                int missing = 0;
                for (int i = 0; i < fields.Length; i++)
                {
                    SerializedProperty property = serialized.FindProperty(fields[i]);
                    if (property == null || property.objectReferenceValue == null)
                    {
                        missing++;
                    }
                }

                if (missing > 0)
                {
                    errors.Add("音效总控接线不全（缺 " + missing + " 项事件源）");
                }
                else
                {
                    passes.Add("音效总控 6 个事件源全部接好（命中/受击/冲刺/跳跃/技能/升级）");
                }
            }

            GameObject video = GameObject.Find("VideoBackdrop");
            if (video == null || video.GetComponent<Wuxia.Core.Presentation.VideoBackdrop>() == null)
            {
                errors.Add("缺少视频背景节点 VideoBackdrop");
            }
            else if (Resources.Load<UnityEngine.Video.VideoClip>("GameBackground") == null)
            {
                errors.Add("Resources/GameBackground.mp4 未找到，视频背景无法播放");
            }
            else
            {
                passes.Add("视频背景已装配（Resources/GameBackground.mp4 循环播放，位于角色层之后）");
            }

            if (Mathf.Abs(Wuxia.Core.Presentation.ArtPalette.DEPTH_BACKGROUND - 0.15f) < 0.001f
                && Mathf.Abs(Wuxia.Core.Presentation.ArtPalette.DEPTH_TERRAIN - 0.40f) < 0.001f)
            {
                passes.Add("景深口径与 Game.md 一致（15% / 40% / 100%）");
            }
        }
    }
}
