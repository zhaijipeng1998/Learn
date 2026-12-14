using UnityEngine;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 墨点飞溅：命中时喷 6–10 粒墨点（Game.md「墨点飞溅 6–10 粒」）。
    /// 用固定容量的小对象池（预先建好 SpriteRenderer，开关 active），命中瞬间不 new 新对象。
    /// @trace NUM-001, ART-001
    /// </summary>
    public sealed class InkSplashSpawner : MonoBehaviour
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private Color _color = new Color32(0x1A, 0x1A, 0x18, 0xFF);
        [SerializeField] private int _minDots = 6;
        [SerializeField] private int _maxDots = 10;
        [SerializeField] private float _dotSize = 0.12f;
        [SerializeField] private float _speed = 3.5f;
        [SerializeField] private float _lifeTime = 0.26f;
        [SerializeField] private int _poolSize = 32;
        [SerializeField] private int _sortingOrder = 20;

        private sealed class Dot
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Life;
            public bool IsAlive;
        }

        private Dot[] _dots;
        private int _cursor;

        public int ActiveDotCount
        {
            get
            {
                if (_dots == null)
                {
                    return 0;
                }

                int count = 0;
                for (int i = 0; i < _dots.Length; i++)
                {
                    if (_dots[i].IsAlive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        private void Awake()
        {
            // 贴图没接就自己造一个墨滴：否则整段飞溅静默失效，命中会毫无反馈
            if (_sprite == null)
            {
                _sprite = SilhouetteArt.Get(SilhouetteKind.InkDrop);
            }

            if (_sprite == null)
            {
                return;
            }

            _dots = new Dot[_poolSize];
            for (int i = 0; i < _poolSize; i++)
            {
                GameObject dotGo = new GameObject("InkDot_" + i);
                dotGo.transform.SetParent(transform, false);
                SpriteRenderer renderer = dotGo.AddComponent<SpriteRenderer>();
                renderer.sprite = _sprite;
                renderer.color = _color;
                renderer.sortingOrder = _sortingOrder;
                dotGo.SetActive(false);

                Dot dot = new Dot();
                dot.Transform = dotGo.transform;
                dot.Renderer = renderer;
                dot.IsAlive = false;
                _dots[i] = dot;
            }
        }

        public void Spawn(Vector2 position)
        {
            Spawn(Random.Range(_minDots, _maxDots + 1), position);
        }

        public void Spawn(int dotCount, Vector2 position)
        {
            if (_dots == null || dotCount <= 0)
            {
                return;
            }

            for (int i = 0; i < dotCount; i++)
            {
                Dot dot = GetFreeDot();
                if (dot == null)
                {
                    return;
                }

                Vector2 direction = Random.insideUnitCircle.normalized;
                if (direction.sqrMagnitude < 0.01f)
                {
                    direction = Vector2.up;
                }

                float speed = _speed * Random.Range(0.6f, 1.2f);
                dot.Velocity = new Vector3(direction.x * speed, direction.y * speed + 1.2f, 0f);
                dot.Life = _lifeTime * Random.Range(0.75f, 1.15f);
                dot.IsAlive = true;
                dot.Transform.position = new Vector3(position.x, position.y, 0f);
                dot.Transform.localScale = Vector3.one * (_dotSize * Random.Range(0.7f, 1.3f));
                dot.Renderer.color = _color;
                dot.Transform.gameObject.SetActive(true);
            }
        }

        private Dot GetFreeDot()
        {
            for (int i = 0; i < _dots.Length; i++)
            {
                int index = (_cursor + i) % _dots.Length;
                if (!_dots[index].IsAlive)
                {
                    _cursor = (index + 1) % _dots.Length;
                    return _dots[index];
                }
            }

            return null;
        }

        private void Update()
        {
            if (_dots == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            for (int i = 0; i < _dots.Length; i++)
            {
                Dot dot = _dots[i];
                if (!dot.IsAlive)
                {
                    continue;
                }

                dot.Life -= deltaTime;
                if (dot.Life <= 0f)
                {
                    dot.IsAlive = false;
                    dot.Transform.gameObject.SetActive(false);
                    continue;
                }

                // 简单抛物线：水平匀速，竖直受重力
                dot.Velocity.y -= 18f * deltaTime;
                dot.Transform.position += dot.Velocity * deltaTime;

                Color fading = _color;
                fading.a = Mathf.Clamp01(dot.Life / _lifeTime);
                dot.Renderer.color = fading;
            }
        }
    }
}
