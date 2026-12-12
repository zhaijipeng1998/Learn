using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 归元：站定 1.2 s，期间伤害减半（由被动运行时汇总），结束时回血 25。
    /// 不消耗内力（Game.md 内力列为 0）。
    /// @trace MECH-004
    /// </summary>
    public sealed class BreathSkill : ActiveSkillRuntime
    {
        private float _timer;
        private bool _reductionApplied;

        public override void Begin(SkillContext context, ActiveSkillData data, int level, SkillBranch branch)
        {
            base.Begin(context, data, level, branch);

            _timer = Mathf.Max(0.1f, data.Duration);
            _reductionApplied = false;

            if (context.Body != null)
            {
                context.Body.velocity = new Vector2(0f, context.Body.velocity.y);
            }

            if (context.Passives != null)
            {
                context.Passives.SetSkillDamageReduction(data.DamageReduction * EffectScale);
                _reductionApplied = true;
            }
        }

        public override void Tick(float deltaTime)
        {
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            if (Context.Health != null)
            {
                Context.Health.Heal(Mathf.RoundToInt(Data.Heal * EffectScale));
            }

            ClearReduction();
            IsFinished = true;
        }

        public override void Cancel()
        {
            ClearReduction();
            base.Cancel();
        }

        private void ClearReduction()
        {
            if (!_reductionApplied || Context == null || Context.Passives == null)
            {
                return;
            }

            Context.Passives.SetSkillDamageReduction(0f);
            _reductionApplied = false;
        }
    }
}
