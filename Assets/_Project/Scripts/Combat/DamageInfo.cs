using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 一次命中的完整描述：由 Hitbox 产出，由 DamageResolver 结算。
    /// 值类型，避免命中瞬间的堆分配。
    /// @trace NUM-001
    /// </summary>
    public struct DamageInfo
    {
        public int Amount;
        public float KnockbackVelocity;
        public float LaunchTime;
        public float HitStop;
        public Vector2 HitPoint;
        public Vector2 SourcePosition;
        public int Facing;
        public string AttackId;

        public bool IsValid
        {
            get { return Amount > 0; }
        }
    }
}
