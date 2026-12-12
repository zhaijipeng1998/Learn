namespace Wuxia.Skills
{
    /// <summary>
    /// 三选一里的一张卡：是「新技能」还是「某技能的升级」，以及对应的槽位与分支。
    /// 纯数据，UI 只负责显示与把选择结果交回升级池。
    /// @trace MECH-004
    /// </summary>
    public struct UpgradeOption
    {
        public SkillDefinition Skill;
        public int SlotIndex;
        public int BranchIndex;
        public bool IsNewSkill;
        public string Title;
        public string Description;
    }
}
