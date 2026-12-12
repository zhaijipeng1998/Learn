namespace Wuxia.Player
{
    /// <summary>
    /// 运行时可变数值。由 PlayerConfig 拷贝而来，调试面板只改这里的值，
    /// 因此 Play 停止即复位，永不污染数据资产。
    /// @trace NUM-001
    /// </summary>
    public sealed class PlayerStats
    {
        public float MaxHealth;
        public float MaxInnerPower;

        public float MoveSpeed;
        public float AccelTime;
        public float DecelTime;
        public float AirControl;

        public float Gravity;
        public float FallGravityMultiplier;
        public float MaxFallSpeed;
        public float JumpVelocity;
        public float DoubleJumpVelocity;
        public float CoyoteTime;
        public float JumpBufferTime;
        public float JumpCutMultiplier;

        public float DropThroughIgnoreTime;
        public float DropThroughFallSpeed;

        public float DashDistance;
        public float DashDuration;
        public float DashInvincibleTime;
        public float DashLift;
        public float DashCooldown;
        public float DashHitCooldownReduce;
        public float DashCooldownMin;

        public float HurtInvincibleTime;

        public float DoubleJumpBonus;
        public float AirAttackBonus;

        public float InnerGainOnDamage;
        public float OutOfCombatDelay;
        public float InnerDecayPerSecond;

        public static PlayerStats CreateFrom(PlayerConfig config)
        {
            PlayerStats stats = new PlayerStats();
            if (config != null)
            {
                stats.CopyFrom(config);
            }

            return stats;
        }

        public void CopyFrom(PlayerConfig config)
        {
            if (config == null)
            {
                return;
            }

            MaxHealth = config.MaxHealth;
            MaxInnerPower = config.MaxInnerPower;

            MoveSpeed = config.MoveSpeed;
            AccelTime = config.AccelTime;
            DecelTime = config.DecelTime;
            AirControl = config.AirControl;

            Gravity = config.Gravity;
            FallGravityMultiplier = config.FallGravityMultiplier;
            MaxFallSpeed = config.MaxFallSpeed;
            JumpVelocity = config.JumpVelocity;
            DoubleJumpVelocity = config.DoubleJumpVelocity;
            CoyoteTime = config.CoyoteTime;
            JumpBufferTime = config.JumpBufferTime;
            JumpCutMultiplier = config.JumpCutMultiplier;
            DropThroughIgnoreTime = config.DropThroughIgnoreTime;
            DropThroughFallSpeed = config.DropThroughFallSpeed;

            DashDistance = config.DashDistance;
            DashDuration = config.DashDuration;
            DashInvincibleTime = config.DashInvincibleTime;
            DashLift = config.DashLift;
            DashCooldown = config.DashCooldown;
            DashHitCooldownReduce = config.DashHitCooldownReduce;
            DashCooldownMin = config.DashCooldownMin;

            HurtInvincibleTime = config.HurtInvincibleTime;

            InnerGainOnDamage = config.InnerGainOnDamage;
            OutOfCombatDelay = config.OutOfCombatDelay;
            InnerDecayPerSecond = config.InnerDecayPerSecond;
        }
    }
}
