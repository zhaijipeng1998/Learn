using UnityEngine;

namespace Wuxia.Enemies
{
    /// <summary>
    /// 山门剑尊（HP 1200）：一阶段剑气三连 + 瞬移突刺；二阶段加剑阵（上层三剑逐个下刺）与分身 ×2；
    /// 三阶段加全屏剑雨（留 3 个安全格）与狂暴连刺（5 段）。
    /// @trace MECH-007, NUM-003
    /// </summary>
    public sealed class MountainSwordBoss : BossBase
    {
        private const int SKILL_WAVE = 0;
        private const int SKILL_BLINK_STAB = 1;
        private const int SKILL_SWORD_ARRAY = 2;
        private const int SKILL_CLONE = 3;
        private const int SKILL_RAIN = 4;
        private const int SKILL_RAGE = 5;

        private const float ENGAGE_DISTANCE = 4f;
        private const float MELEE_FORWARD = 1.3f;
        private const float MELEE_WIDTH = 2.4f;
        private const float MELEE_HEIGHT = 2.6f;
        private const float WAVE_INTERVAL = 0.16f;
        private const float ARRAY_INTERVAL = 0.18f;
        private const float ARRAY_SPACING = 2.2f;
        private const float RAIN_CELL_STEP = 1.8f;
        private const int RAIN_CELLS = 9;
        private const float RAIN_SETTLE = 0.9f;

        private int _skill = -1;
        private int _step;
        private float _timer;
        private int _remaining;
        private int _fired;

        protected override void TickAi(float deltaTime)
        {
            FaceTarget();

            if (_skill < 0)
            {
                TickIdle(deltaTime);
                return;
            }

            switch (_skill)
            {
                case SKILL_WAVE:
                    TickWave(deltaTime);
                    break;
                case SKILL_BLINK_STAB:
                    TickBlinkStab(deltaTime);
                    break;
                case SKILL_SWORD_ARRAY:
                    TickSwordArray(deltaTime);
                    break;
                case SKILL_CLONE:
                    TickClone(deltaTime);
                    break;
                case SKILL_RAIN:
                    TickRain(deltaTime);
                    break;
                case SKILL_RAGE:
                    TickRage(deltaTime);
                    break;
                default:
                    FinishSkill();
                    break;
            }
        }

        private void TickIdle(float deltaTime)
        {
            float distance = DistanceToTarget();
            if (distance > ENGAGE_DISTANCE)
            {
                MoveHorizontal(DirectionToTarget(), 1f);
            }
            else
            {
                StopHorizontal();
            }

            _skillTimer -= deltaTime;
            if (_skillTimer <= 0f)
            {
                PickSkill();
            }
        }

        private void PickSkill()
        {
            // 阶段解锁：一阶段 2 招，二阶段 5 招，三阶段全解锁
            int unlocked = _phaseIndex == 0 ? 2 : (_phaseIndex == 1 ? 5 : 6);
            _skill = Random.Range(0, unlocked);
            _step = 0;
            _remaining = 0;
            _fired = 0;

            switch (_skill)
            {
                case SKILL_WAVE:
                    _remaining = _bossData.PrimaryCount;
                    _timer = 0f;
                    break;
                case SKILL_BLINK_STAB:
                    _timer = _bossData.ChargeWindup * ActionScale;
                    break;
                case SKILL_SWORD_ARRAY:
                    _remaining = _bossData.AreaCount;
                    _timer = 0f;
                    break;
                case SKILL_CLONE:
                    _timer = 0.3f * ActionScale;
                    break;
                case SKILL_RAIN:
                    _timer = RAIN_SETTLE * ActionScale;
                    break;
                case SKILL_RAGE:
                    _remaining = _bossData.FinalCount;
                    _timer = 0f;
                    break;
            }

            StopHorizontal();
        }

