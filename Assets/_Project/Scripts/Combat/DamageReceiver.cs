using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 受击盒：实现 IDamageable，把一次伤害落到血量、闪白、击退与浮空上。
    /// 伤害结算顺序固定为「无敌检查 → 扣血 → 闪白 → 位移」，任一步不成立都不算命中。
    /// @trace MECH-003, NUM-001
    /// </summary>
    public sealed class DamageReceiver : MonoBehaviour, IDamageable
    {
        [SerializeField] private Health _health;
        [SerializeField] private HitFlash _flash;
        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private float _invincibleTime = 0.6f;
        [SerializeField] private float _gravity = 45f;
        [SerializeField] private bool _applyKnockback = true;

        public Health Health { get { return _health; } }
        public bool IsInvincible { get { return _health != null && _health.IsInvincible; } }

        private void Awake()
        {
            if (_health == null)
            {
                _health = GetComponent<Health>();
            }

            if (_flash == null)
            {
                _flash = GetComponent<HitFlash>();
            }

            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }
        }

        public bool ApplyDamage(DamageInfo info)
        {
            if (_health == null || info.Amount <= 0)
            {
                return false;
            }

            // 先过减伤链（铁布衫 / 归元），再判无敌与扣血
            IDamageMitigator mitigator = GetComponent<IDamageMitigator>();
            if (mitigator != null)
            {
                int original = info.Amount;
                info.Amount = mitigator.ModifyIncomingDamage(original, info);
                if (info.Amount <= 0)
                {
                    return false;
                }

                if (!_health.TryApplyDamage(info.Amount, _invincibleTime))
                {
                    return false;
                }

                if (_flash != null)
                {
                    _flash.Flash();
                }

                ApplyKnockback(info);
                mitigator.NotifyDamageApplied(info.Amount, info);
                return true;
            }

            if (!_health.TryApplyDamage(info.Amount, _invincibleTime))
            {
                return false;
            }

            if (_flash != null)
            {
                _flash.Flash();
            }

            ApplyKnockback(info);
            return true;
        }

        /// <summary>击退：水平速度按「位移/时长」直接给；浮空则按目标重力换算上抛初速 v = g·t/2。</summary>
        private void ApplyKnockback(DamageInfo info)
        {
            if (!_applyKnockback || _body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;

            if (info.KnockbackVelocity > 0f)
            {
                velocity.x = info.KnockbackVelocity * (info.Facing == 0 ? 1 : info.Facing);
            }

            if (info.LaunchTime > 0f)
            {
                velocity.y = _gravity * info.LaunchTime * 0.5f;
            }
            else if (velocity.y < 0f)
            {
                velocity.y = 0f;
            }

            _body.velocity = velocity;
        }

        public void SetInvincibleTime(float seconds)
        {
            _invincibleTime = Mathf.Max(0f, seconds);
        }
    }
}
