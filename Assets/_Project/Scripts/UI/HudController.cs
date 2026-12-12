using UnityEngine;
using UnityEngine.UI;
using Wuxia.Combat;
using Wuxia.Player;
using Wuxia.Skills;

namespace Wuxia.UI
{
    /// <summary>
    /// HUD：生命条、内力条、两个主动槽、被动槽、波次提示。
    /// 运行时用代码搭 Canvas（不手写场景 YAML），数值变化时才更新文本，避免每帧产生垃圾。
    /// 波次文本留了 SetWaveText 接口，E 轮波次系统直接调。
    /// @trace UI-002
    /// </summary>
    public sealed class HudController : MonoBehaviour
    {
        private const float BAR_WIDTH = 320f;
        private const float BAR_HEIGHT = 22f;

        [SerializeField] private PlayerController _controller;
        [SerializeField] private Health _health;
        [SerializeField] private PlayerInnerPower _innerPower;
        [SerializeField] private PlayerSkillSlots _slots;

        private Image _healthFill;
        private Image _innerFill;
        private Text _healthLabel;
        private Text _innerLabel;
        private Text _skillLabel;
        private Text _passiveLabel;
        private Text _waveLabel;
        // BOSS 血条：顶部大条 + 名字 + 阶段提示（平时隐藏）
        private Image _bossBg;
        private Image _bossFill;
        private Text _bossName;
        private Text _bossPhase;
        private Text _bossHealthLabel;

        private int _lastHealth = -999;
        private int _lastInner = -999;
        private int _lastActiveVersion = -1;

        public string WaveText { get; private set; }

        private void Awake()
        {
            if (_controller == null)
            {
                _controller = GetComponent<PlayerController>();
            }

            if (_health == null)
            {
                _health = GetComponent<Health>();
            }

            if (_innerPower == null)
            {
                _innerPower = GetComponent<PlayerInnerPower>();
            }

            if (_slots == null)
            {
                _slots = GetComponent<PlayerSkillSlots>();
            }

            Build();
        }

        private void OnEnable()
        {
            if (_slots != null)
            {
                _slots.OnSlotsChanged += RefreshSkillText;
            }
        }

        private void OnDisable()
        {
            if (_slots != null)
            {
                _slots.OnSlotsChanged -= RefreshSkillText;
            }
        }

        /// <summary>BOSS 血条当前是否显示（测试与调试用）。</summary>
        public bool BossVisible { get { return _bossBg != null && _bossBg.gameObject.activeSelf; } }

        /// <summary>BOSS 战开始：显示顶部血条与名字。</summary>
        public void ShowBoss(string displayName)
        {
            if (_bossName != null)
            {
                _bossName.text = displayName;
                _bossName.gameObject.SetActive(true);
            }

            if (_bossBg != null)
            {
                _bossBg.gameObject.SetActive(true);
            }

            if (_bossFill != null)
            {
                _bossFill.fillAmount = 1f;
            }

            if (_bossPhase != null)
            {
                _bossPhase.text = "一阶段";
                _bossPhase.gameObject.SetActive(true);
            }

            if (_bossHealthLabel != null)
            {
                _bossHealthLabel.text = "";
            }
        }

        /// <summary>BOSS 血条当前填充量（0~1，测试/调试用）。</summary>
        public float BossFillAmount { get { return _bossFill != null ? _bossFill.fillAmount : -1f; } }

        /// <summary>
        /// 传实数而不是比例：BOSS 血量高、单刀伤害低，只靠条形长度很难看出在掉血，
        /// 必须把「当前 / 上限」显示出来，玩家才知道自己在推进。
        /// </summary>
        public void SetBossHealth(int current, int max)
        {
            if (_bossFill != null)
            {
                _bossFill.fillAmount = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            }

            if (_bossHealthLabel != null)
            {
                _bossHealthLabel.text = current + " / " + max;
            }
        }

        public void SetBossPhase(string text)
        {
            if (_bossPhase != null)
            {
                _bossPhase.text = text;
            }
        }

