using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 落刃：先跃起，再加速下砸，落地时以自身为中心造成范围伤害（基础半径 2.5）。
    /// 分支「裂地」扩大范围，「千斤」提高伤害。
    /// @trace MECH-004
    /// </summary>
    public sealed class FallingBladeSkill : ActiveSkillRuntime
    {
        private const float RISE_VELOCITY = 12f;
        private const float RISE_TIME = 0.22f;
        private const float SLAM_VELOCITY = -20f;
        private const float SLAM_OFFSET_Y = 0.3f;

        private int _phase;
        private float _timer;

        public override void Begin(SkillContext context, ActiveSkillData data, int level, SkillBranch branch)
        {
            base.Begin(context, data, level, branch);

            _phase = 0;
            _timer = RISE_TIME;

            if (context.Body != null)
            {
                context.Body.velocity = new Vector2(0f, RISE_VELOCITY);
            }
        }

        public override void Tick(float deltaTime)
        {
            if (Context.Body == null)
            {
                IsFinished = true;
                return;
            }

            if (_phase == 0)
            {
                _timer -= deltaTime;
                if (_timer > 0f)
                {
                    return;
                }

                _phase = 1;
                Context.Body.velocity = new Vector2(0f, SLAM_VELOCITY);
                return;
            }

            if (_phase != 1)
            {
                return;
            }

            Context.Body.velocity = new Vector2(0f, SLAM_VELOCITY);

            if (Context.Motor == null || !Context.Motor.IsGrounded)
            {
                return;
            }

            _phase = 2;

            float radius = Data.Radius * RangeScale;
            Vector2 center = Context.Position + new Vector2(0f, -SLAM_OFFSET_Y);
            Vector2 size = new Vector2(radius * 2f, radius);
            SkillDamageUtility.DealArea(center, size, Context.TargetMask, Context.Resolver,
                ScaledDamage, Data.Knockback, Data.LaunchTime, Data.HitStop, Context.Facing, Context.Position);

            if (Context.CameraShake != null)
            {
                Context.CameraShake.PlayHitShake();
            }

            IsFinished = true;
        }
    }
}
