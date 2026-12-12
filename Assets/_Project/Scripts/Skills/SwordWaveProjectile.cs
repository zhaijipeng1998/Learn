using UnityEngine;
using Wuxia.Combat;

namespace Wuxia.Skills
{
    /// <summary>
    /// 剑气弹体：直线飞行、按射程回收、命中即消失（带穿透分支时可打多个）。
    /// 运行时由技能创建，不占场景资源；对象自毁，不做池（一局内数量很少）。
    /// @trace MECH-004
    /// </summary>
    public sealed class SwordWaveProjectile : MonoBehaviour
    {
        private const float HITBOX_WIDTH = 0.8f;
        private const float HITBOX_HEIGHT = 0.5f;

        private Vector2 _direction = Vector2.right;
        private float _speed = 18f;
        private float _remainingRange = 9f;
        private int _damage = 20;
        private float _hitStop = 0.05f;
        private bool _pierce;
        private LayerMask _mask;
        private DamageResolver _resolver;
        private int _facing = 1;

        public void Initialize(Vector2 direction, float speed, float range, int damage, float hitStop,
            bool pierce, LayerMask mask, DamageResolver resolver, int facing)
        {
            _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            _speed = speed;
            _remainingRange = range;
            _damage = damage;
            _hitStop = hitStop;
            _pierce = pierce;
            _mask = mask;
            _resolver = resolver;
            _facing = facing;
        }

        private void Update()
        {
            float step = _speed * Time.deltaTime;
            if (step > _remainingRange)
            {
                step = _remainingRange;
            }

            transform.position += (Vector3)(_direction * step);
            _remainingRange -= step;

            int applied = SkillDamageUtility.DealArea(transform.position,
                new Vector2(HITBOX_WIDTH, HITBOX_HEIGHT), _mask, _resolver,
                _damage, 0f, 0f, _hitStop, _facing, transform.position);

            if (applied > 0 && !_pierce)
            {
                Destroy(gameObject);
                return;
            }

            if (_remainingRange <= 0.01f)
            {
                Destroy(gameObject);
            }
        }
    }
}
