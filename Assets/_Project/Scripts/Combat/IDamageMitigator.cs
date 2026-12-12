namespace Wuxia.Combat
{
    /// <summary>
    /// 受伤前后的拦截点。玩家身上的被动（铁布衫减伤、反震反弹）与技能状态（归元减伤）
    /// 通过实现本接口参与结算，DamageReceiver 不反过来依赖被动系统。
    /// @trace MECH-004
    /// </summary>
    public interface IDamageMitigator
    {
        /// <summary>返回修正后的伤害数值（0 表示完全挡下）。</summary>
        int ModifyIncomingDamage(int amount, DamageInfo info);

        /// <summary>伤害真正落地后通知（用于反震这类「受击后反击」）。</summary>
        void NotifyDamageApplied(int amount, DamageInfo info);
    }
}
