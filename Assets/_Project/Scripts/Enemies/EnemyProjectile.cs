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

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _life -= deltaTime;

            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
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
