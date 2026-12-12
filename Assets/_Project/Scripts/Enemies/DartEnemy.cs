using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 镖师：中层，站桩不移动，每 1.8 s 朝玩家方向扔一支飞镖（伤害 8）。
    /// @trace MECH-005
    /// </summary>
    public sealed class DartEnemy : EnemyBase
    {
        private float _timer;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();
            StopHorizontal();

            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = _data.ProjectileInterval;
            SpawnDart();
        }

        private void SpawnDart()
        {
            if (_target == null)
            {
                return;
            }

            Vector2 direction = new Vector2(DirectionToTarget(), 0f).normalized;
            GameObject projectileGo = new GameObject("Dart");
            projectileGo.transform.position = transform.position + new Vector3(_facing * 0.6f, 0.1f, 0f);

            EnemyProjectile projectile = projectileGo.AddComponent<EnemyProjectile>();
            projectile.Initialize(direction * _data.ProjectileSpeed, _data.ProjectileDamage, 2.5f,
                _playerMask, _resolver, "dart", _data.Color, new Vector2(0.34f, 0.2f));
        }
    }
}
