using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 被动技能数据：效果种类 + 两个主数值 + 1 条进阶（Game.md「被动 1 阶」）。
    /// 数值含义按种类解释：
    /// 内力周天 = 命中回内；铁布衫 = 减伤比例 / 持续秒；疾风 = 暴击倍率 / 有效窗口；
    /// 反震 = 反弹伤害；顺手 = 第三段回内；轻身 = 二段跳加成 / 空中攻击加成。
    /// @trace MECH-004, NUM-001
    /// </summary>
    [CreateAssetMenu(fileName = "passive_skill", menuName = "Wuxia/Passive Skill", order = 4)]
    public sealed class PassiveSkillData : SkillDefinition
    {
        [Header("基础")]
        [SerializeField] private PassiveSkillEffect _effect = PassiveSkillEffect.InnerCirculation;
        [SerializeField] private float _primaryValue = 4f;
        [SerializeField] private float _secondaryValue = 0f;

        [Header("进阶（1 阶）")]
        [SerializeField] private string _tierName = "进阶";
        [SerializeField, TextArea(2, 4)] private string _tierDescription = string.Empty;
        [SerializeField] private float _tierPrimaryValue = 8f;
        [SerializeField] private float _tierSecondaryValue = 0f;

        public PassiveSkillEffect Effect { get { return _effect; } }
        public float PrimaryValue { get { return _primaryValue; } }
        public float SecondaryValue { get { return _secondaryValue; } }
        public string TierName { get { return _tierName; } }
        public string TierDescription { get { return _tierDescription; } }
        public float TierPrimaryValue { get { return _tierPrimaryValue; } }
        public float TierSecondaryValue { get { return _tierSecondaryValue; } }

        public override int MaxLevel { get { return 1; } }
        public override SkillKind Kind { get { return SkillKind.Passive; } }

        public float GetPrimaryValue(int level)
        {
            return level >= 1 ? _tierPrimaryValue : _primaryValue;
        }

        public float GetSecondaryValue(int level)
        {
            return level >= 1 ? _tierSecondaryValue : _secondaryValue;
        }

        public override string GetLevelTitle(int level)
        {
            if (level <= 0)
            {
                return DisplayName;
            }

            return DisplayName + " · " + _tierName;
        }
    }
}
