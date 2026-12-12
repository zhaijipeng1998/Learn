using UnityEngine;
using Wuxia.Combat;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 铁卫：地面层，移动慢、血厚、伤害 15。举盾时正面来的伤害减 70%。
    /// 减伤通过 IDamageMitigator 接入，DamageReceiver 会自动找到它。
    /// @trace MECH-005, NUM-002
    /// </summary>
    public sealed class ShieldEnemy : EnemyBase, IDamageMitigator
    {
        private int _phase;
        private float _timer;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();

            if (_phase == 0)
            {
                if (DistanceToTarget() <= _data.AttackRange)
                {
                    _phase = 1;
                    _timer = _data.AttackWindup;
                    StopHorizontal();
                }
                else
                {
                    MoveHorizontal(DirectionToTarget(), 1f);
                }

                return;
            }

            _timer -= deltaTime;

            if (_phase == 1)
            {
                if (_timer <= 0f)
                {
                    AttackPlayer(_data.AttackDamage);
                    _phase = 2;
                    _timer = _data.AttackRecover;
                }

                return;
            }

            if (_phase == 2)
            {
                if (_timer <= 0f)
                {
                    _phase = 3;
                    _timer = _data.AttackCooldown;
                }

                return;
            }

            if (_timer <= 0f)
            {
                _phase = 0;
            }
        }

        public int ModifyIncomingDamage(int amount, DamageInfo info)
        {
            if (_data == null || _data.ShieldFrontReduction <= 0f)
            {
                return amount;
            }

            float dx = info.SourcePosition.x - transform.position.x;
            int attackerSide = Mathf.Abs(dx) < 0.01f ? _facing : (dx > 0f ? 1 : -1);
            if (attackerSide != _facing)
            {
                return amount;
            }

            return Mathf.Max(1, Mathf.RoundToInt(amount * (1f - _data.ShieldFrontReduction)));
        }

        public void NotifyDamageApplied(int amount, DamageInfo info)
        {
        }
    }
}
