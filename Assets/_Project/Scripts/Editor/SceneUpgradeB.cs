using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Core.Presentation;
using Wuxia.Player;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// B 轮场景升级：把 A 轮的场景补成「可跳跃、可冲刺、可穿单向平台、镜头可震」的状态。
    /// 幂等：重复执行不会叠加组件或 effector。被 ProjectBootstrap（从零重建）与
    /// BUpgradeAutoRun（对已有场景就地升级）共用，保证两条路径产物一致。
    /// 单向平台口径：Ground 为实体，Mid_/Upper_ 为单向（假设已确认）。
    /// @trace MECH-002, NUM-001
    /// </summary>
    public static class SceneUpgradeB
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";
        private const string LEVEL_ROOT = "Level";
        private const string PLAYER = "Player";
        private const string ENTITY_PLATFORM = "Ground";

        // 平台几何：地面顶 −3.2 到中层平台底的净空必须 > 角色身高 2.0，
        // 否则角色头顶与平台底面共面，横向移动会被物理摩擦顶住（实测踩过这个坑）
        private const float GROUND_TOP = -3.2f;
        private const float GROUND_THICKNESS = 1f;
        private const float MID_TOP = -0.8f;
        private const float UPPER_TOP = 1.9f;
        private const float PLATFORM_THICKNESS = 0.15f;
        private const float MIN_CLEARANCE = 2.1f;

        public static string ScenePath { get { return SCENE_PATH; } }

        /// <summary>是否已升级：以玩家身上是否已有跳跃与冲刺能力为准。</summary>
        public static bool IsApplied()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                return false;
            }

            return player.GetComponent<PlayerJump>() != null
                && player.GetComponent<PlayerDash>() != null
                && player.GetComponent<PlayerDropThrough>() != null;
        }

        /// <summary>返回是否发生了实际改动。</summary>
        public static bool Apply(Scene scene)
        {
            bool changed = false;
            changed |= EnsureTerrainClearance();
            changed |= EnsureOneWayPlatforms();
            changed |= EnsurePlayerAbilities();
            changed |= EnsureCameraShake();
            return changed;
        }

        // ---------------- 地形净空 ----------------

        /// <summary>把中/上层平台压到 0.15 厚，保证地面到平台底有 2.25 净空。</summary>
        private static bool EnsureTerrainClearance()
        {
            GameObject levelRoot = GameObject.Find(LEVEL_ROOT);
            if (levelRoot == null)
            {
                return false;
            }

            bool changed = false;
            for (int i = 0; i < levelRoot.transform.childCount; i++)
            {
                Transform child = levelRoot.transform.GetChild(i);
                if (child.GetComponent<BoxCollider2D>() == null)
                {
                    continue;
                }

                float top;
                float thickness;
                if (child.name == ENTITY_PLATFORM)
                {
                    top = GROUND_TOP;
                    thickness = GROUND_THICKNESS;
                }
                else if (child.name.StartsWith("Mid_"))
                {
                    top = MID_TOP;
                    thickness = PLATFORM_THICKNESS;
                }
                else if (child.name.StartsWith("Upper_"))
                {
                    top = UPPER_TOP;
                    thickness = PLATFORM_THICKNESS;
                }
                else
                {
                    continue;
                }

                float desiredY = top - thickness * 0.5f;
                Vector3 scale = child.localScale;
                Vector3 position = child.localPosition;
                if (Mathf.Abs(scale.y - thickness) > 0.001f || Mathf.Abs(position.y - desiredY) > 0.001f)
                {
                    child.localScale = new Vector3(scale.x, thickness, scale.z);
                    child.localPosition = new Vector3(position.x, desiredY, position.z);
                    changed = true;
                }
            }

            return changed;
        }

        /// <summary>净空是否达标（用 transform 计算，避免物理 bounds 尚未刷新的坑）。</summary>
        public static bool TerrainClearanceOk()
        {
            GameObject ground = GameObject.Find(ENTITY_PLATFORM);
            GameObject mid = GameObject.Find("Mid_Left");
            if (ground == null || mid == null)
            {
                return false;
            }

            float groundTop = ground.transform.position.y + ground.transform.localScale.y * 0.5f;
            float midBottom = mid.transform.position.y - mid.transform.localScale.y * 0.5f;
            return midBottom - groundTop >= MIN_CLEARANCE;
        }

        // ---------------- 单向平台 ----------------

        private static bool EnsureOneWayPlatforms()
        {
            GameObject levelRoot = GameObject.Find(LEVEL_ROOT);
            if (levelRoot == null)
            {
                Debug.LogError("[BUpgrade] 找不到 " + LEVEL_ROOT + " 节点，单向平台未配置。");
                return false;
            }

            bool changed = false;
            for (int i = 0; i < levelRoot.transform.childCount; i++)
            {
                Transform child = levelRoot.transform.GetChild(i);
                BoxCollider2D collider = child.GetComponent<BoxCollider2D>();
                if (collider == null)
                {
                    continue;
                }

                bool isEntity = child.name == ENTITY_PLATFORM;
                if (isEntity)
                {
                    PlatformEffector2D existing = child.GetComponent<PlatformEffector2D>();
                    if (existing != null)
                    {
                        Object.DestroyImmediate(existing);
                        collider.usedByEffector = false;
                        changed = true;
                    }

                    continue;
                }

                PlatformEffector2D effector = child.GetComponent<PlatformEffector2D>();
                if (effector == null)
                {
                    effector = child.gameObject.AddComponent<PlatformEffector2D>();
                    effector.useOneWay = true;
                    effector.useSideFriction = false;
                    effector.useSideBounce = false;
                    effector.surfaceArc = 180f;
                    changed = true;
                }

                if (!collider.usedByEffector)
                {
                    collider.usedByEffector = true;
                    changed = true;
                }
            }

            return changed;
        }

        // ---------------- 角色能力 ----------------

        private static bool EnsurePlayerAbilities()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                Debug.LogError("[BUpgrade] 找不到 Player，跳跃/冲刺未接线。");
                return false;
            }

            bool changed = false;

            PlayerJump jump = player.GetComponent<PlayerJump>();
            if (jump == null)
            {
                jump = player.AddComponent<PlayerJump>();
                changed = true;
            }

            PlayerDash dash = player.GetComponent<PlayerDash>();
            if (dash == null)
            {
                dash = player.AddComponent<PlayerDash>();
                changed = true;
            }

            PlayerDropThrough dropThrough = player.GetComponent<PlayerDropThrough>();
            if (dropThrough == null)
            {
                dropThrough = player.AddComponent<PlayerDropThrough>();
                changed = true;
            }

            PlayerController controller = player.GetComponent<PlayerController>();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerDebugSource debugSource = player.GetComponent<PlayerDebugSource>();
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            BoxCollider2D bodyCollider = player.GetComponent<BoxCollider2D>();

            if (controller != null)
            {
                ProjectBootstrap.SetObjectField(controller, "_jump", jump);
                ProjectBootstrap.SetObjectField(controller, "_dash", dash);
                ProjectBootstrap.SetObjectField(controller, "_dropThrough", dropThrough);
                ProjectBootstrap.SetObjectField(controller, "_motor", motor);
            }

            if (dropThrough != null)
            {
                ProjectBootstrap.SetObjectField(dropThrough, "_playerCollider", bodyCollider);
            }

            if (jump != null)
            {
                ProjectBootstrap.SetObjectField(jump, "_body", body);
            }

            if (dash != null)
            {
                ProjectBootstrap.SetObjectField(dash, "_body", body);
            }

            if (debugSource != null)
            {
                ProjectBootstrap.SetObjectField(debugSource, "_controller", controller);
                ProjectBootstrap.SetObjectField(debugSource, "_motor", motor);
            }

            return changed;
        }

        // ---------------- 镜头震动 ----------------

        private static bool EnsureCameraShake()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogError("[BUpgrade] 找不到 Main Camera，镜头震动未安装。");
                return false;
            }

            bool changed = false;
            CameraShake shake = camera.GetComponent<CameraShake>();
            if (shake == null)
            {
                shake = camera.gameObject.AddComponent<CameraShake>();
                changed = true;
            }

            ProjectBootstrap.SetObjectField(shake, "_cameraTransform", camera.transform);

            GameObject player = GameObject.Find(PLAYER);
            if (player != null)
            {
                PlayerDebugSource debugSource = player.GetComponent<PlayerDebugSource>();
                if (debugSource != null)
                {
                    ProjectBootstrap.SetObjectField(debugSource, "_cameraShake", shake);
                }
            }

            return changed;
        }

        // ---------------- 菜单 ----------------

        [MenuItem("Tools/武侠肉鸽/升级基础模块（B 轮）", false, 11)]
        public static void UpgradeFromMenu()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_PATH)
            {
                scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
            }

            bool changed = Apply(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[BUpgrade] 菜单升级完成，实际改动=" + changed);
            SceneValidator.ValidateAndLog();
        }
    }
}
