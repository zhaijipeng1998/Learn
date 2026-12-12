using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 受击表现：把 SpriteRenderer 的颜色临时替换为白色，持续约一帧（Game.md「受击白闪 1 帧」）。
    /// 直接改 renderer.color 而不是材质属性块，避开不同管线 Shader 属性名差异。
    /// @trace MECH-003, ART-001
    /// </summary>
    public sealed class HitFlash : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _flashColor = Color.white;
        [SerializeField] private float _flashDuration = 0.02f;

        private Color _originalColor;
        private float _timer;
        private bool _hasOriginal;

        private void Awake()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (_renderer != null)
            {
                _originalColor = _renderer.color;
                _hasOriginal = true;
            }
        }

        private void Update()
        {
            if (_timer <= 0f)
            {
                return;
            }

            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = 0f;
            Restore();
        }

        public void Flash()
        {
            if (_renderer == null)
            {
                return;
            }

            if (!_hasOriginal)
            {
                _originalColor = _renderer.color;
                _hasOriginal = true;
            }

            _renderer.color = _flashColor;
            _timer = _flashDuration;
        }

        private void Restore()
        {
            if (_renderer != null && _hasOriginal)
            {
                _renderer.color = _originalColor;
            }
        }

        private void OnDisable()
        {
            Restore();
        }
    }
}
