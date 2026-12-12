using System;
using UnityEngine;
using Wuxia.Input;
using Wuxia.Skills;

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
        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private PlayerInnerPower _innerPower;
        // 说明：技能释放器与被动运行时放在 Skills 目录；同程序集内允许引用，
        // 后续若要严格分层可抽 IPlayerAbility 接口，本轮先保持简单
        [SerializeField] private PlayerSkillCaster _skillCaster;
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
        public PlayerCombat Combat { get { return _combat; } }
        public PlayerSkillCaster SkillCaster { get { return _skillCaster; } }
        public PlayerInnerPower InnerPower { get { return _innerPower; } }

        /// <summary>朝向：1 右 / -1 左。无输入时保持上一次朝向。</summary>
        public int Facing { get { return _facing; } }

        /// <summary>状态变化通知：(旧状态, 新状态)。表现层只订阅，不回写状态。</summary>
        public event Action<PlayerState, PlayerState> OnStateChanged;

        /// <summary>冲刺起手（供「疾风」这类被动订阅），避免被动系统反向依赖角色控制器。</summary>
        public event Action OnDashStarted;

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

            if (_combat == null)
            {
                _combat = GetComponent<PlayerCombat>();
            }

            if (_innerPower == null)
            {
                _innerPower = GetComponent<PlayerInnerPower>();
            }

            if (_skillCaster == null)
            {
                _skillCaster = GetComponent<PlayerSkillCaster>();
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

            // 起冲：只能在自动状态（地面或空中）下触发，受击硬直中不可冲；冲刺可取消攻击
            if (isDashPressed && _state != PlayerState.Hurt && _dash != null && _dash.TryStart(inputX, _facing))
            {
                if (_combat != null)
                {
                    _combat.CancelAttack();
                }

                if (_skillCaster != null)
                {
                    _skillCaster.CancelCast();
                }

                if (OnDashStarted != null)
                {
                    OnDashStarted();
                }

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

            // 技能释放：释放中则锁住常规移动，只让技能推进（重力仍生效，避免悬空）
            if (_skillCaster != null)
            {
                _skillCaster.Tick(deltaTime, _facing);
                if (_skillCaster.IsCasting)
                {
                    TryChangeState(PlayerState.Cast);
                    if (_motor != null)
                    {
                        _motor.TickGravity(deltaTime);
                    }

                    return;
                }
            }

            bool isGrounded = _motor != null && _motor.IsGrounded;

            // 战斗与内力：判定窗在 PlayerCombat 内部推进，这里只负责按固定顺序驱动
            if (_combat != null)
            {
                _combat.Tick(deltaTime, isGrounded, _facing);
            }

            if (_innerPower != null)
            {
                _innerPower.Tick(deltaTime);
            }

            // 攻击中禁止起跳（冲刺仍可取消），否则连击会变成跳着打
            bool canJump = _combat == null || !_combat.IsAttacking;

            if (_jump != null && _motor != null)
            {
                _jump.Tick(deltaTime, isGrounded, isJumpPressed && canJump, isJumpHeld);
            }

            if (_combat != null && _combat.IsAttacking)
            {
                TryChangeState(PlayerState.Attack);
            }
            else
            {
                ResolveAutomaticState(inputX);
            }

            if (_state == PlayerState.Hurt)
            {
                // 硬直期间不接受移动输入，但重力照常，避免悬空
                if (_motor != null)
                {
                    _motor.TickGravity(deltaTime);
                }

                return;
            }

            // 地面攻击锁水平输入；空中攻击保留空中横向控制（假设 H9）
            float moveInput = inputX;
            if (_combat != null && _combat.IsAttacking && !_combat.IsAirAttack)
            {
                moveInput = 0f;
            }

            // 诊断：有输入却被锁成 0 时，每 30 帧打一条，定位「走不动」到底是锁定还是别的原因
            if (Mathf.Abs(inputX) > 0.1f && Mathf.Abs(moveInput) < 0.001f && Time.frameCount % 30 == 0)
            {
                Debug.Log("[Player] 移动被锁：state=" + _state
                    + " 攻击中=" + (_combat != null && _combat.IsAttacking)
                    + " 阶段=" + (_combat != null ? _combat.PhaseName : "-"));
            }

            if (_motor != null)
            {
                _motor.TickHorizontal(deltaTime, moveInput);
                _motor.TickGravity(deltaTime);
            }
        }

        /// <summary>
        /// 自动状态只处理 Idle / Run / Air 三者互转；Hurt 与 Dead 由战斗层显式进入，
        /// 避免「受击硬直被一次移动输入冲掉」。
        /// </summary>
        private void ResolveAutomaticState(float inputX)
        {
            // 注意：Attack 不在这里拦截，否则「攻击结束」后状态永远回不到 Idle/Run/Air
            if (_state == PlayerState.Dead || _state == PlayerState.Hurt || _state == PlayerState.Dash)
            {
                return;
            }

            // 技能释放：释放中则锁住常规移动，只让技能推进（重力仍生效，避免悬空）
            if (_skillCaster != null)
            {
                _skillCaster.Tick(deltaTime, _facing);
                if (_skillCaster.IsCasting)
                {
                    TryChangeState(PlayerState.Cast);
                    if (_motor != null)
                    {
                        _motor.TickGravity(deltaTime);
                    }

                    return;
                }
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
