using UnityEditor;
using UnityEngine;

namespace Wuxia.Editor
{
    /// <summary>
    /// 修正导入口径，解决「整张图铺进去 / 尺寸偏大 / 脚不落地」：
    /// 单张立绘按 alpha 实际内容裁紧，PPU 取内容高度 → 角色恰好 1 unit 高、脚落在图底；
    /// 图集每格 PPU 取格高 → 每帧 1 unit 高，再由实体 localScale 放大到实际体型；
    /// pivot 统一居中，实体坐标本来就代表中心，居中才与碰撞体上下对齐。
    /// @trace ART-004
    /// </summary>
    public static class ArtSpriteFixup
    {
        private static readonly Vector2 CENTER_PIVOT = new Vector2(0.5f, 0.5f);

        [MenuItem("Wuxia/Art/修正导入口径（裁紧 + 1unit 高）", false, 20)]
        public static void ApplyFromMenu()
        {
            Apply();
            ArtAnimationClipBuilder.BuildPlayerClips();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArtFixup] 导入口径修正 + 动画重建完成");
        }

        public static void Apply()
        {
            if (ArtManifestProvider.Load() == null)
            {
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtManifestProvider.ART_ROOT });
            int fixedCount = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.IndexOf("/frames/", System.StringComparison.Ordinal) >= 0)
                {
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                ArtAnim anim = ArtManifestProvider.FindAnimByAtlas(path);
                if (anim != null)
                {
                    FixAtlas(importer, anim);
                    fixedCount++;
                }
                else if (importer.spriteImportMode == SpriteImportMode.Single)
                {
                    if (FixSingle(importer, path))
                    {
                        fixedCount++;
                    }
                }
            }

            Debug.Log("[ArtFixup] 修正 " + fixedCount + " 张贴图");
        }

        private static void FixAtlas(TextureImporter importer, ArtAnim anim)
        {
            float cellH = Mathf.Max(1f, anim.cellSize[1]);
            int cellW = anim.cellSize[0];
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = cellH;

            string baseName = System.IO.Path.GetFileNameWithoutExtension(importer.assetPath);
            SpriteMetaData[] metas = new SpriteMetaData[anim.columns * anim.rows];
            int index = 0;

            for (int row = 0; row < anim.rows; row++)
            {
                for (int col = 0; col < anim.columns; col++)
                {
                    SpriteMetaData meta = new SpriteMetaData();
                    meta.name = baseName + "_" + index.ToString("00");
                    meta.rect = new Rect(col * cellW, (anim.rows - 1 - row) * cellH, cellW, cellH);
                    meta.alignment = (int)SpriteAlignment.Custom;
                    meta.pivot = CENTER_PIVOT;
                    meta.border = Vector4.zero;
                    metas[index] = meta;
                    index++;
                }
            }

            importer.spritesheet = metas;
            importer.SaveAndReimport();
        }

        /// <summary>纸白抠图：源图没有 alpha 时，把接近纸白的像素变透明并写回工程副本。</summary>
        private static void KeyOutPaper(TextureImporter importer, string path)
        {
            // 注意：不能靠 importer.DoesSourceTextureHaveAlpha() 判断——
            // Sprite 类型导入时它总返回 true，会把 RGB 源图误判成「已有 alpha」而跳过抠图。
            bool readable = importer.isReadable;
            importer.isReadable = true;
            importer.SaveAndReimport();

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                importer.isReadable = readable;
                importer.SaveAndReimport();
                return;
            }

            Color32[] pixels = texture.GetPixels32();
            int keyed = 0;

            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                // 纸白 #F2EDE3 与纯白都算背景；阈值放宽一点，压掉描边外的灰晕
                bool isPaper = (c.r > 232 && c.g > 227 && c.b > 217)
                    || (c.r > 205 && c.g > 205 && c.b > 205 && c.r - c.b < 22);

                if (isPaper)
                {
                    c.a = 0;
                    pixels[i] = c;
                    keyed++;
                }
            }

            if (keyed < pixels.Length / 10)
            {
                // 透明像素太少，说明这张图本来就是实心或有自带 alpha，不做处理
                importer.isReadable = readable;
                importer.SaveAndReimport();
                Debug.Log("[ArtFixup] 跳过抠图（透明像素过少）：" + System.IO.Path.GetFileName(path));
                return;
            }

            // 源纹理是 RGB24，直接 EncodeToPNG 不会写 alpha 通道；
            // 必须新建 RGBA32 纹理再编码，透明才不会丢。
            Texture2D rgba = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            rgba.SetPixels32(pixels);
            rgba.Apply(false, false);
            byte[] png = rgba.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(rgba);
            System.IO.File.WriteAllBytes(path, png);

            importer.isReadable = readable;
            importer.SaveAndReimport();
            Debug.Log("[ArtFixup] 抠图 " + System.IO.Path.GetFileName(path) + "，透明化像素 " + keyed);
        }

        private static bool FixSingle(TextureImporter importer, string path)
        {
            // 单张图不能改 spriteRect（TextureImporterSettings 没有该字段），
            // 改用等价口径：PPU = 整张图高度 → 贴图整体恰好 1 unit 高，
            // 再由实体 localScale 放大到实际体型；pivot 居中，脚底才会落在碰撞体底边。
            KeyOutPaper(importer, path);

            KeyOutPaper(importer, path);

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                return false;
            }

            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Mathf.Max(1, texture.height);

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = CENTER_PIVOT;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
            return true;
        }
    }
}
