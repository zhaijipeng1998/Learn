using System;
using UnityEngine;
using UnityEngine.UI;

namespace Wuxia.UI
{
    /// <summary>
    /// 运行时 UI 的公共构建工具：字体、矩形节点、纯色块、文本。
    /// 全部用代码搭（不写场景 YAML），样式统一在 UiTheme 里改。
    /// @trace UI-002
    /// </summary>
    public static class UiFactory
    {
        private static readonly Color PAPER = new Color32(0xF2, 0xED, 0xE3, 0xFF);
        private static readonly Color INK = new Color32(0x1A, 0x1A, 0x18, 0xFF);
        private static readonly Color INK_GRAY = new Color32(0x4A, 0x4A, 0x48, 0xFF);
        private static readonly Color VERMILION = new Color32(0xC8, 0x32, 0x2B, 0xFF);

        private static Font _font;

        public static Color Paper { get { return PAPER; } }
        public static Color Ink { get { return INK; } }
        public static Color InkGray { get { return INK_GRAY; } }
        public static Color Vermilion { get { return VERMILION; } }

        /// <summary>优先用系统里的中文字体，取不到再退回内置字体（内置字体没有中文字形，只会显示方块）。</summary>
        public static Font GetFont()
        {
            if (_font != null)
            {
                return _font;
            }

            _font = Font.CreateDynamicFontFromOSFont(
                new string[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC" }, 24);

            if (_font == null)
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return _font;
        }

        public static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            RectTransform rect = CreateRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor anchor)
        {
            RectTransform rect = CreateRect(parent, name);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = GetFont();
            text.fontSize = fontSize;
            text.color = color;
            text.text = content;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>纯色按钮：无 sprite 的 Image + Text，点击走 UnityEvent。</summary>
        public static Button CreateButton(Transform parent, string name, string label, Color background,
            Color textColor, Action onClick)
        {
            Image image = CreatePanel(parent, name, background);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            Text text = CreateText(image.transform, "Label", label, 22, textColor, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);

            if (onClick != null)
            {
                button.onClick.AddListener(delegate { onClick(); });
            }

            return button;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// 把拉伸矩形按比例裁成「只占左边 ratio 部分」。
        /// 说明：Image.Type.Filled 需要 sprite 才会按 fillAmount 生成几何，
        /// 而本工程的气条是没有 sprite 的纯色块，用 fillAmount 会永远画满；
        /// 改锚点宽度才能可靠表现「空槽」。
        /// </summary>
        public static void SetHorizontalRatio(RectTransform rect, float ratio)
        {
            float clamped = Mathf.Clamp01(ratio);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(clamped, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
