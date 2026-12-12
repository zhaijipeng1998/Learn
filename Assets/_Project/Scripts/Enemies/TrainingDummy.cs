using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Diagnostics;
using Wuxia.Core.Presentation;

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

        /// <summary>
        /// 运行时临时生成一个木桩（自动化测试专用）。
        /// 场景里不再常驻木桩，需要验证「技能是否造成伤害」时由测试临时造一个、跑完销毁。
        /// </summary>
        public static TrainingDummy Spawn(Vector3 position)
        {
            const int maxHealth = 60;
            const float width = 0.8f;
            const float height = 2f;

            GameObject go = new GameObject("TrainingDummyTemp");
            go.transform.position = position;
            go.transform.localScale = new Vector3(width, height, 1f);

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
            {
                go.layer = enemyLayer;
            }

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = PlaceholderArt.UnitSprite;
            renderer.color = new Color32(0x4A, 0x4A, 0x48, 0xFF);
            renderer.sortingOrder = 9;

            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = false;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 1f;
            body.drag = 4f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            Health health = go.AddComponent<Health>();
            health.SetMaxHealth(maxHealth, true);

            go.AddComponent<HitFlash>();

            DamageReceiver receiver = go.AddComponent<DamageReceiver>();
            receiver.SetInvincibleTime(0f);

            TrainingDummy dummy = go.AddComponent<TrainingDummy>();
            dummy._autoRevive = false;
            return dummy;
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
