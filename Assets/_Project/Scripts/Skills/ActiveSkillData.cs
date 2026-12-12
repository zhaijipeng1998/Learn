using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 主动技能数据：内力消耗、伤害、持续时间，以及「具体怎么动」的几何参数。
    /// 数值来源：Game.md 三节「主动」表。每个技能还带 2 个进阶分支。
    /// @trace MECH-004, NUM-001
    /// </summary>
    [CreateAssetMenu(fileName = "active_skill", menuName = "Wuxia/Active Skill", order = 3)]
    public sealed class ActiveSkillData : SkillDefinition
    {
        [Header("基础")]
        [SerializeField] private ActiveSkillEffect _effect = ActiveSkillEffect.SwordThrust;
        [SerializeField] private float _innerPowerCost = 20f;
        [SerializeField] private int _damage = 18;
        [SerializeField] private float _hitStop = 0.05f;

        [Header("几何参数（各技能按需使用）")]
        [SerializeField] private float _distance = 3f;
        [SerializeField] private float _speed = 18f;
        [SerializeField] private float _range = 9f;
        [SerializeField] private float _duration = 0.8f;
        [SerializeField] private float _interval = 0.2f;
        [SerializeField] private float _radius = 2.5f;
        [SerializeField] private Vector2 _hitboxSize = new Vector2(2.2f, 2f);
        [SerializeField] private float _launchTime = 0f;
        [SerializeField] private float _knockback = 0f;
        [SerializeField] private float _invincibleTime = 0f;
        [SerializeField] private float _heal = 0f;
        [SerializeField] private float _damageReduction = 0f;

        [Header("进阶分支（二选一）")]
        [SerializeField] private SkillBranch[] _branches = new SkillBranch[2];

        public ActiveSkillEffect Effect { get { return _effect; } }
        public float InnerPowerCost { get { return _innerPowerCost; } }
        public int Damage { get { return _damage; } }
        public float HitStop { get { return _hitStop; } }
        public float Distance { get { return _distance; } }
        public float Speed { get { return _speed; } }
        public float Range { get { return _range; } }
        public float Duration { get { return _duration; } }
        public float Interval { get { return _interval; } }
        public float Radius { get { return _radius; } }
        public Vector2 HitboxSize { get { return _hitboxSize; } }
        public float LaunchTime { get { return _launchTime; } }
        public float Knockback { get { return _knockback; } }
        public float InvincibleTime { get { return _invincibleTime; } }
        public float Heal { get { return _heal; } }
        public float DamageReduction { get { return _damageReduction; } }

        public override int MaxLevel { get { return 2; } }
        public override SkillKind Kind { get { return SkillKind.Active; } }

        public SkillBranch GetBranch(int index)
        {
            if (_branches == null || index < 0 || index >= _branches.Length)
            {
                return null;
            }

            return _branches[index];
        }

        public int BranchCount
        {
            get { return _branches != null ? _branches.Length : 0; }
        }

        public override string GetLevelTitle(int level)
        {
            if (level <= 0)
            {
                return DisplayName;
            }

            return DisplayName + " · " + (level >= 2 ? "二阶" : "一阶");
        }

        /// <summary>二阶在一阶基础上再叠一次分支修正，并把附加次数再 +1，作为「强化该分支」的落法。</summary>
        public float GetDamageMultiplier(int level, SkillBranch branch)
        {
            if (branch == null || level <= 0)
            {
                return 1f;
            }

            float multiplier = branch.DamageMultiplier;
            if (level >= 2)
            {
                multiplier = multiplier * 1.2f;
            }

            return multiplier;
        }

        public int GetExtraHits(int level, SkillBranch branch)
        {
            if (branch == null || level <= 0)
            {
                return 0;
            }

            return level >= 2 ? branch.ExtraHits + 1 : branch.ExtraHits;
        }

        public int GetExtraProjectiles(int level, SkillBranch branch)
        {
            if (branch == null || level <= 0)
            {
                return 0;
            }

            return level >= 2 ? branch.ExtraProjectiles + 1 : branch.ExtraProjectiles;
        }

        public float GetCost(float baseCost, SkillBranch branch, int level)
        {
            if (branch == null || level <= 0)
            {
                return baseCost;
            }

            return baseCost * branch.CostMultiplier;
        }

        private void OnValidate()
        {
            _innerPowerCost = Mathf.Max(0f, _innerPowerCost);
            _damage = Mathf.Max(0, _damage);
            _hitStop = Mathf.Clamp(_hitStop, 0f, 0.2f);
            _distance = Mathf.Max(0f, _distance);
            _speed = Mathf.Max(0.1f, _speed);
            _range = Mathf.Max(0.5f, _range);
            _duration = Mathf.Max(0.05f, _duration);
            _interval = Mathf.Max(0.05f, _interval);
            _radius = Mathf.Max(0.2f, _radius);
            _hitboxSize.x = Mathf.Max(0.2f, _hitboxSize.x);
            _hitboxSize.y = Mathf.Max(0.2f, _hitboxSize.y);
            _launchTime = Mathf.Max(0f, _launchTime);
            _knockback = Mathf.Max(0f, _knockback);
            _invincibleTime = Mathf.Max(0f, _invincibleTime);
            _heal = Mathf.Max(0f, _heal);
            _damageReduction = Mathf.Clamp(_damageReduction, 0f, 0.9f);
        }
    }
}
