using System;
using UnityEngine;

namespace Wuxia.Player
{
    /// <summary>
    /// 跳跃能力：一段跳、二段跳、土狼时间、跳跃缓冲、松键截断上升（可变跳跃高度）。
    /// 不自带 Update，由 PlayerController 按固定顺序调用 Tick。
    /// 口径说明：土狼时间内起跳算「第一段」，消耗跳跃次数，落地重置（假设 H6）；
    /// 走下平台且土狼时间耗尽后，第一段自动视为已用，空中只剩一次二段跳。
    /// @trace NUM-001, MECH-003
    /// </summary>
    public sealed class PlayerJump : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D _body;

        private PlayerStats _stats;
        private float _coyoteTimer;
        private float _bufferTimer;
        private int _jumpsUsed;
        private bool _isJumpCutAvailable;

        public int JumpsUsed { get { return _jumpsUsed; } }
        public bool HasBufferedJump { get { return _bufferTimer > 0f; } }
        public float CoyoteRemaining { get { return _coyoteTimer; } }
        public float BufferRemaining { get { return _bufferTimer; } }

        /// <summary>一段跳（含土狼跳）触发。</summary>
        public event Action OnJumped;

        /// <summary>二段跳触发，供特效与音效订阅。</summary>
        public event Action OnDoubleJumped;

        public void Initialize(PlayerStats stats, Rigidbody2D body)
        {
            _stats = stats;
            _body = body;
        }

        /// <summary>
        /// 每帧调用一次，顺序为：刷新计时器 → 消费缓冲 → 处理松键截断。
        /// 必须在 PlayerMotor.TickGravity 之前调用，否则本帧跳跃会被重力吃掉一帧。
        /// </summary>
        public void Tick(float deltaTime, bool isGrounded, bool isJumpPressed, bool isJumpHeld)
        {
            if (_stats == null || _body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;

            // 只在下落或静止时重置跳跃次数，避免「起跳当帧仍判定在地面」导致无限跳
            if (isGrounded && velocity.y <= 0.01f)
            {
                _jumpsUsed = 0;
                _coyoteTimer = _stats.CoyoteTime;
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - deltaTime);

                // 走下平台且土狼时间耗尽：第一段视为已用
                if (!isGrounded && _coyoteTimer <= 0f && _jumpsUsed == 0)
                {
                    _jumpsUsed = 1;
                }
            }

            if (isJumpPressed)
            {
                _bufferTimer = _stats.JumpBufferTime;
            }
            else
            {
                _bufferTimer = Mathf.Max(0f, _bufferTimer - deltaTime);
            }

            if (_bufferTimer > 0f)
            {
                if (isGrounded || _coyoteTimer > 0f)
                {
                    PerformJump(_stats.JumpVelocity, false);
                }
                else if (_jumpsUsed < 2)
                {
                    // 「轻身」被动：二段跳初速按百分比提高
                    float boosted = _stats.DoubleJumpVelocity * (1f + _stats.DoubleJumpBonus);
                    PerformJump(boosted, true);
                }
            }

            // 松键截断：只截断一次上升，且必须仍在上升
            velocity = _body.velocity;
            if (!isJumpHeld && _isJumpCutAvailable && velocity.y > 0f)
            {
                velocity.y *= _stats.JumpCutMultiplier;
                _body.velocity = velocity;
                _isJumpCutAvailable = false;
            }
        }

        /// <summary>冲刺、受击等会打断跳跃状态时清空缓冲与土狼计时。</summary>
        public void Interrupt()
        {
            _bufferTimer = 0f;
            _coyoteTimer = 0f;
            _isJumpCutAvailable = false;
        }

        private void PerformJump(float jumpVelocity, bool isDoubleJump)
        {
            Vector2 velocity = _body.velocity;
            velocity.y = jumpVelocity;
            _body.velocity = velocity;

            _jumpsUsed++;
            _bufferTimer = 0f;
            _coyoteTimer = 0f;
            _isJumpCutAvailable = true;

            if (isDoubleJump)
            {
                if (OnDoubleJumped != null)
                {
                    OnDoubleJumped();
                }
            }
            else
            {
                if (OnJumped != null)
                {
                    OnJumped();
                }
            }
        }
    }
}
