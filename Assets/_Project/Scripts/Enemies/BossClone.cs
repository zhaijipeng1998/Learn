using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 山门剑尊的分身：外形与本体一致（半透明），1 点血、一击就破，靠近玩家但不出招。
    /// 不计入波次人头，BOSS 死亡时由 BossBase 一并清掉。
    /// @trace MECH-007
    /// </summary>
    public sealed class BossClone : EnemyBase
    {
        private const float CLONE_ALPHA = 0.55f;
        private const float KEEP_DISTANCE = 1.4f;

        public static BossClone Spawn(Vector3 position, BossData source, Transform target,
            DamageResolver resolver, LayerMask playerMask, float surfaceY, LayerMask groundMask, int layer)
        {
            if (source == null)
            {
                return null;
            }

            EnemyData runtime = ScriptableObject.CreateInstance<EnemyData>();
            runtime.ConfigureRuntime(1, source.MoveSpeed, source.Size, source.Color);

            GameObject go = new GameObject("BossClone");
            go.transform.position = position;

            if (layer >= 0)
            {
                go.layer = layer;
            }

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = PlaceholderArt.UnitSprite;
            renderer.color = new Color(source.Color.r, source.Color.g, source.Color.b, CLONE_ALPHA);
            renderer.sortingOrder = 8;

            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = false;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            go.AddComponent<Health>();
            go.AddComponent<HitFlash>();

            DamageReceiver receiver = go.AddComponent<DamageReceiver>();
            receiver.SetInvincibleTime(0f);

            BossClone clone = go.AddComponent<BossClone>();
            clone.Setup(runtime, target, resolver, playerMask, surfaceY, groundMask);
            return clone;
        }

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();

            if (DistanceToTarget() > KEEP_DISTANCE)
            {
                MoveHorizontal(DirectionToTarget(), 1f);
            }
            else
            {
                StopHorizontal();
            }
        }
    }
}
