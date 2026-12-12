using System;
using UnityEngine;
using Wuxia.Combat;

namespace Wuxia.Player
{
    /// <summary>
    /// 内力：命中回内、受击回内、脱战流失、技能消耗。
    /// 「脱战」口径＝连续 3 s 既没有命中也没有受击（已确认），随后每秒 −5 直至 0。
    /// 只做数值，不碰 UI 与消耗品判定。
    /// @trace NUM-001, MECH-003
    /// </summary>
    public sealed class PlayerInnerPower : MonoBehaviour
    {
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private Health _health;

        private float _max;
        private float _current;
        private float _outOfCombatTimer;

        public float Max { get { return _max; } }
        public float Current { get { return _current; } }

        public float Ratio
        {
            get
            {
                if (_max <= 0f)
                {
                    return 0f;
                }

                return Mathf.Clamp01(_current / _max);
            }
        }

        /// <summary>已脱战秒数，达到 OutOfCombatDelay 后开始流失。</summary>
        public float OutOfCombatTimer { get { return _outOfCombatTimer; } }

        public event Action<float, float> OnValueChanged;

        private void Awake()
        {
            if (_config != null)
            {
                _max = _config.MaxInnerPower;
            }

            _current = 0f;

            if (_health == null)
            {
                _health = GetComponent<Health>();
            }

            if (_health != null)
            {
                _health.OnDamaged += HandleDamaged;
            }
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnDamaged -= HandleDamaged;
            }
        }

        /// <summary>每帧推进脱战计时与流失。</summary>
        public void Tick(float deltaTime)
        {
            if (_config == null)
            {
                return;
            }

            _outOfCombatTimer += deltaTime;
            if (_outOfCombatTimer < _config.OutOfCombatDelay || _current <= 0f)
            {
                return;
            }

            _current = Mathf.Max(0f, _current - _config.InnerDecayPerSecond * deltaTime);
            Notify();
        }

        /// <summary>命中回内，同时刷新脱战计时。</summary>
        /// <summary>把内力直接设为指定值（死亡回滚按快照恢复用）。</summary>
        public void Restore(float value)
        {
            _current = Mathf.Clamp(value, 0f, _max);
            if (OnValueChanged != null)
            {
                OnValueChanged(_current, _max);
            }
        }

        public void Gain(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            _outOfCombatTimer = 0f;
            _current = Mathf.Min(_max, _current + amount);
            Notify();
        }

        /// <summary>受击回内（Game.md「受击回复 +10」），同时刷新脱战计时。</summary>
        public void NotifyDamaged()
        {
            if (_config == null)
            {
                return;
            }

            _outOfCombatTimer = 0f;
            _current = Mathf.Min(_max, _current + _config.InnerGainOnDamage);
            Notify();
        }

        /// <summary>技能消耗；不足则返回 false 且不扣。</summary>
        public bool TryConsume(float amount)
        {
            if (amount <= 0f)
            {
                return true;
            }

            if (_current < amount)
            {
                return false;
            }

            _current -= amount;
            Notify();
            return true;
        }

        public void ResetTo(float value)
        {
            _current = Mathf.Clamp(value, 0f, _max);
            _outOfCombatTimer = 0f;
            Notify();
        }

        private void HandleDamaged(int amount)
        {
            NotifyDamaged();
        }

        private void Notify()
        {
            if (OnValueChanged != null)
            {
                OnValueChanged(_current, _max);
            }
        }
    }
}
