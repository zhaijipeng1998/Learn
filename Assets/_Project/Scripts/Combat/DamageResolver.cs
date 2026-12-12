using UnityEngine;
using Wuxia.Core.Presentation;

namespace Wuxia.Combat
{
    /// <summary>
    /// 伤害结算唯一入口：先让受击盒决定是否生效，生效后才播命中定格、震屏与墨点。
    /// 好处是被无敌帧挡掉的攻击不会触发假反馈（不会出现「闪白但没掉血」）。
    /// @trace MECH-003
    /// </summary>
    public sealed class DamageResolver : MonoBehaviour
    {
        [SerializeField] private HitStop _hitStop;
        [SerializeField] private CameraShake _cameraShake;
        [SerializeField] private InkSplashSpawner _inkSplash;
        [SerializeField] private bool _enableHitStop = true;

        private int _lastHitFrame;
        private int _hitsThisFrame;

        /// <summary>返回这一击是否真的生效（未生效则不会产生任何表现）。</summary>
        public bool Apply(DamageInfo info, DamageReceiver target)
        {
            if (target == null)
            {
                return false;
            }

            if (!target.ApplyDamage(info))
            {
                return false;
            }

            if (_enableHitStop && _hitStop != null)
            {
                _hitStop.Freeze(info.HitStop);
            }

            if (_cameraShake != null)
            {
                _cameraShake.PlayHitShake();
            }

            if (_inkSplash != null)
            {
                _inkSplash.Spawn(info.HitPoint);
            }

            if (Time.frameCount != _lastHitFrame)
            {
                _lastHitFrame = Time.frameCount;
                _hitsThisFrame = 0;
            }

            _hitsThisFrame++;
            return true;
        }

        public int HitsThisFrame { get { return _hitsThisFrame; } }
    }
}