        public void HideBoss()
        {
            if (_bossBg != null)
            {
                _bossBg.gameObject.SetActive(false);
            }

            if (_bossName != null)
            {
                _bossName.gameObject.SetActive(false);
            }

            if (_bossPhase != null)
            {
                _bossPhase.gameObject.SetActive(false);
            }
        }

        /// <summary>波次系统（E 轮）调用：传「第 1 关 · 第 2 波」这类文本。</summary>
        public void SetWaveText(string text)
        {
            WaveText = text;
            if (_waveLabel != null)
            {
                _waveLabel.text = text;
            }
        }

        private void Update()
        {
            if (_health != null)
            {
                if (_health.Current != _lastHealth || _health.MaxHealth != 0)
                {
                    _lastHealth = _health.Current;
                    if (_healthFill != null)
                    {
                        float ratio = _health.MaxHealth > 0 ? (float)_health.Current / _health.MaxHealth : 0f;
                        _healthFill.fillAmount = Mathf.Clamp01(ratio);
                    }

                    if (_healthLabel != null)
                    {
                        _healthLabel.text = "生命 " + _health.Current + " / " + _health.MaxHealth;
                    }
                }
            }

            if (_innerPower != null)
            {
                int inner = Mathf.RoundToInt(_innerPower.Current);
                if (inner != _lastInner)
                {
                    _lastInner = inner;
                    if (_innerFill != null)
                    {
                        _innerFill.fillAmount = Mathf.Clamp01(_innerPower.Ratio);
                    }

                    if (_innerLabel != null)
                    {
                        _innerLabel.text = "内力 " + inner + " / " + Mathf.RoundToInt(_innerPower.Max);
                    }
                }
            }
        }

