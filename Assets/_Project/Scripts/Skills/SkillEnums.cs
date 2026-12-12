namespace Wuxia.Skills
{
    /// <summary>主动技能的效果种类。一个种类对应一个运行时实现，数据资产只选种类不写逻辑。</summary>
    public enum ActiveSkillEffect
    {
        SwordThrust = 0,
        SwordWave = 1,
        BlinkStep = 2,
        WhirlSlash = 3,
        Breath = 4,
        FallingBlade = 5
    }

    /// <summary>被动技能的效果种类。数值全部来自资产，代码只按种类走不同分支。</summary>
    public enum PassiveSkillEffect
    {
        InnerCirculation = 0,
        IronShirt = 1,
        GaleStep = 2,
        Retaliate = 3,
        Handy = 4,
        LightBody = 5
    }

    /// <summary>技能槽类型。</summary>
    public enum SkillKind
    {
        Active = 0,
        Passive = 1
    }
}
