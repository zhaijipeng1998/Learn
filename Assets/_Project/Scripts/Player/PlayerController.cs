using System;
using UnityEngine;
using Wuxia.Input;

namespace Wuxia.Player
{
    /// <summary>
    /// 主角唯一的状态机与 Update 入口。位移、跳跃、冲刺、战斗都作为能力被本类调用，
    /// 它们不各自跑 Update（见 AGENTS.md 规则二）。A 轮只接入水平移动与重力，
    /// 跳跃/冲刺/战斗在 B、C 轮接入同一状态机。
    /// @trace MECH-003
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private InputReader _input;
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerState _initialState = PlayerState.Idle;

        private PlayerStats _stats;
        private PlayerState _state;

        public PlayerConfig Config { get { return _config; } }
        public PlayerStats Stats { get { return _stats; } }
        public PlayerState State { get { return _state; } }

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

            if (_motor != null)
            {
                _motor.Initialize(_stats);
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
            if (_input != null)
            {
                inputX = _input.MoveX;
            }

            if (_motor != null)
            {
                _motor.RefreshGrounded();
            }

            ResolveAutomaticState(inputX);

            if (_state == PlayerState.Dead)
            {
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
            if (_state == PlayerState.Dead || _state == PlayerState.Hurt)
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
        }
    }
}
