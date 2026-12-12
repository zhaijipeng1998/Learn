using System;
using UnityEngine;
using Wuxia.Input;

namespace Wuxia.Player
{
    /// <summary>
    /// 主角唯一的状态机与 Update 入口。位移、跳跃、冲刺、穿平台都作为能力被本类调用，
    /// 它们不各自跑 Update（见 AGENTS.md 规则二）。
    /// 每帧调用顺序固定：刷新地面 → 推进计时器 → 冲刺（早退）→ 跳跃 → 穿平台 → 状态解析 → 位移与重力。
    /// @trace MECH-003
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private InputReader _input;
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerJump _jump;
        [SerializeField] private PlayerDash _dash;
        [SerializeField] private PlayerDropThrough _dropThrough;
        [SerializeField] private PlayerState _initialState = PlayerState.Idle;

        private PlayerStats _stats;
        private PlayerState _state;
        private int _facing = 1;

        public PlayerConfig Config { get { return _config; } }
        public PlayerStats Stats { get { return _stats; } }
        public PlayerState State { get { return _state; } }
        public PlayerMotor Motor { get { return _motor; } }
        public PlayerJump Jump { get { return _jump; } }
        public PlayerDash Dash { get { return _dash; } }

        /// <summary>朝向：1 右 / -1 左。无输入时保持上一次朝向。</summary>
        public int Facing { get { return _facing; } }

        /// <summary>状态变化通知：(旧状态, 新状态)。表现层只订阅，不回写状态。</summary>
        public event Action<PlayerState, PlayerState> OnStateChanged;

        private void Awake()
        {
            if (_config == null)
            {
                Debug.LogError("[PlayerController] 未指定 PlayerConfig，组件停用。");
                enabled = false;
                return;
            }

            _stats = PlayerStats.CreateFrom(_config);

            if (_motor == null)
            {
                _motor = GetComponent<PlayerMotor>();
            }

            if (_jump == null)
            {
                _jump = GetComponent<PlayerJump>();
            }

            if (_dash == null)
            {
                _dash = GetComponent<PlayerDash>();
            }

            if (_dropThrough == null)
            {
                _dropThrough = GetComponent<PlayerDropThrough>();
            }

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            Collider2D bodyCollider = GetComponent<Collider2D>();

            if (_motor != null)
            {
                _motor.Initialize(_stats);
            }

            if (_jump != null)
            {
                _jump.Initialize(_stats, body);
            }

            if (_dash != null)
            {
                _dash.Initialize(_stats, body);
            }

            if (_dropThrough != null)
            {
                _dropThrough.Initialize(_stats, _motor, body, bodyCollider);
            }

            _state = _initialState;
        }

        private void Update()
        {
            if (_stats == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;

            float inputX = 0f;
            bool isJumpPressed = false;
            bool isJumpHeld = false;
            bool isDashPressed = false;
            bool isDropPressed = false;
            if (_input != null)
            {
                inputX = _input.MoveX;
                isJumpPressed = _input.IsJumpPressed;
                isJumpHeld = _input.IsJumpHeld;
                isDashPressed = _input.IsDashPressed;
                isDropPressed = _input.IsDropThroughPressed;
            }

            if (Mathf.Abs(inputX) > 0.05f)
            {
                _facing = (int)Mathf.Sign(inputX);
            }

            if (_motor != null)
            {
                _motor.RefreshGrounded();
            }

            if (_dash != null)
            {
                _dash.Tick(deltaTime);
            }

            if (_dropThrough != null)
            {
                _dropThrough.Tick(deltaTime);
            }

            if (_state == PlayerState.Dead)
            {
                return;
            }

            // 冲刺中：只维持冲刺速度，不跑水平控制与重力
            if (_dash != null && _dash.IsDashing)
            {
                TryChangeState(PlayerState.Dash);
                _dash.TickDash(deltaTime);
                return;
            }

            // 起冲：只能在自动状态（地面或空中）下触发，受击硬直中不可冲
            if (isDashPressed && _state != PlayerState.Hurt && _dash != null && _dash.TryStart(inputX, _facing))
            {
                if (_jump != null)
                {
                    _jump.Interrupt();
                }

                TryChangeState(PlayerState.Dash);
                _dash.TickDash(deltaTime);
                return;
            }

            if (isDropPressed && _dropThrough != null)
            {
                _dropThrough.TryDropThrough();
            }

            if (_jump != null && _motor != null)
            {
                _jump.Tick(deltaTime, _motor.IsGrounded, isJumpPressed, isJumpHeld);
            }

            ResolveAutomaticState(inputX);

            if (_state == PlayerState.Hurt)
            {
                // 硬直期间不接受移动输入，但重力照常，避免悬空
                if (_motor != null)
                {
                    _motor.TickGravity(deltaTime);
                }

                return;
            }

            if (_motor != null)
            {
                _motor.TickHorizontal(deltaTime, inputX);
                _motor.TickGravity(deltaTime);
            }
        }

        /// <summary>
        /// 自动状态只处理 Idle / Run / Air 三者互转；Hurt 与 Dead 由战斗层显式进入，
        /// 避免「受击硬直被一次移动输入冲掉」。
        /// </summary>
        private void ResolveAutomaticState(float inputX)
        {
            if (_state == PlayerState.Dead || _state == PlayerState.Hurt || _state == PlayerState.Dash)
            {
                return;
            }

            bool isGrounded = _motor != null && _motor.IsGrounded;
            PlayerState next;
            if (!isGrounded)
            {
                next = PlayerState.Air;
            }
            else
            {
                next = Mathf.Abs(inputX) > 0.05f ? PlayerState.Run : PlayerState.Idle;
            }

            TryChangeState(next);
        }

        /// <summary>返回是否真的发生转移；终态 Dead 不可被覆盖。</summary>
        public bool TryChangeState(PlayerState next)
        {
            if (_state == next)
            {
                return false;
            }

            if (_state == PlayerState.Dead)
            {
                return false;
            }

            PlayerState previous = _state;
            _state = next;
            if (OnStateChanged != null)
            {
                OnStateChanged(previous, next);
            }

            return true;
        }

        /// <summary>战斗层在受击硬直结束时调用，把控制权交回自动状态。</summary>
        public void RecoverFromHurt()
        {
            if (_state == PlayerState.Hurt)
            {
                TryChangeState(PlayerState.Idle);
            }
        }

        /// <summary>把运行时数值整体重置回数据资产的值（调试面板「还原」按钮用）。</summary>
        public void ResetStatsToConfig()
        {
            if (_stats == null || _config == null)
            {
                return;
            }

            _stats.CopyFrom(_config);
        }

        public void TeleportTo(Vector3 position)
        {
            transform.position = position;
            if (_motor != null)
            {
                _motor.StopMotion();
            }

            if (_jump != null)
            {
                _jump.Interrupt();
            }
        }
    }
}
