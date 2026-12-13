using System;
using UnityEditor;
using UnityEngine;

namespace Wuxia.Editor
{
    /// <summary>
    /// 贴图导入的唯一入口：所有参数来自 manifest.json，不在资源上手动调。
    /// 这样换一批美术只要重出清单，不用逐个点 Inspector。
    /// </summary>
    public class ArtSpritePostprocessor : AssetPostprocessor
    {
        private const string FRAMES_SEGMENT = "/frames/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtManifestProvider.ART_ROOT, StringComparison.Ordinal))
            {
                return;
            }

            // frames/ 是逐帧原图，只作对照用，不进引擎，这里直接跳过。
            if (assetPath.IndexOf(FRAMES_SEGMENT, StringComparison.Ordinal) >= 0)
            {
                return;
            }

            ArtManifest manifest = ArtManifestProvider.Load();
            if (manifest == null)
            {
                return;
            }

            TextureImporter importer = assetImporter as TextureImporter;
            if (importer == null)
            {
                return;
            }

            ApplyCommon(importer, manifest);

            ArtAnim anim = ArtManifestProvider.FindAnimByAtlas(assetPath);
            if (anim != null)
            {
                ApplyAtlas(importer, manifest, anim);
                return;
            }

            ApplyPortrait(importer);
        }

        private void ApplyCommon(TextureImporter importer, ArtManifest manifest)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.maxTextureSize = manifest.sprite.maxTextureSize;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
        }

        private void ApplyAtlas(TextureImporter importer, ArtManifest manifest, ArtAnim anim)
        {
            importer.spriteImportMode = SpriteImportMode.Multiple;

            int cellW = anim.cellSize[0];
            int cellH = anim.cellSize[1];
            // 每格恰好 1 unit 高：由实体 localScale 放大到实际体型，
            // 否则「清单 PPU + 实体缩放」会双重放大（人物偏大）。
            importer.spritePixelsPerUnit = Mathf.Max(1f, cellH);
            // 实体坐标代表中心，pivot 必须居中，脚底才会与碰撞体底边对齐。
            float pivotX = 0.5f;
            float pivotY = 0.5f;
            string baseName = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            SpriteMetaData[] metas = new SpriteMetaData[anim.columns * anim.rows];
            int index = 0;
            for (int row = 0; row < anim.rows; row++)
            {
                for (int col = 0; col < anim.columns; col++)
                {
                    SpriteMetaData meta = new SpriteMetaData();
                    meta.name = baseName + "_" + index.ToString("00");
                    // Unity 的 sprite rect 原点在左下，行号需要上下翻转。
                    int y = (anim.rows - 1 - row) * cellH;
                    meta.rect = new Rect(col * cellW, y, cellW, cellH);
                    meta.alignment = (int)SpriteAlignment.Custom;
                    meta.pivot = new Vector2(pivotX, pivotY);
                    meta.border = Vector4.zero;
                    metas[index] = meta;
                    index++;
                }
            }

            importer.spritesheet = metas;
        }

        private void ApplyPortrait(TextureImporter importer)
        {
            // PPU 由 ArtSpriteFixup 统一成「整图 1 unit 高」，这里不再覆盖清单值，
            // 否则每次导入都会把口径改回去，导致人物被放大。
            importer.spriteImportMode = SpriteImportMode.Single;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