        private void Build()
        {
            Canvas canvas = GetComponentInChildren<Canvas>();
            if (canvas == null)
            {
                RectTransform canvasRect = UiFactory.CreateRect(transform, "HUD");
                canvas = canvasRect.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;
                canvasRect.gameObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                CanvasScaler scaler = canvasRect.GetComponent<CanvasScaler>();
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                canvasRect.gameObject.AddComponent<GraphicRaycaster>();
            }

            Transform root = canvas.transform;

            // 左下角：生命条
            Image healthBg = UiFactory.CreatePanel(root, "HealthBarBg", new Color(0f, 0f, 0f, 0.35f));
            UiFactory.Anchor(healthBg.rectTransform, Vector2.zero, Vector2.zero, new Vector2(32f, 96f), new Vector2(BAR_WIDTH, BAR_HEIGHT));

            _healthFill = UiFactory.CreatePanel(healthBg.transform, "HealthBarFill", UiFactory.Vermilion);
            UiFactory.Stretch(_healthFill.rectTransform);
            _healthFill.type = Image.Type.Filled;
            _healthFill.fillMethod = Image.FillMethod.Horizontal;
            _healthFill.fillAmount = 1f;
            _healthFill.raycastTarget = false;

            _healthLabel = UiFactory.CreateText(healthBg.transform, "HealthLabel", "生命 100 / 100", 16, UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Stretch(_healthLabel.rectTransform);

            // 左下角：内力条
            Image innerBg = UiFactory.CreatePanel(root, "InnerBarBg", new Color(0f, 0f, 0f, 0.35f));
            UiFactory.Anchor(innerBg.rectTransform, Vector2.zero, Vector2.zero, new Vector2(32f, 62f), new Vector2(BAR_WIDTH, 18f));

            _innerFill = UiFactory.CreatePanel(innerBg.transform, "InnerBarFill", UiFactory.InkGray);
            UiFactory.Stretch(_innerFill.rectTransform);
            _innerFill.type = Image.Type.Filled;
            _innerFill.fillMethod = Image.FillMethod.Horizontal;
            _innerFill.fillAmount = 0f;
            _innerFill.raycastTarget = false;

            _innerLabel = UiFactory.CreateText(innerBg.transform, "InnerLabel", "内力 0 / 100", 14, UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Stretch(_innerLabel.rectTransform);

            // 右下角：技能槽
            _skillLabel = UiFactory.CreateText(root, "SkillSlots", "I 空槽\nO 空槽", 20, UiFactory.Ink, TextAnchor.LowerRight);
            UiFactory.Anchor(_skillLabel.rectTransform, Vector2.one, Vector2.one, new Vector2(-32f, 96f), new Vector2(360f, 100f));

            _passiveLabel = UiFactory.CreateText(root, "PassiveSlots", "被动 空 / 空", 16, UiFactory.InkGray, TextAnchor.LowerRight);
            UiFactory.Anchor(_passiveLabel.rectTransform, Vector2.one, Vector2.one, new Vector2(-32f, 56f), new Vector2(360f, 34f));

            // 顶部中间：波次
            _waveLabel = UiFactory.CreateText(root, "WaveText", "调试：按 F2 弹升级", 22, UiFactory.Ink, TextAnchor.UpperCenter);
            UiFactory.Anchor(_waveLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(900f, 40f));

            BuildBossBar(root);
            RefreshSkillText();
        }

        /// <summary>顶部 BOSS 血条：名字在上、血条在下、阶段提示在右。</summary>
        private void BuildBossBar(Transform root)
        {
            _bossName = UiFactory.CreateText(root, "BossName", "竹影刀君", 24, UiFactory.Ink, TextAnchor.MiddleCenter);
            UiFactory.Anchor(_bossName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(780f, 30f));
            _bossName.gameObject.SetActive(false);

            _bossBg = UiFactory.CreatePanel(root, "BossBarBg", new Color(0f, 0f, 0f, 0.55f));
            UiFactory.Anchor(_bossBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(780f, 22f));
            _bossBg.gameObject.SetActive(false);

            _bossFill = UiFactory.CreatePanel(_bossBg.transform, "BossBarFill", UiFactory.Vermilion);
            UiFactory.Stretch(_bossFill.rectTransform);
            _bossFill.type = Image.Type.Filled;
            _bossFill.fillMethod = Image.FillMethod.Horizontal;
            _bossFill.fillAmount = 1f;
            _bossFill.raycastTarget = false;

            _bossHealthLabel = UiFactory.CreateText(_bossBg.transform, "BossHealthLabel", "900 / 900", 15,
                UiFactory.Paper, TextAnchor.MiddleCenter);
            UiFactory.Stretch(_bossHealthLabel.rectTransform);

            _bossPhase = UiFactory.CreateText(root, "BossPhase", "", 18, UiFactory.Vermilion, TextAnchor.MiddleLeft);
            UiFactory.Anchor(_bossPhase.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(400f, -104f), new Vector2(180f, 22f));
            _bossPhase.gameObject.SetActive(false);
        }

        private void RefreshSkillText()
        {
            if (_skillLabel == null || _slots == null)
            {
                return;
            }

            _skillLabel.text = "I " + DescribeActive(0) + "\nO " + DescribeActive(1);
            if (_passiveLabel != null)
            {
                _passiveLabel.text = "被动  " + DescribePassive(0) + "  /  " + DescribePassive(1);
            }

            _lastActiveVersion++;
        }

        private string DescribeActive(int slot)
        {
            ActiveSkillData data = _slots.GetActive(slot);
            if (data == null)
            {
                return "空槽";
            }

            int level = _slots.GetActiveLevel(slot);
            SkillBranch branch = _slots.GetActiveBranch(slot);
            if (branch == null)
            {
                return data.DisplayName + "（未选分支）";
            }

            return data.DisplayName + "·" + branch.Name + (level >= 2 ? " II" : " I");
        }

        private string DescribePassive(int slot)
        {
            PassiveSkillData data = _slots.GetPassive(slot);
            if (data == null)
            {
                return "空";
            }

            return _slots.GetPassiveLevel(slot) >= 1 ? data.DisplayName + " II" : data.DisplayName;
        }
    }
}
