using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 弓手：上层，站桩。每轮先预警 0.8 s，再在玩家头顶落下一支箭（伤害 10）。
    /// 说明：Game.md 写「高抛箭雨」，本轮先做成「竖直落下 + 预警」的可玩版本，抛物线留到美术/打磨轮。
    /// @trace MECH-005
    /// </summary>
    public sealed class ArcherEnemy : EnemyBase
    {
        private const float FALL_SPEED = 14f;
        private const float SPAWN_HEIGHT = 6f;

        private int _phase;
        private float _timer;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();
            StopHorizontal();

            _timer -= deltaTime;

            if (_phase == 0 && _timer <= 0f)
            {
                _phase = 1;
                _timer = _data.TelegraphTime;
                return;
            }

            if (_phase == 1 && _timer <= 0f)
            {
                DropArrow();
                _phase = 0;
                _timer = _data.ProjectileInterval;
            }
        }

        private void DropArrow()
        {
            if (_target == null)
            {
                return;
            }

            GameObject arrowGo = new GameObject("Arrow");
            arrowGo.transform.position = new Vector3(_target.position.x, _target.position.y + SPAWN_HEIGHT, 0f);

            EnemyProjectile projectile = arrowGo.AddComponent<EnemyProjectile>();
            projectile.Initialize(new Vector2(0f, -FALL_SPEED), _data.ProjectileDamage, 2.5f,
                _playerMask, _resolver, "arrow", _data.Color, new Vector2(0.18f, 0.6f));
        }
    }
}
