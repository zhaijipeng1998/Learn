using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Wuxia.Combat;
using Wuxia.Core.Presentation;
using Wuxia.Input;
using Wuxia.Player;
using Wuxia.Skills;
using Wuxia.UI;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// D 轮场景升级：建 6 个主动 + 6 个被动技能资产、给玩家装技能槽/释放器/被动运行时/HUD、
    /// 给 Systems 装技能总表/升级池/升级中枢/三选一面板，并给 Debug 映射补 F2 触发键。
    /// 幂等：组件缺了才加，资产缺了才建（数值每次按 Game.md 覆盖）。
    /// @trace MECH-004, UI-002, UI-003
    /// </summary>
    public static class SceneUpgradeD
    {
        private const string SCENE_PATH = "Assets/_Project/Scenes/MainGame.unity";
        private const string SKILL_DIR = "Assets/_Project/Data/Configs/Skills";
        private const string INPUT_PATH = "Assets/_Project/Data/Configs/game_input.inputactions";
        private const string PLAYER = "Player";
        private const string SYSTEMS = "Systems";
        private const string LAYER_ENEMY = "Enemy";
        private const string DUMMY = "TrainingDummy";

        public static string ScenePath { get { return SCENE_PATH; } }

        public static bool IsApplied()
        {
            GameObject player = GameObject.Find(PLAYER);
            GameObject systems = GameObject.Find(SYSTEMS);
            if (player == null || systems == null)
            {
                return false;
            }

            if (player.GetComponent<PlayerSkillSlots>() == null
                || player.GetComponent<PlayerSkillCaster>() == null
                || player.GetComponent<PlayerPassiveRuntime>() == null
                || player.GetComponent<HudController>() == null)
            {
                return false;
            }

            if (systems.GetComponent<SkillCatalog>() == null
                || systems.GetComponent<UpgradePool>() == null
                || systems.GetComponent<UpgradeController>() == null
                || systems.GetComponent<UpgradePanel>() == null)
            {
                return false;
            }

            return SkillAssetsMatchSpec();
        }

        [MenuItem("Tools/武侠肉鸽/升级基础模块（D 轮）", false, 13)]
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
            Debug.Log("[DUpgrade] 菜单升级完成，实际改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply(Scene scene)
        {
            bool changed = false;

            changed |= SceneUpgradeC.Apply(scene);

            EnsureFolder(SKILL_DIR);
            EnsureDebugAction(InputActionNames.DEBUG_TRIGGER_UPGRADE, "<Keyboard>/f2");

            ActiveSkillData[] actives = EnsureActiveSkills();
            PassiveSkillData[] passives = EnsurePassiveSkills();

            changed |= EnsurePlayer();
            changed |= EnsureSystems(actives, passives);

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

        // ---------------- 输入动作 ----------------

        internal static void EnsureDebugAction(string actionName, string binding)
        {
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(INPUT_PATH);
            if (asset == null)
            {
                Debug.LogWarning("[DUpgrade] 找不到输入资产，F2 触发键未添加。");
                return;
            }

            InputActionMap debugMap = asset.FindActionMap(InputActionNames.DEBUG_MAP, false);
            if (debugMap == null)
            {
                Debug.LogWarning("[DUpgrade] 输入资产缺少 Debug 映射。");
                return;
            }

            if (debugMap.FindAction(actionName, false) != null)
            {
                return;
            }

            debugMap.AddAction(actionName, InputActionType.Button, binding);
            System.IO.File.WriteAllText(INPUT_PATH, asset.ToJson());
            AssetDatabase.ImportAsset(INPUT_PATH, ImportAssetOptions.ForceUpdate);
            Debug.Log("[DUpgrade] 已给 Debug 映射添加 " + actionName + " → " + binding);
        }

        // ---------------- 技能资产 ----------------

        private struct BranchSpec
        {
            public string Id;
            public string Name;
            public string Desc;
            public float Damage;
            public float Range;
            public float Effect;
            public int ExtraHits;
            public int ExtraProjectiles;
            public bool Pierce;
        }

        private static ActiveSkillData[] EnsureActiveSkills()
        {
            ActiveSkillData[] result = new ActiveSkillData[6];

            result[0] = EnsureActive("active_sword_thrust", "剑挑", "突进 3 unit，命中把敌人挑飞 0.5 s。消耗 20 内力。",
                ActiveSkillEffect.SwordThrust, 20f, 18, 3f, 0f, 0f, -1f, 0.18f, 0.2f,
                new Vector2(2.2f, 2f), 0.5f, 0f, 0f, 0f, 0f,
                Branch("a", "破甲", "伤害提高到 27（×1.5）。", 1.5f, 1f, 1f, 0, 0, false),
                Branch("b", "长驱", "突进距离 3 → 5 unit。", 1f, 1.67f, 1f, 0, 0, false));

            result[1] = EnsureActive("active_sword_wave", "剑气", "发出一道剑气，速度 18、射程 9。消耗 25 内力。",
                ActiveSkillEffect.SwordWave, 25f, 20, 0f, 18f, 9f, -1f, 0.1f, 0.2f,
                new Vector2(0.8f, 0.5f), 0f, 0f, 0f, 0f, 0f,
                Branch("a", "三连", "一次发三道剑气（扇形）。", 1f, 1f, 1f, 0, 2, false),
                Branch("b", "贯石", "剑气可穿透多个敌人。", 1f, 1f, 1f, 0, 0, true));

            result[2] = EnsureActive("active_blink_step", "阵步", "瞬移 4 unit 穿人，期间无敌 0.25 s。消耗 15 内力。",
                ActiveSkillEffect.BlinkStep, 15f, 10, 4f, 0f, 0f, -1f, 0.1f, 0.2f,
                new Vector2(0.8f, 0.5f), 0f, 0f, 0.25f, 0f, 0f,
                Branch("a", "斩影", "穿过的敌人受到双倍伤害（×2）。", 2f, 1f, 1f, 0, 0, false),
                Branch("b", "留影", "无敌时间 0.25 → 0.45 s。", 1f, 1f, 1.8f, 0, 0, false));

            result[3] = EnsureActive("active_whirl_slash", "旋斩", "原地旋转 0.8 s，每 0.2 s 一段，共 4 段。消耗 30 内力。",
                ActiveSkillEffect.WhirlSlash, 30f, 12, 0f, 0f, 0f, 1.2f, 0.8f, 0.2f,
                new Vector2(1.2f, 1.2f), 0f, 0f, 0f, 0f, 0f,
                Branch("a", "狂风", "段数 4 → 6 段。", 1f, 1f, 1f, 2, 0, false),
                Branch("b", "重刃", "每段伤害提高到 18（×1.5）。", 1.5f, 1f, 1f, 0, 0, false));

            result[4] = EnsureActive("active_breath", "归元", "站定 1.2 s，回血 25，期间减伤 50%。不耗内力。",
                ActiveSkillEffect.Breath, 0f, 0, 0f, 0f, 0f, -1f, 1.2f, 0.2f,
                new Vector2(1f, 2f), 0f, 0f, 0f, 25f, 0.5f,
                Branch("a", "养气", "回血 25 → 40。", 1f, 1f, 1.6f, 0, 0, false),
                Branch("b", "金刚", "减伤 50% → 70%。", 1f, 1f, 1.4f, 0, 0, false));

            result[5] = EnsureActive("active_falling_blade", "落刃", "跃起后下砸，落地造成范围 2.5 的伤害。消耗 20 内力。",
                ActiveSkillEffect.FallingBlade, 20f, 25, 0f, 0f, 0f, 2.5f, 0.6f, 0.2f,
                new Vector2(2.5f, 2f), 0f, 0f, 0f, 0f, 0f,
                Branch("a", "裂地", "范围 2.5 → 3.5。", 1f, 1.4f, 1f, 0, 0, false),
                Branch("b", "千斤", "伤害提高到 38（×1.5）。", 1.5f, 1f, 1f, 0, 0, false));

            return result;
        }

        private static PassiveSkillData[] EnsurePassiveSkills()
        {
            PassiveSkillData[] result = new PassiveSkillData[6];

            result[0] = EnsurePassive("passive_inner_circulation", "内力周天", "命中回内 +4。",
                PassiveSkillEffect.InnerCirculation, 4f, 0f, "周天运转", "命中回内提升到 +8。", 8f, 0f);

            result[1] = EnsurePassive("passive_iron_shirt", "铁布衫", "受击后 0.8 s 内受伤 −40%。",
                PassiveSkillEffect.IronShirt, 0.4f, 0.8f, "金钟罩", "减伤 −50%，持续 1.2 s。", 0.5f, 1.2f);

            result[2] = EnsurePassive("passive_gale_step", "疾风", "冲刺后 0.5 s 内下一击必暴（×1.8）。",
                PassiveSkillEffect.GaleStep, 1.8f, 0.5f, "疾风骤", "暴击 ×2.2，窗口 0.7 s。", 2.2f, 0.7f);

            result[3] = EnsurePassive("passive_retaliate", "反震", "受击时四周反弹 10 点伤害。",
                PassiveSkillEffect.Retaliate, 10f, 0f, "震山劲", "反弹伤害提升到 18。", 18f, 0f);

            result[4] = EnsurePassive("passive_handy", "顺手", "普攻第三段额外回 5 内力。",
                PassiveSkillEffect.Handy, 5f, 0f, "顺势", "第三段额外回 10 内力。", 10f, 0f);

            result[5] = EnsurePassive("passive_light_body", "轻身", "二段跳 +30%，空中攻击 +20%。",
                PassiveSkillEffect.LightBody, 0.3f, 0.2f, "身轻如燕", "二段跳 +50%，空中攻击 +35%。", 0.5f, 0.35f);

            return result;
        }

        private static BranchSpec Branch(string id, string name, string desc, float damage, float range, float effect,
            int extraHits, int extraProjectiles, bool pierce)
        {
            BranchSpec spec = new BranchSpec();
            spec.Id = id;
            spec.Name = name;
            spec.Desc = desc;
            spec.Damage = damage;
            spec.Range = range;
            spec.Effect = effect;
            spec.ExtraHits = extraHits;
            spec.ExtraProjectiles = extraProjectiles;
            spec.Pierce = pierce;
            return spec;
        }

        private static ActiveSkillData EnsureActive(string fileName, string displayName, string description,
            ActiveSkillEffect effect, float cost, int damage, float distance, float speed, float range,
            float radius, float duration, float interval, Vector2 hitboxSize,
            float launchTime, float knockback, float invincible, float heal, float damageReduction,
            BranchSpec branchA, BranchSpec branchB)
        {
            string path = SKILL_DIR + "/" + fileName + ".asset";
            ActiveSkillData data = AssetDatabase.LoadAssetAtPath<ActiveSkillData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ActiveSkillData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject serialized = new SerializedObject(data);
            SetString(serialized, "_skillId", fileName);
            SetString(serialized, "_displayName", displayName);
            SetString(serialized, "_description", description);
            SetEnum(serialized, "_effect", (int)effect);
            SetFloat(serialized, "_innerPowerCost", cost);
            SetInt(serialized, "_damage", damage);
            SetFloat(serialized, "_distance", distance);
            SetFloat(serialized, "_speed", speed);
            SetFloat(serialized, "_range", range);
            SetFloat(serialized, "_duration", duration);
            SetFloat(serialized, "_interval", interval);
            // 半径传负值表示「这个技能不用半径」，写 1 避免 OnValidate 报警
            SetFloat(serialized, "_radius", radius < 0f ? 1f : radius);
            SetVector2(serialized, "_hitboxSize", hitboxSize);
            SetFloat(serialized, "_launchTime", launchTime);
            SetFloat(serialized, "_knockback", knockback);
            SetFloat(serialized, "_invincibleTime", invincible);
            SetFloat(serialized, "_heal", heal);
            SetFloat(serialized, "_damageReduction", damageReduction);

            SerializedProperty branches = serialized.FindProperty("_branches");
            if (branches != null)
            {
                branches.arraySize = 2;
                ApplyBranch(branches.GetArrayElementAtIndex(0), branchA);
                ApplyBranch(branches.GetArrayElementAtIndex(1), branchB);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static void ApplyBranch(SerializedProperty property, BranchSpec spec)
        {
            property.FindPropertyRelative("_branchId").stringValue = spec.Id;
            property.FindPropertyRelative("_name").stringValue = spec.Name;
            property.FindPropertyRelative("_description").stringValue = spec.Desc;
            property.FindPropertyRelative("_damageMultiplier").floatValue = spec.Damage;
            property.FindPropertyRelative("_rangeMultiplier").floatValue = spec.Range;
            property.FindPropertyRelative("_effectMultiplier").floatValue = spec.Effect;
            property.FindPropertyRelative("_costMultiplier").floatValue = 1f;
            property.FindPropertyRelative("_extraHits").intValue = spec.ExtraHits;
            property.FindPropertyRelative("_extraProjectiles").intValue = spec.ExtraProjectiles;
            property.FindPropertyRelative("_pierce").boolValue = spec.Pierce;
        }

        private static PassiveSkillData EnsurePassive(string fileName, string displayName, string description,
            PassiveSkillEffect effect, float primary, float secondary,
            string tierName, string tierDescription, float tierPrimary, float tierSecondary)
        {
            string path = SKILL_DIR + "/" + fileName + ".asset";
            PassiveSkillData data = AssetDatabase.LoadAssetAtPath<PassiveSkillData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<PassiveSkillData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject serialized = new SerializedObject(data);
            SetString(serialized, "_skillId", fileName);
            SetString(serialized, "_displayName", displayName);
            SetString(serialized, "_description", description);
            SetEnum(serialized, "_effect", (int)effect);
            SetFloat(serialized, "_primaryValue", primary);
            SetFloat(serialized, "_secondaryValue", secondary);
            SetString(serialized, "_tierName", tierName);
            SetString(serialized, "_tierDescription", tierDescription);
            SetFloat(serialized, "_tierPrimaryValue", tierPrimary);
            SetFloat(serialized, "_tierSecondaryValue", tierSecondary);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }

        private static bool SkillAssetsMatchSpec()
        {
            ActiveSkillData thrust = AssetDatabase.LoadAssetAtPath<ActiveSkillData>(SKILL_DIR + "/active_sword_thrust.asset");
            ActiveSkillData wave = AssetDatabase.LoadAssetAtPath<ActiveSkillData>(SKILL_DIR + "/active_sword_wave.asset");
            PassiveSkillData inner = AssetDatabase.LoadAssetAtPath<PassiveSkillData>(SKILL_DIR + "/passive_inner_circulation.asset");

            if (thrust == null || wave == null || inner == null)
            {
                return false;
            }

            return thrust.Damage == 18 && Mathf.Abs(thrust.InnerPowerCost - 20f) < 0.01f
                && wave.Damage == 20 && Mathf.Abs(wave.InnerPowerCost - 25f) < 0.01f
                && Mathf.Abs(inner.PrimaryValue - 4f) < 0.01f;
        }

        // ---------------- 玩家侧 ----------------

        private static bool EnsurePlayer()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                Debug.LogError("[DUpgrade] 找不到 Player。");
                return false;
            }

            bool changed = false;

            PlayerSkillSlots slots = player.GetComponent<PlayerSkillSlots>();
            if (slots == null)
            {
                slots = player.AddComponent<PlayerSkillSlots>();
                changed = true;
            }

            PlayerPassiveRuntime passivesRuntime = player.GetComponent<PlayerPassiveRuntime>();
            if (passivesRuntime == null)
            {
                passivesRuntime = player.AddComponent<PlayerPassiveRuntime>();
                changed = true;
            }

            PlayerSkillCaster caster = player.GetComponent<PlayerSkillCaster>();
            if (caster == null)
            {
                caster = player.AddComponent<PlayerSkillCaster>();
                changed = true;
            }

            HudController hud = player.GetComponent<HudController>();
            if (hud == null)
            {
                hud = player.AddComponent<HudController>();
                changed = true;
            }

            PlayerController controller = player.GetComponent<PlayerController>();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerInnerPower innerPower = player.GetComponent<PlayerInnerPower>();
            Health health = player.GetComponent<Health>();
            Hitbox hitbox = player.GetComponentInChildren<Hitbox>();

            GameObject systemsGo = GameObject.Find(SYSTEMS);
            DamageResolver resolver = systemsGo != null ? systemsGo.GetComponent<DamageResolver>() : null;
            Camera camera = Camera.main;
            CameraShake shake = camera != null ? camera.GetComponent<CameraShake>() : null;
            int enemyMask = 1 << Mathf.Max(0, LayerMask.NameToLayer(LAYER_ENEMY));

            ProjectBootstrap.SetObjectField(passivesRuntime, "_slots", slots);
            ProjectBootstrap.SetObjectField(passivesRuntime, "_controller", controller);
            ProjectBootstrap.SetObjectField(passivesRuntime, "_resolver", resolver);
            ProjectBootstrap.SetIntField(passivesRuntime, "_targetMask", enemyMask);

            ProjectBootstrap.SetObjectField(caster, "_controller", controller);
            ProjectBootstrap.SetObjectField(caster, "_motor", motor);
            ProjectBootstrap.SetObjectField(caster, "_slots", slots);
            ProjectBootstrap.SetObjectField(caster, "_innerPower", innerPower);
            ProjectBootstrap.SetObjectField(caster, "_passives", passivesRuntime);
            ProjectBootstrap.SetObjectField(caster, "_health", health);
            ProjectBootstrap.SetObjectField(caster, "_hitbox", hitbox);
            ProjectBootstrap.SetObjectField(caster, "_resolver", resolver);
            ProjectBootstrap.SetObjectField(caster, "_cameraShake", shake);
            ProjectBootstrap.SetIntField(caster, "_targetMask", enemyMask);

            InputReader reader = systemsGo != null ? systemsGo.GetComponent<InputReader>() : null;
            ProjectBootstrap.SetObjectField(caster, "_input", reader);

            if (controller != null)
            {
                ProjectBootstrap.SetObjectField(controller, "_skillCaster", caster);
            }

            ProjectBootstrap.SetObjectField(hud, "_controller", controller);
            ProjectBootstrap.SetObjectField(hud, "_health", health);
            ProjectBootstrap.SetObjectField(hud, "_innerPower", innerPower);
            ProjectBootstrap.SetObjectField(hud, "_slots", slots);

            return changed;
        }

        // ---------------- 系统侧 ----------------

        private static bool EnsureSystems(ActiveSkillData[] actives, PassiveSkillData[] passives)
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            if (systems == null)
            {
                Debug.LogError("[DUpgrade] 找不到 Systems。");
                return false;
            }

            bool changed = false;

            SkillCatalog catalog = systems.GetComponent<SkillCatalog>();
            if (catalog == null)
            {
                catalog = systems.AddComponent<SkillCatalog>();
                changed = true;
            }

            ProjectBootstrap.SetObjectArrayField(catalog, "_activeSkills", actives);
            ProjectBootstrap.SetObjectArrayField(catalog, "_passiveSkills", passives);

            UpgradePool pool = systems.GetComponent<UpgradePool>();
            if (pool == null)
            {
                pool = systems.AddComponent<UpgradePool>();
                changed = true;
            }

            UpgradePanel panel = systems.GetComponent<UpgradePanel>();
            if (panel == null)
            {
                panel = systems.AddComponent<UpgradePanel>();
                changed = true;
            }

            UpgradeController upgradeController = systems.GetComponent<UpgradeController>();
            if (upgradeController == null)
            {
                upgradeController = systems.AddComponent<UpgradeController>();
                changed = true;
            }

            GameObject player = GameObject.Find(PLAYER);
            PlayerSkillSlots slots = player != null ? player.GetComponent<PlayerSkillSlots>() : null;
            InputReader reader = systems.GetComponent<InputReader>();

            ProjectBootstrap.SetObjectField(pool, "_catalog", catalog);
            ProjectBootstrap.SetObjectField(pool, "_slots", slots);

            ProjectBootstrap.SetObjectField(upgradeController, "_input", reader);
            ProjectBootstrap.SetObjectField(upgradeController, "_pool", pool);
            ProjectBootstrap.SetObjectField(upgradeController, "_panel", panel);
            ProjectBootstrap.SetObjectField(upgradeController, "_slots", slots);

            return changed;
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

        private static void SetFloat(SerializedObject serialized, string fieldName, float value)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property != null)
            {
                property.floatValue = value;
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
    }
}
