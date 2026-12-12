using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Diagnostics;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 训练木桩：E 轮之前的受击验证对象。无 AI、不移动、不还手，死亡后延时自动复位。
    /// 受击无敌设为 0，保证三段连击每一段都能打满；E 轮会由真正的敌人基类替换。
    /// 同时把自己挂到调试面板上，让「打了多少下、剩多少血」变成可读数字。
    /// @trace MECH-003, UI-001
    /// </summary>
    public sealed class TrainingDummy : MonoBehaviour, IDebugPanelSource
    {
        [SerializeField] private Health _health;
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private float _reviveDelay = 1.2f;
        [SerializeField] private bool _autoRevive = true;

        private Vector3 _homePosition;
        private float _reviveTimer;
        private bool _isWaitingRevive;
        private int _hitCount;

        public Health Health { get { return _health; } }
        public bool IsWaitingRevive { get { return _isWaitingRevive; } }
        public float ReviveRemaining { get { return _reviveTimer; } }
        public int HitCount { get { return _hitCount; } }

        public string DebugSectionTitle
        {
            get { return "训练木桩"; }
        }

        public void DrawDebugSection()
        {
            if (_health == null)
            {
                GUILayout.Label("木桩未初始化（缺 Health）。");
                return;
            }

            GUILayout.Label("生命  " + _health.Current + " / " + _health.MaxHealth
                + "    累计受击  " + _hitCount + " 次");
            GUILayout.Label("状态  " + (_isWaitingRevive
                ? "等待复活 " + _reviveTimer.ToString("F2") + " s"
                : "存活"));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("立刻复活"))
            {
                Revive();
            }

            if (GUILayout.Button("回满血"))
            {
                _health.ResetToFull();
            }

            GUILayout.EndHorizontal();
        }

        private void Awake()
        {
            if (_health == null)
            {
                _health = GetComponent<Health>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SpriteRenderer>();
            }

            _homePosition = transform.position;

            if (_health != null)
            {
                _health.OnDied += HandleDied;
                _health.OnDamaged += HandleDamaged;
            }
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnDied -= HandleDied;
                _health.OnDamaged -= HandleDamaged;
            }
        }

        private void HandleDamaged(int amount)
        {
            _hitCount++;
        }

        private void Update()
        {
            if (!_isWaitingRevive || !_autoRevive)
            {
                return;
            }

            _reviveTimer -= Time.deltaTime;
            if (_reviveTimer > 0f)
            {
                return;
            }

            Revive();
        }

        private void HandleDied()
        {
            _isWaitingRevive = true;
            _reviveTimer = _reviveDelay;

            if (_renderer != null)
            {
                _renderer.enabled = false;
            }
        }

        public void Revive()
        {
            _isWaitingRevive = false;
            _reviveTimer = 0f;
            transform.position = _homePosition;
            transform.rotation = Quaternion.identity;

            if (_renderer != null)
            {
                _renderer.enabled = true;
            }

            if (_health != null)
            {
                _health.ResetToFull();
            }
        }
    }
}
