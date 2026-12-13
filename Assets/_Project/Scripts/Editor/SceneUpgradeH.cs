using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wuxia.Combat;
using Wuxia.Core.Audio;
using Wuxia.Core.Presentation;
using Wuxia.Enemies;
using Wuxia.Player;
using Wuxia.Skills;

namespace Wuxia.EditorTools
{
    /// <summary>
    /// H 轮场景升级：远景层、玩家剪影、音效总控、景深与排序口径统一。
    /// 幂等：对象与组件只在缺失时创建，颜色/排序每次都按四色板与景深重写。
    /// @trace ART-001, AUDIO-001
    /// </summary>
    public static class SceneUpgradeH
    {
        private const string SCENE_FILE = "Assets/_Project/Scenes/MainGame.unity";
        private const string SYSTEMS = "Systems";
        private const string PLAYER = "Player";
        private const string LEVEL = "Level";
        private const string BACKDROP = "Backdrop";

        public static bool IsApplied()
        {
            GameObject backdrop = GameObject.Find(BACKDROP);
            if (backdrop == null || backdrop.GetComponent<BackdropView>() == null)
            {
                return false;
            }

            GameObject player = GameObject.Find(PLAYER);
            if (player == null || player.GetComponent<SilhouetteSkin>() == null)
            {
                return false;
            }

            GameObject systems = GameObject.Find(SYSTEMS);
            return systems != null && systems.GetComponent<AudioDirector>() != null;
        }

        [MenuItem("Tools/武侠肉鸽/升级基础模块（H 轮）", false, 17)]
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
            Debug.Log("[HUpgrade] 菜单升级完成，实际改动=" + changed);
            SceneValidator.ValidateAndLog();
        }

        public static bool Apply(Scene scene)
        {
            bool changed = false;

            // 前置：G 轮（流程）先补齐
            changed |= SceneUpgradeG.Apply(scene);

            changed |= EnsureBackdrop();
            changed |= EnsurePlayerSkin();
            changed |= EnsureAudio();
            changed |= NormalizeDepth();

            return changed;
        }

        private static bool EnsureBackdrop()
        {
            if (GameObject.Find(BACKDROP) != null)
            {
                return false;
            }

            GameObject backdrop = new GameObject(BACKDROP);
            backdrop.transform.position = Vector3.zero;
            backdrop.AddComponent<BackdropView>();
            Debug.Log("[HUpgrade] 已创建远景层 Backdrop（远山 + 竹影，15% 不透明）。");
            return true;
        }

        private static bool EnsurePlayerSkin()
        {
            GameObject player = GameObject.Find(PLAYER);
            if (player == null)
            {
                return false;
            }

            SilhouetteSkin skin = player.GetComponent<SilhouetteSkin>();
            if (skin != null)
            {
                return false;
            }

            skin = player.AddComponent<SilhouetteSkin>();
            skin.SetKind(SilhouetteKind.Hero);
            Debug.Log("[HUpgrade] 玩家已挂剪影皮肤（Hero）。");
            return true;
        }

        private static bool EnsureAudio()
        {
            GameObject systems = GameObject.Find(SYSTEMS);
            GameObject player = GameObject.Find(PLAYER);
            if (systems == null || player == null)
            {
                return false;
            }

            AudioDirector audio = systems.GetComponent<AudioDirector>();
            bool created = false;
            if (audio == null)
            {
                audio = systems.AddComponent<AudioDirector>();
                created = true;
            }

            SerializedObject serialized = new SerializedObject(audio);
            bool wired = false;
            wired |= SetIfEmpty(serialized, "_player", player.GetComponent<PlayerController>());
            wired |= SetIfEmpty(serialized, "_playerHealth", player.GetComponent<Health>());
            wired |= SetIfEmpty(serialized, "_combat", player.GetComponent<PlayerCombat>());
            wired |= SetIfEmpty(serialized, "_jump", player.GetComponent<PlayerJump>());
            wired |= SetIfEmpty(serialized, "_caster", player.GetComponent<PlayerSkillCaster>());
            wired |= SetIfEmpty(serialized, "_upgrade", systems.GetComponent<UpgradeController>());

            if (wired)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(audio);
            }

            if (created)
            {
                Debug.Log("[HUpgrade] Systems 已挂音效总控（6 个运行时合成音效）。");
            }

            return created || wired;
        }

        /// <summary>景深与排序统一：地形 40%、角色 100%、特效最前。</summary>
        private static bool NormalizeDepth()
        {
            bool changed = false;

            GameObject level = GameObject.Find(LEVEL);
            if (level != null)
            {
                SpriteRenderer[] renderers = level.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer renderer = renderers[i];
                    Color target = ArtPalette.WithDepth(renderer.color, ArtPalette.DEPTH_TERRAIN);
                    if (!SameColor(renderer.color, target) || renderer.sortingOrder != ArtPalette.ORDER_TERRAIN)
                    {
                        renderer.color = target;
                        renderer.sortingOrder = ArtPalette.ORDER_TERRAIN;
                        changed = true;
                    }
                }
            }

            GameObject player = GameObject.Find(PLAYER);
            if (player != null)
            {
                SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    Color target = ArtPalette.WithDepth(renderer.color, ArtPalette.DEPTH_CHARACTER);
                    if (!SameColor(renderer.color, target) || renderer.sortingOrder != ArtPalette.ORDER_CHARACTER)
                    {
                        renderer.color = target;
                        renderer.sortingOrder = ArtPalette.ORDER_CHARACTER;
                        changed = true;
                    }
                }
            }

            Camera camera = Camera.main;
            if (camera != null && !SameColor(camera.backgroundColor, ArtPalette.Paper))
            {
                camera.backgroundColor = ArtPalette.Paper;
                changed = true;
            }

            return changed;
        }

        private static bool SameColor(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f
                && Mathf.Abs(a.b - b.b) < 0.004f && Mathf.Abs(a.a - b.a) < 0.004f;
        }

        private static bool SetIfEmpty(SerializedObject serialized, string field, Object value)
        {
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null || value == null || property.objectReferenceValue != null)
            {
                return false;
            }

            property.objectReferenceValue = value;
            return true;
        }
    }
}
