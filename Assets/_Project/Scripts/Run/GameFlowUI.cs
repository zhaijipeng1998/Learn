using System;
using UnityEngine;
using UnityEngine.UI;
using Wuxia.UI;

namespace Wuxia.Run
{
    /// <summary>
    /// 流程界面：主菜单 / 暂停 / 死亡提示 / 通关结算。
    /// 全部运行时程序化搭 uGUI（不写场景 YAML），风格与 HUD 共用 UiFactory 的四色板。
    /// 只负责「显示与按钮回调」，不决定流程走向——流程归 GameRunManager。
    /// @trace UI-004
    /// </summary>
    public sealed class GameFlowUI : MonoBehaviour
    {
        private static readonly Color OVERLAY = new Color(0.04f, 0.04f, 0.035f, 0.92f);
        private static readonly Color OVERLAY_SOFT = new Color(0.04f, 0.04f, 0.035f, 0.72f);
        private static readonly Color BUTTON = new Color32(0xC8, 0x32, 0x2B, 0xFF);
        private static readonly Color BUTTON_ALT = new Color32(0x4A, 0x4A, 0x48, 0xFF);

        private GameObject _menuRoot;
        private GameObject _pauseRoot;
        private GameObject _deathRoot;
        private GameObject _victoryRoot;

        private Text _victoryStats;

        public bool IsMenuOpen { get { return _menuRoot != null && _menuRoot.activeSelf; } }
        public bool IsPauseOpen { get { return _pauseRoot != null && _pauseRoot.activeSelf; } }
        public bool IsDeathOpen { get { return _deathRoot != null && _deathRoot.activeSelf; } }
        public bool IsVictoryOpen { get { return _victoryRoot != null && _victoryRoot.activeSelf; } }
        public string VictoryStatsText { get { return _victoryStats != null ? _victoryStats.text : string.Empty; } }

        private void Awake()
        {
            Build();
            HideAll();
        }

        private void Build()
        {
            RectTransform canvasRect = UiFactory.CreateRect(transform, "FlowCanvas");
            Canvas canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasRect.gameObject.AddComponent<GraphicRaycaster>();

            Transform root = canvasRect;
            _menuRoot = BuildMenu(root);
            _pauseRoot = BuildPause(root);
            _deathRoot = BuildDeath(root);
            _victoryRoot = BuildVictory(root);
        }

        // ---------------- 各面板 ----------------

        private GameObject BuildMenu(Transform root)
        {
            GameObject panel = BuildOverlay(root, "MainMenu", OVERLAY);

            Text title = UiFactory.CreateText(panel.transform, "Title", "武侠肉鸽", 64, UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 180f), new Vector2(900f, 90f));

            Text subtitle = UiFactory.CreateText(panel.transform, "Subtitle",
                "竹径与山门，两关各四波 + 一名 BOSS", 22, UiFactory.InkGray, TextAnchor.MiddleCenter);
            UiFactory.Anchor(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 110f), new Vector2(900f, 40f));

            Button start = UiFactory.CreateButton(panel.transform, "StartButton", "开始游戏", BUTTON, UiFactory.Paper, null);
            UiFactory.Anchor(start.image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(320f, 64f));

