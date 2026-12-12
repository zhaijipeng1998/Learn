using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 单个招式的全部数值：伤害、前摇/判定/后摇、判定框、击退与浮空、命中定格、连击窗口、回内。
    /// 每招一个资产（普攻一段/二段/三段、上挑、空中攻击），后续 6 个主动技能复用本类。
    /// 数值来源：Game.md 二节「伤害」表；判定框偏移向前，由攻击朝向翻转。
    /// @trace NUM-001, MECH-003
    /// </summary>
    [CreateAssetMenu(fileName = "attack_data", menuName = "Wuxia/Attack Data", order = 2)]
    public sealed class AttackData : ScriptableObject
    {
        [Header("标识")]
        [SerializeField] private string _attackId = "attack_1";
        [SerializeField] private string _displayName = "普攻一段";

        [Header("伤害")]
        [SerializeField] private int _damage = 8;
        [SerializeField] private float _innerPowerGain = 6f;

        [Header("时序（秒）")]
        [SerializeField] private float _startup = 0.06f;
        [SerializeField] private float _activeTime = 0.06f;
        [SerializeField] private float _recovery = 0.12f;
        [SerializeField] private float _comboWindow = 0f;
        [SerializeField] private float _hitStop = 0.05f;

        [Header("判定框（unit）")]
        [SerializeField] private Vector2 _hitboxSize = new Vector2(2f, 1.6f);
        [SerializeField] private Vector2 _hitboxOffset = new Vector2(1f, 0f);

        [Header("击退与浮空")]
        [SerializeField] private float _knockbackDistance = 0f;
        [SerializeField] private float _knockbackDuration = 0.1f;
        [SerializeField] private float _launchTime = 0f;

        [Header("类型")]
        [SerializeField] private bool _isAirAttack = false;

        public string AttackId { get { return _attackId; } }
        public string DisplayName { get { return _displayName; } }
        public int Damage { get { return _damage; } }
        public float InnerPowerGain { get { return _innerPowerGain; } }
        public float Startup { get { return _startup; } }
        public float ActiveTime { get { return _activeTime; } }
        public float Recovery { get { return _recovery; } }
        public float ComboWindow { get { return _comboWindow; } }
        public float HitStop { get { return _hitStop; } }
        public Vector2 HitboxSize { get { return _hitboxSize; } }
        public Vector2 HitboxOffset { get { return _hitboxOffset; } }
        public float LaunchTime { get { return _launchTime; } }
        public bool IsAirAttack { get { return _isAirAttack; } }

        /// <summary>击退水平速度 = 击退位移 / 击退时长，供 DamageReceiver 直接设速度。</summary>
        public float KnockbackVelocity
        {
            get
            {
                if (_knockbackDistance <= 0f)
                {
                    return 0f;
                }

                return _knockbackDistance / Mathf.Max(0.01f, _knockbackDuration);
            }
        }

        public float TotalDuration
        {
            get { return _startup + _activeTime + _recovery; }
        }

        private void OnValidate()
        {
            _damage = Mathf.Max(0, _damage);
            _innerPowerGain = Mathf.Max(0f, _innerPowerGain);
            _startup = Mathf.Max(0f, _startup);
            _activeTime = Mathf.Max(0.01f, _activeTime);
            _recovery = Mathf.Max(0f, _recovery);
            _comboWindow = Mathf.Max(0f, _comboWindow);
            _hitStop = Mathf.Clamp(_hitStop, 0f, 0.2f);
            _hitboxSize.x = Mathf.Max(0.1f, _hitboxSize.x);
            _hitboxSize.y = Mathf.Max(0.1f, _hitboxSize.y);
            _knockbackDistance = Mathf.Max(0f, _knockbackDistance);
            _knockbackDuration = Mathf.Max(0.01f, _knockbackDuration);
            _launchTime = Mathf.Max(0f, _launchTime);
        }
    }
}
