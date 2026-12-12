using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Wuxia.Combat;
using Wuxia.Input;
using Wuxia.Player;
using Wuxia.Run;
using Wuxia.Skills;
using Wuxia.Waves;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// G 轮场景升级：给 Systems 挂流程中枢与流程界面并接线，注册 ESC 暂停键。
    /// 幂等：组件只在缺失时添加，引用只在为空时填。
    /// @trace MECH-008, UI-004
    /// </summary>
    public static class SceneUpgradeG
    {
        private const string SCENE_FILE = "Assets/_Project/Scenes/MainGame.unity";
        private const string INPUT_PATH = "Assets/_Project/Data/Configs/game_input.inputactions";
        private const string SYSTEMS = "Systems";
        private const string PLAYER = "Player";

        public static bool IsApplied()
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            if (systems == null)
            {
                return false;
            }

            GameRunManager run = systems.GetComponent<GameRunManager>();
            GameFlowUI ui = systems.GetComponent<GameFlowUI>();
            if (run == null || ui == null)
            {
                return false;
            }

            InputActionAsset input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(INPUT_PATH);
            InputActionMap debugMap = input != null ? input.FindActionMap(InputActionNames.DEBUG_MAP, false) : null;
            if (debugMap == null || debugMap.FindAction(InputActionNames.PAUSE, false) == null)
            {
                return false;
            }

            SerializedObject serialized = new SerializedObject(run);
            return Wired(serialized, "_player") && Wired(serialized, "_waves")
                && Wired(serialized, "_ui") && Wired(serialized, "_input")
                && Wired(serialized, "_slots") && Wired(serialized, "_catalog");
        }

        [MenuItem("Tools/武侠肉鸽/升级基础模块（G 轮）", false, 16)]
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
            Debug.Log("[GUpgrade] 菜单升级完成，实际改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply(Scene scene)
        {
            bool changed = false;

            // 前置：F 轮（BOSS / 关卡 BOSS 接线 / F4）先补齐
            changed |= SceneUpgradeF.Apply(scene);

            SceneUpgradeD.EnsureDebugAction(InputActionNames.PAUSE, "<Keyboard>/escape");

            changed |= EnsureSystems();
            return changed;
        }

        private static bool EnsureSystems()
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            GameObject playerGo = GameObject.Find(PLAYER);
            if (systems == null || playerGo == null)
            {
                Debug.LogWarning("[GUpgrade] 找不到 Systems 或 Player，流程中枢未装配。");
                return false;
            }

            bool changed = false;

            GameFlowUI ui = systems.GetComponent<GameFlowUI>();
            if (ui == null)
            {
                ui = systems.AddComponent<GameFlowUI>();
                changed = true;
            }

            GameRunManager run = systems.GetComponent<GameRunManager>();
            if (run == null)
            {
                run = systems.AddComponent<GameRunManager>();
                changed = true;
            }

            PlayerController controller = playerGo.GetComponent<PlayerController>();
            SerializedObject serialized = new SerializedObject(run);

            changed |= SetIfEmpty(serialized, "_player", controller);
            changed |= SetIfEmpty(serialized, "_playerHealth", playerGo.GetComponent<Health>());
            changed |= SetIfEmpty(serialized, "_innerPower", playerGo.GetComponent<PlayerInnerPower>());
            changed |= SetIfEmpty(serialized, "_slots", playerGo.GetComponent<PlayerSkillSlots>());
            changed |= SetIfEmpty(serialized, "_catalog", systems.GetComponent<SkillCatalog>());
            changed |= SetIfEmpty(serialized, "_waves", systems.GetComponent<WaveController>());
            changed |= SetIfEmpty(serialized, "_upgrade", systems.GetComponent<UpgradeController>());
            changed |= SetIfEmpty(serialized, "_ui", ui);
            changed |= SetIfEmpty(serialized, "_input", systems.GetComponent<InputReader>());

            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(run);
            }
            else
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return changed;
        }

        private static bool SetIfEmpty(SerializedObject serialized, string field, Object value)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null || value == null)
            {
                return false;
            }

            if (property.objectReferenceValue != null)
            {
                return false;
            }

            property.objectReferenceValue = value;
            return true;
        }

        private static bool Wired(SerializedObject serialized, string field)
        {
            SerializedProperty property = serialized.FindProperty(field);
            return property != null && property.objectReferenceValue != null;
        }
    }
}
