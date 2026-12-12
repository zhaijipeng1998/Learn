using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 剑侍：全层，唯一会跨层追人的敌人（4.0 速度、10 伤害）。
    /// 目标与自己不在同一层时，冷却允许就跳过去。
    /// @trace MECH-005
    /// </summary>
    public sealed class SwordsmanEnemy : EnemyBase
    {
        private const float LAYER_HEIGHT_THRESHOLD = 1.2f;

        private int _phase;
        private float _timer;
        private float _jumpTimer;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();
            _jumpTimer = Mathf.Max(0f, _jumpTimer - deltaTime);

            if (_phase == 0)
            {
                float heightDelta = HeightDeltaToTarget();
                if (Mathf.Abs(heightDelta) > LAYER_HEIGHT_THRESHOLD && _jumpTimer <= 0f)
                {
                    JumpTo(SurfaceNearestTo(_target != null ? _target.position.y : transform.position.y));
                    _jumpTimer = _data.JumpCooldown;
                }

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
