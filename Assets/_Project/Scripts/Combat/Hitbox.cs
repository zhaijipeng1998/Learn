using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wuxia.Combat
{
    /// <summary>
    /// 命中判定框：判定窗开启时每帧做一次 OverlapBox，同一目标在一次攻击内只吃一次。
    /// 判定框尺寸与偏移来自 AttackData，偏移按朝向水平翻转。
    /// 只产出 DamageInfo，扣血与表现交给 DamageResolver。
    /// @trace MECH-003, NUM-001
    /// </summary>
    public sealed class Hitbox : MonoBehaviour
    {
        [SerializeField] private DamageResolver _resolver;
        [SerializeField] private LayerMask _targetMask;
        [SerializeField] private int _maxTargetsPerAttack = 8;
        [SerializeField] private bool _logHits = true;

        private readonly Collider2D[] _buffer = new Collider2D[16];
        private readonly List<Collider2D> _alreadyHit = new List<Collider2D>();

        private AttackData _data;
        private int _facing = 1;
        private bool _isActive;
        private int _hitCount;
        private bool _loggedWindow;

        /// <summary>本次攻击的伤害倍率（暴击、空中加成），由攻击方在起手时设置。</summary>
        public float DamageMultiplier = 1f;

        public bool IsActive { get { return _isActive; } }
        public int HitCount { get { return _hitCount; } }

        /// <summary>每次成功命中触发一次，用于回内、加连击数、播特效。</summary>
        public event Action<DamageInfo> OnHitLanded;

        public void BeginAttack(AttackData data, int facing)
        {
            _data = data;
            _facing = facing == 0 ? 1 : facing;
            _alreadyHit.Clear();
            _hitCount = 0;
            _isActive = false;
            _loggedWindow = false;
        }

        public void SetActiveWindow(bool isActive)
        {
            _isActive = isActive;
            if (isActive)
            {
                _loggedWindow = false;
            }
        }

        /// <summary>判定窗内每帧调用一次；同一目标不会重复结算。</summary>
        public void TickHit()
        {
            if (!_isActive || _data == null)
            {
                return;
            }

            Vector2 center = GetWorldCenter();
            int count = Physics2D.OverlapBoxNonAlloc(center, _data.HitboxSize, 0f, _buffer, _targetMask);

            // 每次判定窗只打一条诊断日志：能直接区分「框没盖住」与「盖住了但类型不对」
            if (_logHits && !_loggedWindow)
            {
                _loggedWindow = true;
                Debug.Log("[Hitbox] 判定窗首帧：OverlapBox 命中 " + count + " 个碰撞体"
                    + "，中心 " + center + "，尺寸 " + _data.HitboxSize
                    + "，层掩码 " + _targetMask.value + "，朝向 " + _facing);
            }
            for (int i = 0; i < count; i++)
            {
                Collider2D collider = _buffer[i];
                if (collider == null || _alreadyHit.Contains(collider))
                {
                    continue;
                }

                DamageReceiver receiver = collider.GetComponentInParent<DamageReceiver>();
                if (receiver == null)
                {
                    continue;
                }

                _alreadyHit.Add(collider);
                if (_hitCount >= _maxTargetsPerAttack)
                {
                    break;
                }

                DamageInfo info = BuildInfo(receiver);
                bool applied;
                if (_resolver != null)
                {
                    applied = _resolver.Apply(info, receiver);
                }
                else
                {
                    applied = receiver.ApplyDamage(info);
                }

                if (!applied)
                {
                    continue;
                }

                _hitCount++;
                if (OnHitLanded != null)
                {
                    OnHitLanded(info);
                }
            }
        }

        public void EndAttack()
        {
            _isActive = false;
            _data = null;
            _alreadyHit.Clear();
        }

        private Vector2 GetWorldCenter()
        {
            if (_data == null)
            {
                return transform.position;
            }

            Vector2 offset = _data.HitboxOffset;
            offset.x *= _facing;
            return (Vector2)transform.position + offset;
        }

        private DamageInfo BuildInfo(DamageReceiver target)
        {
            DamageInfo info = new DamageInfo();
            info.Amount = Mathf.Max(1, Mathf.RoundToInt(_data.Damage * Mathf.Max(0.01f, DamageMultiplier)));
            info.KnockbackVelocity = _data.KnockbackVelocity;
            info.LaunchTime = _data.LaunchTime;
            info.HitStop = _data.HitStop;
            info.AttackId = _data.AttackId;
            info.HitPoint = target.transform.position;
            info.SourcePosition = transform.position;
            info.Facing = _facing;
            return info;
        }

        private void OnDrawGizmosSelected()
        {
            if (_data == null)
            {
                return;
            }

            Vector2 offset = _data.HitboxOffset;
            offset.x *= _facing == 0 ? 1 : _facing;
            Gizmos.color = new Color(0.78f, 0.2f, 0.17f, 0.35f);
            Gizmos.DrawCube((Vector2)transform.position + offset, _data.HitboxSize);
        }
    }
}
