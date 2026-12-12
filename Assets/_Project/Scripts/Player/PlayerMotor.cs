using UnityEngine;

namespace Wuxia.Player
{
    /// <summary>
    /// 位移能力：水平加减速、自写重力、地面检测。不自带 Update，全部由 PlayerController 驱动。
    /// 物理使用 Rigidbody2D 做碰撞解算，但重力与速度全部自写（gravityScale 必须为 0）。
    /// @trace NUM-001
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private BoxCollider2D _bodyCollider;
        [SerializeField] private LayerMask _groundMask;
        [SerializeField] private float _groundCheckExtra = 0.06f;
        [SerializeField] private float _groundCheckInset = 0.08f;

        private PlayerStats _stats;

        /// <summary>脚下是否有可站立的地形。由 RefreshGrounded 每帧刷新。</summary>
        public bool IsGrounded { get; private set; }

        /// <summary>当前踩着的碰撞体，下坠穿平台需要精确到那一个平台。</summary>
        public Collider2D CurrentGroundCollider { get; private set; }

        /// <summary>当前踩的是否单向平台（由碰撞体上是否挂 PlatformEffector2D 判定）。</summary>
        public bool IsOnOneWayPlatform { get; private set; }

        public float VelocityX
        {
            get
            {
                if (_body == null)
                {
                    return 0f;
                }

                return _body.velocity.x;
            }
        }

        public float VelocityY
        {
            get
            {
                if (_body == null)
                {
                    return 0f;
                }

                return _body.velocity.y;
            }
        }

        public void Initialize(PlayerStats stats)
        {
            _stats = stats;
            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }

            if (_bodyCollider == null)
            {
                _bodyCollider = GetComponent<BoxCollider2D>();
            }
        }

        /// <summary>向下发三条射线判断脚下地形，命中任一即视为落地。</summary>
        public void RefreshGrounded()
        {
            if (_bodyCollider == null || _stats == null)
            {
                IsGrounded = false;
                CurrentGroundCollider = null;
                IsOnOneWayPlatform = false;
                return;
            }

            Bounds bounds = _bodyCollider.bounds;
            float originY = bounds.min.y + 0.01f;
            float distance = _groundCheckExtra + 0.02f;
            float inset = Mathf.Min(_groundCheckInset, bounds.extents.x * 0.5f);

            // 三条射线依次探测，记下第一个命中的平台（左脚 → 中间 → 右脚）
            RaycastHit2D hit = CastDown(bounds.min.x + inset, originY, distance);
            if (hit.collider == null)
            {
                hit = CastDown(bounds.center.x, originY, distance);
            }

            if (hit.collider == null)
            {
                hit = CastDown(bounds.max.x - inset, originY, distance);
            }

            IsGrounded = hit.collider != null;
            CurrentGroundCollider = hit.collider;
            IsOnOneWayPlatform = hit.collider != null && hit.collider.GetComponent<PlatformEffector2D>() != null;
        }

        private RaycastHit2D CastDown(float x, float y, float distance)
        {
            return Physics2D.Raycast(new Vector2(x, y), Vector2.down, distance, _groundMask);
        }

        /// <summary>直接设定竖直速度，供跳跃、穿平台与死亡回滚使用。</summary>
        public void SetVerticalVelocity(float velocityY)
        {
            if (_body == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            velocity.y = velocityY;
            _body.velocity = velocity;
        }

        /// <summary>水平速度向目标推进；地面与空中的控制强度不同（空中乘 AirControl）。</summary>
        public void TickHorizontal(float deltaTime, float inputX)
        {
            if (_body == null || _stats == null)
            {
                return;
            }

            float control = IsGrounded ? 1f : _stats.AirControl;
            float target = inputX * _stats.MoveSpeed * control;
            float rate = Mathf.Abs(target) > 0.01f
                ? _stats.MoveSpeed / Mathf.Max(0.01f, _stats.AccelTime)
                : _stats.MoveSpeed / Mathf.Max(0.01f, _stats.DecelTime);

            Vector2 velocity = _body.velocity;
            velocity.x = Mathf.MoveTowards(velocity.x, target, rate * deltaTime);
            _body.velocity = velocity;
        }

        /// <summary>自写重力：下落时乘 FallGravityMultiplier，并限制最大下落速度。</summary>
        public void TickGravity(float deltaTime)
        {
            if (_body == null || _stats == null)
            {
                return;
            }

            Vector2 velocity = _body.velocity;
            if (IsGrounded && velocity.y <= 0f)
            {
                velocity.y = 0f;
                _body.velocity = velocity;
                return;
            }

            float multiplier = velocity.y < 0f ? _stats.FallGravityMultiplier : 1f;
            velocity.y -= _stats.Gravity * multiplier * deltaTime;
            if (velocity.y < -_stats.MaxFallSpeed)
            {
                velocity.y = -_stats.MaxFallSpeed;
            }

            _body.velocity = velocity;
        }

        /// <summary>瞬时置零速度，用于死亡与场景回滚。</summary>
        public void StopMotion()
        {
            if (_body == null)
            {
                return;
            }

            _body.velocity = Vector2.zero;
        }
    }
}
