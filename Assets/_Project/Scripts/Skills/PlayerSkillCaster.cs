using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;
using Wuxia.Input;
using Wuxia.Player;

namespace Wuxia.Skills
{
    /// <summary>
    /// 技能释放器：按 I / O 放槽 1 / 槽 2，先扣内力再创建运行时。
    /// 内力不足时不放，只打日志与提示（UI 可订阅 OnCastRejected）。
    /// @trace MECH-004
    /// </summary>
    public sealed class PlayerSkillCaster : MonoBehaviour
    {
        [SerializeField] private InputReader _input;
        [SerializeField] private PlayerController _controller;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerSkillSlots _slots;
        [SerializeField] private PlayerInnerPower _innerPower;
        [SerializeField] private PlayerPassiveRuntime _passives;
        [SerializeField] private Health _health;
        [SerializeField] private Hitbox _hitbox;
        [SerializeField] private DamageResolver _resolver;
        [SerializeField] private CameraShake _cameraShake;
        [SerializeField] private LayerMask _targetMask;
        [SerializeField] private bool _logCast = true;

        private SkillContext _context;
        private ActiveSkillRuntime _running;

        public bool IsCasting { get { return _running != null && !_running.IsFinished; } }

        /// <summary>技能真的放出来了（供音效等表现层订阅）。</summary>
        public event System.Action OnCastStarted;
        public ActiveSkillRuntime Running { get { return _running; } }
        public string CurrentSkillName { get { return _running != null && _running.SkillData != null ? _running.SkillData.DisplayName : "-"; } }

        private void Awake()
        {
            _context = new SkillContext();
            _context.Transform = transform;
            _context.Controller = _controller != null ? _controller : GetComponent<PlayerController>();
            _context.Motor = _motor != null ? _motor : GetComponent<PlayerMotor>();
            _context.Body = GetComponent<Rigidbody2D>();
            _context.InnerPower = _innerPower != null ? _innerPower : GetComponent<PlayerInnerPower>();
            _context.Health = _health != null ? _health : GetComponent<Health>();
            _context.Hitbox = _hitbox;
            _context.Resolver = _resolver;
            _context.CameraShake = _cameraShake;
            _context.Passives = _passives;
            _context.TargetMask = _targetMask;
        }

        /// <summary>由 PlayerController 每帧调用；释放中则只推进技能。</summary>
        public void Tick(float deltaTime, int facing)
        {
            if (_context != null)
            {
                _context.Facing = facing;
            }

            if (_running != null)
            {
                _running.Tick(deltaTime);
                if (_running.IsFinished)
                {
                    _running = null;
                }

                return;
            }

            if (_input == null)
            {
                return;
            }

            if (_input.IsSkill1Pressed)
            {
                TryCast(0);
            }
            else if (_input.IsSkill2Pressed)
            {
                TryCast(1);
            }
        }

        /// <summary>尝试释放某个槽；返回是否真的放出来了。</summary>
        public bool TryCast(int slot)
        {
            if (IsCasting || _slots == null)
            {
                return false;
            }

            ActiveSkillData data = _slots.GetActive(slot);
            if (data == null)
            {
                if (_logCast)
                {
                    Debug.Log("[Skill] 槽 " + (slot + 1) + " 是空的（还没获得技能）");
                }

                return false;
            }

            int level = _slots.GetActiveLevel(slot);
            SkillBranch branch = _slots.GetActiveBranch(slot);
            float cost = data.GetCost(data.InnerPowerCost, branch, level);

            if (_innerPower != null && !_innerPower.TryConsume(cost))
            {
                if (_logCast)
                {
                    Debug.Log("[Skill] 内力不足：" + data.DisplayName + " 需要 " + cost.ToString("F0")
                        + "，当前 " + _innerPower.Current.ToString("F0"));
                }

                return false;
            }

            if (OnCastStarted != null)
            {
                OnCastStarted();
            }

            ActiveSkillRuntime runtime = ActiveSkillFactory.Create(data.Effect);
            if (runtime == null)
            {
                if (_logCast)
                {
                    Debug.LogWarning("[Skill] 未实现的效果种类：" + data.Effect);
                }

                return false;
            }

            runtime.Begin(_context, data, level, branch);
            _running = runtime;

            if (_logCast)
            {
                Debug.Log("[Skill] 释放 " + data.DisplayName + "（消耗 " + cost.ToString("F0")
                    + "，剩余内力 " + (_innerPower != null ? _innerPower.Current.ToString("F0") : "-") + "）");
            }

            return true;
        }

        /// <summary>冲刺 / 受击时中断技能。</summary>
        public void CancelCast()
        {
            if (_running == null)
            {
                return;
            }

            _running.Cancel();
            _running = null;
        }
    }
}
