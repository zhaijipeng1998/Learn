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

                // 骨骼分层切片：必须保持同画布、同 PPU、轴心居中，
                // 一旦被抠图/裁紧就会与其它层错位，直接跳过。
                if (path.IndexOf("/rig/", System.StringComparison.Ordinal) >= 0)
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
            int cellW = anim.cellSize[0];
            float cellH = Mathf.Max(1f, anim.cellSize[1]);

            // 每格里有留白，直接按格高定 PPU 会把人物缩小（显瘦）。
            // 先量整张图的实际内容高度，用它当 PPU，让人物接近 1 unit。
            float contentH = MeasureContentHeight(importer.assetPath);
            if (contentH > 1f)
            {
                cellH = contentH;
            }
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

            LiftIfSilhouette(importer, path: importer.assetPath);
        }

        /// <summary>
        /// 动画图集若是「纯黑剪影」（RGB 最大值很低），整体提亮成可辨识的墨灰：
        /// 否则在暗背景上就是一团黑，玩家看不到任何形体。
        /// </summary>
        private static void LiftIfSilhouette(TextureImporter importer, string path)
        {
            bool readable = importer.isReadable;
            if (!readable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                importer.isReadable = readable;
                importer.SaveAndReimport();
                return;
            }

            Color32[] pixels = texture.GetPixels32();
            int maxRgb = 0;
            int opaque = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a > 128)
                {
                    opaque++;
                    int v = Mathf.Max(pixels[i].r, Mathf.Max(pixels[i].g, pixels[i].b));
                    if (v > maxRgb) { maxRgb = v; }
                }
            }

            if (opaque == 0 || maxRgb > 60)
            {
                importer.isReadable = readable;
                importer.SaveAndReimport();
                return;
            }

            // 剪影提亮：保留相对明暗，整体抬到 70~140 的墨灰区间
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a <= 8)
                {
                    continue;
                }

                Color32 c = pixels[i];
                c.r = (byte)Mathf.Clamp(70 + c.r * 2, 0, 255);
                c.g = (byte)Mathf.Clamp(70 + c.g * 2, 0, 255);
                c.b = (byte)Mathf.Clamp(68 + c.b * 2, 0, 255);
                pixels[i] = c;
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            byte[] png = texture.EncodeToPNG();
            System.IO.File.WriteAllBytes(path, png);

            importer.isReadable = readable;
            importer.SaveAndReimport();
            Debug.Log("[ArtFixup] 剪影提亮 " + System.IO.Path.GetFileName(path) + "（原最大亮度 " + maxRgb + "）");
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
            int w = texture.width;
            int h = texture.height;
            int keyed = 0;

            // 只从四边向内泛洪：与边框连通的纸白才算背景。
            // 直接按亮度阈值会把人物身上的浅色一起吃掉，表现就是「只剩墨线、黑糊糊、还偏瘦」。
            bool[] visited = new bool[pixels.Length];
            int[] stack = new int[pixels.Length];
            int top = 0;

            for (int x = 0; x < w; x++)
            {
                PushIfPaper(pixels, visited, stack, ref top, x, 0, w);
                PushIfPaper(pixels, visited, stack, ref top, x, h - 1, w);
            }

            for (int y = 0; y < h; y++)
            {
                PushIfPaper(pixels, visited, stack, ref top, 0, y, w);
                PushIfPaper(pixels, visited, stack, ref top, w - 1, y, w);
            }

            while (top > 0)
            {
                top--;
                int index = stack[top];
                Color32 c = pixels[index];
                c.a = 0;
                pixels[index] = c;
                keyed++;

                int px = index % w;
                int py = index / w;

                if (px > 0) { PushIfPaper(pixels, visited, stack, ref top, px - 1, py, w); }
                if (px < w - 1) { PushIfPaper(pixels, visited, stack, ref top, px + 1, py, w); }
                if (py > 0) { PushIfPaper(pixels, visited, stack, ref top, px, py - 1, w); }
                if (py < h - 1) { PushIfPaper(pixels, visited, stack, ref top, px, py + 1, w); }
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
            // 同时按内容裁紧：人物占满画幅，缩放后不会被空白边「压瘦」。
            int minX = texture.width, minY = texture.height, maxX = -1, maxY = -1;
            for (int y = 0; y < texture.height; y++)
            {
                int rowOffset = y * texture.width;
                for (int x = 0; x < texture.width; x++)
                {
                    if (pixels[rowOffset + x].a > 8)
                    {
                        if (x < minX) { minX = x; }
                        if (x > maxX) { maxX = x; }
                        if (y < minY) { minY = y; }
                        if (y > maxY) { maxY = y; }
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                importer.isReadable = readable;
                importer.SaveAndReimport();
                return;
            }

            int pad = 2;
            int cropX = Mathf.Max(0, minX - pad);
            int cropY = Mathf.Max(0, minY - pad);
            int cropW = Mathf.Min(texture.width - cropX, maxX - minX + 1 + pad * 2);
            int cropH = Mathf.Min(texture.height - cropY, maxY - minY + 1 + pad * 2);

            Color32[] cropped = new Color32[cropW * cropH];
            for (int y = 0; y < cropH; y++)
            {
                for (int x = 0; x < cropW; x++)
                {
                    cropped[y * cropW + x] = pixels[(cropY + y) * texture.width + (cropX + x)];
                }
            }

            Texture2D rgba = new Texture2D(cropW, cropH, TextureFormat.RGBA32, false);
            rgba.SetPixels32(cropped);
            rgba.Apply(false, false);
            byte[] png = rgba.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(rgba);
            System.IO.File.WriteAllBytes(path, png);

            importer.isReadable = readable;
            importer.SaveAndReimport();

            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Mathf.Max(1, cropH);
            importer.SaveAndReimport();
            Debug.Log("[ArtFixup] 抠图+裁紧 " + System.IO.Path.GetFileName(path)
                + "（透明像素 " + keyed + "，画幅 " + cropW + "x" + cropH + "）");
        }

        /// <summary>量一张图里不透明内容的像素高度（用于确定「人物 = 1 unit」的 PPU）。</summary>
        private static float MeasureContentHeight(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return 0f;
            }

            bool readable = importer.isReadable;
            if (!readable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            float height = 0f;

            if (texture != null)
            {
                Color32[] pixels = texture.GetPixels32();
                int minY = texture.height;
                int maxY = -1;
                for (int y = 0; y < texture.height; y++)
                {
                    int rowOffset = y * texture.width;
                    for (int x = 0; x < texture.width; x++)
                    {
                        if (pixels[rowOffset + x].a > 8)
                        {
                            if (y < minY) { minY = y; }
                            if (y > maxY) { maxY = y; }
                        }
                    }
                }

                if (maxY >= minY)
                {
                    height = maxY - minY + 1;
                }
            }

            importer.isReadable = readable;
            importer.SaveAndReimport();
            return height;
        }

        /// <summary>纸白判定：只认接近 #F2EDE3 与纯白，不用大范围浅灰，避免吃掉人物浅色。</summary>
        private static bool IsPaper(Color32 c)
        {
            int paper = Mathf.Abs(c.r - 242) + Mathf.Abs(c.g - 237) + Mathf.Abs(c.b - 227);
            bool pureWhite = c.r >= 248 && c.g >= 248 && c.b >= 248;
            return paper <= 24 || pureWhite;
        }

        private static void PushIfPaper(Color32[] pixels, bool[] visited, int[] stack, ref int top, int x, int y, int w)
        {
            int index = y * w + x;
            if (index < 0 || index >= pixels.Length || visited[index])
            {
                return;
            }

            visited[index] = true;
            if (!IsPaper(pixels[index]))
            {
                return;
            }

            stack[top] = index;
            top++;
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
