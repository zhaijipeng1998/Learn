using System.Collections.Generic;
using UnityEngine;
using Wuxia.Combat;
using Wuxia.Core.Presentation;
using Wuxia.UI;

namespace Wuxia.Enemies
{
    /// <summary>
    /// BOSS 共同骨架：三阶段切换（血量 60% / 25%，切换时 1 s 无敌 + 震屏 + 血条提示）、
    /// 招式调度节奏、召唤与分身的统一管理、死亡时清理战场。
    /// 具体的招式组合由子类在 TickAi 里按阶段挑，本类不写「某个 BOSS」的特例。
    /// @trace MECH-007
    /// </summary>
    public abstract class BossBase : EnemyBase
    {
        private const float CLEANUP_RADIUS = 14f;

        [SerializeField] protected BossData _bossData;

        protected HudController _hud;
        protected CameraShake _shake;
        protected int _phaseIndex;
        protected float _skillTimer;
        protected bool _isTransitioning;

        private EnemyData _runtimeData;
        private float _transitionTimer;
        private readonly List<GameObject> _spawned = new List<GameObject>();

        public BossData BossData { get { return _bossData; } }
        public int PhaseIndex { get { return _phaseIndex; } }
        public bool IsTransitioning { get { return _isTransitioning; } }
        public float SkillTimer { get { return _skillTimer; } }

        /// <summary>由波次控制器在开 BOSS 战时调用：注入数据、目标、HUD 并接管血条。</summary>
        public void SetupBoss(BossData data, Transform target, DamageResolver resolver,
            LayerMask playerMask, float surfaceY, LayerMask groundMask, HudController hud)
        {
            _bossData = data;

            // BOSS 复用一个运行时 EnemyData 承载骨架参数（血量 / 体型 / 移速 / 颜色），
            // 招式数值全部在 BossData 里，不把两套数据混在一个资产里。
            _runtimeData = ScriptableObject.CreateInstance<EnemyData>();
            _runtimeData.ConfigureRuntime(data.MaxHealth, data.MoveSpeed, data.Size, data.Color);

            Setup(_runtimeData, target, resolver, playerMask, surfaceY, groundMask);

            _hud = hud;
            _shake = FindObjectOfType<CameraShake>();
            _phaseIndex = 0;
            _skillTimer = data.SkillCooldown;
            _isTransitioning = false;

            if (_hud != null)
            {
                _hud.ShowBoss(data.DisplayName);
                _hud.SetBossHealth(data.MaxHealth, data.MaxHealth);
                _hud.SetBossPhase(PhaseName(0));
            }

            if (_health != null)
            {
                _health.OnHealthChanged += HandleHealthChanged;
                _health.OnDied += HandleBossDied;
            }
        }

        protected override void OnDestroy()
        {
            if (_health != null)
            {
                _health.OnHealthChanged -= HandleHealthChanged;
                _health.OnDied -= HandleBossDied;
            }

            if (_runtimeData != null)
            {
                Destroy(_runtimeData);
            }

            base.OnDestroy();
        }

        protected override void Update()
        {
            // 阶段切换的 1 s 无敌期内不接受输入也不出招，让玩家看清阶段变化
            if (_isTransitioning)
            {
                _transitionTimer -= Time.deltaTime;
                if (_transitionTimer <= 0f)
                {
                    _isTransitioning = false;
                }

                return;
            }

            base.Update();
        }

        // ---------------- 阶段 ----------------

        private void HandleHealthChanged(int current, int max)
        {
            if (_bossData == null)
            {
                return;
            }

            float ratio = max > 0 ? (float)current / max : 0f;
            if (_hud != null)
            {
                _hud.SetBossHealth(current, max);
            }

            int target = 0;
            if (ratio <= _bossData.Phase3Threshold)
            {
                target = 2;
            }
            else if (ratio <= _bossData.Phase2Threshold)
            {
                target = 1;
            }

            if (target > _phaseIndex && !_isTransitioning)
            {
                BeginTransition(target);
            }
        }

        private void BeginTransition(int phase)
        {
            _phaseIndex = phase;
            _isTransitioning = true;
            _transitionTimer = _bossData.PhaseInvincible;

            StopHorizontal();

            if (_health != null)
            {
                _health.MarkInvincible(_bossData.PhaseInvincible);
            }

            if (_shake != null)
            {
                _shake.ShakePixels(6f, 0.25f);
            }

            if (_hud != null)
            {
                _hud.SetBossPhase(PhaseName(phase));
            }

            Debug.Log("[Boss] " + _bossData.DisplayName + " 进入" + PhaseName(phase) + "（1 s 无敌）");
            OnPhaseChanged(phase);
        }

        /// <summary>子类在白金阶段切换时重置自己的招式状态（清空正在执行的招式）。</summary>
        protected virtual void OnPhaseChanged(int phase)
        {
        }

        private static string PhaseName(int phase)
        {
            if (phase <= 0)
            {
                return "一阶段";
            }

            return phase == 1 ? "二阶段" : "三阶段";
        }

