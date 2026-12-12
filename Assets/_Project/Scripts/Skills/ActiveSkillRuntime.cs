using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 主动技能的运行时基类：一次释放创建一个实例，由 PlayerSkillCaster 每帧驱动。
    /// 只负责「这段技能表现与判定」，消耗内力的判定在 Caster 里。
    /// @trace MECH-004
    /// </summary>
    public abstract class ActiveSkillRuntime
    {
        protected SkillContext Context;
        protected ActiveSkillData Data;
        protected SkillBranch Branch;
        protected int Level;

        public bool IsFinished { get; protected set; }
        public ActiveSkillData SkillData { get { return Data; } }

        public virtual void Begin(SkillContext context, ActiveSkillData data, int level, SkillBranch branch)
        {
            Context = context;
            Data = data;
            Level = level;
            Branch = branch;
            IsFinished = false;
        }

        public abstract void Tick(float deltaTime);

        public virtual void Cancel()
        {
            IsFinished = true;
        }

        /// <summary>当前等级与分支修正后的伤害。</summary>
        protected int ScaledDamage
        {
            get
            {
                float multiplier = Data.GetDamageMultiplier(Level, Branch);
                return Mathf.RoundToInt(Data.Damage * multiplier);
            }
        }

        /// <summary>几何倍率：距离 / 半径 / 判定框。</summary>
        protected float RangeScale
        {
            get { return Branch != null && Level > 0 ? Branch.RangeMultiplier : 1f; }
        }

        /// <summary>效果倍率：回血 / 减伤 / 无敌时长。</summary>
        protected float EffectScale
        {
            get { return Branch != null && Level > 0 ? Branch.EffectMultiplier : 1f; }
        }

        protected bool IsBranchActive
        {
            get { return Branch != null && Level > 0; }
        }
    }
}
