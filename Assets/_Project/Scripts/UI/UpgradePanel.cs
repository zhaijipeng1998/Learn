using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Wuxia.Skills;

namespace Wuxia.UI
{
    /// <summary>
    /// 三选一面板：清波后暂停游戏、弹三张卡，点一张即生效。
    /// 卡片内容完全来自 UpgradePool 给出的选项，面板不判断规则。
    /// @trace UI-003
    /// </summary>
    public sealed class UpgradePanel : MonoBehaviour
    {
        private const int CARD_COUNT = 3;
        private const float CARD_WIDTH = 400f;
        private const float CARD_HEIGHT = 320f;
        private const float CARD_GAP = 32f;

        [SerializeField] private string _title = "选择一项强化";

        private readonly UpgradeOption[] _options = new UpgradeOption[CARD_COUNT];
        private Action<UpgradeOption> _onPick;

        private GameObject _root;
        private Text _titleLabel;
        private Text[] _cardTitles = new Text[CARD_COUNT];
        private Text[] _cardBodies = new Text[CARD_COUNT];
        private Button[] _cardButtons = new Button[CARD_COUNT];

        private int _optionCount;
        private float _previousTimeScale = 1f;

        public bool IsShowing { get; private set; }
        public int OptionCount { get { return _optionCount; } }

        private void Awake()
        {
            Build();
            Hide();
        }

        /// <summary>弹出卡片；不足三张时只显示可用的几张。</summary>
        public void Show(List<UpgradeOption> options, Action<UpgradeOption> onPick)
        {
            if (options == null || options.Count == 0)
            {
                Debug.LogWarning("[UpgradePanel] 没有可选项，本次升级跳过。");
                return;
            }

            _onPick = onPick;
            _optionCount = Mathf.Min(CARD_COUNT, options.Count);

            for (int i = 0; i < CARD_COUNT; i++)
            {
                bool visible = i < _optionCount;
                _cardButtons[i].gameObject.SetActive(visible);
                if (!visible)
                {
                    continue;
                }

                _options[i] = options[i];
                _cardTitles[i].text = options[i].Title;
                _cardBodies[i].text = options[i].Description;
            }

            _previousTimeScale = Time.timeScale <= 0f ? 1f : Time.timeScale;
            Time.timeScale = 0f;
            _root.SetActive(true);
            IsShowing = true;

            Debug.Log("[Upgrade] 弹出三选一，共 " + _optionCount + " 张："
                + DescribeOptions(options, _optionCount));
        }

        /// <summary>放弃本次升级（例如按 F2 关闭），不产生任何效果。</summary>
        public void Hide()
        {
            if (_root != null)
            {
                _root.SetActive(false);
            }

            if (IsShowing)
            {
                Time.timeScale = _previousTimeScale;
            }

            IsShowing = false;
            _onPick = null;
        }

        private void Pick(int index)
        {
            if (!IsShowing || index < 0 || index >= _optionCount)
            {
                return;
            }

            UpgradeOption chosen = _options[index];
            Action<UpgradeOption> callback = _onPick;

            Debug.Log("[Upgrade] 选中：" + chosen.Title);
            Hide();

            if (callback != null)
            {
                callback(chosen);
            }
        }

        private static string DescribeOptions(List<UpgradeOption> options, int count)
        {
            string text = string.Empty;
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    text += " | ";
                }

                text += options[i].Title;
            }

            return text;
        }

        // ---------------- 构建 ----------------

        private void Build()
        {
            EnsureEventSystem();

            RectTransform canvasRect = UiFactory.CreateRect(transform, "UpgradeCanvas");
            Canvas canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasRect.gameObject.AddComponent<GraphicRaycaster>();

            _root = canvasRect.gameObject;

            Image overlay = UiFactory.CreatePanel(canvasRect, "Overlay", new Color(0f, 0f, 0f, 0.65f));
            UiFactory.Stretch(overlay.rectTransform);

            _titleLabel = UiFactory.CreateText(canvasRect, "Title", _title, 34, UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Anchor(_titleLabel.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 60f));

            for (int i = 0; i < CARD_COUNT; i++)
            {
                float x = (i - (CARD_COUNT - 1) * 0.5f) * (CARD_WIDTH + CARD_GAP);

                Image card = UiFactory.CreatePanel(canvasRect, "Card_" + i, UiFactory.Paper);
                UiFactory.Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, 0f), new Vector2(CARD_WIDTH, CARD_HEIGHT));

                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                int captured = i;
                button.onClick.AddListener(delegate { Pick(captured); });
                _cardButtons[i] = button;

                Text title = UiFactory.CreateText(card.transform, "CardTitle", "选项", 24, UiFactory.Ink, TextAnchor.UpperCenter);
                UiFactory.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(CARD_WIDTH - 40f, 70f));
                _cardTitles[i] = title;

                Image accent = UiFactory.CreatePanel(card.transform, "Accent", UiFactory.Vermilion);
                UiFactory.Anchor(accent.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(CARD_WIDTH - 60f, 3f));

                Text body = UiFactory.CreateText(card.transform, "CardBody", "说明", 18, UiFactory.InkGray, TextAnchor.UpperCenter);
                UiFactory.Anchor(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(CARD_WIDTH - 48f, 170f));
                _cardBodies[i] = body;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();

            InputSystemUIInputModule module = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            // 新版输入系统下必须显式给模块一套默认动作，否则鼠标点击不生效
            module.AssignDefaultActions();
        }
    }
}
