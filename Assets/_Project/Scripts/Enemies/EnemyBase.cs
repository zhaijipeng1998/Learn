using System;
using UnityEngine;
using Wuxia.Combat;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 敌人共同骨架：血量、受击、击退与落地、朝向、对玩家造成伤害、死亡通知。
    /// 具体行为由子类实现 TickAi；本类不写任何「某种敌人」的特例。
    /// 分层规则（已确认）：平时只在台面上活动；被击飞后允许落到别的台面并就地继续，
    /// 落地时把最近的一层台面认作新的基准高度。
    /// @trace MECH-005, NUM-002
    /// </summary>
    public abstract class EnemyBase : MonoBehaviour, IHitReaction
    {
        protected const float GRAVITY = 45f;
        protected const float LAND_SNAP_EPSILON = 0.06f;
        /// <summary>脚底向下探地的射线长度，用来判断「现在脚下还有没有地形」。</summary>
        private const float GROUND_PROBE = 0.18f;
        /// <summary>入场走到位的判定半径，进入这个范围就停步（不再做位置瞬移）。</summary>
        private const float ENTRANCE_STOP_DISTANCE = 0.06f;
        /// <summary>掉到这个高度以下视为被击出场地。兜底：否则它会永远下落，本波永不结束。</summary>
        private const float VOID_Y = -9f;

        [SerializeField] protected EnemyData _data;
        [SerializeField] protected Rigidbody2D _body;
        [SerializeField] protected Health _health;
        [SerializeField] protected DamageReceiver _receiver;
        [SerializeField] protected SpriteRenderer _renderer;
        [SerializeField] protected DamageResolver _resolver;
        [SerializeField] protected LayerMask _playerMask;
        protected LayerMask _groundMask;

        protected Transform _target;
        protected float _surfaceY;
        protected float _baseCenterY;
        protected int _facing = -1;
        protected bool _isDead;
        protected bool _isAirborne;

        private float _hurtTimer;
        private bool _eventsHooked;
        // 站桩敌人（移速 0）的入场：刷新点在屏幕外，必须用独立入场速度走到画面内站位，
        // 否则它会一直留在画面外「空放」远程攻击，玩家只看到飞来的东西却看不见敌人。
        private bool _needsEntrance;
        private float _entranceTargetX;

        public EnemyData Data { get { return _data; } }
        public bool IsDead { get { return _isDead; } }
        public Health Health { get { return _health; } }

        /// <summary>最近一次落地时记录的地形顶面高度。</summary>
        public float SurfaceY { get { return _surfaceY; } }
        public bool IsAirborne { get { return _isAirborne; } }

        /// <summary>死亡时通知（波次控制器用来数人头）。</summary>
        public event Action<EnemyBase> OnDied;

        /// <summary>由 EnemyFactory 在创建时调用，注入数据与目标。</summary>
        public virtual void Setup(EnemyData data, Transform target, DamageResolver resolver,
            LayerMask playerMask, float surfaceY, LayerMask groundMask)
        {
            // 运行时创建时没有 Inspector 接线，这里补齐自身组件引用
            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }

            if (_health == null)
            {
                _health = GetComponent<Health>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            if (_receiver == null)
            {
                _receiver = GetComponent<DamageReceiver>();
            }

            _data = data;
            _target = target;
            _resolver = resolver;
            _playerMask = playerMask;
            _groundMask = groundMask;
            _surfaceY = surfaceY;
            _baseCenterY = surfaceY + data.Size.y * 0.5f;

            // 位置完全由生成方与物理决定：这里不再把 y 强行改成「标准台面高度」，
            // 否则从平台上方向下落进来的入场会被瞬间拉平（就是玩家看到的平移）。
            transform.localScale = new Vector3(data.Size.x, data.Size.y, 1f);

            if (_renderer != null)
            {
                _renderer.color = data.Color;
            }

            if (_health != null)
            {
                _health.SetMaxHealth(data.MaxHealth, true);
                if (!_eventsHooked)
                {
                    _health.OnDied += HandleDied;
                    _health.OnDamaged += HandleDamaged;
                    _eventsHooked = true;
                }
            }

            if (_target != null)
            {
                _facing = _target.position.x >= transform.position.x ? 1 : -1;
            }

            if (transform.position.y > _baseCenterY + LAND_SNAP_EPSILON)
            {
                _isAirborne = true;
            }

            PrepareEntrance(data);
        }

        /// <summary>移速为 0 的站桩类敌人：给一段走到画面内站位的横向入场。</summary>
        private void PrepareEntrance(EnemyData data)
        {
            _needsEntrance = data.MoveSpeed <= 0.01f && data.StanceDistance > 0.01f;
            if (!_needsEntrance)
            {
                return;
            }

            float side = transform.position.x >= 0f ? 1f : -1f;
            _entranceTargetX = side * data.StanceDistance;
            // 不在这里重置 _isAirborne：中/上层敌人是从平台上方落下来的，
            // 竖直状态必须交给脚下检测与重力，不能被入场逻辑清掉。
        }

        private void TickEntrance(float deltaTime)
        {
            // 空中（从平台上方落下来的入场）不横向走，等落地后再走位
            if (_isAirborne)
            {
                return;
            }

            float dx = _entranceTargetX - transform.position.x;

            if (Mathf.Abs(dx) <= ENTRANCE_STOP_DISTANCE)
            {
                StopHorizontal();
                _needsEntrance = false;
                FaceTarget();
                return;
            }

            if (_body == null)
            {
                return;
            }

            // 用「剩余距离 ÷ 本帧时长」封顶，最后一帧自然减速到位，不做位置瞬移
            float speed = Mathf.Min(_data.EntranceSpeed, Mathf.Abs(dx) / Mathf.Max(deltaTime, 0.0001f));
            Vector2 velocity = _body.velocity;
            velocity.x = Mathf.Sign(dx) * speed;
            _body.velocity = velocity;
        }

        protected virtual void OnDestroy()
        {
            if (_health != null && _eventsHooked)
            {
                _health.OnDied -= HandleDied;
                _health.OnDamaged -= HandleDamaged;
            }
        }

        protected virtual void Update()
        {
            if (_isDead || _data == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;

            if (transform.position.y < VOID_Y)
            {
                HandleDied();
                return;
            }

            if (_hurtTimer > 0f)
            {
                _hurtTimer -= deltaTime;
            }

            ApplyVertical(deltaTime);

            if (_hurtTimer > 0f)
            {
                return;
            }

            if (_needsEntrance)
            {
                TickEntrance(deltaTime);
                return;
            }

            TickAi(deltaTime);
        }

        protected abstract void TickAi(float deltaTime);

        // ---------------- 移动 ----------------

        protected void MoveHorizontal(float direction, float speedScale)
        {
            if (_body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            velocity.x = direction * _data.MoveSpeed * speedScale;
            _body.velocity = velocity;
        }

        protected void StopHorizontal()
        {
            if (_body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            velocity.x = 0f;
            _body.velocity = velocity;
        }

        /// <summary>朝目标转身（只做视觉与判定方向，不改变位置）。</summary>
        protected void FaceTarget()
        {
            if (_target == null)
            {
                return;
            }

            _facing = _target.position.x >= transform.position.x ? 1 : -1;
        }

        protected float DistanceToTarget()
        {
            if (_target == null)
            {
                return float.MaxValue;
            }

            return Mathf.Abs(_target.position.x - transform.position.x);
        }

        protected float HeightDeltaToTarget()
        {
            if (_target == null)
            {
                return 0f;
            }

            return _target.position.y - transform.position.y;
        }

        protected int DirectionToTarget()
        {
            if (_target == null)
            {
                return _facing;
            }

            return _target.position.x >= transform.position.x ? 1 : -1;
        }

        // ---------------- 竖直：自写重力与落地 ----------------

        private void ApplyVertical(float deltaTime)
        {
            if (_body == null || _data == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            bool hasGround = HasGroundBelow();

            if (hasGround && velocity.y <= 0.01f)
            {
                // 站在地形上：只把竖直速度归零，位置完全交给物理引擎的碰撞解算。
                // 旧实现会把 y 直接瞬移到「最近一层台面」的高度，那正是怪物在平台之间
                // 平移、以及走出平台边缘还悬空平走的根源。
                if (_isAirborne)
                {
                    _isAirborne = false;
                    _surfaceY = GroundTopY();
                }

                velocity.y = 0f;
                _body.velocity = velocity;
                return;
            }

            // 脚下没地形（走出平台边缘 / 被击退到空中）→ 交给重力自由下落
            _isAirborne = true;
            velocity.y -= GRAVITY * deltaTime;
            _body.velocity = velocity;
        }

        /// <summary>脚底正下方是否还有地形。没有就说明已经离开平台，该掉下去了。</summary>
        private bool HasGroundBelow()
        {
            if (_data == null)
            {
                return false;
            }

            float half = _data.Size.y * 0.5f;
            Vector2 origin = new Vector2(transform.position.x, transform.position.y - half + 0.02f);
            return Physics2D.Raycast(origin, Vector2.down, GROUND_PROBE, _groundMask).collider != null;
        }

        /// <summary>脚下地形的顶面高度（落地瞬间记录，供 AI 与调试读取）。</summary>
        private float GroundTopY()
        {
            float half = _data.Size.y * 0.5f;
            Vector2 origin = new Vector2(transform.position.x, transform.position.y - half + 0.02f);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, GROUND_PROBE, _groundMask);
            return hit.collider != null ? hit.point.y : transform.position.y - half;
        }

        /// <summary>把任意高度映射到最近的台面（剑侍跨层追击用）。</summary>
        protected float SurfaceNearestTo(float centerY)
        {
            return FindNearestSurface(centerY);
        }

        private float FindNearestSurface(float centerY)
        {
            float half = _data.Size.y * 0.5f;
            float feetY = centerY - half;

            float ground = LevelLayers.GROUND_TOP;
            float mid = LevelLayers.MID_TOP;
            float upper = LevelLayers.UPPER_TOP;

            float best = ground;
            float bestDistance = Mathf.Abs(feetY - ground);

            float midDistance = Mathf.Abs(feetY - mid);
            if (midDistance < bestDistance)
            {
                best = mid;
                bestDistance = midDistance;
            }

            float upperDistance = Mathf.Abs(feetY - upper);
            if (upperDistance < bestDistance)
            {
                best = upper;
            }

            return best;
        }

        /// <summary>剑侍跨层追击用：给定目标台面，直接给一个够到它的上抛初速。</summary>
        protected void JumpTo(float targetSurfaceY)
        {
            if (_body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            float rise = targetSurfaceY + _data.Size.y * 0.5f - transform.position.y;
            if (rise <= 0.1f)
            {
                return;
            }

            velocity.y = Mathf.Sqrt(2f * GRAVITY * rise) + 1.5f;
            _body.velocity = velocity;
            _isAirborne = true;
            // 不预设 _surfaceY：落到哪一层由物理与脚底射线决定，避免「空中就认定自己在目标层」
        }

        // ---------------- 攻击 ----------------

        /// <summary>以自身前方一块矩形判定对玩家造成伤害。</summary>
        protected void AttackPlayer(int damage)
        {
            if (_resolver == null || _target == null || _data == null)
            {
                return;
            }

            Vector2 center = (Vector2)transform.position
                + new Vector2(_facing * (_data.AttackRange + _data.AttackBox.x * 0.5f), 0f);

            AreaDamage.DealArea(center, _data.AttackBox, _playerMask, _resolver,
                damage, 6f, 0f, 0.03f, _facing, transform.position, _data.Kind.ToString());
        }

        // ---------------- 受击与死亡 ----------------

        private void HandleDamaged(int amount)
        {
            _hurtTimer = 0.12f;
        }

        /// <summary>
        /// 受击反应：硬直比默认更长（受击期间会跳过 AI，等于被打断），
        /// 小招式也补一个最小后仰，否则看起来像"打了没反应"。
        /// </summary>
        public void OnHit(DamageInfo info)
        {
            if (_isDead)
            {
                return;
            }

            _hurtTimer = Mathf.Max(_hurtTimer, 0.16f);

            if (_body == null || info.KnockbackVelocity >= 1.5f)
            {
                return;
            }

            float direction = transform.position.x >= info.SourcePosition.x ? 1f : -1f;
            Vector2 velocity = _body.velocity;
            velocity.x = direction * 1.5f;
            _body.velocity = velocity;
        }

        private void HandleDied()
        {
            if (_isDead)
            {
                return;
            }

            _isDead = true;
            StopHorizontal();

            if (_renderer != null)
            {
                _renderer.enabled = false;
            }

            Collider2D collider = GetComponent<Collider2D>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            if (OnDied != null)
            {
                OnDied(this);
            }

            Destroy(gameObject, 0.35f);
        }
    }
}