            Button quit = UiFactory.CreateButton(panel.transform, "QuitButton", "退出", BUTTON_ALT, UiFactory.Paper, null);
            UiFactory.Anchor(quit.image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -96f), new Vector2(320f, 56f));

            return panel;
        }

        private GameObject BuildPause(Transform root)
        {
            GameObject panel = BuildOverlay(root, "PausePanel", OVERLAY_SOFT);

            Text title = UiFactory.CreateText(panel.transform, "Title", "暂停", 48, UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 150f), new Vector2(600f, 70f));

            Button resume = UiFactory.CreateButton(panel.transform, "ResumeButton", "继续", BUTTON, UiFactory.Paper, null);
            UiFactory.Anchor(resume.image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 40f), new Vector2(320f, 64f));

            Button restart = UiFactory.CreateButton(panel.transform, "RestartButton", "重新开始本局", BUTTON_ALT, UiFactory.Paper, null);
            UiFactory.Anchor(restart.image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -44f), new Vector2(320f, 56f));

            Button menu = UiFactory.CreateButton(panel.transform, "MenuButton", "返回主菜单", BUTTON_ALT, UiFactory.Paper, null);
            UiFactory.Anchor(menu.image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -120f), new Vector2(320f, 56f));

            return panel;
        }

        private GameObject BuildDeath(Transform root)
        {
            GameObject panel = BuildOverlay(root, "DeathOverlay", new Color(0.04f, 0.04f, 0.035f, 0.96f));

            Text title = UiFactory.CreateText(panel.transform, "Title", "重整旗鼓", 54, UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 40f), new Vector2(700f, 80f));

            Text hint = UiFactory.CreateText(panel.transform, "Hint", "正在回到本关开头", 24, UiFactory.InkGray, TextAnchor.MiddleCenter);
            UiFactory.Anchor(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -30f), new Vector2(700f, 40f));

            return panel;
        }

        private GameObject BuildVictory(Transform root)
        {
            GameObject panel = BuildOverlay(root, "VictoryPanel", OVERLAY);

            Text title = UiFactory.CreateText(panel.transform, "Title", "通关", 60, UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f), new Vector2(800f, 90f));

            _victoryStats = UiFactory.CreateText(panel.transform, "Stats", "", 24, UiFactory.Paper, TextAnchor.UpperLeft);
            UiFactory.Anchor(_victoryStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 40f), new Vector2(760f, 320f));

            Button again = UiFactory.CreateButton(panel.transform, "AgainButton", "再来一局", BUTTON, UiFactory.Paper, null);
            UiFactory.Anchor(again.image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-180f, -280f), new Vector2(320f, 62f));

            Button quit = UiFactory.CreateButton(panel.transform, "QuitButton", "退出", BUTTON_ALT, UiFactory.Paper, null);
            UiFactory.Anchor(quit.image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(180f, -280f), new Vector2(320f, 62f));

            return panel;
        }

        private static GameObject BuildOverlay(Transform root, string name, Color color)
        {
            Image image = UiFactory.CreatePanel(root, name, color);
            UiFactory.Stretch(image.rectTransform);
            image.raycastTarget = true;
            return image.gameObject;
        }

        // ---------------- 对外接口 ----------------

        public void ShowMenu(Action onStart, Action onQuit)
        {
            Bind(_menuRoot, "StartButton", onStart);
            Bind(_menuRoot, "QuitButton", onQuit);
            SetActive(_menuRoot, true);
        }

        public void ShowPause(Action onResume, Action onRestart, Action onMenu)
        {
            Bind(_pauseRoot, "ResumeButton", onResume);
            Bind(_pauseRoot, "RestartButton", onRestart);
            Bind(_pauseRoot, "MenuButton", onMenu);
            SetActive(_pauseRoot, true);
        }

        public void ShowDeath()
        {
            SetActive(_deathRoot, true);
        }

        public void ShowVictory(string stats, Action onRestart, Action onQuit)
        {
            if (_victoryStats != null)
            {
                _victoryStats.text = stats;
            }

            Bind(_victoryRoot, "AgainButton", onRestart);
            Bind(_victoryRoot, "QuitButton", onQuit);
            SetActive(_victoryRoot, true);
        }

        public void HideAll()
        {
            SetActive(_menuRoot, false);
            SetActive(_pauseRoot, false);
            SetActive(_deathRoot, false);
            SetActive(_victoryRoot, false);
        }

        public void HideMenu() { SetActive(_menuRoot, false); }
        public void HidePause() { SetActive(_pauseRoot, false); }
        public void HideDeath() { SetActive(_deathRoot, false); }
        public void HideVictory() { SetActive(_victoryRoot, false); }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null)
            {
                target.SetActive(active);
            }
        }

        /// <summary>每次显示都重绑回调：按钮是复用的，回调里的状态可能每次不同。</summary>
        private static void Bind(GameObject root, string buttonName, Action callback)
        {
            if (root == null)
            {
                return;
            }

            Transform child = root.transform.Find(buttonName);
            if (child == null)
            {
                return;
            }

            Button button = child.GetComponent<Button>();
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveAllListeners();
            if (callback != null)
            {
                button.onClick.AddListener(delegate { callback(); });
            }
        }
    }
}
