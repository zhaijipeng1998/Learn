namespace Wuxia.Combat
{
    /// <summary>
    /// 可受伤对象的统一契约。返回 true 表示这一击真的生效（未被无敌/死亡挡掉），
    /// 结算方据此决定是否播命中定格、震屏与墨点。
    /// @trace MECH-003
    /// </summary>
    public interface IDamageable
    {
        bool ApplyDamage(DamageInfo info);
    }
}
