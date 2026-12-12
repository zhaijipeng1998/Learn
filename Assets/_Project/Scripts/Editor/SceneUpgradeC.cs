using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Combat;
using Wuxia.Core.Diagnostics;
using Wuxia.Core.Presentation;
using Wuxia.Enemies;
using Wuxia.Player;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// C 轮场景升级：建 5 个招式资产、给玩家挂战斗组件与判定框、放一个训练木桩、
    /// 在 Systems 上装结算链（HitStop / DamageResolver / 墨点），然后接线。
    /// 幂等：组件只在缺失时添加；招式资产只在缺失时创建，但**数值每次按 Game.md 覆盖**
    /// （改数值请改这里的常量，或直接在资产上调并接受下次重跑覆盖）。
    /// 数值全部来自 Game.md 二节「伤害」表。
    /// @trace NUM-001, MECH-003
    /// </summary>
    public static class SceneUpgradeC
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";
        private const string ATTACK_DIR = "Assets/_Project/Data/Configs/Attacks";
        private const string SPRITE_PATH = "Assets/_Project/Art/Placeholder/placeholder_square.png";
        private const string LEVEL_ROOT = "Level";
        private const string PLAYER = "Player";
        private const string DUMMY = "TrainingDummy";
        private const string SYSTEMS = "Systems";
        private const string HITBOX = "AttackHitbox";
        private const string LAYER_ENEMY = "Enemy";

        private static readonly Vector3 DUMMY_POSITION = new Vector3(-4f, -2.2f, 0f);

        public static string ScenePath { get { return SCENE_PATH; } }

        public static bool IsApplied()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                return false;
            }

            bool componentsReady = player.GetComponent<PlayerCombat>() != null
                && player.GetComponent<PlayerInnerPower>() != null
                && GameObject.Find(DUMMY) != null;

            if (!componentsReady)
            {
                return false;
            }

            // 木桩的物理与层也必须对：Trigger 碰撞体会让动态刚体穿过地面
            GameObject dummy = GameObject.Find(DUMMY);
            BoxCollider2D dummyCollider = dummy.GetComponent<BoxCollider2D>();
            int enemyLayer = LayerMask.NameToLayer(LAYER_ENEMY);
            if (dummyCollider == null || dummyCollider.isTrigger)
            {
                return false;
            }

            if (enemyLayer >= 0 && dummy.layer != enemyLayer)
            {
                return false;
            }

            // 数值也算「是否已升级」：招式资产被改错时自动重跑，避免只补组件不补数值
            if (!AttackAssetsMatchSpec())
            {
                return false;
            }

            // 地形净空不足会让角色走不到木桩下面（头顶与平台底共面）
            if (!SceneUpgradeB.TerrainClearanceOk())
            {
                return false;
            }

            // 调试面板要把木桩分区挂上，否则看不到木桩血量
            return DebugPanelHasDummySource();
        }

        private static bool DebugPanelHasDummySource()
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            GameObject dummy = GameObject.Find(DUMMY);
            if (systems == null || dummy == null)
            {
                return false;
            }

            DebugPanel panel = systems.GetComponent<DebugPanel>();
            TrainingDummy source = dummy.GetComponent<TrainingDummy>();
            if (panel == null || source == null)
            {
                return false;
            }

            SerializedObject panelSerialized = new SerializedObject(panel);
            SerializedProperty sources = panelSerialized.FindProperty("_sourceBehaviours");
            if (sources == null)
            {
                return false;
            }

            for (int i = 0; i < sources.arraySize; i++)
            {
                if (sources.GetArrayElementAtIndex(i).objectReferenceValue == source)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool AttackAssetsMatchSpec()
        {
            AttackData first = LoadAttack("attack_1");
            AttackData third = LoadAttack("attack_3");
            AttackData launch = LoadAttack("attack_launch");
            AttackData air = LoadAttack("attack_air");

            if (first == null || third == null || launch == null || air == null)
            {
                return false;
            }

            if (first.Damage != 8 || third.Damage != 14 || launch.Damage != 10 || air.Damage != 12)
            {
                return false;
            }

            if (Mathf.Abs(launch.LaunchTime - 0.45f) > 0.001f)
            {
                return false;
            }

            if (first.LaunchTime > 0.001f || third.LaunchTime > 0.001f || air.LaunchTime > 0.001f)
            {
                return false;
            }

            if (Mathf.Abs(third.KnockbackVelocity - 30f) > 0.5f)
            {
                return false;
            }

            return air.IsAirAttack;
        }

        private static AttackData LoadAttack(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AttackData>(ATTACK_DIR + "/" + fileName + ".asset");
        }

        [MenuItem("Tools/武侠肉鸽/升级基础模块（C 轮）", false, 12)]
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
            Debug.Log("[CUpgrade] 菜单升级完成，实际改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply(Scene scene)
        {
            bool changed = false;

            // 先确保 B 轮能力就位（幂等），结算链要拿到相机上的 CameraShake
            changed |= SceneUpgradeB.Apply(scene);

            EnsureLayer(LAYER_ENEMY);

            AttackAssets attacks = EnsureAttackAssets();
            Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PATH);

            changed |= EnsureDummy(square);
            changed |= EnsureSystems();
            changed |= EnsurePlayerCombat(attacks, square);

            return changed;
        }

        // ---------------- Layer ----------------

        private static void EnsureLayer(string layerName)
        {
            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null)
            {
                return;
            }

            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                {
                    return;
                }
            }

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

            Debug.LogWarning("[CUpgrade] 自定义层已满，未能添加 " + layerName);
        }

        // ---------------- 招式资产 ----------------

        private struct AttackAssets
        {
            public AttackData Combo1;
            public AttackData Combo2;
            public AttackData Combo3;
            public AttackData Launch;
            public AttackData Air;
        }

        private static bool EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return false;
            }

            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, leaf);
            return true;
        }

        private static AttackAssets EnsureAttackAssets()
        {
            bool created = EnsureFolder(ATTACK_DIR);
            if (created)
            {
                AssetDatabase.Refresh();
            }

            AttackAssets assets = new AttackAssets();

            // 参数顺序（务必对齐签名）：击退位移 / 击退时长 / 浮空时长 / 是否空中招式
            // 普攻一段：8 伤害 / 0.06 前摇 / 0.12 后摇 / 判定 2.0×1.6 / 无击退无浮空
            assets.Combo1 = EnsureAttack("attack_1", "普攻一段", 8, 0.06f, 0.06f, 0.12f,
                new Vector2(2f, 1.6f), new Vector2(1f, 0f), 6f, 0.35f, 0.05f, 0f, 0.1f, 0f, false);

            // 普攻二段：8 伤害 / 同段时序 / 连击窗口 0.35 s
            assets.Combo2 = EnsureAttack("attack_2", "普攻二段", 8, 0.06f, 0.06f, 0.12f,
                new Vector2(2f, 1.6f), new Vector2(1f, 0f), 6f, 0.35f, 0.05f, 0f, 0.1f, 0f, false);

            // 普攻三段：14 伤害 / 0.10 前摇 / 0.20 后摇 / 击退 3.0 unit / 不浮空
            assets.Combo3 = EnsureAttack("attack_3", "普攻三段", 14, 0.10f, 0.06f, 0.20f,
                new Vector2(2.2f, 1.8f), new Vector2(1.1f, 0f), 6f, 0f, 0.05f, 3f, 0.1f, 0f, false);

            // 上挑：10 伤害 / 浮空 0.45 s / 判定整体上偏
            assets.Launch = EnsureAttack("attack_launch", "上挑", 10, 0.08f, 0.06f, 0.14f,
                new Vector2(1.8f, 2.2f), new Vector2(0.9f, 0.6f), 6f, 0f, 0.05f, 0f, 0.1f, 0.45f, false);

            // 空中攻击：12 伤害 / 向下判定 1.4×1.8
            assets.Air = EnsureAttack("attack_air", "空中攻击", 12, 0.08f, 0.06f, 0.10f,
                new Vector2(1.4f, 1.8f), new Vector2(0f, -0.9f), 6f, 0f, 0.05f, 0f, 0.1f, 0f, true);

            return assets;
        }

        private static AttackData EnsureAttack(string fileName, string displayName, int damage,
            float startup, float activeTime, float recovery, Vector2 hitboxSize, Vector2 hitboxOffset,
            float innerGain, float comboWindow, float hitStop, float knockbackDistance,
            float knockbackDuration, float launchTime, bool isAirAttack)
        {
            string path = ATTACK_DIR + "/" + fileName + ".asset";
            AttackData data = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<AttackData>();
                AssetDatabase.CreateAsset(data, path);
            }

            ApplyAttackFields(data, fileName, displayName, damage, startup, activeTime, recovery,
                hitboxSize, hitboxOffset, innerGain, comboWindow, hitStop, knockbackDistance,
                knockbackDuration, launchTime, isAirAttack);

            return data;
        }

        private static void ApplyAttackFields(AttackData data, string attackId, string displayName, int damage,
            float startup, float activeTime, float recovery, Vector2 hitboxSize, Vector2 hitboxOffset,
            float innerGain, float comboWindow, float hitStop, float knockbackDistance,
            float knockbackDuration, float launchTime, bool isAirAttack)
        {
            SerializedObject serialized = new SerializedObject(data);
            SetString(serialized, "_attackId", attackId);
            SetString(serialized, "_displayName", displayName);
            SetInt(serialized, "_damage", damage);
            SetFloat(serialized, "_startup", startup);
            SetFloat(serialized, "_activeTime", activeTime);
            SetFloat(serialized, "_recovery", recovery);
            SetFloat(serialized, "_innerPowerGain", innerGain);
            SetFloat(serialized, "_comboWindow", comboWindow);
            SetFloat(serialized, "_hitStop", hitStop);
            SetVector2(serialized, "_hitboxSize", hitboxSize);
            SetVector2(serialized, "_hitboxOffset", hitboxOffset);
            SetFloat(serialized, "_knockbackDistance", knockbackDistance);
            SetFloat(serialized, "_knockbackDuration", knockbackDuration);
            SetFloat(serialized, "_launchTime", launchTime);
            SetBool(serialized, "_isAirAttack", isAirAttack);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        // ---------------- 训练木桩 ----------------

        private static bool EnsureDummy(Sprite square)
        {
            bool changed = false;
            int enemyLayer = LayerMask.NameToLayer(LAYER_ENEMY);

            GameObject dummy = GameObject.Find(DUMMY);
            if (dummy == null)
            {
                if (square == null)
                {
                    Debug.LogError("[CUpgrade] 找不到占位贴图，训练木桩未创建。");
                    return false;
                }

                dummy = new GameObject(DUMMY);
                dummy.transform.position = DUMMY_POSITION;
                dummy.transform.localScale = new Vector3(0.8f, 2f, 1f);
                changed = true;

                SpriteRenderer newRenderer = dummy.AddComponent<SpriteRenderer>();
                newRenderer.sprite = square;
                newRenderer.color = new Color32(0x4A, 0x4A, 0x48, 0xFF);
                newRenderer.sortingOrder = 9;
            }

            // 以下是幂等修复段：已有木桩也会被纠正（层 / 碰撞体类型 / 血量 / 接线）
            if (enemyLayer >= 0 && dummy.layer != enemyLayer)
            {
                dummy.layer = enemyLayer;
                changed = true;
            }

            SpriteRenderer renderer = dummy.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = dummy.AddComponent<SpriteRenderer>();
                changed = true;
            }

            if (renderer.sprite == null && square != null)
            {
                renderer.sprite = square;
                changed = true;
            }

            renderer.sortingOrder = 9;

            BoxCollider2D collider = dummy.GetComponent<BoxCollider2D>();
            if (collider == null)
            {
                collider = dummy.AddComponent<BoxCollider2D>();
                changed = true;
            }

            if (collider.size != Vector2.one)
            {
                collider.size = Vector2.one;
                changed = true;
            }

            // 必须是实体碰撞体：Trigger 不参与物理解算，动态刚体会直接穿过地面往下掉。
            // 判定用 OverlapBox 查 Enemy 层，实体碰撞体同样能被查到。
            if (collider.isTrigger)
            {
                collider.isTrigger = false;
                changed = true;
            }

            Rigidbody2D body = dummy.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = dummy.AddComponent<Rigidbody2D>();
                changed = true;
            }

            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 1f;
            body.drag = 4f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            Health health = dummy.GetComponent<Health>();
            if (health == null)
            {
                health = dummy.AddComponent<Health>();
                changed = true;
            }

            SerializedObject healthSerialized = new SerializedObject(health);
            SerializedProperty maxHealth = healthSerialized.FindProperty("_maxHealth");
            if (maxHealth != null && maxHealth.intValue != 60)
            {
                maxHealth.intValue = 60;
                changed = true;
            }

            SerializedProperty healthInvincible = healthSerialized.FindProperty("_invincibleTime");
            if (healthInvincible != null && healthInvincible.floatValue > 0.001f)
            {
                healthInvincible.floatValue = 0f;
                changed = true;
            }

            healthSerialized.ApplyModifiedPropertiesWithoutUndo();

            HitFlash flash = dummy.GetComponent<HitFlash>();
            if (flash == null)
            {
                flash = dummy.AddComponent<HitFlash>();
                changed = true;
            }

            ProjectBootstrap.SetObjectField(flash, "_renderer", renderer);

            DamageReceiver receiver = dummy.GetComponent<DamageReceiver>();
            if (receiver == null)
            {
                receiver = dummy.AddComponent<DamageReceiver>();
                changed = true;
            }

            ProjectBootstrap.SetObjectField(receiver, "_health", health);
            ProjectBootstrap.SetObjectField(receiver, "_flash", flash);
            ProjectBootstrap.SetObjectField(receiver, "_body", body);
            SerializedObject receiverSerialized = new SerializedObject(receiver);
            SetFloat(receiverSerialized, "_invincibleTime", 0f);
            SetFloat(receiverSerialized, "_gravity", 45f);
            receiverSerialized.ApplyModifiedPropertiesWithoutUndo();

            TrainingDummy training = dummy.GetComponent<TrainingDummy>();
            if (training == null)
            {
                training = dummy.AddComponent<TrainingDummy>();
                changed = true;
            }

            ProjectBootstrap.SetObjectField(training, "_health", health);
            ProjectBootstrap.SetObjectField(training, "_renderer", renderer);

            return changed;
        }

        // ---------------- 结算链 ----------------

        private static bool EnsureSystems()
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            if (systems == null)
            {
                Debug.LogError("[CUpgrade] 找不到 Systems 节点，结算链未安装。");
                return false;
            }

            bool changed = false;

            HitStop hitStop = systems.GetComponent<HitStop>();
            if (hitStop == null)
            {
                hitStop = systems.AddComponent<HitStop>();
                changed = true;
            }

            InkSplashSpawner inkSplash = systems.GetComponent<InkSplashSpawner>();
            if (inkSplash == null)
            {
                inkSplash = systems.AddComponent<InkSplashSpawner>();
                changed = true;
            }

            Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITE_PATH);
            if (inkSplash != null && square != null)
            {
                ProjectBootstrap.SetObjectField(inkSplash, "_sprite", square);
            }

            DamageResolver resolver = systems.GetComponent<DamageResolver>();
            if (resolver == null)
            {
                resolver = systems.AddComponent<DamageResolver>();
                changed = true;
            }

            Camera camera = Camera.main;
            CameraShake shake = camera != null ? camera.GetComponent<CameraShake>() : null;
            ProjectBootstrap.SetObjectField(resolver, "_hitStop", hitStop);
            ProjectBootstrap.SetObjectField(resolver, "_cameraShake", shake);
            ProjectBootstrap.SetObjectField(resolver, "_inkSplash", inkSplash);

            WireDebugPanelSources();

            return changed;
        }

        /// <summary>把主角与木桩两个调试分区注册到面板上（幂等覆盖）。</summary>
        private static void WireDebugPanelSources()
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            if (systems == null)
            {
                return;
            }

            DebugPanel panel = systems.GetComponent<DebugPanel>();
            if (panel == null)
            {
                return;
            }

            System.Collections.Generic.List<Object> sources = new System.Collections.Generic.List<Object>();

            GameObject player = GameObject.Find(PLAYER);
            if (player != null)
            {
                PlayerDebugSource playerSource = player.GetComponent<PlayerDebugSource>();
                if (playerSource != null)
                {
                    sources.Add(playerSource);
                }
            }

            GameObject dummy = GameObject.Find(DUMMY);
            if (dummy != null)
            {
                TrainingDummy dummySource = dummy.GetComponent<TrainingDummy>();
                if (dummySource != null)
                {
                    sources.Add(dummySource);
                }
            }

            ProjectBootstrap.SetObjectArrayField(panel, "_sourceBehaviours", sources.ToArray());
        }

        // ---------------- 玩家战斗 ----------------

        private static bool EnsurePlayerCombat(AttackAssets attacks, Sprite square)
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                Debug.LogError("[CUpgrade] 找不到 Player，战斗组件未安装。");
                return false;
            }

            bool changed = false;

            SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();

            Health health = player.GetComponent<Health>();
            if (health == null)
            {
                health = player.AddComponent<Health>();
                changed = true;
            }

            SerializedObject healthSerialized = new SerializedObject(health);
            SetInt(healthSerialized, "_maxHealth", 100);
            SetFloat(healthSerialized, "_invincibleTime", 0.6f);
            healthSerialized.ApplyModifiedPropertiesWithoutUndo();

            HitFlash flash = player.GetComponent<HitFlash>();
            if (flash == null)
            {
                flash = player.AddComponent<HitFlash>();
                changed = true;
            }

            ProjectBootstrap.SetObjectField(flash, "_renderer", renderer);

            DamageReceiver receiver = player.GetComponent<DamageReceiver>();
            if (receiver == null)
            {
                receiver = player.AddComponent<DamageReceiver>();
                changed = true;
            }

            ProjectBootstrap.SetObjectField(receiver, "_health", health);
            ProjectBootstrap.SetObjectField(receiver, "_flash", flash);
            ProjectBootstrap.SetObjectField(receiver, "_body", body);
            SerializedObject receiverSerialized = new SerializedObject(receiver);
            SetFloat(receiverSerialized, "_invincibleTime", 0.6f);
            receiverSerialized.ApplyModifiedPropertiesWithoutUndo();

            // 判定框挂在角色下，位置由 AttackData 的偏移决定
            Transform hitboxTransform = player.transform.Find(HITBOX);
            GameObject hitboxGo;
            if (hitboxTransform == null)
            {
                hitboxGo = new GameObject(HITBOX);
                hitboxGo.transform.SetParent(player.transform, false);
                hitboxGo.transform.localPosition = Vector3.zero;
                changed = true;
            }
            else
            {
                hitboxGo = hitboxTransform.gameObject;
            }

            Hitbox hitbox = hitboxGo.GetComponent<Hitbox>();
            if (hitbox == null)
            {
                hitbox = hitboxGo.AddComponent<Hitbox>();
                changed = true;
            }

            GameObject systems = GameObject.Find(SYSTEMS);
            DamageResolver resolver = systems != null ? systems.GetComponent<DamageResolver>() : null;
            ProjectBootstrap.SetObjectField(hitbox, "_resolver", resolver);
            int enemyMask = 1 << Mathf.Max(0, LayerMask.NameToLayer(LAYER_ENEMY));
            ProjectBootstrap.SetIntField(hitbox, "_targetMask", enemyMask);

            PlayerInnerPower innerPower = player.GetComponent<PlayerInnerPower>();
            if (innerPower == null)
            {
                innerPower = player.AddComponent<PlayerInnerPower>();
                changed = true;
            }

            PlayerController controller = player.GetComponent<PlayerController>();
            PlayerDebugSource debugSource = player.GetComponent<PlayerDebugSource>();
            PlayerConfig config = controller != null ? controller.Config : null;

            if (config == null)
            {
                config = AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/_Project/Data/Configs/player_config.asset");
            }

            ProjectBootstrap.SetObjectField(innerPower, "_config", config);
            ProjectBootstrap.SetObjectField(innerPower, "_health", health);

            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            if (combat == null)
            {
                combat = player.AddComponent<PlayerCombat>();
                changed = true;
            }

            ProjectBootstrap.SetObjectField(combat, "_input", FindInputReader(systems));
            ProjectBootstrap.SetObjectField(combat, "_hitbox", hitbox);
            ProjectBootstrap.SetObjectField(combat, "_innerPower", innerPower);
            ProjectBootstrap.SetObjectField(combat, "_comboAttack1", attacks.Combo1);
            ProjectBootstrap.SetObjectField(combat, "_comboAttack2", attacks.Combo2);
            ProjectBootstrap.SetObjectField(combat, "_comboAttack3", attacks.Combo3);
            ProjectBootstrap.SetObjectField(combat, "_launchAttack", attacks.Launch);
            ProjectBootstrap.SetObjectField(combat, "_airAttack", attacks.Air);

            if (controller != null)
            {
                ProjectBootstrap.SetObjectField(controller, "_combat", combat);
                ProjectBootstrap.SetObjectField(controller, "_innerPower", innerPower);
            }

            if (debugSource != null)
            {
                ProjectBootstrap.SetObjectField(debugSource, "_health", health);
                ProjectBootstrap.SetObjectField(debugSource, "_innerPower", innerPower);
                ProjectBootstrap.SetObjectField(debugSource, "_combat", combat);
            }

            return changed;
        }

        private static Wuxia.Input.InputReader FindInputReader(GameObject systems)
        {
            if (systems == null)
            {
                return null;
            }

            return systems.GetComponent<Wuxia.Input.InputReader>();
        }

        // ---------------- SerializedObject 小工具 ----------------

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

        private static void SetBool(SerializedObject serialized, string fieldName, bool value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.boolValue = value;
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
    }
}
