using UnityEngine;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 全项目唯一的四色板与景深口径（Game.md 五节：纸白 / 墨灰 / 墨黑 / 朱红，不许第五色）。
    /// 景深按「背景 15% / 地形 40% / 角色 100%」翻译成 alpha 与排序区间。
    /// @trace ART-001
    /// </summary>
    public static class ArtPalette
    {
        public const byte PAPER_R = 0xF2, PAPER_G = 0xED, PAPER_B = 0xE3;
        public const byte GRAY_R = 0x4A, GRAY_G = 0x4A, GRAY_B = 0x48;
        public const byte INK_R = 0x1A, INK_G = 0x1A, INK_B = 0x18;
        public const byte RED_R = 0xC8, RED_G = 0x32, RED_B = 0x2B;

        public static Color Paper { get { return new Color32(PAPER_R, PAPER_G, PAPER_B, 0xFF); } }
        public static Color Gray { get { return new Color32(GRAY_R, GRAY_G, GRAY_B, 0xFF); } }
        public static Color Ink { get { return new Color32(INK_R, INK_G, INK_B, 0xFF); } }
        public static Color Vermilion { get { return new Color32(RED_R, RED_G, RED_B, 0xFF); } }

        /// <summary>景深：背景 15% / 地形 40% / 角色 100%。</summary>
        public const float DEPTH_BACKGROUND = 0.15f;
        public const float DEPTH_TERRAIN = 0.40f;
        public const float DEPTH_CHARACTER = 1f;
        public const float DEPTH_EFFECT = 1f;

        // 排序区间：越靠「前」数字越大。用区间而不是 Unity 的 Sorting Layer，
        // 避免为了加层去改 TagManager（会牵动所有现有渲染器）。
        public const int ORDER_BACKGROUND = 0;
        public const int ORDER_TERRAIN = 10;
        public const int ORDER_CHARACTER = 30;
        public const int ORDER_EFFECT = 50;

        /// <summary>按景深比例给颜色加水印（保持 RGB 不变，只压 alpha）。</summary>
        public static Color WithDepth(Color color, float depth)
        {
            return new Color(color.r, color.g, color.b, Mathf.Clamp01(depth));
        }
    }
}
