using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 刀客：地面层，直线冲过来砍。前摇 0.5 s 时站定不动，砍完有后摇与冷却。
    /// 数值（40 血 / 3.5 速 / 12 伤害）来自 EnemyData 资产。
    /// @trace MECH-005
    /// </summary>
    public sealed class SaberEnemy : EnemyBase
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
    }
}
