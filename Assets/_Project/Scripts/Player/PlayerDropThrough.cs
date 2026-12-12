using UnityEngine;

namespace Wuxia.Player
{
    /// <summary>
    /// S 键下坠穿单向平台：只对带 PlatformEffector2D 的平台生效，地面这类实体平台穿不过去。
    /// 实现方式是对「玩家碰撞体」与「当前踩着的平台碰撞体」做局部 IgnoreCollision，
    /// 持续时间结束（或已落离）后恢复，不动全局层碰撞矩阵。
    /// @trace MECH-002, NUM-001
    /// </summary>
    public sealed class PlayerDropThrough : MonoBehaviour
    {
        [SerializeField] private Collider2D _playerCollider;

        private PlayerStats _stats;
        private PlayerMotor _motor;
        private Rigidbody2D _body;
        private Collider2D _ignoredCollider;
        private float _timer;

        public bool IsDropping { get { return _timer > 0f; } }

        public void Initialize(PlayerStats stats, PlayerMotor motor, Rigidbody2D body, Collider2D playerCollider)
        {
            _stats = stats;
            _motor = motor;
            _body = body;

            if (playerCollider != null)
            {
                _playerCollider = playerCollider;
            }
        }

        /// <summary>返回是否真的穿下去了（未落地、踩的不是单向平台、或正在下坠时返回 false）。</summary>
        public bool TryDropThrough()
        {
            if (_stats == null || _motor == null || _body == null || _playerCollider == null)
            {
                return false;
            }

            if (_timer > 0f || !_motor.IsGrounded)
            {
                return false;
            }

            Collider2D ground = _motor.CurrentGroundCollider;
            if (ground == null)
            {
                return false;
            }

            // 只有单向平台可以穿；实体地面（无 effector）直接拒绝
            if (ground.GetComponent<PlatformEffector2D>() == null)
            {
                return false;
            }

            Physics2D.IgnoreCollision(_playerCollider, ground, true);
            _ignoredCollider = ground;
            _timer = _stats.DropThroughIgnoreTime;

            Vector2 velocity = _body.velocity;
            velocity.y = -_stats.DropThroughFallSpeed;
            _body.velocity = velocity;

            return true;
        }

        /// <summary>推进忽略计时，结束后恢复碰撞。</summary>
        public void Tick(float deltaTime)
        {
            if (_timer <= 0f)
            {
                return;
            }

            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = 0f;
            RestoreCollision();
        }

        /// <summary>死亡回滚、切场景等场合强制恢复，避免残留忽略状态。</summary>
        public void RestoreCollision()
        {
            if (_ignoredCollider != null && _playerCollider != null)
            {
                Physics2D.IgnoreCollision(_playerCollider, _ignoredCollider, false);
            }

            _ignoredCollider = null;
        }

        private void OnDisable()
        {
            RestoreCollision();
        }
    }
}
