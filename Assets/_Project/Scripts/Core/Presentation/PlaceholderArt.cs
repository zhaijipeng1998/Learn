using UnityEngine;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 运行时占位图：不依赖任何美术资产，用 1×1 白色贴图生成一个 1 unit 的方块 Sprite。
    /// 敌人、飞镖、阵法圈都用它临时占位，美术轮再换正式图。
    /// @trace ART-001
    /// </summary>
    public static class PlaceholderArt
    {
        private static Sprite _unitSprite;

        public static Sprite UnitSprite
        {
            get
            {
                if (_unitSprite == null)
                {
                    Texture2D texture = Texture2D.whiteTexture;
                    _unitSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), texture.width);
                    _unitSprite.name = "RuntimeUnitSquare";
                }

                return _unitSprite;
            }
        }
    }
}
