using System;
using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 生命值与受击无敌。只负责数字与计时，不碰位移与表现。
    /// 玩家：100 血 / 受击无敌 0.6 s；木桩：受击无敌设为 0，保证三段连击都能打满。
    /// @trace NUM-001
    /// </summary>
    public sealed class Health : MonoBehaviour
    {
        [SerializeField] private int _maxHealth = 100;
        [SerializeField] private float _invincibleTime = 0.6f;
        [SerializeField] private bool _startFull = true;

        private int _current;
        private float _invincibleTimer;

        public int MaxHealth { get { return _maxHealth; } }
        public int Current { get { return _current; } }
        public bool IsInvincible { get { return _invincibleTimer > 0f; } }
        public bool IsDead { get { return _current <= 0; } }
        public float InvincibleRemaining { get { return _invincibleTimer; } }

        public event Action<int, int> OnHealthChanged;
        public event Action<int> OnDamaged;
        public event Action OnDied;

        private void Awake()
        {
            _current = _startFull ? _maxHealth : 0;
        }

        private void Update()
        {
            if (_invincibleTimer <= 0f)
            {
                return;
            }

            _invincibleTimer -= Time.deltaTime;
            if (_invincibleTimer < 0f)
            {
                _invincibleTimer = 0f;
            }
        }

        /// <summary>返回是否真的扣了血（无敌或已死时返回 false）。</summary>
        public bool TryApplyDamage(int amount, float invincibleTime)
        {
            if (amount <= 0 || _current <= 0)
            {
                return false;
            }

            if (_invincibleTimer > 0f)
            {
                return false;
            }

            _current -= amount;
            if (_current < 0)
            {
                _current = 0;
            }

            // 传负值表示「用本组件配置的默认无敌时长」，避免字段只写不读
            _invincibleTimer = invincibleTime >= 0f ? invincibleTime : _invincibleTime;

            if (OnDamaged != null)
            {
                OnDamaged(amount);
            }

            if (OnHealthChanged != null)
            {
                OnHealthChanged(_current, _maxHealth);
            }

            if (_current == 0)
            {
                if (OnDied != null)
                {
                    OnDied();
                }
            }

            return true;
        }

        /// <summary>把当前血量直接设为指定值（死亡回滚按快照恢复用）。</summary>
        public void RestoreHealth(int value)
        {
            int clamped = Mathf.Clamp(value, 0, _maxHealth);
            if (_current == clamped)
            {
                return;
            }

            _current = clamped;
            _invincibleTimer = 0f;
            if (OnHealthChanged != null)
            {
                OnHealthChanged(_current, _maxHealth);
            }
        }

        public void ResetToFull()
        {
            _current = _maxHealth;
            _invincibleTimer = 0f;
            if (OnHealthChanged != null)
            {
                OnHealthChanged(_current, _maxHealth);
            }
        }

        /// <summary>技能（如阵步）主动给一段无敌时间，取「较长者」不与受击无敌互相覆盖。</summary>
        public void MarkInvincible(float seconds)
        {
            if (seconds > _invincibleTimer)
            {
                _invincibleTimer = seconds;
            }
        }

        /// <summary>直接回血（归元等），不超过上限。</summary>
        public void Heal(int amount)
        {
            if (amount <= 0 || _current <= 0)
            {
                return;
            }

            _current = Mathf.Min(_maxHealth, _current + amount);
            if (OnHealthChanged != null)
            {
                OnHealthChanged(_current, _maxHealth);
            }
        }

        public void SetMaxHealth(int maxHealth, bool resetCurrent)
        {
            _maxHealth = Mathf.Max(1, maxHealth);
            if (resetCurrent)
            {
                ResetToFull();
            }
        }
    }
}
