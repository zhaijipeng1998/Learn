using UnityEngine;
using Wuxia.Combat;
using Wuxia.Player;

namespace Wuxia.Skills
{
    /// <summary>
    /// 被动汇总：把 2 个被动槽的数值折算成一组运行时修正，供战斗、跳跃、受伤结算直接读取。
    /// 同时实现 IDamageMitigator，承接铁布衫（受击后减伤）与反震（受击反击），
    /// 也承接归元这类「技能期间减伤」（SetSkillDamageReduction）。
    /// @trace MECH-004, NUM-001
    /// </summary>
    public sealed class PlayerPassiveRuntime : MonoBehaviour, IDamageMitigator, IHitModifier
    {
        [SerializeField] private PlayerSkillSlots _slots;
        [SerializeField] private PlayerController _controller;
        [SerializeField] private DamageResolver _resolver;
        [SerializeField] private LayerMask _targetMask;
        [SerializeField] private float _reflectRadius = 2.5f;
        [SerializeField] private float _reflectKnockback = 5f;

        private float _innerOnHitBonus;
        private float _ironShirtReduction;
        private float _ironShirtWindow;
        private float _critMultiplier = 1f;
        private float _critWindow;
        private float _reflectDamage;
        private float _thirdHitInner;
        private float _doubleJumpBonus;
        private float _airAttackBonus;

        private float _ironShirtTimer;
        private float _critTimer;
        private bool _critArmed;
        private float _skillReduction;

        public float InnerOnHitBonus { get { return _innerOnHitBonus; } }
        public float ThirdHitInner { get { return _thirdHitInner; } }
        public float DoubleJumpBonus { get { return _doubleJumpBonus; } }
        public float AirAttackBonus { get { return _airAttackBonus; } }
        public bool IsIronShirtActive { get { return _ironShirtTimer > 0f; } }
        public bool IsCritArmed { get { return _critArmed && _critTimer > 0f; } }
        public float SkillDamageReduction { get { return _skillReduction; } }

        private void Awake()
        {
            if (_slots != null)
            {
                _slots.OnSlotsChanged += Rebuild;
            }

            Rebuild();
        }

        private void OnEnable()
        {
            if (_controller != null)
            {
                _controller.OnDashStarted += NotifyDashStarted;
            }
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.OnDashStarted -= NotifyDashStarted;
            }
        }

        private void OnDestroy()
        {
            if (_slots != null)
            {
                _slots.OnSlotsChanged -= Rebuild;
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (_ironShirtTimer > 0f)
            {
                _ironShirtTimer -= deltaTime;
            }

            if (_critTimer > 0f)
            {
                _critTimer -= deltaTime;
                if (_critTimer <= 0f)
                {
                    _critArmed = false;
                }
            }
        }

        /// <summary>冲刺后「疾风」生效：接下来一次命中必暴。</summary>
        // 所有 Awake 跑完后再同步一次静态加成，避免拿到还没建好的 PlayerStats
        private void Start()
        {
            Rebuild();
        }

        public float GetDamageBonus(bool isAirAttack)
        {
            return isAirAttack ? _airAttackBonus : 0f;
        }

        public float GetInnerGainBonus(int comboIndex)
        {
            float bonus = _innerOnHitBonus;
            if (comboIndex >= 2)
            {
                bonus += _thirdHitInner;
            }

            return bonus;
        }

        public void NotifyDashStarted()
        {
            if (_critMultiplier <= 1f)
            {
                return;
            }

            _critArmed = true;
            _critTimer = _critWindow;
        }

        /// <summary>取一次暴击倍率；取出后该次窗口作废（一次冲刺只加强一次）。</summary>
        public float ConsumeCritMultiplier()
        {
            if (!_critArmed || _critTimer <= 0f)
            {
                return 1f;
            }

            _critArmed = false;
            _critTimer = 0f;
            return _critMultiplier;
        }

        /// <summary>归元等技能开启的减伤，0 表示无。</summary>
        public void SetSkillDamageReduction(float reduction)
        {
            _skillReduction = Mathf.Clamp01(reduction);
        }

        public int ModifyIncomingDamage(int amount, DamageInfo info)
        {
            float multiplier = 1f;

            if (_ironShirtTimer > 0f)
            {
                multiplier *= 1f - _ironShirtReduction;
            }

            if (_skillReduction > 0f)
            {
                multiplier *= 1f - _skillReduction;
            }

            if (multiplier >= 1f)
            {
                return amount;
            }

            return Mathf.Max(1, Mathf.RoundToInt(amount * multiplier));
        }

        public void NotifyDamageApplied(int amount, DamageInfo info)
        {
            if (_ironShirtReduction > 0f)
            {
                _ironShirtTimer = _ironShirtWindow;
            }

            if (_reflectDamage > 0f)
            {
                Reflect();
            }
        }

        private void Reflect()
        {
            Vector2 center = transform.position;
            Vector2 size = new Vector2(_reflectRadius * 2f, _reflectRadius * 2f);
            SkillDamageUtility.DealArea(center, size, _targetMask, _resolver,
                Mathf.RoundToInt(_reflectDamage), _reflectKnockback, 0f, 0.03f, 1, center);
        }

        private void Rebuild()
        {
            _innerOnHitBonus = 0f;
            _ironShirtReduction = 0f;
            _ironShirtWindow = 0f;
            _critMultiplier = 1f;
            _critWindow = 0f;
            _reflectDamage = 0f;
            _thirdHitInner = 0f;
            _doubleJumpBonus = 0f;
            _airAttackBonus = 0f;

            if (_slots == null)
            {
                SyncStaticBonuses();
                return;
            }

            for (int i = 0; i < PlayerSkillSlots.PASSIVE_SLOT_COUNT; i++)
            {
                PassiveSkillData data = _slots.GetPassive(i);
                if (data == null)
                {
                    continue;
                }

                int level = _slots.GetPassiveLevel(i);
                float primary = data.GetPrimaryValue(level);
                float secondary = data.GetSecondaryValue(level);

                switch (data.Effect)
                {
                    case PassiveSkillEffect.InnerCirculation:
                        _innerOnHitBonus = primary;
                        break;
                    case PassiveSkillEffect.IronShirt:
                        _ironShirtReduction = primary;
                        _ironShirtWindow = secondary;
                        break;
                    case PassiveSkillEffect.GaleStep:
                        _critMultiplier = primary;
                        _critWindow = secondary;
                        break;
                    case PassiveSkillEffect.Retaliate:
                        _reflectDamage = primary;
                        break;
                    case PassiveSkillEffect.Handy:
                        _thirdHitInner = primary;
                        break;
                    case PassiveSkillEffect.LightBody:
                        _doubleJumpBonus = primary;
                        _airAttackBonus = secondary;
                        break;
                }
            }

            SyncStaticBonuses();
        }

        /// <summary>把跳跃/空中加成写进运行时数值，PlayerJump 与 PlayerCombat 从那里读，不反向依赖技能模块。</summary>
        private void SyncStaticBonuses()
        {
            if (_controller == null || _controller.Stats == null)
            {
                return;
            }

            _controller.Stats.DoubleJumpBonus = _doubleJumpBonus;
            _controller.Stats.AirAttackBonus = _airAttackBonus;
        }
    }
}
