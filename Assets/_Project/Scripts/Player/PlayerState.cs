namespace Wuxia.Player
{
    /// <summary>
    /// 玩家状态枚举。与 Game.md 的状态表一一对应；Attack 在 C 轮启用。
    /// @trace MECH-003
    /// </summary>
    public enum PlayerState
    {
        Idle = 0,
        Run = 1,
        Air = 2,
        Hurt = 3,
        Dead = 4,
        Dash = 5,
        Attack = 6,
        Cast = 7
    }
}
