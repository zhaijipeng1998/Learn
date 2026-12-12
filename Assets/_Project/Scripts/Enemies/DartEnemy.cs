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

            // 必须朝玩家的「实际位置」瞄准（含竖直分量）。
            // 之前用纯水平方向，飞镖锁在镖师那层的高度，站地面的玩家永远打不到，
            // 视觉上就成了在屏幕上横穿的无害小方块。
            Vector3 muzzle = transform.position + new Vector3(_facing * 0.6f, 0.1f, 0f);
            Vector2 aim = (Vector2)_target.position - (Vector2)muzzle;
            if (aim.sqrMagnitude < 0.01f)
            {
                aim = new Vector2(_facing, 0f);
            }

            aim = aim.normalized;

            GameObject projectileGo = new GameObject("Dart");
            projectileGo.transform.position = muzzle;

            EnemyProjectile projectile = projectileGo.AddComponent<EnemyProjectile>();
            projectile.Initialize(aim * _data.ProjectileSpeed, _data.ProjectileDamage, 2.5f,
                _playerMask, _resolver, "dart", _data.Color, new Vector2(0.34f, 0.2f));
        }
    }
}
