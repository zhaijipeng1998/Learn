using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;
using Wuxia.UI;

namespace Wuxia.Enemies
{
    /// <summary>
    /// BOSS 生成器：与 EnemyFactory 同样的思路，运行时搭出完整 BOSS（图形/实体碰撞/刚体/血量/受击/AI）。
    /// 实体碰撞体保证 BOSS 也遵守地形物理；与玩家、敌人的碰撞解算沿用敌人那一套设置。
    /// @trace MECH-007
    /// </summary>
    public static class BossFactory
    {
        public static BossBase Create(BossData data, Vector3 position, Transform target, DamageResolver resolver,
            LayerMask playerMask, int layer, float surfaceY, LayerMask groundMask, HudController hud)
        {
            if (data == null)
            {
                return null;
            }

            GameObject bossGo = new GameObject("Boss_" + data.DisplayName);
            bossGo.transform.position = position;

            if (layer >= 0)
            {
                bossGo.layer = layer;
            }

            SpriteRenderer renderer = bossGo.AddComponent<SpriteRenderer>();
            Sprite artSprite = ArtLibrary.BossSprite(data.Kind);
            renderer.sprite = artSprite != null ? artSprite : SilhouetteArt.Get(
                data.Kind == BossKind.BambooBlade ? SilhouetteKind.BossBamboo : SilhouetteKind.BossSword);
            renderer.color = artSprite != null ? Color.white : data.Color;
            renderer.color = data.Color;
            renderer.sortingOrder = ArtPalette.ORDER_CHARACTER + 1;

            BoxCollider2D collider = bossGo.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = false;

            Rigidbody2D body = bossGo.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            bossGo.AddComponent<Health>();
            bossGo.AddComponent<HitFlash>();

            DamageReceiver receiver = bossGo.AddComponent<DamageReceiver>();
            // 受击无敌压到很短：连段每一段都能打进去，但同一帧不会重复结算
            receiver.SetInvincibleTime(0.08f);

            BossBase boss = AddBehaviour(bossGo, data.Kind);
            if (boss == null)
            {
                Object.Destroy(bossGo);
                return null;
            }

            boss.SetupBoss(data, target, resolver, playerMask, surfaceY, groundMask, hud);
            return boss;
        }

        private static BossBase AddBehaviour(GameObject bossGo, BossKind kind)
        {
            switch (kind)
            {
                case BossKind.BambooBlade:
                    return bossGo.AddComponent<BambooBladeBoss>();
                case BossKind.MountainSword:
                    return bossGo.AddComponent<MountainSwordBoss>();
                default:
                    return null;
            }
        }
    }
}
