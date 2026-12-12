using UnityEditor;
using UnityEngine.InputSystem;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Enemies;
using Wuxia.Input;
using Wuxia.Waves;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// F 轮场景升级：建两个 BOSS 资产并挂到关卡数据上。
    /// 幂等：资产只在缺失时创建，数值始终按 Game.md 写回（改数值直接改这里最省心）。
    /// @trace MECH-007
    /// </summary>
    public static class SceneUpgradeF
    {
        private const string BOSS_DIR = "Assets/_Project/Data/Configs/Bosses";
        private const string LEVEL_DIR = "Assets/_Project/Data/Configs/Waves";
        private const string ENEMY_DIR = "Assets/_Project/Data/Configs/Enemies";
        private const string SCENE_FILE = "Assets/_Project/Scenes/MainGame.unity";
        private const string INPUT_PATH = "Assets/_Project/Data/Configs/game_input.inputactions";

        public static bool IsApplied()
        {
            LevelData level1 = AssetDatabase.LoadAssetAtPath<LevelData>(LEVEL_DIR + "/level_1.asset");
            LevelData level2 = AssetDatabase.LoadAssetAtPath<LevelData>(LEVEL_DIR + "/level_2.asset");
            if (level1 == null || level2 == null)
            {
                return false;
            }

            BossData bamboo = level1.Boss;
            BossData sword = level2.Boss;
            if (bamboo == null || sword == null)
            {
                return false;
            }

            InputActionAsset input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(INPUT_PATH);
            if (input == null)
            {
                return false;
            }

            InputActionMap debugMap = input.FindActionMap(InputActionNames.DEBUG_MAP, false);
            if (debugMap == null || debugMap.FindAction(InputActionNames.DEBUG_SKIP_BOSS, false) == null)
            {
                return false;
            }

            GameObject systems = GameObject.Find("Systems");
            WaveController waves = systems != null ? systems.GetComponent<WaveController>() : null;
            if (waves != null)
            {
                SerializedObject waveSerialized = new SerializedObject(waves);
                SerializedProperty inputProperty = waveSerialized.FindProperty("_input");
                if (inputProperty != null && inputProperty.objectReferenceValue == null)
                {
                    return false;
                }
            }

            return bamboo.MaxHealth == 600 && sword.MaxHealth == 800
                && Mathf.Abs(bamboo.Phase2Threshold - 0.6f) < 0.001f
                && Mathf.Abs(sword.Phase3Threshold - 0.25f) < 0.001f
                && bamboo.MinionData != null;
        }

        [MenuItem("Tools/武侠肉鸽/升级基础模块（F 轮）", false, 15)]
        public static void UpgradeFromMenu()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != SCENE_FILE)
            {
                scene = EditorSceneManager.OpenScene(SCENE_FILE, OpenSceneMode.Single);
            }

            bool changed = Apply(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[FUpgrade] 菜单升级完成，实际改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply(Scene scene)
        {
            bool changed = false;

            // 前置：E 轮（敌人 / 波次 / 关卡）先补齐
            changed |= SceneUpgradeE.Apply(scene);

            EnsureFolder(BOSS_DIR);

            EnemyData saber = AssetDatabase.LoadAssetAtPath<EnemyData>(ENEMY_DIR + "/enemy_saber.asset");

            BossData bamboo = EnsureBamboo(saber);
            BossData sword = EnsureSword();

            changed |= AssignBoss("level_1", bamboo);
            changed |= AssignBoss("level_2", sword);

            // 调试键 F4：直跳 BOSS
            SceneUpgradeD.EnsureDebugAction(InputActionNames.DEBUG_SKIP_BOSS, "<Keyboard>/f4");
            changed |= EnsureWaveInput();

            return changed;
        }

        // ---------------- 两个 BOSS ----------------

        private static BossData EnsureBamboo(EnemyData minion)
        {
            BossData data = EnsureBossAsset("boss_bamboo_blade");
            SerializedObject serialized = new SerializedObject(data);

            SetEnum(serialized, "_kind", (int)BossKind.BambooBlade);
            SetString(serialized, "_displayName", "竹影刀君");
            // 按「一刀约 10 伤害、约 60 刀打完」反算：600 血
            SetInt(serialized, "_maxHealth", 600);
            SetFloat(serialized, "_moveSpeed", 2.6f);
            SetVector2(serialized, "_size", new Vector2(1.6f, 3f));
            SetColor(serialized, "_color", new Color32(0x1A, 0x1A, 0x18, 0xFF));

            SetFloat(serialized, "_phase2Threshold", 0.6f);
            SetFloat(serialized, "_phase3Threshold", 0.25f);
            SetFloat(serialized, "_phaseInvincible", 1f);
            SetFloat(serialized, "_phase3SpeedUp", 1.2f);
            SetFloat(serialized, "_skillCooldown", 1.1f);

            // 招式一：三连斩（每段前摇 0.4 s，12 伤害）
            SetInt(serialized, "_primaryCount", 3);
            SetInt(serialized, "_primaryDamage", 12);
            SetFloat(serialized, "_primaryWindup", 0.4f);
            SetFloat(serialized, "_primaryInterval", 0.18f);
            SetFloat(serialized, "_primarySpeed", 10f);

            // 招式二：突进斩（前摇 0.6 s，20 伤害）
            SetFloat(serialized, "_chargeWindup", 0.6f);
            SetInt(serialized, "_chargeDamage", 20);
            SetFloat(serialized, "_chargeSpeed", 13f);
            SetFloat(serialized, "_chargeDuration", 0.3f);

            // 招式三：旋风斩（1.5 s，每 0.3 s 10 伤害）
            SetInt(serialized, "_areaDamage", 10);
            SetFloat(serialized, "_areaDuration", 1.5f);
            SetFloat(serialized, "_areaTick", 0.3f);
            SetFloat(serialized, "_areaRadius", 2.2f);
            SetInt(serialized, "_areaCount", 3);
            SetFloat(serialized, "_areaTelegraph", 0.5f);

            // 招式四：召唤刀客 ×2
            SetInt(serialized, "_summonCount", 2);
            SetObject(serialized, "_minionData", minion);

            // 招式五：刀气（8 伤害，存在 1 s）
            SetInt(serialized, "_rangedDamage", 8);
            SetInt(serialized, "_rangedCount", 3);
            SetFloat(serialized, "_rangedLife", 1f);
            SetFloat(serialized, "_rangedSpeed", 6f);
            SetFloat(serialized, "_rangedTelegraph", 0.6f);
            SetInt(serialized, "_rangedSafeGaps", 3);

            // 狂暴连刺对刀君不启用（保持默认，阶段不开放）
            SetInt(serialized, "_finalCount", 3);
            SetInt(serialized, "_finalDamage", 12);
            SetFloat(serialized, "_finalInterval", 0.25f);

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static BossData EnsureSword()
        {
            BossData data = EnsureBossAsset("boss_mountain_sword");
            SerializedObject serialized = new SerializedObject(data);

            SetEnum(serialized, "_kind", (int)BossKind.MountainSword);
            SetString(serialized, "_displayName", "山门剑尊");
            // 第二关按同一比例放大（约 80 刀）
            SetInt(serialized, "_maxHealth", 800);
            SetFloat(serialized, "_moveSpeed", 2.2f);
            SetVector2(serialized, "_size", new Vector2(1.5f, 3.2f));
            SetColor(serialized, "_color", new Color32(0x1A, 0x1A, 0x18, 0xFF));

            SetFloat(serialized, "_phase2Threshold", 0.6f);
            SetFloat(serialized, "_phase3Threshold", 0.25f);
            SetFloat(serialized, "_phaseInvincible", 1f);
            SetFloat(serialized, "_phase3SpeedUp", 1.2f);
            SetFloat(serialized, "_skillCooldown", 1.2f);

            // 招式一：剑气三连（各 15）
            SetInt(serialized, "_primaryCount", 3);
            SetInt(serialized, "_primaryDamage", 15);
            SetFloat(serialized, "_primaryWindup", 0.2f);
            SetFloat(serialized, "_primaryInterval", 0.16f);
            SetFloat(serialized, "_primarySpeed", 10f);

            // 招式二：瞬移突刺（前摇 0.5 s，25 伤害）
            SetFloat(serialized, "_chargeWindup", 0.5f);
            SetInt(serialized, "_chargeDamage", 25);
            SetFloat(serialized, "_chargeSpeed", 12f);
            SetFloat(serialized, "_chargeDuration", 0.2f);

            // 招式三：剑阵（上层 3 剑逐个下刺，各 18，预警 0.7 s）
            SetInt(serialized, "_areaDamage", 18);
            SetFloat(serialized, "_areaDuration", 1.2f);
            SetFloat(serialized, "_areaTick", 0.3f);
            SetFloat(serialized, "_areaRadius", 2f);
            SetInt(serialized, "_areaCount", 3);
            SetFloat(serialized, "_areaTelegraph", 0.7f);

            // 招式四：分身 ×2（一击破）
            SetInt(serialized, "_summonCount", 2);
            SetObject(serialized, "_minionData", null);

            // 招式五：全屏剑雨（留 3 安全格，各 20）
            SetInt(serialized, "_rangedDamage", 20);
            SetInt(serialized, "_rangedCount", 3);
            SetFloat(serialized, "_rangedLife", 1f);
            SetFloat(serialized, "_rangedSpeed", 8f);
            SetFloat(serialized, "_rangedTelegraph", 0.7f);
            SetInt(serialized, "_rangedSafeGaps", 3);

            // 招式六：狂暴连刺（5 段，各 10）
            SetInt(serialized, "_finalCount", 5);
            SetInt(serialized, "_finalDamage", 10);
            SetFloat(serialized, "_finalInterval", 0.22f);

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static BossData EnsureBossAsset(string fileName)
        {
            string path = BOSS_DIR + "/" + fileName + ".asset";
            BossData data = AssetDatabase.LoadAssetAtPath<BossData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BossData>();
                AssetDatabase.CreateAsset(data, path);
            }

            return data;
        }

        private static bool AssignBoss(string levelFileName, BossData boss)
        {
            string path = LEVEL_DIR + "/" + levelFileName + ".asset";
            LevelData level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (level == null)
            {
                return false;
            }

            SerializedObject serialized = new SerializedObject(level);
            SerializedProperty property = serialized.FindProperty("_boss");
            if (property == null)
            {
                return false;
            }

            bool changed = property.objectReferenceValue != boss;
            property.objectReferenceValue = boss;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (changed)
            {
                EditorUtility.SetDirty(level);
            }

            return changed;
        }

        /// <summary>波次控制器的调试键读取依赖 InputReader（全局唯一读输入的地方）。</summary>
        private static bool EnsureWaveInput()
        {
            GameObject systems = GameObject.Find("Systems");
            if (systems == null)
            {
                return false;
            }

            WaveController waves = systems.GetComponent<WaveController>();
            InputReader reader = systems.GetComponent<InputReader>();
            if (waves == null || reader == null)
            {
                return false;
            }

            SerializedObject serialized = new SerializedObject(waves);
            SerializedProperty property = serialized.FindProperty("_input");
            if (property == null)
            {
                return false;
            }

            bool changed = property.objectReferenceValue != reader;
            property.objectReferenceValue = reader;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (changed)
            {
                EditorUtility.SetDirty(waves);
            }

            return changed;
        }

        // ---------------- 目录与序列化工具 ----------------

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void SetString(SerializedObject serialized, string fieldName, string value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.stringValue = value;
            }
        }

        private static void SetInt(SerializedObject serialized, string fieldName, int value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.intValue = value;
            }
        }

        private static void SetFloat(SerializedObject serialized, string fieldName, float value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.floatValue = value;
            }
        }

        private static void SetEnum(SerializedObject serialized, string fieldName, int value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.enumValueIndex = value;
            }
        }

        private static void SetVector2(SerializedObject serialized, string fieldName, Vector2 value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.vector2Value = value;
            }
        }

        private static void SetColor(SerializedObject serialized, string fieldName, Color value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.colorValue = value;
            }
        }

        private static void SetObject(SerializedObject serialized, string fieldName, Object value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.objectReferenceValue = value;
            }
        }
    }
}
