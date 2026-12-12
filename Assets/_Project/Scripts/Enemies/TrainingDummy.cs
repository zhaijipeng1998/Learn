using UnityEngine;
using Wuxia.Combat;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 训练木桩：E 轮之前的受击验证对象。无 AI、不移动、不还手，死亡后延时自动复位。
    /// 受击无敌设为 0，保证三段连击每一段都能打满；E 轮会由真正的敌人基类替换。
    /// @trace MECH-003
    /// </summary>
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private Health _health;
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private float _reviveDelay = 1.2f;
        [SerializeField] private bool _autoRevive = true;

        private Vector3 _homePosition;
        private float _reviveTimer;
        private bool _isWaitingRevive;

        public Health Health { get { return _health; } }
        public bool IsWaitingRevive { get { return _isWaitingRevive; } }
        public float ReviveRemaining { get { return _reviveTimer; } }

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
            }
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnDied -= HandleDied;
            }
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
