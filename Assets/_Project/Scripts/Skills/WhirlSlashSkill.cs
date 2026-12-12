using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 旋斩：原地转 0.8 s，每 0.2 s 一段，共 4 段（分支「狂风」+2 段，「重刃」每段伤害提高）。
    /// 期间横向速度为 0，避免边转边滑走。
    /// @trace MECH-004
    /// </summary>
    public sealed class WhirlSlashSkill : ActiveSkillRuntime
    {
        private const int BASE_HITS = 4;

        private float _timer;
        private float _intervalTimer;
        private int _hitsDone;
        private int _maxHits;

        public override void Begin(SkillContext context, ActiveSkillData data, int level, SkillBranch branch)
        {
            base.Begin(context, data, level, branch);

            _timer = Mathf.Max(0.1f, data.Duration);
            _intervalTimer = 0f;
            _hitsDone = 0;
            _maxHits = BASE_HITS + data.GetExtraHits(level, branch);

            if (context.Body != null)
            {
                context.Body.velocity = new Vector2(0f, context.Body.velocity.y);
            }
        }

        public override void Tick(float deltaTime)
        {
            _timer -= deltaTime;
            _intervalTimer -= deltaTime;

            if (_hitsDone < _maxHits && _intervalTimer <= 0f)
            {
                _intervalTimer = Data.Interval;
                _hitsDone++;

                Vector2 center = Context.Position;
                Vector2 size = new Vector2(Data.Radius * 2f * RangeScale, Data.Radius * 2f * RangeScale);
                SkillDamageUtility.DealArea(center, size, Context.TargetMask, Context.Resolver,
                    ScaledDamage, Data.Knockback, Data.LaunchTime, Data.HitStop, Context.Facing, Context.Position);
            }

            if (_timer > 0f)
            {
                return;
            }

            IsFinished = true;
        }
    }
}
