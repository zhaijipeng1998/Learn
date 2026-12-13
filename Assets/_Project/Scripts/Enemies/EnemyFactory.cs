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
        private static bool _collisionsConfigured;

        public static EnemyBase Create(EnemyData data, Vector3 position, Transform target,
            DamageResolver resolver, LayerMask playerMask, int enemyLayer, float surfaceY, LayerMask groundMask)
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
                ConfigureCollisions(enemyLayer);
            }

            SpriteRenderer renderer = enemyGo.AddComponent<SpriteRenderer>();
            // 优先用成品贴图（Resources/Art），缺失时回落到程序化剪影
            Sprite artSprite = ArtLibrary.EnemySprite(data.Kind);
            renderer.sprite = artSprite != null ? artSprite : SilhouetteArt.Get(SilhouetteOf(data.Kind));
            // 成品图必须用白色渲染：data.Color 是占位时代的墨色，会把多色成品压成单色剪影
            renderer.color = artSprite != null ? Color.white : data.Color;
            renderer.color = data.Color;
            renderer.sortingOrder = ArtPalette.ORDER_CHARACTER;

            BoxCollider2D collider = enemyGo.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            // 实体碰撞体：要让重力与平台真正解算（触发器不参与物理，会悬空平移）。
            // 与其它敌人、玩家的碰撞解算在 ConfigureCollisions 里关掉，避免互相推挤/堵路。
            collider.isTrigger = false;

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

            ai.Setup(data, target, resolver, playerMask, surfaceY, groundMask);
            return ai;
        }

        /// <summary>
        /// 只让敌人与地形产生物理碰撞。敌人之间、敌人与玩家之间关掉解算，
        /// 否则实体碰撞体互相顶推会把玩家堵死、也会让怪叠在一起抖。
        /// 伤害判定走 OverlapBox，不受这条影响。
        /// </summary>
        private static void ConfigureCollisions(int enemyLayer)
        {
            if (_collisionsConfigured || enemyLayer < 0)
            {
                return;
            }

            _collisionsConfigured = true;
            Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
            {
                Physics2D.IgnoreLayerCollision(enemyLayer, playerLayer, true);
            }
        }

        private static SilhouetteKind SilhouetteOf(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Shield:
                    return SilhouetteKind.Shield;
                case EnemyKind.Dart:
                    return SilhouetteKind.Dart;
                case EnemyKind.Swordsman:
                    return SilhouetteKind.Swordsman;
                case EnemyKind.Archer:
                    return SilhouetteKind.Archer;
                case EnemyKind.ArrayMaster:
                    return SilhouetteKind.ArrayMaster;
                default:
                    return SilhouetteKind.Saber;
            }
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
