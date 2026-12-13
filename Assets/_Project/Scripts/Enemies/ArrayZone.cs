using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 阵师的地面阵法：站在圈里持续掉血（Game.md「阵内 6 / s」）。
    /// 每 0.5 s 结算一次 dps × 0.5，避免每帧扣血导致受击无敌被刷爆。
    /// 到时自动消失。
    /// @trace MECH-005, NUM-002
    /// </summary>
    public sealed class ArrayZone : MonoBehaviour
    {
        private const float TICK = 0.5f;

        private float _radius = 1.6f;
        private float _dps = 6f;
        private float _remaining = 4f;
        private LayerMask _playerMask;
        private DamageResolver _resolver;
        private float _tickTimer;

        public void Initialize(float radius, float dps, float duration, LayerMask playerMask, DamageResolver resolver)
        {
            _radius = radius;
            _dps = dps;
            _remaining = duration;
            _playerMask = playerMask;
            _resolver = resolver;
            _tickTimer = TICK;

            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = gameObject.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = SilhouetteArt.Get(SilhouetteKind.ArrayRing);
            renderer.color = ArtPalette.WithDepth(ArtPalette.Vermilion, 0.45f);
            renderer.sortingOrder = ArtPalette.ORDER_EFFECT;
            transform.localScale = new Vector3(radius * 2f, 0.12f, 1f);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _remaining -= deltaTime;
            _tickTimer -= deltaTime;

            if (_remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (_tickTimer > 0f)
            {
                return;
            }

            _tickTimer = TICK;

            int damage = Mathf.Max(1, Mathf.RoundToInt(_dps * TICK));
            Vector2 size = new Vector2(_radius * 2f, 1.2f);
            AreaDamage.DealArea(transform.position, size, _playerMask, _resolver,
                damage, 0f, 0f, 0.02f, 1, transform.position, "array_zone");
        }
    }
}
