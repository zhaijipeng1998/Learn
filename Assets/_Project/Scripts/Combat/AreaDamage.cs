using UnityEngine;
using Wuxia.Combat;

namespace Wuxia.Combat
{
    /// <summary>
    /// 通用范围伤害：给一块矩形区域里的所有受击盒统一结算，技能与敌人共用。
    /// 只负责「找目标 + 组装 DamageInfo」，扣血与表现仍由 DamageResolver 统一处理。
    /// @trace MECH-005
    /// </summary>
    public static class AreaDamage
    {
        private static readonly Collider2D[] BUFFER = new Collider2D[24];

        public static int DealArea(Vector2 center, Vector2 size, LayerMask mask, DamageResolver resolver,
            int damage, float knockback, float launchTime, float hitStop, int facing, Vector2 source, string attackId)
        {
            if (damage <= 0)
            {
                return 0;
            }

            int count = Physics2D.OverlapBoxNonAlloc(center, size, 0f, BUFFER, mask);
            int applied = 0;

            for (int i = 0; i < count; i++)
            {
                Collider2D collider = BUFFER[i];
                if (collider == null)
                {
                    continue;
                }

                DamageReceiver receiver = collider.GetComponentInParent<DamageReceiver>();
                if (receiver == null)
                {
                    continue;
                }

                DamageInfo info = new DamageInfo();
                info.Amount = damage;
                info.KnockbackVelocity = knockback;
                info.LaunchTime = launchTime;
                info.HitStop = hitStop;
                info.HitPoint = receiver.transform.position;
                info.SourcePosition = source;
                info.Facing = facing;
                info.AttackId = attackId;

                bool ok = resolver != null ? resolver.Apply(info, receiver) : receiver.ApplyDamage(info);
                if (ok)
                {
                    applied++;
                }
            }

            return applied;
        }
    }
}
