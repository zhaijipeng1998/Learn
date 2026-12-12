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
    public abstract class EnemyBase : MonoBehaviour
    {
        protected const float GRAVITY = 45f;
        protected const float LAND_SNAP_EPSILON = 0.06f;

        [SerializeField] protected EnemyData _data;
        [SerializeField] protected Rigidbody2D _body;
        [SerializeField] protected Health _health;
        [SerializeField] protected DamageReceiver _receiver;
        [SerializeField] protected SpriteRenderer _renderer;
        [SerializeField] protected DamageResolver _resolver;
        [SerializeField] protected LayerMask _playerMask;

        protected Transform _target;
        protected float _surfaceY;
        protected float _baseCenterY;
        protected int _facing = -1;
        protected bool _isDead;
        protected bool _isAirborne;

        private float _hurtTimer;
        private bool _eventsHooked;

        public EnemyData Data { get { return _data; } }
        public bool IsDead { get { return _isDead; } }
        public Health Health { get { return _health; } }

        /// <summary>死亡时通知（波次控制器用来数人头）。</summary>
        public event Action<EnemyBase> OnDied;

        /// <summary>由 EnemyFactory 在创建时调用，注入数据与目标。</summary>
        public virtual void Setup(EnemyData data, Transform target, DamageResolver resolver, LayerMask playerMask, float surfaceY)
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
            _surfaceY = surfaceY;
            _baseCenterY = surfaceY + data.Size.y * 0.5f;

            transform.position = new Vector3(transform.position.x, _baseCenterY, 0f);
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

            if (_hurtTimer > 0f)
            {
                _hurtTimer -= deltaTime;
            }

            ApplyVertical(deltaTime);

            if (_hurtTimer > 0f)
            {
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
            if (_body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            float standCenterY = SurfaceToCenterY(_surfaceY);

            bool aboveSurface = transform.position.y > standCenterY + LAND_SNAP_EPSILON;
            if (aboveSurface || velocity.y > 0.01f)
            {
                _isAirborne = true;
                velocity.y -= GRAVITY * deltaTime;
                _body.velocity = velocity;
                return;
            }

            if (!_isAirborne)
            {
                velocity.y = 0f;
                _body.velocity = velocity;
                return;
            }

            // 落地：把最近的一层台面认作新的基准（允许被击飞到别的层）
            _isAirborne = false;
            _surfaceY = FindNearestSurface(transform.position.y);
            velocity.y = 0f;
            _body.velocity = velocity;
            transform.position = new Vector3(transform.position.x, SurfaceToCenterY(_surfaceY), 0f);
        }

        private float SurfaceToCenterY(float surfaceY)
        {
            return surfaceY + _data.Size.y * 0.5f;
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
            _surfaceY = targetSurfaceY;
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
