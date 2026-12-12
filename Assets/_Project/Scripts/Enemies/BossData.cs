using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>BOSS 种类，决定挂哪个行为组件。</summary>
    public enum BossKind
    {
        BambooBlade = 0,
        MountainSword = 1
    }

    /// <summary>
    /// 一个 BOSS 的全部数据：血量、体型、阶段阈值与「六组招式参数」。
    /// 六个招式槽位按角色命名，两种 BOSS 各取所需：
    ///   一（三连斩 / 剑气三连）、二（突进斩 / 瞬移突刺）、三（旋风斩 / 剑阵）、
    ///   四（召唤 / 分身）、五（刀气 / 剑雨）、六（狂暴连刺）。
    /// 数值来源 Game.md 四节「BOSS 阶段」表。
    /// @trace MECH-007, NUM-003
    /// </summary>
    [CreateAssetMenu(fileName = "boss_data", menuName = "Wuxia/Boss Data", order = 8)]
    public sealed class BossData : ScriptableObject
    {
        [Header("基础")]
        [SerializeField] private BossKind _kind = BossKind.BambooBlade;
        [SerializeField] private string _displayName = "竹影刀君";
        [SerializeField] private int _maxHealth = 900;
        [SerializeField] private float _moveSpeed = 2.6f;
        [SerializeField] private Vector2 _size = new Vector2(1.6f, 3f);
        [SerializeField] private Color _color = new Color32(0x1A, 0x1A, 0x18, 0xFF);

        [Header("阶段")]
        // 血量比例高于 0.6 为一阶段、(0.25, 0.6] 为二阶段、低于 0.25 为三阶段
        [SerializeField] private float _phase2Threshold = 0.6f;
        [SerializeField] private float _phase3Threshold = 0.25f;
        [SerializeField] private float _phaseInvincible = 1f;
        [SerializeField] private float _phase3SpeedUp = 1.2f;

        [Header("节奏")]
        [SerializeField] private float _skillCooldown = 1.1f;

        [Header("招式一 · 三连斩 / 剑气三连")]
        [SerializeField] private int _primaryCount = 3;
        [SerializeField] private int _primaryDamage = 12;
        [SerializeField] private float _primaryWindup = 0.4f;
        [SerializeField] private float _primaryInterval = 0.18f;
        [SerializeField] private float _primarySpeed = 10f;

        [Header("招式二 · 突进斩 / 瞬移突刺")]
        [SerializeField] private float _chargeWindup = 0.6f;
        [SerializeField] private int _chargeDamage = 20;
        [SerializeField] private float _chargeSpeed = 13f;
        [SerializeField] private float _chargeDuration = 0.3f;

        [Header("招式三 · 旋风斩 / 剑阵")]
        [SerializeField] private int _areaDamage = 10;
        [SerializeField] private float _areaDuration = 1.5f;
        [SerializeField] private float _areaTick = 0.3f;
        [SerializeField] private float _areaRadius = 2.2f;
        [SerializeField] private int _areaCount = 3;
        [SerializeField] private float _areaTelegraph = 0.7f;

        [Header("招式四 · 召唤 / 分身")]
        [SerializeField] private int _summonCount = 2;
        [SerializeField] private EnemyData _minionData;

        [Header("招式五 · 刀气 / 剑雨")]
        [SerializeField] private int _rangedDamage = 8;
        [SerializeField] private int _rangedCount = 3;
        [SerializeField] private float _rangedLife = 1f;
        [SerializeField] private float _rangedSpeed = 6f;
        [SerializeField] private float _rangedTelegraph = 0.7f;
        [SerializeField] private int _rangedSafeGaps = 3;

        [Header("招式六 · 狂暴连刺")]
        [SerializeField] private int _finalCount = 5;
        [SerializeField] private int _finalDamage = 10;
        [SerializeField] private float _finalInterval = 0.22f;

        public BossKind Kind { get { return _kind; } }
        public string DisplayName { get { return _displayName; } }
        public int MaxHealth { get { return _maxHealth; } }
        public float MoveSpeed { get { return _moveSpeed; } }
        public Vector2 Size { get { return _size; } }
        public Color Color { get { return _color; } }
        public float Phase2Threshold { get { return _phase2Threshold; } }
        public float Phase3Threshold { get { return _phase3Threshold; } }
        public float PhaseInvincible { get { return _phaseInvincible; } }
        public float Phase3SpeedUp { get { return _phase3SpeedUp; } }
        public float SkillCooldown { get { return _skillCooldown; } }
        public int PrimaryCount { get { return _primaryCount; } }
        public int PrimaryDamage { get { return _primaryDamage; } }
        public float PrimaryWindup { get { return _primaryWindup; } }
        public float PrimaryInterval { get { return _primaryInterval; } }
        public float PrimarySpeed { get { return _primarySpeed; } }
        public float ChargeWindup { get { return _chargeWindup; } }
        public int ChargeDamage { get { return _chargeDamage; } }
        public float ChargeSpeed { get { return _chargeSpeed; } }
        public float ChargeDuration { get { return _chargeDuration; } }
        public int AreaDamage { get { return _areaDamage; } }
        public float AreaDuration { get { return _areaDuration; } }
        public float AreaTick { get { return _areaTick; } }
        public float AreaRadius { get { return _areaRadius; } }
        public int AreaCount { get { return _areaCount; } }
        public float AreaTelegraph { get { return _areaTelegraph; } }
        public int SummonCount { get { return _summonCount; } }
        public EnemyData MinionData { get { return _minionData; } }
        public int RangedDamage { get { return _rangedDamage; } }
        public int RangedCount { get { return _rangedCount; } }
        public float RangedLife { get { return _rangedLife; } }
        public float RangedSpeed { get { return _rangedSpeed; } }
        public float RangedTelegraph { get { return _rangedTelegraph; } }
        public int RangedSafeGaps { get { return _rangedSafeGaps; } }
        public int FinalCount { get { return _finalCount; } }
        public int FinalDamage { get { return _finalDamage; } }
        public float FinalInterval { get { return _finalInterval; } }

        private void OnValidate()
        {
            _maxHealth = Mathf.Max(1, _maxHealth);
            _moveSpeed = Mathf.Max(0f, _moveSpeed);
            _size.x = Mathf.Max(0.5f, _size.x);
            _size.y = Mathf.Max(0.5f, _size.y);
            _phase2Threshold = Mathf.Clamp(_phase2Threshold, 0.05f, 0.95f);
            _phase3Threshold = Mathf.Clamp(_phase3Threshold, 0.05f, _phase2Threshold - 0.02f);
            _phaseInvincible = Mathf.Max(0f, _phaseInvincible);
            _phase3SpeedUp = Mathf.Max(1f, _phase3SpeedUp);
            _skillCooldown = Mathf.Max(0.1f, _skillCooldown);
            _primaryCount = Mathf.Max(1, _primaryCount);
            _primaryDamage = Mathf.Max(1, _primaryDamage);
            _primaryWindup = Mathf.Max(0f, _primaryWindup);
            _primaryInterval = Mathf.Max(0.02f, _primaryInterval);
            _primarySpeed = Mathf.Max(1f, _primarySpeed);
            _chargeWindup = Mathf.Max(0f, _chargeWindup);
            _chargeDamage = Mathf.Max(1, _chargeDamage);
            _chargeSpeed = Mathf.Max(1f, _chargeSpeed);
            _chargeDuration = Mathf.Max(0.05f, _chargeDuration);
            _areaDamage = Mathf.Max(1, _areaDamage);
            _areaDuration = Mathf.Max(0.1f, _areaDuration);
            _areaTick = Mathf.Max(0.05f, _areaTick);
            _areaRadius = Mathf.Max(0.3f, _areaRadius);
            _areaCount = Mathf.Max(1, _areaCount);
            _areaTelegraph = Mathf.Max(0.1f, _areaTelegraph);
            _summonCount = Mathf.Max(0, _summonCount);
            _rangedDamage = Mathf.Max(1, _rangedDamage);
            _rangedCount = Mathf.Max(1, _rangedCount);
            _rangedLife = Mathf.Max(0.1f, _rangedLife);
            _rangedSpeed = Mathf.Max(0.5f, _rangedSpeed);
            _rangedTelegraph = Mathf.Max(0.1f, _rangedTelegraph);
            _rangedSafeGaps = Mathf.Max(0, _rangedSafeGaps);
            _finalCount = Mathf.Max(1, _finalCount);
            _finalDamage = Mathf.Max(1, _finalDamage);
            _finalInterval = Mathf.Max(0.03f, _finalInterval);
        }
    }
}
