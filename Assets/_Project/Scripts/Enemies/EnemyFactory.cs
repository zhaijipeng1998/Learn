using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 敌人生成器：按数据资产在运行时搭出一个完整的敌人（图形/碰撞/刚体/血量/受击/AI）。
    /// 不依赖预制体，保证没有美术资源也能跑；美术轮再换成预制体即可。
    /// @trace MECH-005
    /// </summary>
    public static class EnemyFactory
    {
        public static EnemyBase Create(EnemyData data, Vector3 position, Transform target,
            DamageResolver resolver, LayerMask playerMask, int enemyLayer, float surfaceY)
        {
            if (data == null)
            {
                return null;
            }

            GameObject enemyGo = new GameObject("Enemy_" + data.Kind);
            enemyGo.transform.position = position;

            if (enemyLayer >= 0)
            {
                enemyGo.layer = enemyLayer;
            }

            SpriteRenderer renderer = enemyGo.AddComponent<SpriteRenderer>();
            renderer.sprite = PlaceholderArt.UnitSprite;
            renderer.color = data.Color;
            renderer.sortingOrder = 8;

            BoxCollider2D collider = enemyGo.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            // 触发器：敌人之间、敌人与玩家之间不产生物理推挤，伤害靠 OverlapBox 判定
            collider.isTrigger = true;

            Rigidbody2D body = enemyGo.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f; // 重力由 EnemyBase 自写，便于「被打飞换层」
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            enemyGo.AddComponent<Health>();
            enemyGo.AddComponent<HitFlash>();

            DamageReceiver receiver = enemyGo.AddComponent<DamageReceiver>();
            // 敌人受击无敌压到极短，保证连段每一段都能打满
            receiver.SetInvincibleTime(0.05f);

            EnemyBase ai = AddBehaviour(enemyGo, data.Kind);
            if (ai == null)
            {
                Object.Destroy(enemyGo);
                return null;
            }

            ai.Setup(data, target, resolver, playerMask, surfaceY);
            return ai;
        }

        private static EnemyBase AddBehaviour(GameObject enemyGo, EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Saber:
                    return enemyGo.AddComponent<SaberEnemy>();
                case EnemyKind.Shield:
                    return enemyGo.AddComponent<ShieldEnemy>();
                case EnemyKind.Dart:
                    return enemyGo.AddComponent<DartEnemy>();
                case EnemyKind.Swordsman:
                    return enemyGo.AddComponent<SwordsmanEnemy>();
                case EnemyKind.Archer:
                    return enemyGo.AddComponent<ArcherEnemy>();
                case EnemyKind.ArrayMaster:
                    return enemyGo.AddComponent<ArrayMasterEnemy>();
                default:
                    return null;
            }
        }
    }
}
