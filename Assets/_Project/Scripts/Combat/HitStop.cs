using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 命中定格：把 Time.timeScale 压到 0，用 unscaledDeltaTime 计时，结束后恢复原值。
    /// 叠多次命中取最长的剩余时间，不会因为连击互相打断。
    /// 注意：这是全局停顿，UI 与特效会一起停（Game.md 的 0.05 s 规格按此口径实现）。
    /// @trace NUM-001
    /// </summary>
    public sealed class HitStop : MonoBehaviour
    {
        private float _remaining;
        private float _restoreTimeScale = 1f;
        private bool _isActive;

        public bool IsActive { get { return _isActive; } }
        public float Remaining { get { return _remaining; } }

        private void Awake()
        {
            // 安全网：上一轮 Play 里如果时间被压到 0 且没恢复，进场景时强制拉回 1
            if (Time.timeScale <= 0f)
            {
                Time.timeScale = 1f;
            }
        }

        /// <summary>冻结指定秒数；已在冻结中则延长到更长的剩余时间。</summary>
        public void Freeze(float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }

            if (!_isActive)
            {
                _restoreTimeScale = Time.timeScale <= 0f ? 1f : Time.timeScale;
                _isActive = true;
            }

            _remaining = Mathf.Max(_remaining, seconds);
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (!_isActive)
            {
                return;
            }

            _remaining -= Time.unscaledDeltaTime;
            if (_remaining > 0f)
            {
                return;
            }

            Release();
        }

        private void Release()
        {
            _remaining = 0f;
            _isActive = false;
            Time.timeScale = _restoreTimeScale;
        }

        private void OnDisable()
        {
            if (_isActive)
            {
                Release();
            }
        }
    }
}