        private void TickWave(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            // 三连扇形：中间一发正前，另两发上下偏一点，三发都能命中站桩目标
            float spread = _fired == 0 ? 0.14f : (_fired == 1 ? 0f : -0.14f);
            Vector2 muzzle = (Vector2)transform.position + new Vector2(_facing * 1.3f, 0.3f);
            Vector2 direction = new Vector2(_facing, spread);

            SpawnProjectile(muzzle, direction, _bossData.PrimarySpeed, _bossData.PrimaryDamage,
                _bossData.RangedLife, new Vector2(0.6f, 0.3f));

            _fired++;
            _remaining--;

            if (_remaining <= 0)
            {
                FinishSkill();
                return;
            }

            _timer = WAVE_INTERVAL * ActionScale;
        }

        private void TickBlinkStab(float deltaTime)
        {
            _timer -= deltaTime;

            if (_step == 0)
            {
                StopHorizontal();
                if (_timer > 0f)
                {
                    return;
                }

                // 瞬移：闪到玩家背后（这是招式设定，不是地形穿越）
                if (_target != null)
                {
                    float behind = _target.position.x - _facing * 1.4f;
                    transform.position = new Vector3(behind, transform.position.y, transform.position.z);
                    _facing = _target.position.x >= transform.position.x ? 1 : -1;
                }

                _step = 1;
                _timer = 0.12f * ActionScale;
                return;
            }

            if (_timer > 0f)
            {
                return;
            }

            HitPlayerBox(MELEE_FORWARD, new Vector2(MELEE_WIDTH, MELEE_HEIGHT), _bossData.ChargeDamage, 4f);
            FinishSkill();
        }

        private void TickSwordArray(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            float centerX = _target != null ? _target.position.x : transform.position.x;
            float offset = (_fired - (_bossData.AreaCount - 1) * 0.5f) * ARRAY_SPACING;
            float landingX = Mathf.Clamp(centerX + offset, -8.5f, 8.5f);
            float landingY = _target != null ? _target.position.y : transform.position.y;

            SpawnFallingBlade(new Vector2(landingX, landingY), _bossData.AreaTelegraph, _bossData.AreaDamage);

            _fired++;
            _remaining--;

            if (_remaining <= 0)
            {
                // 剑要等落下来才结束这招
                _timer = _bossData.AreaTelegraph * ActionScale;
                _remaining = -1;
                return;
            }

            _timer = ARRAY_INTERVAL * ActionScale;
        }

        private void TickClone(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            SpawnClones(_bossData.SummonCount);
            FinishSkill();
        }

        private void TickRain(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            if (_remaining < 0)
            {
                FinishSkill();
                return;
            }

            SpawnRain();
            _remaining = -1;
            _timer = RAIN_SETTLE * ActionScale;
        }

        private void SpawnRain()
        {
            bool[] safe = new bool[RAIN_CELLS];
            int gaps = Mathf.Clamp(_bossData.RangedSafeGaps, 0, RAIN_CELLS - 1);
            int placed = 0;

            for (int i = 0; i < RAIN_CELLS && placed < gaps; i++)
            {
                int index = Random.Range(0, RAIN_CELLS);
                if (!safe[index])
                {
                    safe[index] = true;
                    placed++;
                }
            }

            float landingY = _target != null ? _target.position.y : transform.position.y;
            float halfSpan = (RAIN_CELLS - 1) * 0.5f * RAIN_CELL_STEP;

            for (int i = 0; i < RAIN_CELLS; i++)
            {
                if (safe[i])
                {
                    continue;
                }

                float x = -halfSpan + i * RAIN_CELL_STEP;
                SpawnFallingBlade(new Vector2(x, landingY), _bossData.RangedTelegraph, _bossData.RangedDamage);
            }
        }

        private void TickRage(float deltaTime)
        {
            StopHorizontal();
            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            HitPlayerBox(MELEE_FORWARD, new Vector2(MELEE_WIDTH, MELEE_HEIGHT), _bossData.FinalDamage, 2f);
            _remaining--;

            if (_remaining <= 0)
            {
                FinishSkill();
                return;
            }

            _timer = _bossData.FinalInterval * ActionScale;
        }

        private void FinishSkill()
        {
            _skill = -1;
            _step = 0;
            StopHorizontal();
            StartCooldown();
        }

        protected override void OnPhaseChanged(int phase)
        {
            _skill = -1;
            _step = 0;
            StopHorizontal();
        }
    }
}
