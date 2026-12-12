namespace Wuxia.Combat
{
    /// <summary>
    /// 命中修正点：被动（疾风暴击、轻身空中加成、内力周天回内）通过实现本接口参与命中结算。
    /// 放在 Combat 里，玩法模块（Player）只需依赖接口，不必依赖技能模块。
    /// @trace MECH-004
    /// </summary>
    public interface IHitModifier
    {
        /// <summary>消耗一次暴击机会并返回倍率（无暴击返回 1）。</summary>
        float ConsumeCritMultiplier();

        /// <summary>该次攻击的额外伤害倍率（空中攻击加成等），0 表示无。</summary>
        float GetDamageBonus(bool isAirAttack);

        /// <summary>该次命中额外回内（内力周天 / 顺手第三段）。comboIndex 从 0 开始。</summary>
        float GetInnerGainBonus(int comboIndex);
    }
}
