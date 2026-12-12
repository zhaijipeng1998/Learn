using System;
using UnityEngine;

namespace Wuxia.Skills
{
    /// <summary>
    /// 主动技能的一个进阶分支。分支只做「倍率与附加」修正，不改技能逻辑：
    /// 伤害倍率、几何倍率（距离/半径/判定框）、效果倍率（回血/减伤/无敌时长）。
    /// 12 条分支 = 6 个技能 × 2 条。
    /// @trace MECH-004
    /// </summary>
    [Serializable]
    public sealed class SkillBranch
    {
        [SerializeField] private string _branchId = "branch_a";
        [SerializeField] private string _name = "分支";
        [SerializeField, TextArea(2, 4)] private string _description = string.Empty;

        [Header("倍率（1 表示不改变）")]
        [SerializeField] private float _damageMultiplier = 1f;
        [SerializeField] private float _rangeMultiplier = 1f;
        [SerializeField] private float _effectMultiplier = 1f;
        [SerializeField] private float _costMultiplier = 1f;

        [Header("附加（0 表示不增加）")]
        [SerializeField] private int _extraHits = 0;
        [SerializeField] private int _extraProjectiles = 0;
        [SerializeField] private bool _pierce = false;

        public string BranchId { get { return _branchId; } }
        public string Name { get { return _name; } }
        public string Description { get { return _description; } }
        public float DamageMultiplier { get { return _damageMultiplier; } }
        public float RangeMultiplier { get { return _rangeMultiplier; } }
        public float EffectMultiplier { get { return _effectMultiplier; } }
        public float CostMultiplier { get { return _costMultiplier; } }
        public int ExtraHits { get { return _extraHits; } }
        public int ExtraProjectiles { get { return _extraProjectiles; } }
        public bool Pierce { get { return _pierce; } }
    }
}
