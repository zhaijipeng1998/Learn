using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 技能数据基类：只放「所有技能都有」的字段（编号、名字、描述、图标、等级上限）。
    /// 主动与被动各自派生，具体数值在子类里。
    /// @trace MECH-004
    /// </summary>
    public abstract class SkillDefinition : ScriptableObject
    {
        [SerializeField] private string _skillId = "skill_id";
        [SerializeField] private string _displayName = "未命名技能";
        [SerializeField, TextArea(2, 4)] private string _description = string.Empty;
        [SerializeField] private Sprite _icon;

        public string SkillId { get { return _skillId; } }
        public string DisplayName { get { return _displayName; } }
        public string Description { get { return _description; } }
        public Sprite Icon { get { return _icon; } }

        /// <summary>等级上限：主动 2 阶、被动 1 阶（Game.md 升级规则）。</summary>
        public abstract int MaxLevel { get; }

        public abstract SkillKind Kind { get; }

        /// <summary>某一等级下显示在卡片上的标题，例如「剑气 · 三连」。</summary>
        public abstract string GetLevelTitle(int level);
    }
}
