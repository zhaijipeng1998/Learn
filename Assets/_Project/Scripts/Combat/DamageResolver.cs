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
                LastHitStop = ResolveHitStop(info);
                _hitStop.Freeze(LastHitStop);
            }

            if (_cameraShake != null)
            {
                _cameraShake.PlayHitShake();
            }

            if (_inkSplash != null)
            {
                _inkSplash.Spawn(info.HitPoint);
            }

            // 只给实现了受击反应的目标（敌人）冒伤害数字，玩家受伤看血条
            IHitReaction reaction = target.GetComponent<IHitReaction>();
            if (reaction != null)
            {
                reaction.OnHit(info);

                if (HitFeedback.Instance != null)
                {
                    HitFeedback.Instance.PlayDamage(info.HitPoint, info.Amount);
                }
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

        /// <summary>最近一次命中使用的顿帧时长（测试用，验证分档生效）。</summary>
        public float LastHitStop { get; private set; }

        /// <summary>
        /// 顿帧按伤害分档：轻击 2 帧、中击 3 帧、重击 5 帧（0.03 / 0.05 / 0.08 s）。
        /// 招式上单独配了更长的定格（比档位多 0.02 s 以上）才以配置为准，
        /// 否则所有攻击都是同一个手感，"重"就体现不出来。
        /// </summary>
        private static float ResolveHitStop(DamageInfo info)
        {
            float tier;
            if (info.Amount <= 10)
            {
                tier = 0.03f;
            }
            else if (info.Amount <= 20)
            {
                tier = 0.05f;
            }
            else
            {
                tier = 0.08f;
            }

            return info.HitStop > tier + 0.02f ? info.HitStop : tier;
        }
    }
}
