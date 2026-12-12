using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 敌人飞行物：直飞（镖师的飞镖）与竖直下落（弓手的箭）两种模式。
    /// 命中玩家即自毁；超时/出界回收。运行时创建，不占预制体。
    /// @trace MECH-005
    /// </summary>
    public sealed class EnemyProjectile : MonoBehaviour
    {
        private const float HITBOX_WIDTH = 0.5f;
        private const float HITBOX_HEIGHT = 0.4f;

        private Vector2 _velocity;
        private int _damage;
        private float _life;
        private LayerMask _playerMask;
        private DamageResolver _resolver;
        private string _sourceId;
        private bool _hasHit;
        private float _gravity;
        private bool _faceVelocity;

        public void Initialize(Vector2 velocity, int damage, float life, LayerMask playerMask, DamageResolver resolver, string sourceId, Color color, Vector2 size)
        {
            _velocity = velocity;
            _damage = damage;
            _life = life;
            _playerMask = playerMask;
            _resolver = resolver;
            _sourceId = sourceId;

            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = gameObject.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = PlaceholderArt.UnitSprite;
            renderer.color = color;
            renderer.sortingOrder = 12;
            transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        /// <summary>
        /// 抛物线模式：给定起点与落点、飞行时长，反解初速，让飞行物在重力下正好落到落点。
        /// 弓手的「高抛箭雨」用这条路径，箭从弓手身上飞出而不是凭空出现在玩家头顶。
        /// </summary>
        public void InitializeArc(Vector2 start, Vector2 target, float flightTime, float gravity,
            int damage, LayerMask playerMask, DamageResolver resolver, string sourceId, Color color, Vector2 size)
        {
            float time = Mathf.Max(0.05f, flightTime);
            Vector2 delta = target - start;

            // v0 = Δ/T − ½·g·T（竖直分量取向上为正）
            Vector2 velocity = delta / time;
            velocity.y += 0.5f * Mathf.Abs(gravity) * time;

            Initialize(velocity, damage, time + 0.7f, playerMask, resolver, sourceId, color, size);
            _gravity = Mathf.Abs(gravity);
            _faceVelocity = true;
            transform.position = new Vector3(start.x, start.y, 0f);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _life -= deltaTime;

            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_gravity > 0f)
            {
                _velocity.y -= _gravity * deltaTime;

                if (_faceVelocity)
                {
                    // 箭头本体是竖长条，旋转到与飞行方向一致
                    float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg - 90f;
                    transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }
            }

            transform.position += (Vector3)(_velocity * deltaTime);

            if (_hasHit)
            {
                return;
            }

            int applied = AreaDamage.DealArea(transform.position,
                new Vector2(HITBOX_WIDTH, HITBOX_HEIGHT), _playerMask, _resolver,
                _damage, 4f, 0f, 0.02f, _velocity.x >= 0f ? 1 : -1, transform.position, _sourceId);

            if (applied > 0)
            {
                _hasHit = true;
                Destroy(gameObject);
            }
        }
    }
}
