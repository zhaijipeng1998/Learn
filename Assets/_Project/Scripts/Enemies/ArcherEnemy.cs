using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 弓手：上层，站桩。每轮先在「预警开始时玩家所在位置」画落点标记，0.8 s 后从弓手身上
    /// 抛一支箭沿抛物线落到该点（伤害 10）。
    /// 三条规则都是为了「可读、可躲、看得见来源」：落点提前锁定（走开即躲）、有地面标记、
    /// 箭从弓手处飞出（而不是凭空出现在玩家头顶）。
    /// @trace MECH-005
    /// </summary>
    public sealed class ArcherEnemy : EnemyBase
    {
        private int _phase;
        private float _timer;
        private Vector2 _landingPoint;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();
            StopHorizontal();

            _timer -= deltaTime;

            if (_phase == 0 && _timer <= 0f)
            {
                StartTelegraph();
                _phase = 1;
                _timer = _data.TelegraphTime;
                return;
            }

            if (_phase == 1 && _timer <= 0f)
            {
                LaunchArrow();
                _phase = 0;
                _timer = _data.ProjectileInterval;
            }
        }

        /// <summary>预警开始：此刻锁定落点，之后玩家移动就能躲开。</summary>
        private void StartTelegraph()
        {
            if (_target == null)
            {
                return;
            }

            _landingPoint = _target.position;
            ArrowLandingMarker.Spawn(_landingPoint, _data.TelegraphTime, _data.Color);
        }

        private void LaunchArrow()
        {
            if (_target == null)
            {
                return;
            }

            Vector2 start = transform.position;

            GameObject arrowGo = new GameObject("Arrow");
            arrowGo.transform.position = new Vector3(start.x, start.y, 0f);

            EnemyProjectile projectile = arrowGo.AddComponent<EnemyProjectile>();
            projectile.InitializeArc(start, _landingPoint, _data.ArrowFlightTime, _data.ArrowGravity,
                _data.ProjectileDamage, _playerMask, _resolver, "arrow", _data.Color, new Vector2(0.18f, 0.6f));
        }
    }
}