        /// <summary>三阶段起招式速度 +20%（时长除以倍率）。</summary>
        protected float ActionScale
        {
            get
            {
                if (_bossData == null || _phaseIndex < 2)
                {
                    return 1f;
                }

                return 1f / Mathf.Max(1.01f, _bossData.Phase3SpeedUp);
            }
        }

        protected void StartCooldown()
        {
            _skillTimer = _bossData.SkillCooldown * ActionScale;
        }

        // ---------------- 招式工具 ----------------

        /// <summary>在身前一块矩形里结算伤害。forward 为判定框中心相对自身的水平偏移。</summary>
        protected void HitPlayerBox(float forward, Vector2 size, int damage, float knockback)
        {
            Vector2 center = (Vector2)transform.position + new Vector2(forward * _facing, 0f);
            AreaDamage.DealArea(center, size, _playerMask, _resolver, damage, knockback, 0f, 0.04f,
                _facing, transform.position, _bossData != null ? _bossData.DisplayName : "boss");
        }

        protected void HitPlayerAround(Vector2 size, int damage, float knockback)
        {
            AreaDamage.DealArea(transform.position, size, _playerMask, _resolver, damage, knockback, 0f, 0.04f,
                _facing, transform.position, _bossData != null ? _bossData.DisplayName : "boss");
        }

        protected void SpawnProjectile(Vector2 start, Vector2 direction, float speed, int damage, float life, Vector2 size)
        {
            Vector2 velocity = direction.sqrMagnitude > 0.001f ? direction.normalized * speed : new Vector2(_facing * speed, 0f);

            GameObject go = new GameObject("BossProjectile");
            go.transform.position = new Vector3(start.x, start.y, 0f);

            EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
            projectile.Initialize(velocity, damage, life, _playerMask, _resolver, "boss_projectile",
                _bossData != null ? _bossData.Color : Color.black, size);
        }

        /// <summary>预警后从上方落下的剑：落点先画标记，剑以「高度 ÷ 预警时长」的速度下坠，正好在预警结束时落地。</summary>
        protected void SpawnFallingBlade(Vector2 landing, float telegraph, int damage)
        {
            const float dropHeight = 6f;

            ArrowLandingMarker.Spawn(landing, telegraph, _bossData != null ? _bossData.Color : Color.black);

            float speed = dropHeight / Mathf.Max(0.1f, telegraph);
            GameObject go = new GameObject("BossFallingBlade");
            go.transform.position = new Vector3(landing.x, landing.y + dropHeight, 0f);

            EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
            projectile.Initialize(new Vector2(0f, -speed), damage, telegraph + 0.4f, _playerMask, _resolver,
                "boss_blade", _bossData != null ? _bossData.Color : Color.black, new Vector2(0.24f, 0.9f));
        }

        /// <summary>召唤小怪（不计入波次人头，BOSS 死亡时一并清掉）。</summary>
        protected void SpawnMinions(int count)
        {
            if (_bossData == null || _bossData.MinionData == null || count <= 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * 1.8f;
                float x = transform.position.x + offset;

                EnemyBase minion = EnemyFactory.Create(_bossData.MinionData,
                    new Vector3(x, _surfaceY + _bossData.MinionData.Size.y * 0.5f, 0f),
                    _target, _resolver, _playerMask, gameObject.layer, _surfaceY, _groundMask);

                if (minion != null)
                {
                    _spawned.Add(minion.gameObject);
                }
            }
        }

        /// <summary>分身：一击就破，靠近玩家但不还手。</summary>
        protected void SpawnClones(int count)
        {
            if (_bossData == null || count <= 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * 2.4f;
                BossClone clone = BossClone.Spawn(new Vector3(transform.position.x + offset, transform.position.y, 0f),
                    _bossData, _target, _resolver, _playerMask, _surfaceY, _groundMask, gameObject.layer);

                if (clone != null)
                {
                    _spawned.Add(clone.gameObject);
                }
            }
        }

        private void HandleBossDied()
        {
            if (_hud != null)
            {
                _hud.HideBoss();
            }

            // 召唤物与分身一并清场，避免 BOSS 死后残兵把玩家困住
            for (int i = 0; i < _spawned.Count; i++)
            {
                if (_spawned[i] != null)
                {
                    Destroy(_spawned[i]);
                }
            }

            _spawned.Clear();
            Debug.Log("[Boss] " + (_bossData != null ? _bossData.DisplayName : "BOSS") + " 已被击败。");
        }

        /// <summary>调试/测试用：直接跳到指定阶段（不改变血量）。</summary>
        public void ForcePhase(int phase)
        {
            if (_bossData == null)
            {
                return;
            }

            int clamped = Mathf.Clamp(phase, 0, 2);
            if (clamped == _phaseIndex)
            {
                return;
            }

            BeginTransition(clamped);
        }

        /// <summary>方便外部（HUD / 测试）读取战场半径内的残留物数量。</summary>
        public int SpawnedCount { get { return _spawned.Count; } }
        public float CleanupRadius { get { return CLEANUP_RADIUS; } }
    }
}
