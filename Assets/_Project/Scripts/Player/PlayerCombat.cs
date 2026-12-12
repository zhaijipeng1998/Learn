using System;
using UnityEngine;
using Wuxia.Combat;
using Wuxia.Input;

namespace Wuxia.Player
{
    /// <summary>
    /// 战斗能力：普攻三段连击（含连击窗口）、上挑（上+U）、空中攻击。
    /// 由 PlayerController 每帧驱动，自身不跑 Update。
    /// 阶段流转：Startup → Active（判定窗）→ Recovery →（ComboWindow / 下一段）。
    /// 连击窗口 0.35 s 从后摇结束时起算；落地、超时、受击都会重置连段（假设 H10）。
    /// @trace MECH-003, NUM-001
    /// </summary>
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private InputReader _input;
        [SerializeField] private Hitbox _hitbox;
        [SerializeField] private PlayerInnerPower _innerPower;
        [SerializeField] private AttackData _comboAttack1;
        [SerializeField] private AttackData _comboAttack2;
        [SerializeField] private AttackData _comboAttack3;
        [SerializeField] private AttackData _launchAttack;
        [SerializeField] private AttackData _airAttack;
        [SerializeField] private float _defaultComboWindow = 0.35f;
        [SerializeField] private bool _logCombatEvents = true;

        private enum AttackPhase
        {
            Idle = 0,
            Startup = 1,
            Active = 2,
            Recovery = 3,
            ComboWindow = 4
        }

        private IHitModifier _hitModifier;

        private AttackPhase _phase = AttackPhase.Idle;
        private AttackData _current;
        private float _phaseTimer;
        private int _completedSegments;
        private bool _isNextQueued;
        private int _facing = 1;

        /// <summary>是否处于前摇/判定/后摇（连击窗口不算，此时允许移动）。</summary>
        public bool IsAttacking
        {
            get
            {
                return _phase == AttackPhase.Startup
                    || _phase == AttackPhase.Active
                    || _phase == AttackPhase.Recovery;
            }
        }

        public bool IsInComboWindow { get { return _phase == AttackPhase.ComboWindow; } }
        public int CompletedSegments { get { return _completedSegments; } }
        public AttackData CurrentAttack { get { return _current; } }
        public float PhaseTimer { get { return _phaseTimer; } }
        public bool IsAirAttack { get { return _current != null && _current.IsAirAttack; } }
        public string PhaseName { get { return _phase.ToString(); } }

        /// <summary>命中事件转发，供特效 / 音效 / 统计订阅。</summary>
        public event Action<DamageInfo> OnHitLanded;

        private void Awake()
        {
            _hitModifier = GetComponent<IHitModifier>();
        }

        private void OnEnable()
        {
            if (_hitbox != null)
            {
                _hitbox.OnHitLanded += HandleHitLanded;
            }
        }

        private void OnDisable()
        {
            if (_hitbox != null)
            {
                _hitbox.OnHitLanded -= HandleHitLanded;
            }
        }

        /// <summary>每帧调用一次，必须在位移与重力之前。</summary>
        public void Tick(float deltaTime, bool isGrounded, int facing)
        {
            _facing = facing == 0 ? 1 : facing;

            if (_input == null)
            {
                return;
            }

            if (_phase == AttackPhase.Idle)
            {
                if (_input.IsAttackPressed)
                {
                    TryStartAttack(isGrounded);
                }

                return;
            }

            if (_phase == AttackPhase.ComboWindow)
            {
                _phaseTimer -= deltaTime;
                if (!isGrounded)
                {
                    ResetCombo();
                    return;
                }

                if (_input.IsAttackPressed)
                {
                    StartNextComboAttack();
                    return;
                }

                if (_phaseTimer <= 0f)
                {
                    ResetCombo();
                }

                return;
            }

            _phaseTimer -= deltaTime;

            if (_phase == AttackPhase.Active)
            {
                if (_hitbox != null)
                {
                    _hitbox.TickHit();
                }
            }

            // 判定或后摇中按 U 都算「预约下一段」，避免玩家要卡在后摇末尾才能连上
            if ((_phase == AttackPhase.Active || _phase == AttackPhase.Recovery)
                && _input.IsAttackPressed
                && _completedSegments < 3)
            {
                _isNextQueued = true;
            }

            if (_phaseTimer > 0f)
            {
                return;
            }

            if (_phase == AttackPhase.Startup)
            {
                EnterActive();
            }
            else if (_phase == AttackPhase.Active)
            {
                EnterRecovery();
            }
            else if (_phase == AttackPhase.Recovery)
            {
                FinishRecovery(isGrounded);
            }
        }

