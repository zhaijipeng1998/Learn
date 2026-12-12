using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;
using Wuxia.Player;

namespace Wuxia.Skills
{
    /// <summary>
    /// 技能运行时需要的全部外部引用。技能逻辑只通过这个上下文与角色/结算系统打交道，
    /// 不直接 GetComponent 到处找，也不持有全局单例。
    /// @trace MECH-004
    /// </summary>
    public sealed class SkillContext
    {
        public Transform Transform;
        public Rigidbody2D Body;
        public PlayerMotor Motor;
        public PlayerController Controller;
        public PlayerInnerPower InnerPower;
        public Health Health;
        public Hitbox Hitbox;
        public DamageResolver Resolver;
        public CameraShake CameraShake;
        public PlayerPassiveRuntime Passives;
        public LayerMask TargetMask;
        public int Facing = 1;

        public Vector2 Position
        {
            get { return Transform != null ? (Vector2)Transform.position : Vector2.zero; }
        }

        public void SetInvincible(float seconds)
        {
            if (Health != null && seconds > 0f)
            {
                Health.MarkInvincible(seconds);
            }
        }
    }
}
