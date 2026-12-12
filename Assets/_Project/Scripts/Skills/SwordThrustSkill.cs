using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 剑挑：向前突进一段距离，命中一次，把敌人挑飞（浮空 0.5 s）。
    /// 突进速度 = 距离 / 时长，与冲刺同一口径。
    /// @trace MECH-004
    /// </summary>
    public sealed class SwordThrustSkill : ActiveSkillRuntime
    {
        private float _timer;
        private bool _hasHit;

        public override void Begin(SkillContext context, ActiveSkillData data, int level, SkillBranch branch)
        {
            base.Begin(context, data, level, branch);

            float duration = Mathf.Max(0.05f, data.Duration);
            _timer = duration;
            _hasHit = false;

            if (context.Body != null)
            {
                context.Body.velocity = new Vector2(context.Facing * (data.Distance * RangeScale / duration), 0f);
            }
        }

        public override void Tick(float deltaTime)
        {
            if (!_hasHit)
            {
                _hasHit = true;
                Vector2 center = Context.Position + new Vector2(Context.Facing * Data.Distance * RangeScale * 0.5f, 0f);
                Vector2 size = new Vector2(Data.HitboxSize.x * RangeScale, Data.HitboxSize.y * RangeScale);
                SkillDamageUtility.DealArea(center, size, Context.TargetMask, Context.Resolver,
                    ScaledDamage, Data.Knockback, Data.LaunchTime, Data.HitStop, Context.Facing, Context.Position);
            }

            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            if (Context.Body != null)
            {
                Vector2 velocity = Context.Body.velocity;
                Context.Body.velocity = new Vector2(velocity.x * 0.2f, velocity.y);
            }

            IsFinished = true;
        }
    }
}
