using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 一种敌人的全部数值：血量、移速、体型、所属层、攻击时序与判定、远程/阵法/盾牌参数。
    /// 数值来源 Game.md 四节「敌人」表；每种敌人一个资产。
    /// @trace MECH-005, NUM-002
    /// </summary>
    [CreateAssetMenu(fileName = "enemy_data", menuName = "Wuxia/Enemy Data", order = 5)]
    public sealed class EnemyData : ScriptableObject
    {
        [Header("标识")]
        [SerializeField] private EnemyKind _kind = EnemyKind.Saber;
        [SerializeField] private string _displayName = "刀客";

        [Header("基础")]
        [SerializeField] private int _maxHealth = 40;
        [SerializeField] private float _moveSpeed = 3.5f;
        [SerializeField] private Vector2 _size = new Vector2(0.85f, 1.7f);
        [SerializeField] private Color _color = new Color32(0x4A, 0x4A, 0x48, 0xFF);
        [SerializeField] private EnemyLayerKind _layer = EnemyLayerKind.Ground;

        [Header("近战攻击")]
        [SerializeField] private int _attackDamage = 12;
        [SerializeField] private float _attackWindup = 0.5f;
        [SerializeField] private float _attackRecover = 0.35f;
        [SerializeField] private float _attackRange = 1.2f;
        [SerializeField] private Vector2 _attackBox = new Vector2(1.4f, 1.6f);
        [SerializeField] private float _attackCooldown = 0.8f;

        [Header("远程")]
        [SerializeField] private float _projectileInterval = 1.8f;
        [SerializeField] private float _projectileSpeed = 12f;
        [SerializeField] private int _projectileDamage = 8;
        [SerializeField] private float _telegraphTime = 0f;
        // 弓手箭雨：从弓手身上抛到落点所需的飞行时长与下坠加速度。
        // 时长越短越陡、越像“砸下来”；越长弧线越明显。
        [SerializeField] private float _arrowFlightTime = 0.7f;
        [SerializeField] private float _arrowGravity = 30f;

        [Header("盾牌")]
        [SerializeField] private float _shieldFrontReduction = 0f;

        [Header("阵法")]
        [SerializeField] private float _zoneDps = 0f;
        [SerializeField] private float _zoneRadius = 1.6f;
        [SerializeField] private float _zoneDuration = 4f;
        [SerializeField] private float _zoneInterval = 3f;

        [Header("AI")]
        [SerializeField] private float _detectRange = 12f;
        [SerializeField] private float _jumpCooldown = 2.2f;

        [Header("入场")]
        // 站桩类敌人（移速 0）无法靠自己走进画面，必须用这段独立入场速度走到站位；
        // 站位距离取所在层平台的中心，保证进场后脚下有台面。
        [SerializeField] private float _entranceSpeed = 6f;
        [SerializeField] private float _stanceDistance = 5f;

        public EnemyKind Kind { get { return _kind; } }
        public string DisplayName { get { return _displayName; } }
        public int MaxHealth { get { return _maxHealth; } }
        public float MoveSpeed { get { return _moveSpeed; } }
        public Vector2 Size { get { return _size; } }
        public Color Color { get { return _color; } }
        public EnemyLayerKind Layer { get { return _layer; } }
        public int AttackDamage { get { return _attackDamage; } }
        public float AttackWindup { get { return _attackWindup; } }
        public float AttackRecover { get { return _attackRecover; } }
        public float AttackRange { get { return _attackRange; } }
        public Vector2 AttackBox { get { return _attackBox; } }
        public float AttackCooldown { get { return _attackCooldown; } }
        public float ProjectileInterval { get { return _projectileInterval; } }
        public float ProjectileSpeed { get { return _projectileSpeed; } }
        public int ProjectileDamage { get { return _projectileDamage; } }
        public float TelegraphTime { get { return _telegraphTime; } }
        public float ArrowFlightTime { get { return _arrowFlightTime; } }
        public float ArrowGravity { get { return _arrowGravity; } }
        public float ShieldFrontReduction { get { return _shieldFrontReduction; } }
        public float ZoneDps { get { return _zoneDps; } }
        public float ZoneRadius { get { return _zoneRadius; } }
        public float ZoneDuration { get { return _zoneDuration; } }
        public float ZoneInterval { get { return _zoneInterval; } }
        public float DetectRange { get { return _detectRange; } }
        public float JumpCooldown { get { return _jumpCooldown; } }
        public float EntranceSpeed { get { return _entranceSpeed; } }
        public float StanceDistance { get { return _stanceDistance; } }

        /// <summary>
        /// 运行时给 BOSS 复用同一套骨架与表现参数（不写资产、不进版本库）。
        /// BOSS 的招式数值在 BossData 里，这里只承载「血量 / 体型 / 移速 / 颜色」这些骨架参数。
        /// </summary>
        public void ConfigureRuntime(int maxHealth, float moveSpeed, Vector2 size, Color color)
        {
            _maxHealth = Mathf.Max(1, maxHealth);
            _moveSpeed = Mathf.Max(0f, moveSpeed);
            _size = new Vector2(Mathf.Max(0.2f, size.x), Mathf.Max(0.2f, size.y));
            _color = color;
            _attackDamage = 0;
            _attackWindup = 0f;
            _attackRecover = 0f;
        }

        private void OnValidate()
        {
            _maxHealth = Mathf.Max(1, _maxHealth);
            _moveSpeed = Mathf.Max(0f, _moveSpeed);
            _size.x = Mathf.Max(0.2f, _size.x);
            _size.y = Mathf.Max(0.2f, _size.y);
            _attackDamage = Mathf.Max(0, _attackDamage);
            _attackWindup = Mathf.Max(0f, _attackWindup);
            _attackRecover = Mathf.Max(0f, _attackRecover);
            _attackRange = Mathf.Max(0.2f, _attackRange);
            _attackBox.x = Mathf.Max(0.2f, _attackBox.x);
            _attackBox.y = Mathf.Max(0.2f, _attackBox.y);
            _attackCooldown = Mathf.Max(0f, _attackCooldown);
            _projectileInterval = Mathf.Max(0.2f, _projectileInterval);
            _projectileSpeed = Mathf.Max(1f, _projectileSpeed);
            _arrowFlightTime = Mathf.Max(0.1f, _arrowFlightTime);
            _arrowGravity = Mathf.Max(1f, _arrowGravity);
            _shieldFrontReduction = Mathf.Clamp(_shieldFrontReduction, 0f, 0.9f);
            _zoneRadius = Mathf.Max(0.3f, _zoneRadius);
            _zoneDuration = Mathf.Max(0.2f, _zoneDuration);
            _zoneInterval = Mathf.Max(0.5f, _zoneInterval);
            _detectRange = Mathf.Max(1f, _detectRange);
            _entranceSpeed = Mathf.Max(0.1f, _entranceSpeed);
            _stanceDistance = Mathf.Max(0f, _stanceDistance);
        }
    }
}
