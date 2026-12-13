using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Wuxia.Editor
{
    /// <summary>
    /// 从切好的图集批量生成 AnimationClip。
    /// 帧率取清单里的 fps，循环标记取清单里的 loop，
    /// 手感和数值无关的参数一律不给美术留手改的口子。
    /// </summary>
    public static class ArtAnimationClipBuilder
    {
        private const string CLIP_DIR = "Assets/Resources/Art/Generated/Clips";
        private const string FX_CLIP_DIR = "Assets/Resources/Art/Generated/Clips/Fx";

        [MenuItem("Wuxia/Art/Build Player Animation Clips")]
        public static void BuildPlayerClips()
        {
            ArtManifest manifest = ArtManifestProvider.Load();
            if (manifest == null)
            {
                Debug.LogError("[Art] 找不到 Assets/Art/manifest.json");
                return;
            }

            EnsureFolder(CLIP_DIR);
            EnsureFolder(FX_CLIP_DIR);

            List<ArtAnim> anims = manifest.characters.player.anims;
            for (int i = 0; i < anims.Count; i++)
            {
                BuildOne(anims[i], CLIP_DIR);
            }

            List<ArtAnim> projectiles = manifest.characters.player.projectiles;
            for (int i = 0; i < projectiles.Count; i++)
            {
                BuildOne(projectiles[i], FX_CLIP_DIR);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Art] 动画片段生成完成");
        }

        private static void BuildOne(ArtAnim anim, string clipDir)
        {
            string atlasPath = ArtManifestProvider.ART_ROOT + anim.atlas;
            Sprite[] sprites = LoadSlices(atlasPath);
            if (sprites == null || sprites.Length < anim.frameCount)
            {
                Debug.LogError("[Art] 图集切图数量不足：" + atlasPath);
                return;
            }

            AnimationClip clip = new AnimationClip();
            clip.name = anim.clip;
            // 必须是 legacy：运行时的 Animation 组件只播 legacy 片段，
            // 否则叠上去的换图曲线不会生效（表现就是「人物没有动作」）。
            clip.legacy = true;
            clip.frameRate = anim.fps;

            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(
                string.Empty, typeof(SpriteRenderer), "m_Sprite");

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[anim.frameCount];
            for (int f = 0; f < anim.frameCount; f++)
            {
                keys[f] = new ObjectReferenceKeyframe();
                keys[f].time = f / (float)anim.fps;
                keys[f].value = sprites[f];
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = new AnimationClipSettings();
            settings.loopTime = anim.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string path = clipDir + "/" + anim.clip + ".anim";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            Debug.Log("[Art] 生成 " + path + "（" + anim.frameCount + " 帧 / " + anim.fps + " fps / 循环 " + anim.loop + "）");
        }

        private static Sprite[] LoadSlices(string atlasPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetRepresentationsAtPath(atlasPath);
            List<Sprite> sprites = new List<Sprite>();
            for (int i = 0; i < assets.Length; i++)
            {
                Sprite sprite = assets[i] as Sprite;
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }

            // 按名字里的序号排序，避免依赖资源序列化顺序。
            sprites.Sort(CompareByName);
            return sprites.ToArray();
        }

        private static int CompareByName(Sprite a, Sprite b)
        {
            return string.CompareOrdinal(a.name, b.name);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
