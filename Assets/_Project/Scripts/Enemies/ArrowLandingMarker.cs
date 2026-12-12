using UnityEngine;
using Wuxia.Core.Presentation;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 弓手箭雨的落点预警：在锁定点上画一条朱红细条，0.8 s 内从宽收到窄。
    /// 存在意义是把「凭空挨打」变成「看得见、能躲开」——收窄的终点就是落箭瞬间。
    /// @trace MECH-005
    /// </summary>
    public sealed class ArrowLandingMarker : MonoBehaviour
    {
        private const float WIDTH_START = 1.6f;
        private const float WIDTH_END = 0.35f;
        private const float HEIGHT = 0.1f;
        private const int SORTING_ORDER = 5;

        private float _duration;
        private float _elapsed;
        private Color _color;
        private SpriteRenderer _renderer;

        public static ArrowLandingMarker Spawn(Vector2 position, float duration, Color color)
        {
            GameObject go = new GameObject("ArrowLanding");
            go.transform.position = new Vector3(position.x, position.y, 0f);

            ArrowLandingMarker marker = go.AddComponent<ArrowLandingMarker>();
            marker.Setup(duration, color);
            return marker;
        }

        private void Setup(float duration, Color color)
        {
            _duration = Mathf.Max(0.05f, duration);
            _color = color;

            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null)
            {
                _renderer = gameObject.AddComponent<SpriteRenderer>();
            }

            _renderer.sprite = PlaceholderArt.UnitSprite;
            _renderer.sortingOrder = SORTING_ORDER;
            _renderer.color = new Color(color.r, color.g, color.b, 0.35f);
            transform.localScale = new Vector3(WIDTH_START, HEIGHT, 1f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);

            float width = Mathf.Lerp(WIDTH_START, WIDTH_END, t);
            transform.localScale = new Vector3(width, HEIGHT, 1f);

            if (_renderer != null)
            {
                // 越接近落箭越亮，收窄 + 变亮双通道提示
                _renderer.color = new Color(_color.r, _color.g, _color.b, Mathf.Lerp(0.35f, 0.9f, t));
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
