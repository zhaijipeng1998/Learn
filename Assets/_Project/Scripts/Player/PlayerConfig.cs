using UnityEngine;

namespace Wuxia.Player
{
    /// <summary>
    /// 主角数值基线（只读数据资产）。运行时会被 PlayerStats 拷贝一份，Play 中改值只落在拷贝上。
    /// 数值来源：Game.md 二节「主角」表。
    /// @trace NUM-001
    /// </summary>
    [CreateAssetMenu(fileName = "player_config", menuName = "Wuxia/Player Config", order = 1)]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("生存资源")]
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private float _maxInnerPower = 100f;

        [Header("水平移动")]
        [SerializeField] private float _moveSpeed = 7f;
        [SerializeField] private float _accelTime = 0.08f;
        [SerializeField] private float _decelTime = 0.06f;
        [SerializeField] private float _airControl = 0.85f;

        [Header("重力与跳跃")]
        [SerializeField] private float _gravity = 45f;
        [SerializeField] private float _fallGravityMultiplier = 1.4f;
        [SerializeField] private float _maxFallSpeed = 28f;
        [SerializeField] private float _jumpVelocity = 15f;
        [SerializeField] private float _doubleJumpVelocity = 12f;
        [SerializeField] private float _coyoteTime = 0.1f;
        [SerializeField] private float _jumpBufferTime = 0.1f;
        [SerializeField] private float _jumpCutMultiplier = 0.5f;

        [Header("单向平台")]
        [SerializeField] private float _dropThroughIgnoreTime = 0.25f;
        [SerializeField] private float _dropThroughFallSpeed = 2f;

        [Header("冲刺")]
        [SerializeField] private float _dashDistance = 4.5f;
        [SerializeField] private float _dashDuration = 0.18f;
        [SerializeField] private float _dashInvincibleTime = 0.15f;
        [SerializeField] private float _dashLift = 1f;
        [SerializeField] private float _dashCooldown = 1.2f;
        [SerializeField] private float _dashHitCooldownReduce = 0.25f;
        [SerializeField] private float _dashCooldownMin = 0.3f;

        [Header("受击")]
        [SerializeField] private float _hurtInvincibleTime = 0.6f;

        [Header("内力")]
        [SerializeField] private float _innerGainOnDamage = 10f;
        [SerializeField] private float _outOfCombatDelay = 3f;
        [SerializeField] private float _innerDecayPerSecond = 5f;

        [Header("体型")]
        [SerializeField] private Vector2 _bodySize = new Vector2(0.8f, 2f);

        public float MaxHealth { get { return _maxHealth; } }
        public float MaxInnerPower { get { return _maxInnerPower; } }
        public float MoveSpeed { get { return _moveSpeed; } }
        public float AccelTime { get { return _accelTime; } }
        public float DecelTime { get { return _decelTime; } }
        public float AirControl { get { return _airControl; } }
        public float Gravity { get { return _gravity; } }
        public float FallGravityMultiplier { get { return _fallGravityMultiplier; } }
        public float MaxFallSpeed { get { return _maxFallSpeed; } }
        public float JumpVelocity { get { return _jumpVelocity; } }
        public float DoubleJumpVelocity { get { return _doubleJumpVelocity; } }
        public float CoyoteTime { get { return _coyoteTime; } }
        public float JumpBufferTime { get { return _jumpBufferTime; } }
        public float JumpCutMultiplier { get { return _jumpCutMultiplier; } }
        public float DropThroughIgnoreTime { get { return _dropThroughIgnoreTime; } }
        public float DropThroughFallSpeed { get { return _dropThroughFallSpeed; } }
        public float DashDistance { get { return _dashDistance; } }
        public float DashDuration { get { return _dashDuration; } }
        public float DashInvincibleTime { get { return _dashInvincibleTime; } }
        public float DashLift { get { return _dashLift; } }
        public float DashCooldown { get { return _dashCooldown; } }
        public float DashHitCooldownReduce { get { return _dashHitCooldownReduce; } }
        public float DashCooldownMin { get { return _dashCooldownMin; } }
        public float HurtInvincibleTime { get { return _hurtInvincibleTime; } }
        public float InnerGainOnDamage { get { return _innerGainOnDamage; } }
        public float OutOfCombatDelay { get { return _outOfCombatDelay; } }
        public float InnerDecayPerSecond { get { return _innerDecayPerSecond; } }
        public Vector2 BodySize { get { return _bodySize; } }

        private void OnValidate()
        {
            _maxHealth = Mathf.Max(1f, _maxHealth);
            _maxInnerPower = Mathf.Max(0f, _maxInnerPower);
            _moveSpeed = Mathf.Max(0.1f, _moveSpeed);
            _accelTime = Mathf.Max(0.01f, _accelTime);
            _decelTime = Mathf.Max(0.01f, _decelTime);
            _airControl = Mathf.Clamp(_airControl, 0f, 1f);
            _gravity = Mathf.Max(0f, _gravity);
            _fallGravityMultiplier = Mathf.Max(1f, _fallGravityMultiplier);
            _maxFallSpeed = Mathf.Max(1f, _maxFallSpeed);
            _jumpVelocity = Mathf.Max(0f, _jumpVelocity);
            _doubleJumpVelocity = Mathf.Max(0f, _doubleJumpVelocity);
            _coyoteTime = Mathf.Max(0f, _coyoteTime);
            _jumpBufferTime = Mathf.Max(0f, _jumpBufferTime);
            _jumpCutMultiplier = Mathf.Clamp(_jumpCutMultiplier, 0f, 1f);
            _dropThroughIgnoreTime = Mathf.Clamp(_dropThroughIgnoreTime, 0.05f, 0.6f);
            _dropThroughFallSpeed = Mathf.Max(0f, _dropThroughFallSpeed);
            _dashDistance = Mathf.Max(0f, _dashDistance);
            _dashDuration = Mathf.Max(0.01f, _dashDuration);
            _dashInvincibleTime = Mathf.Clamp(_dashInvincibleTime, 0f, _dashDuration);
            _dashCooldown = Mathf.Max(0f, _dashCooldown);
            _dashHitCooldownReduce = Mathf.Max(0f, _dashHitCooldownReduce);
            _dashCooldownMin = Mathf.Clamp(_dashCooldownMin, 0f, _dashCooldown);
            _hurtInvincibleTime = Mathf.Max(0f, _hurtInvincibleTime);
            _innerGainOnDamage = Mathf.Max(0f, _innerGainOnDamage);
            _outOfCombatDelay = Mathf.Max(0f, _outOfCombatDelay);
            _innerDecayPerSecond = Mathf.Max(0f, _innerDecayPerSecond);
            _bodySize.x = Mathf.Max(0.1f, _bodySize.x);
            _bodySize.y = Mathf.Max(0.1f, _bodySize.y);
        }
    }
}
