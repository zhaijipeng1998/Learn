namespace Wuxia.Combat
{
    /// <summary>
    /// 受击反应接口：DamageResolver 在伤害真正生效后调用，
    /// 让目标自己决定要不要后仰、硬直多久。敌人实现它，玩家不实现（玩家受伤看血条）。
    /// @trace NUM-001
    /// </summary>
    public interface IHitReaction
    {
        void OnHit(DamageInfo info);
    }
}
