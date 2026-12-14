using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 伤害数字：命中时从接触点向上飘并淡出。
    /// 用世界空间的 TextMesh 而不是 UI，因为伤害发生在世界坐标、要跟着镜头走。
    /// 计时用 unscaledDeltaTime，顿帧期间数字仍会继续冒出（否则定格时数字像卡住）。
    /// @trace NUM-001
    /// </summary>
    public sealed class DamagePopup : MonoBehaviour
    {
        private const float LIFETIME = 0.62f;
        private const float RISE = 0.95f;
        private const float FADE_START = 0.6f;
        private static readonly Color NORMAL_COLOR = new Color32(0xC8, 0x32, 0x2B, 0xFF);
        private static readonly Color HEAVY_COLOR = new Color32(0xE8, 0x4A, 0x30, 0xFF);

        private TextMesh _text;
        private MeshRenderer _renderer;
        private Color _baseColor;
        private Vector3 _origin;
        private float _time;
        private float _driftX;
        private bool _isActive;

        public bool IsActive { get { return _isActive; } }

        /// <summary>池化预建时调用一次。</summary>
        public void Init(Font font, int sortingOrder)
        {
            _text = gameObject.AddComponent<TextMesh>();
            _text.font = font;
            _text.fontSize = 64;
            _text.characterSize = 0.052f;
            _text.anchor = TextAnchor.MiddleCenter;
            _text.alignment = TextAlignment.Center;
            _text.color = NORMAL_COLOR;

            _renderer = GetComponent<MeshRenderer>();
            if (_renderer != null)
            {
                // TextMesh 必须用字体自带的材质，否则不显示
                _renderer.material = font.material;
                _renderer.sortingOrder = sortingOrder;
            }
        }

        public void Show(Vector3 worldPosition, int amount, bool isHeavy)
        {
            _origin = worldPosition;
            _driftX = Random.Range(-0.18f, 0.18f);
            _time = 0f;
            _isActive = true;
            _baseColor = isHeavy ? HEAVY_COLOR : NORMAL_COLOR;

            if (_text != null)
            {
                _text.text = amount.ToString();
                _text.characterSize = isHeavy ? 0.072f : 0.052f;
                _text.color = _baseColor;
            }

            transform.position = worldPosition;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            _isActive = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_isActive)
            {
                return;
            }

            _time += Time.unscaledDeltaTime;

            if (_time >= LIFETIME)
            {
                Hide();
                return;
            }

            float k = _time / LIFETIME;
            // 先快后慢的上飘，横向轻微漂移，避免连击时数字叠在一起
            float rise = RISE * (1f - (1f - k) * (1f - k));
            transform.position = _origin + new Vector3(_driftX * k, rise, 0f);

            if (_time > LIFETIME * FADE_START && _text != null)
            {
                float fade = 1f - Mathf.InverseLerp(LIFETIME * FADE_START, LIFETIME, _time);
                _text.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, fade);
            }
        }
    }
}
