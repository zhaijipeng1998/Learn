namespace Wuxia.Skills
{
    /// <summary>
    /// 按效果种类创建运行时实例。加新技能只需在这里加一行 + 写一个运行时类，
    /// 其他系统（槽位、升级池、UI）都不用改。
    /// @trace MECH-004
    /// </summary>
    public static class ActiveSkillFactory
    {
        public static ActiveSkillRuntime Create(ActiveSkillEffect effect)
        {
            switch (effect)
            {
                case ActiveSkillEffect.SwordThrust:
                    return new SwordThrustSkill();
                case ActiveSkillEffect.SwordWave:
                    return new SwordWaveSkill();
                case ActiveSkillEffect.BlinkStep:
                    return new BlinkStepSkill();
                case ActiveSkillEffect.WhirlSlash:
                    return new WhirlSlashSkill();
                case ActiveSkillEffect.Breath:
                    return new BreathSkill();
                case ActiveSkillEffect.FallingBlade:
                    return new FallingBladeSkill();
                default:
                    return null;
            }
        }
    }
}
