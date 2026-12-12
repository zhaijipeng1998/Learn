using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Combat;
using Wuxia.Enemies;
using Wuxia.Skills;
using Wuxia.UI;
using Wuxia.Waves;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// E 轮场景升级：建 6 个敌人资产、8 个波次资产、2 个关卡资产，
    /// 给 Systems 装波次控制器并接线。数值全部照 Game.md 四节「敌人与关卡」。
    /// 幂等：资产缺了才建，数值每次按表覆盖。
    /// @trace MECH-005, MECH-006
    /// </summary>
    public static class SceneUpgradeE
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";
        private const string ENEMY_DIR = "Assets/_Project/Data/Configs/Enemies";
        private const string WAVE_DIR = "Assets/_Project/Data/Configs/Waves";
        private const string SYSTEMS = "Systems";
        private const string PLAYER = "Player";
        private const string LAYER_ENEMY = "Enemy";
        private const string LAYER_PLAYER = "Player";
        private const string LAYER_GROUND = "Ground";

        public static string ScenePath { get { return SCENE_PATH; } }

        public static bool IsApplied()
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            if (systems == null || systems.GetComponent<WaveController>() == null)
            {
                return false;
            }

            return EnemyAssetsMatchSpec();
        }

        [MenuItem("Tools/武侠肉鸽/升级基础模块（E 轮）", false, 14)]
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
            Debug.Log("[EUpgrade] 菜单升级完成，实际改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply(Scene scene)
        {
            bool changed = false;
            changed |= SceneUpgradeD.Apply(scene);

            EnsureFolder(ENEMY_DIR);
            EnsureFolder(WAVE_DIR);

            EnemyData[] enemies = EnsureEnemyAssets();
            LevelData[] levels = EnsureLevelAssets(enemies);
            changed |= EnsureWaveController(levels);

            return changed;
        }

        // ---------------- 目录 ----------------

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
            AssetDatabase.Refresh();
        }

        private static EnemyData LoadEnemy(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<EnemyData>(ENEMY_DIR + "/" + fileName + ".asset");
        }

        // ---------------- 敌人资产 ----------------

        private static EnemyData[] EnsureEnemyAssets()
        {
            EnemyData[] result = new EnemyData[6];

            // 刀客：地面 / 40 血 / 3.5 速 / 冲锋前摇 0.5 s / 伤害 12
            result[0] = EnsureEnemy("enemy_saber", EnemyKind.Saber, "刀客", EnemyLayerKind.Ground,
                maxHealth: 40, moveSpeed: 3.5f, size: new Vector2(0.85f, 1.7f), color: new Color32(0x4A, 0x4A, 0x48, 0xFF),
                attackDamage: 12, windup: 0.5f, recover: 0.35f, attackRange: 1.2f,
                attackBox: new Vector2(1.4f, 1.6f), attackCooldown: 0.8f);

            // 铁卫：地面 / 90 血 / 1.8 速 / 伤害 15 / 正面减伤 70%
            result[1] = EnsureEnemy("enemy_shield", EnemyKind.Shield, "铁卫", EnemyLayerKind.Ground,
                maxHealth: 90, moveSpeed: 1.8f, size: new Vector2(1f, 1.9f), color: new Color32(0x1A, 0x1A, 0x18, 0xFF),
                attackDamage: 15, windup: 0.6f, recover: 0.45f, attackRange: 1.2f,
                attackBox: new Vector2(1.5f, 1.7f), attackCooldown: 1f, shieldReduction: 0.7f);

            // 镖师：中层 / 30 血 / 站桩 / 每 1.8 s 一镖 / 伤害 8
            result[2] = EnsureEnemy("enemy_dart", EnemyKind.Dart, "镖师", EnemyLayerKind.Mid,
                maxHealth: 30, moveSpeed: 0f, size: new Vector2(0.75f, 1.5f), color: new Color32(0x4A, 0x4A, 0x48, 0xFF),
                // 飞镖速度按用户要求改为原值的 2/3：12 → 8（寿命 2.5 s，射程 20 unit）
                projectileInterval: 1.8f, projectileSpeed: 8f, projectileDamage: 8,
                entranceSpeed: 6f, stanceDistance: 5f);

            // 剑侍：全层 / 35 血 / 4.0 速 / 伤害 10 / 唯一跨层
            result[3] = EnsureEnemy("enemy_swordsman", EnemyKind.Swordsman, "剑侍", EnemyLayerKind.All,
                maxHealth: 35, moveSpeed: 4f, size: new Vector2(0.8f, 1.7f), color: new Color32(0x1A, 0x1A, 0x18, 0xFF),
                attackDamage: 10, windup: 0.35f, recover: 0.3f, attackRange: 1.2f,
                attackBox: new Vector2(1.3f, 1.6f), attackCooldown: 0.6f);

            // 弓手：上层 / 25 血 / 站桩 / 预警 0.8 s / 箭雨伤害 10
            result[4] = EnsureEnemy("enemy_archer", EnemyKind.Archer, "弓手", EnemyLayerKind.Upper,
                maxHealth: 25, moveSpeed: 0f, size: new Vector2(0.7f, 1.4f), color: new Color32(0x4A, 0x4A, 0x48, 0xFF),
                projectileInterval: 2.4f, projectileDamage: 10, telegraph: 0.8f,
                entranceSpeed: 6f, stanceDistance: 3.5f,
                arrowFlightTime: 0.7f, arrowGravity: 30f);

            // 阵师：地面 / 70 血 / 2.0 速 / 阵内 6 点每秒
            result[5] = EnsureEnemy("enemy_array_master", EnemyKind.ArrayMaster, "阵师", EnemyLayerKind.Ground,
                maxHealth: 70, moveSpeed: 2f, size: new Vector2(0.9f, 1.8f), color: new Color32(0x1A, 0x1A, 0x18, 0xFF),
                zoneDps: 6f, zoneRadius: 1.6f, zoneDuration: 4f, zoneInterval: 3f);

            return result;
        }

        private static EnemyData EnsureEnemy(string fileName, EnemyKind kind, string displayName, EnemyLayerKind layer,
            int maxHealth, float moveSpeed, Vector2 size, Color color,
            int attackDamage = 0, float windup = 0f, float recover = 0.3f, float attackRange = 1.2f,
            Vector2 attackBox = default(Vector2), float attackCooldown = 0.8f,
            float projectileInterval = 0f, float projectileSpeed = 0f, int projectileDamage = 0, float telegraph = 0f,
            float shieldReduction = 0f, float zoneDps = 0f, float zoneRadius = 1.6f,
            float zoneDuration = 4f, float zoneInterval = 3f,
            float entranceSpeed = 6f, float stanceDistance = 5f,
            float arrowFlightTime = 0.7f, float arrowGravity = 30f)
        {
            string path = ENEMY_DIR + "/" + fileName + ".asset";
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(data, path);
            }

            if (attackBox == Vector2.zero)
            {
                attackBox = new Vector2(1.4f, 1.6f);
            }

            SerializedObject serialized = new SerializedObject(data);
            SetEnum(serialized, "_kind", (int)kind);
            SetString(serialized, "_displayName", displayName);
            SetInt(serialized, "_maxHealth", maxHealth);
            SetFloat(serialized, "_moveSpeed", moveSpeed);
            SetVector2(serialized, "_size", size);
            SetColor(serialized, "_color", color);
            SetEnum(serialized, "_layer", (int)layer);
            SetInt(serialized, "_attackDamage", attackDamage);
            SetFloat(serialized, "_attackWindup", windup);
            SetFloat(serialized, "_attackRecover", recover);
            SetFloat(serialized, "_attackRange", attackRange);
            SetVector2(serialized, "_attackBox", attackBox);
            SetFloat(serialized, "_attackCooldown", attackCooldown);
            SetFloat(serialized, "_projectileInterval", projectileInterval);
            SetFloat(serialized, "_projectileSpeed", projectileSpeed);
            SetInt(serialized, "_projectileDamage", projectileDamage);
            SetFloat(serialized, "_telegraphTime", telegraph);
            SetFloat(serialized, "_shieldFrontReduction", shieldReduction);
            SetFloat(serialized, "_zoneDps", zoneDps);
            SetFloat(serialized, "_zoneRadius", zoneRadius);
            SetFloat(serialized, "_zoneDuration", zoneDuration);
            SetFloat(serialized, "_zoneInterval", zoneInterval);
            SetFloat(serialized, "_entranceSpeed", entranceSpeed);
            SetFloat(serialized, "_stanceDistance", stanceDistance);
            SetFloat(serialized, "_arrowFlightTime", arrowFlightTime);
            SetFloat(serialized, "_arrowGravity", arrowGravity);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static bool EnemyAssetsMatchSpec()
        {
            EnemyData saber = LoadEnemy("enemy_saber");
            EnemyData shield = LoadEnemy("enemy_shield");
            EnemyData archer = LoadEnemy("enemy_archer");
            EnemyData dart = LoadEnemy("enemy_dart");
            if (saber == null || shield == null || archer == null || dart == null)
            {
                return false;
            }

            // 站位/入场也算「已升级」：老资产没有这两个字段时读到的默认值会让弓手站错平台，
            // 这里把它纳入一致性判定，强制再跑一遍把数值写对。
            bool stanceOk = Mathf.Abs(dart.StanceDistance - 5f) < 0.01f
                && Mathf.Abs(archer.StanceDistance - 3.5f) < 0.01f
                && dart.EntranceSpeed > 0.5f && archer.EntranceSpeed > 0.5f
                && Mathf.Abs(archer.ArrowFlightTime - 0.7f) < 0.01f
                && archer.ArrowGravity > 1f
                && Mathf.Abs(dart.ProjectileSpeed - 12f) > 0.01f;

            return saber.MaxHealth == 40 && Mathf.Abs(saber.MoveSpeed - 3.5f) < 0.01f
                && shield.MaxHealth == 90 && Mathf.Abs(shield.ShieldFrontReduction - 0.7f) < 0.01f
                && archer.MaxHealth == 25 && Mathf.Abs(archer.TelegraphTime - 0.8f) < 0.01f
                && stanceOk;
        }

        // ---------------- 波次与关卡 ----------------

        private static LevelData[] EnsureLevelAssets(EnemyData[] enemies)
        {
            // 第一关 · 竹径（数量照 Game.md 波次表）
            WaveData l1w1 = EnsureWave("wave_1_1", "竹径 第 1 波", 5, 3,
                new EnemyData[] { enemies[0] }, new int[] { 3 });

            WaveData l1w2 = EnsureWave("wave_1_2", "竹径 第 2 波", 5, 3,
                new EnemyData[] { enemies[0], enemies[2] }, new int[] { 2, 2 });

            WaveData l1w3 = EnsureWave("wave_1_3", "竹径 第 3 波", 5, 3,
                new EnemyData[] { enemies[0], enemies[3], enemies[4] }, new int[] { 3, 1, 1 });

            WaveData l1w4 = EnsureWave("wave_1_4", "竹径 第 4 波", 5, 2,
                new EnemyData[] { enemies[1], enemies[0], enemies[2], enemies[4] }, new int[] { 1, 2, 2, 1 });

            // 第二关 · 山门
            WaveData l2w1 = EnsureWave("wave_2_1", "山门 第 1 波", 5, 3,
                new EnemyData[] { enemies[3] }, new int[] { 3 });

            WaveData l2w2 = EnsureWave("wave_2_2", "山门 第 2 波", 5, 3,
                new EnemyData[] { enemies[1], enemies[4], enemies[5] }, new int[] { 2, 2, 1 });

            WaveData l2w3 = EnsureWave("wave_2_3", "山门 第 3 波", 5, 3,
                new EnemyData[] { enemies[0], enemies[2], enemies[3] }, new int[] { 3, 2, 2 });

            WaveData l2w4 = EnsureWave("wave_2_4", "山门 第 4 波", 5, 2,
                new EnemyData[] { enemies[1], enemies[0], enemies[2], enemies[4], enemies[5] }, new int[] { 2, 3, 2, 2, 1 });

            LevelData[] levels = new LevelData[2];
            levels[0] = EnsureLevel("level_1", "第一关 · 竹径", l1w1, l1w2, l1w3, l1w4);
            levels[1] = EnsureLevel("level_2", "第二关 · 山门", l2w1, l2w2, l2w3, l2w4);
            return levels;
        }

        private static WaveData EnsureWave(string fileName, string displayName, int maxAlive, int batchSize,
            EnemyData[] enemies, int[] counts)
        {
            string path = WAVE_DIR + "/" + fileName + ".asset";
            WaveData data = AssetDatabase.LoadAssetAtPath<WaveData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WaveData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject serialized = new SerializedObject(data);
            SetString(serialized, "_displayName", displayName);
            SetInt(serialized, "_maxAlive", maxAlive);
            SetInt(serialized, "_batchSize", batchSize);
            SetFloat(serialized, "_spawnInterval", 0.45f);

            SerializedProperty entries = serialized.FindProperty("_entries");
            if (entries != null)
            {
                entries.arraySize = enemies.Length;
                for (int i = 0; i < enemies.Length; i++)
                {
                    SerializedProperty element = entries.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("_enemy").objectReferenceValue = enemies[i];
                    element.FindPropertyRelative("_count").intValue = i < counts.Length ? counts[i] : 1;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static LevelData EnsureLevel(string fileName, string displayName, params WaveData[] waves)
        {
            string path = WAVE_DIR + "/" + fileName + ".asset";
            LevelData data = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject serialized = new SerializedObject(data);
            SetString(serialized, "_displayName", displayName);

            SerializedProperty waveArray = serialized.FindProperty("_waves");
            if (waveArray != null)
            {
                waveArray.arraySize = waves.Length;
                for (int i = 0; i < waves.Length; i++)
                {
                    waveArray.GetArrayElementAtIndex(i).objectReferenceValue = waves[i];
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        // ---------------- 波次控制器接线 ----------------

        private static bool EnsureWaveController(LevelData[] levels)
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            GameObject player = GameObject.Find(PLAYER);
            if (systems == null || player == null)
            {
                Debug.LogError("[EUpgrade] 缺少 Systems 或 Player。");
                return false;
            }

            bool changed = false;
            WaveController controller = systems.GetComponent<WaveController>();
            if (controller == null)
            {
                controller = systems.AddComponent<WaveController>();
                changed = true;
            }

            DamageResolver resolver = systems.GetComponent<DamageResolver>();
            HudController hud = player.GetComponent<HudController>();
            UpgradeController upgrade = systems.GetComponent<UpgradeController>();

            ProjectBootstrap.SetObjectField(controller, "_resolver", resolver);
            ProjectBootstrap.SetObjectField(controller, "_hud", hud);
            ProjectBootstrap.SetObjectField(controller, "_upgradeController", upgrade);

            SerializedObject serialized = new SerializedObject(controller);
            SerializedProperty levelArray = serialized.FindProperty("_levels");
            if (levelArray != null)
            {
                levelArray.arraySize = levels.Length;
                for (int i = 0; i < levels.Length; i++)
                {
                    levelArray.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
                }
            }

            SerializedProperty playerMask = serialized.FindProperty("_playerMask");
            if (playerMask != null)
            {
                playerMask.intValue = 1 << Mathf.Max(0, LayerMask.NameToLayer(LAYER_PLAYER));
            }

            SerializedProperty enemyLayer = serialized.FindProperty("_enemyLayer");
            if (enemyLayer != null)
            {
                enemyLayer.intValue = Mathf.Max(0, LayerMask.NameToLayer(LAYER_ENEMY));
            }

            SerializedProperty groundLayer = serialized.FindProperty("_groundLayer");
            if (groundLayer != null)
            {
                groundLayer.intValue = Mathf.Max(0, LayerMask.NameToLayer(LAYER_GROUND));
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            return changed;
        }

        // ---------------- 小工具 ----------------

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
    }
}
