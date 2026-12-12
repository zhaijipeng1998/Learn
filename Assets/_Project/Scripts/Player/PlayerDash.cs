using System;
using UnityEngine;

namespace Wuxia.Player
{
    /// <summary>
    /// 冲刺能力：水平突进 + 轨迹上扬 1.0 unit，带前段无敌帧与冷却（命中减 CD）。
    /// 水平速度 = DashDistance / DashDuration，竖直速度 = DashLift / DashDuration，
    /// 因此 0.18 s 内水平走满 4.5、竖直抬升 1.0（假设：轨迹为斜向上的直线）。
    /// 冷却按「两次冲刺起始时刻间隔 1.2 s」计算（假设 H8），从冲刺开始计时。
    /// @trace NUM-001, MECH-003
    /// </summary>
    public sealed class PlayerDash : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D _body;

        private PlayerStats _stats;
        private float _cooldownTimer;
        private float _dashTimer;
        private float _invincibleTimer;
        private int _direction = 1;

        public bool IsDashing { get { return _dashTimer > 0f; } }
        public bool IsInvincible { get { return _invincibleTimer > 0f; } }
        public float CooldownRemaining { get { return _cooldownTimer; } }
        public int Direction { get { return _direction; } }

        /// <summary>冲刺可用的进度，0 表示刚用完，1 表示已就绪，供 UI 画冷却环。</summary>
        public float CooldownProgress
        {
            get
            {
                if (_stats == null || _stats.DashCooldown <= 0f)
                {
                    return 1f;
                }

                return Mathf.Clamp01(1f - _cooldownTimer / _stats.DashCooldown);
            }
        }

        public event Action OnDashStarted;
        public event Action OnDashEnded;

        public void Initialize(PlayerStats stats, Rigidbody2D body)
        {
            _stats = stats;
            _body = body;
        }

        /// <summary>每帧推进冷却与无敌计时；冲刺期间的速度由 TickDash 维持。</summary>
        public void Tick(float deltaTime)
        {
            if (_stats == null)
            {
                return;
            }

            _cooldownTimer = Mathf.Max(0f, _cooldownTimer - deltaTime);
            _invincibleTimer = Mathf.Max(0f, _invincibleTimer - deltaTime);
        }

        /// <summary>
        /// 尝试起冲。moveInput 非零时朝输入方向，否则朝面向。
        /// 返回 false 表示仍在冷却或已在冲刺中，调用方据此保持原状态。
        /// </summary>
        public bool TryStart(float moveInput, int facing)
        {
            if (_stats == null || _body == null)
            {
                return false;
            }

            if (_dashTimer > 0f || _cooldownTimer > 0f)
            {
                return false;
            }

            _direction = Mathf.Abs(moveInput) > 0.1f ? (int)Mathf.Sign(moveInput) : facing;
            _dashTimer = _stats.DashDuration;
            _invincibleTimer = _stats.DashInvincibleTime;
            _cooldownTimer = _stats.DashCooldown;

            ApplyDashVelocity();

            if (OnDashStarted != null)
            {
                OnDashStarted();
            }

            return true;
        }

        /// <summary>冲刺期间每帧调用：维持恒定速度并推进剩余时长。</summary>
        public void TickDash(float deltaTime)
        {
            if (_dashTimer <= 0f)
            {
                return;
            }

            ApplyDashVelocity();
            _dashTimer -= deltaTime;
            if (_dashTimer <= 0f)
            {
                _dashTimer = 0f;
                if (OnDashEnded != null)
                {
                    OnDashEnded();
                }
            }
        }

        /// <summary>命中敌人时调用：冷却按 0.25 s 递减，但不低于 0.3 s。</summary>
        public void NotifyHitEnemy()
        {
            if (_stats == null || _cooldownTimer <= 0f)
            {
                return;
            }

            _cooldownTimer = Mathf.Max(_stats.DashCooldownMin, _cooldownTimer - _stats.DashHitCooldownReduce);
        }

        private void ApplyDashVelocity()
        {
            float horizontalSpeed = _stats.DashDistance / Mathf.Max(0.01f, _stats.DashDuration);
            float liftSpeed = _stats.DashLift / Mathf.Max(0.01f, _stats.DashDuration);
            _body.velocity = new Vector2(_direction * horizontalSpeed, liftSpeed);
        }
    }
}
