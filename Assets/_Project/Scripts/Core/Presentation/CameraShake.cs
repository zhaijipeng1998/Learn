using UnityEngine;

namespace Wuxia.Core.Presentation
{
    /// <summary>
    /// 摄像机震动。数值以「屏幕像素」给，内部按 1 unit = 100 px 换算成世界单位，
    /// 与 Game.md「屏幕震动 3 px / 0.1 s」口径一致。
    /// 表现层组件：只被调用，不主动读取玩法状态（受击触发在 C 轮由战斗层调用）。
    /// @trace NUM-001, ART-001
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private float _pixelsPerUnit = 100f;

        [Header("受击震动默认值（Game.md）")]
        [SerializeField] private float _hitAmplitudePixels = 3f;
        [SerializeField] private float _hitDuration = 0.1f;

        private Vector3 _basePosition;
        private float _remaining;
        private float _duration;
        private float _amplitude;

        private void Awake()
        {
            if (_cameraTransform == null)
            {
                _cameraTransform = transform;
            }

            _basePosition = _cameraTransform.localPosition;
        }

        public float HitAmplitudePixels { get { return _hitAmplitudePixels; } }
        public float HitDuration { get { return _hitDuration; } }

        /// <summary>按 Game.md 的受击规格震动一次（3 px / 0.1 s）。</summary>
        public void PlayHitShake()
        {
            ShakePixels(_hitAmplitudePixels, _hitDuration);
        }

        public void ShakePixels(float amplitudePixels, float duration)
        {
            ShakeUnits(amplitudePixels / Mathf.Max(1f, _pixelsPerUnit), duration);
        }

        /// <summary>以世界单位给振幅。多次调用取「剩余时间更长 / 振幅更大」的一档，避免被小震动顶掉。</summary>
        public void ShakeUnits(float amplitudeUnits, float duration)
        {
            if (duration <= 0f || amplitudeUnits <= 0f)
            {
                return;
            }

            if (_remaining > 0f && _remaining > duration && _amplitude >= amplitudeUnits)
            {
                return;
            }

            _amplitude = amplitudeUnits;
            _duration = duration;
            _remaining = duration;
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null)
            {
                return;
            }

            if (_remaining <= 0f)
            {
                return;
            }

            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
            {
                _remaining = 0f;
                _cameraTransform.localPosition = _basePosition;
                return;
            }

            float decay = _remaining / Mathf.Max(0.0001f, _duration);
            Vector2 offset = Random.insideUnitCircle * (_amplitude * decay);
            _cameraTransform.localPosition = _basePosition + new Vector3(offset.x, offset.y, 0f);
        }

        /// <summary>镜头被外部移动（切场景）后重设基准点。</summary>
        public void Rebase()
        {
            if (_cameraTransform != null)
            {
                _basePosition = _cameraTransform.localPosition;
            }
        }
    }
}