        /// <summary>冲刺 / 受击时强制中断，不进入连击窗口。</summary>
        public void CancelAttack()
        {
            ResetCombo();
        }

        private void TryStartAttack(bool isGrounded)
        {
            AttackData data;

            if (!isGrounded)
            {
                data = _airAttack;
            }
            else if (_input.IsUpHeld)
            {
                data = _launchAttack;
            }
            else
            {
                _completedSegments = 0;
                data = _comboAttack1;
            }

            if (data == null)
            {
                if (_logCombatEvents)
                {
                    Debug.LogWarning("[Combat] 收到攻击输入，但招式资产未挂（isGrounded=" + isGrounded
                        + " up=" + _input.IsUpHeld + "）");
                }

                return;
            }

            if (_logCombatEvents)
            {
                Debug.Log("[Combat] 起手 " + data.DisplayName + "（前摇 " + data.Startup + " s）");
            }

            BeginAttack(data);
        }

        private void BeginAttack(AttackData data)
        {
            _current = data;
            _phase = AttackPhase.Startup;
            _phaseTimer = data.Startup;
            _isNextQueued = false;

            if (_hitbox != null)
            {
                _hitbox.DamageMultiplier = ComputeDamageMultiplier(data);
                _hitbox.BeginAttack(data, _facing);
            }
        }

        /// <summary>暴击（疾风）在起手时结算一次；空中攻击吃「轻身」加成。</summary>
        private float ComputeDamageMultiplier(AttackData data)
        {
            float multiplier = 1f;
            if (_hitModifier == null)
            {
                return multiplier;
            }

            multiplier *= _hitModifier.ConsumeCritMultiplier();
            multiplier *= 1f + _hitModifier.GetDamageBonus(data != null && data.IsAirAttack);
            return multiplier;
        }

        private void EnterActive()
        {
            _phase = AttackPhase.Active;
            _phaseTimer = _current != null ? _current.ActiveTime : 0.05f;

            if (_hitbox != null)
            {
                _hitbox.SetActiveWindow(true);
            }
        }

        private void EnterRecovery()
        {
            _phase = AttackPhase.Recovery;
            _phaseTimer = _current != null ? _current.Recovery : 0.1f;

            if (_hitbox != null)
            {
                _hitbox.SetActiveWindow(false);
            }
        }

        private void FinishRecovery(bool isGrounded)
        {
            if (_hitbox != null)
            {
                _hitbox.EndAttack();
            }

            bool isComboAttack = _current == _comboAttack1 || _current == _comboAttack2 || _current == _comboAttack3;
            if (isComboAttack)
            {
                _completedSegments++;
            }

            bool canContinue = isComboAttack && _completedSegments < 3 && isGrounded;

            if (_isNextQueued && canContinue)
            {
                StartNextComboAttack();
                return;
            }

            if (canContinue)
            {
                _phase = AttackPhase.ComboWindow;
                float window = _current != null && _current.ComboWindow > 0f
                    ? _current.ComboWindow
                    : _defaultComboWindow;
                _phaseTimer = window;
                return;
            }

            ResetCombo();
        }

        private void StartNextComboAttack()
        {
            AttackData next;

            if (_completedSegments == 0)
            {
                next = _comboAttack1;
            }
            else if (_completedSegments == 1)
            {
                next = _comboAttack2;
            }
            else if (_completedSegments == 2)
            {
                next = _comboAttack3;
            }
            else
            {
                next = null;
            }

            if (next == null)
            {
                ResetCombo();
                return;
            }

            if (_hitbox != null)
            {
                _hitbox.EndAttack();
            }

            BeginAttack(next);
        }

        private void ResetCombo()
        {
            _phase = AttackPhase.Idle;
            _phaseTimer = 0f;
            _current = null;
            _completedSegments = 0;
            _isNextQueued = false;

            if (_hitbox != null)
            {
                _hitbox.EndAttack();
            }
        }

        private void HandleHitLanded(DamageInfo info)
        {
            if (_innerPower != null && _current != null)
            {
                float gain = _current.InnerPowerGain;
                if (_hitModifier != null)
                {
                    gain += _hitModifier.GetInnerGainBonus(_completedSegments);
                }

                _innerPower.Gain(gain);
            }

            if (_logCombatEvents)
            {
                Debug.Log("[Combat] 命中 " + (info.AttackId != null ? info.AttackId : "?")
                    + "  伤害 " + info.Amount
                    + "  连段 " + _completedSegments
                    + "  内力 " + (_innerPower != null ? _innerPower.Current.ToString("F1") : "-"));
            }

            if (OnHitLanded != null)
            {
                OnHitLanded(info);
            }
        }
    }
}
